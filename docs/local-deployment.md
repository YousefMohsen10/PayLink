# Local deployment and rollback

PayLink deploys as a Docker Compose stack: SQL Server, RabbitMQ, the API, two RabbitMQ consumers, the Nginx frontend, and four mock billers. The same scripts are used by the main-branch CI deployment job and by a team laptop.

## Prerequisites

- Docker Engine or Docker Desktop with Compose v2 and Linux containers.
- PowerShell 7 (`pwsh`).
- At least 4 GB of memory available to Docker for SQL Server.
- A local `.env` created from `.env.example`; never commit it.

```bash
cp .env.example .env
```

On PowerShell, use `Copy-Item .env.example .env`.

## Deploy

From the repository root:

```bash
pwsh -NoLogo -NoProfile -File deploy/deploy-local.ps1 -ProjectName paylink -HealthTimeoutSeconds 180
```

The script:

1. Verifies the Compose file and `.env`.
2. Snapshots the current `paylink-<service>:latest` application images in `deploy/.deployment-state.json` (gitignored).
3. Builds all images and starts the stack with `docker compose up -d`.
4. Waits for `http://localhost:5080/api/health` to return a successful response.

Verify the deployment:

```bash
curl --fail http://localhost:5080/api/health
docker compose --project-name paylink --env-file .env ps
```

`/api/health` reports `Healthy` only when SQL Server and RabbitMQ are reachable. The `ps` output should show all ten services running: `db`, `rabbitmq`, `backend`, `frontend`, `notifications-consumer`, `reconciliation-consumer`, `electroco`, `aquaco`, `topupnet`, and `smsgateway`.

## Roll back

If a deployment is unhealthy or a newly built image must be reverted:

```bash
pwsh -NoLogo -NoProfile -File deploy/rollback.ps1 -ProjectName paylink -HealthTimeoutSeconds 180
```

The rollback script:

1. Reads the image snapshot written by the last deploy.
2. Re-tags the saved previous images as `paylink-<service>:latest`.
3. Recreates the stack with `docker compose up -d --no-build`.
4. Waits for `/api/health` again.

Rollback requires a snapshot from a prior successful deployment. If no snapshot exists, the script exits with an error. The deploy script also attempts the same image restore automatically when a deployment fails.

## Automatic local deployment on push

For a team laptop that should update itself when a branch moves, install the watcher user service:

```bash
bash deploy/install-local-watcher.sh
```

The watcher:

1. Clones `origin/develop` into `~/PayLink-deploy` (override with `PAYLINK_DEPLOY_DIR`).
2. Polls `origin/develop` every 20 seconds (`PAYLINK_POLL_SECONDS`) and redeploys when the branch commit changes.
3. Copies `.env` from this repository, runs `deploy/deploy-local.ps1`, and verifies `http://localhost:3000/` plus the website's `/api/health` proxy.
4. Records the deployed commit in `~/.local/state/paylink-watcher/`, so restarts do not rebuild unnecessarily.

Prerequisites: Docker, Git, curl, Python 3, PowerShell 7 (`pwsh`, or `~/.local/share/powershell/pwsh`), and a running systemd user manager. Use `PAYLINK_WATCH_BRANCH=main bash deploy/install-local-watcher.sh` to watch `main` instead of `develop`. Run `bash deploy/watch-and-deploy.sh --once` for a single manual check and deploy.

View logs and check status:

```bash
journalctl --user -u paylink-watcher -f
systemctl --user status paylink-watcher
```

To keep the watcher running after logout or reboot, enable lingering for your user:

```bash
sudo loginctl enable-linger "$USER"
```

Only commits pushed to the watched branch are deployed; feature-branch pushes deploy after they are merged into that branch.

## CI behavior

- **Every push and pull request:** backend restore/format/build/test with coverage and a 70% domain line gate, frontend lint/build, mock-biller integration tests, Docker image builds, and a full-stack Compose smoke test (outside `main` and the default branch) that also exercises deploy and rollback.
- **Push to `main` or the default branch (`develop`):** the `Deploy full stack locally` job runs after the quality jobs, invokes `deploy/deploy-local.ps1` (creating `.env` from `.env.example` only when `.env` is absent), verifies all ten services, `/api/health`, the website root at `http://localhost:3000/`, and the `/api` proxy through the website, then leaves the stack running on the deployment target.
- **Where the site runs:** the job uses `vars.LOCAL_DEPLOY_RUNNER` when set, otherwise a temporary `ubuntu-latest` GitHub-hosted runner. To keep the website reachable after the workflow finishes, point `LOCAL_DEPLOY_RUNNER` at a persistent self-hosted runner label (for example `self-hosted`), or run `deploy/deploy-local.ps1` on a team laptop. A GitHub-hosted runner is destroyed when the job ends, so the site is only available during the run.
- **Failure visibility:** a failed deployment fails the workflow and prints the Compose logs. On a self-hosted runner or laptop, the previous images remain available for the rollback command above.
