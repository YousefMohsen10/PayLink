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
if (-not (Test-Path $ComposeFile)) { throw "Compose file not found: $ComposeFile" }
if (-not (Test-Path $ResolvedEnvFile)) { throw "Environment file not found: $ResolvedEnvFile" }
if (-not (Test-Path $StateFile)) {
    throw "No deployment snapshot found. Run deploy/deploy-local.ps1 successfully before rollback."
}
$Snapshot = @(Get-Content -Path $StateFile -Raw | ConvertFrom-Json)
$Restored = $false
foreach ($Entry in $Snapshot) {
    if ($Entry.BackupTag) {
        $TargetTag = '{0}-{1}:latest' -f $ProjectName, $Entry.Service
        & docker image tag $Entry.BackupTag $TargetTag
        if ($LASTEXITCODE -ne 0) { throw "Could not restore the previous $($Entry.Service) image." }
        $Restored = $true
    }
}
if (-not $Restored) { throw "The saved deployment snapshot contains no previous application images." }
Invoke-DockerCompose -Arguments @("up", "-d", "--no-build", "--remove-orphans")
Wait-ForApiHealth
Write-Host "Rollback completed and API health check passed."
