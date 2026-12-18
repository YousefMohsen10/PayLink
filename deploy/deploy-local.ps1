[CmdletBinding()]
param(
    [string]$ProjectName = "paylink",
    [string]$EnvFile = ".env",
    [string]$HealthUrl = "http://localhost:5080/api/health",
    [int]$HealthTimeoutSeconds = 120
)
$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ComposeFile = Join-Path $RepoRoot "docker-compose.yml"
$ResolvedEnvFile = Join-Path $RepoRoot $EnvFile
$StateFile = Join-Path $PSScriptRoot ".deployment-state.json"
$Services = @("backend", "frontend", "electroco", "aquaco", "topupnet", "smsgateway")
$Timestamp = Get-Date -Format "yyyyMMdd-HHmmss"

function Invoke-DockerCompose {
    param([string[]]$Arguments)
    & docker compose --project-name $ProjectName --env-file $ResolvedEnvFile --file $ComposeFile @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Docker Compose failed: $($Arguments -join ' ')" }
}
function Wait-ForApiHealth {
    $Deadline = (Get-Date).AddSeconds($HealthTimeoutSeconds)
    do {
        try {
            $Response = Invoke-WebRequest -Uri $HealthUrl -Method Get -TimeoutSec 5
            if ($Response.StatusCode -ge 200 -and $Response.StatusCode -lt 300) { return }
        } catch { Start-Sleep -Seconds 3 }
    } while ((Get-Date) -lt $Deadline)
    throw "API health check did not succeed within $HealthTimeoutSeconds seconds: $HealthUrl"
}
function Restore-PreviousImages {
    param([object[]]$Snapshot)
    $Restored = $false
    foreach ($Entry in $Snapshot) {
        if ($Entry.BackupTag) {
            $TargetTag = '{0}-{1}:latest' -f $ProjectName, $Entry.Service
            & docker image tag $Entry.BackupTag $TargetTag
            if ($LASTEXITCODE -ne 0) { throw "Could not restore the previous $($Entry.Service) image." }
            $Restored = $true
        }
    }
    if ($Restored) { Invoke-DockerCompose -Arguments @("up", "-d", "--no-build", "--remove-orphans") }
    return $Restored
}
if (-not (Test-Path $ComposeFile)) { throw "Compose file not found: $ComposeFile" }
if (-not (Test-Path $ResolvedEnvFile)) {
    throw "Environment file not found: $ResolvedEnvFile. Copy .env.example to .env and configure local values first."
}
$Snapshot = foreach ($Service in $Services) {
    $ImageName = '{0}-{1}:latest' -f $ProjectName, $Service
    $ImageId = & docker image inspect $ImageName --format "{{.Id}}" 2>$null
    if ($LASTEXITCODE -eq 0 -and $ImageId) {
        $BackupTag = "paylink-rollback:$Timestamp-$Service"
        & docker image tag $ImageId $BackupTag
        if ($LASTEXITCODE -ne 0) { throw "Could not preserve the previous $Service image." }
        [pscustomobject]@{ Service = $Service; BackupTag = $BackupTag }
    } else {
        [pscustomobject]@{ Service = $Service; BackupTag = $null }
    }
}
$Snapshot | ConvertTo-Json -Depth 4 | Set-Content -Path $StateFile -Encoding utf8
try {
    Invoke-DockerCompose -Arguments @("config", "--quiet")
    Invoke-DockerCompose -Arguments @("build")
    Invoke-DockerCompose -Arguments @("up", "-d", "--remove-orphans")
    Wait-ForApiHealth
    Write-Host "PayLink deployment completed and API health check passed."
    Write-Host "Previous image snapshot is available to deploy/rollback.ps1."
} catch {
    Write-Warning "Deployment failed: $($_.Exception.Message)"
    try {
        $Restored = Restore-PreviousImages -Snapshot $Snapshot
        if ($Restored) { Write-Warning "Previous images were restored." }
        else { Write-Warning "No previous application images were available to restore." }
    } catch { Write-Warning "Automatic rollback also failed: $($_.Exception.Message)" }
    throw
}
