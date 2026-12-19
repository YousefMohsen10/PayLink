# PayLink

PayLink is a university team project implementing a .NET modular monolith with SQL Server and RabbitMQ workers for asynchronous Notifications and Reconciliation processing.

## Technology stack

- React 19 and Vite, served by Nginx
- ASP.NET Core Web API on .NET 10
- Microsoft SQL Server 2022 Developer container
- RabbitMQ 4 with Management UI for Notifications and Reconciliation consumers
- Docker Compose and GitHub Actions
- Mock providers: ElectroCo, AquaCo, TopUpNet, and SmsGateway

## Prerequisites

Install Git and Docker Desktop with Linux containers enabled. Allow Docker enough memory for SQL Server (4 GB or more recommended).

## Clean-clone startup

From the repository root, copy `.env.example` to `.env`, then run:

```bash
docker compose up --build
```

On PowerShell, copy the file with `Copy-Item .env.example .env`. Visit the frontend at **http://localhost:3000**. The API endpoint is **http://localhost:5080/api/health**. SQL Server listens on **localhost:1433** (database name `PayLink`, login `sa`); RabbitMQ Management is at **http://localhost:15672** (example login `paylink` / `paylink`). The API publishes payment outcome events; `notifications-consumer` and `reconciliation-consumer` process their durable queues separately.

To stop services, press Ctrl+C and run `docker compose down`. Data stays in the `sqlserver_data` and `rabbitmq_data` named volumes. To delete containers and both volumes, run `docker compose down --volumes` (this permanently deletes local database and broker data).

RabbitMQ's local development credentials and all other sample values are in `.env.example`. Replace them before using a shared environment. Never commit `.env`.

```bash
docker compose ps
docker compose logs -f
docker compose logs -f backend
docker compose logs -f notifications-consumer reconciliation-consumer
docker compose down
```

## Local checks

Backend (requires .NET 10 SDK):

```bash
dotnet restore PayLink.sln
dotnet format PayLink.sln --verify-no-changes --no-restore
dotnet build PayLink.sln --configuration Release
dotnet test PayLink.sln --configuration Release
```

Frontend (requires Node.js 22):

```bash
cd src/Frontend
npm ci
npm run lint
npm run build
```

Mock biller integration tests:

```bash
python mock-billers/tests/integration_tests.py
```

## Load and outage checks

The k6 load and biller outage scripts, account provisioning instructions, and current measured results are in the [load testing guide](docs/load-testing.md) and [2026-12-19 results](docs/load-test-results-2026-12-19.md). The latest run exposed that the local stack does not yet meet the 100 TPS / 250 ms performance target.

## Local deployment and rollback

Pushes to `main` or the repository default branch (`develop`) deploy the full Compose stack with the same script a team can run on a laptop. The full runbook is in [Local deployment and rollback](docs/local-deployment.md).

```bash
cp .env.example .env
pwsh -NoLogo -NoProfile -File deploy/deploy-local.ps1 -ProjectName paylink -HealthTimeoutSeconds 180
curl --fail http://localhost:5080/api/health
```

The deploy script validates Compose, snapshots the previous application images, builds and starts every service, and waits for `/api/health` to report `Healthy`. If deployment fails, it restores the previous images automatically. The snapshot is stored in `deploy/.deployment-state.json` (gitignored).

To roll back a local deployment:

```bash
pwsh -NoLogo -NoProfile -File deploy/rollback.ps1 -ProjectName paylink -HealthTimeoutSeconds 180
```

Rollback restores the saved image tags, recreates the stack without rebuilding, and waits for health. It requires a snapshot from a previous successful deployment. On `main` or the default branch (`develop`), the `Deploy full stack locally` job runs after the quality jobs, checks `/api/health` and the website at `http://localhost:3000`, and leaves the stack running on the deployment runner. Set the repository variable `LOCAL_DEPLOY_RUNNER` to a persistent self-hosted runner label (for example `self-hosted`) so the site stays available after the job; otherwise the workflow uses a temporary `ubuntu-latest` runner. You can also run the commands above on a team laptop.

To make a team laptop redeploy automatically when `develop` (or another branch) changes, install the watcher user service:

```bash
bash deploy/install-local-watcher.sh
```

The watcher polls the branch, runs the same deploy script whenever its commit changes, and verifies the website at `http://localhost:3000`. See [Local deployment and rollback](docs/local-deployment.md) for prerequisites, logs, and branch selection.

## Deployment options

See [Deployment comparison](docs/deployment-comparison.md) for the trade-offs between local Docker Compose, a cloud VM, and managed containers.

## Repository structure

- `src/Frontend/` — React/Vite client and Nginx configuration
- `src/Backend/PayLink.Api/` — ASP.NET Core API host
- `src/Backend/Modules/` — modular monolith projects
- `mock-billers/` — local provider simulators and integration tests
- `deploy/` — local deployment, automatic watcher, and rollback scripts
- `docs/` — architecture, integration contracts, task tracking, and deployment notes (including [local deployment and rollback](docs/local-deployment.md))
- `.github/workflows/ci.yml` — build, test, lint, Compose validation, and Docker build pipeline

## Team Git workflow

Use `develop` as the integration branch and short-lived feature branches for independent work. Open reviewed pull requests back to `develop`; do not merge another member's branch without their review. Require all relevant CI checks to pass before merging. Never commit credentials, `.env`, or build outputs.
