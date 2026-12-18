# PayLink

PayLink is a university team project implementing a .NET modular monolith with SQL Server and RabbitMQ workers for asynchronous Notifications and Reconciliation processing.

## Technology stack

- React 19 and Vite, served by Nginx
- ASP.NET Core Web API on .NET 10
- Microsoft SQL Server 2022 Developer container
- RabbitMQ 4 with Management UI for Notifications and Reconciliation consumers
- Docker Compose and GitHub Actions

## Prerequisites

Install Git, Docker Desktop (with Linux containers enabled), and optionally .NET 10 SDK and Node.js 22 for running checks outside Docker. Allow Docker enough memory for SQL Server (4 GB or more recommended).

## Repository structure

- `src/Frontend/` ? React app, Vite, Nginx config and Dockerfile
- `src/Backend/PayLink.Api/` ? API host and Dockerfile
- `src/Backend/Modules/` and `BuildingBlocks/` ? prepared modular monolith project scaffold for later phases
- `tests/` ? unit, integration, and architecture test projects
- `docs/` ? architecture, infrastructure, Phase 1 notes, and architecture decisions
- `.github/workflows/ci.yml` ? build, test, lint, and container build pipeline

## Run with Docker Compose

From the repository root, copy `.env.example` to `.env`, then run:

```bash
docker compose up --build
```

On PowerShell, copy the file with `Copy-Item .env.example .env`. Visit the frontend at **http://localhost:3000**. The API endpoint is **http://localhost:5080/api/health**. SQL Server listens on **localhost:1433** (database name `PayLink`, login `sa`); RabbitMQ Management is at **http://localhost:15672** (example login `paylink` / `paylink`). The API publishes payment outcome events; `notifications-consumer` and `reconciliation-consumer` process their durable queues separately.

To stop services, press Ctrl+C and run `docker compose down`. Data stays in the `sqlserver_data` and `rabbitmq_data` named volumes. To delete containers and both volumes, run `docker compose down --volumes` (this permanently deletes local database and broker data).

Useful commands:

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
dotnet build PayLink.sln
dotnet test PayLink.sln
```

Frontend (requires Node.js 22):

```bash
cd src/Frontend
npm ci
npm run lint
npm run build
```

The UI uses `/api/health`, which works locally when the frontend is served through Compose/Nginx. Running the Vite dev server directly does not configure an API proxy yet.

## Team Git workflow

Use `main` as the protected production branch and `develop` as the integration branch. Create short feature branches from `develop` (`feature/<name>`, `fix/<name>`, or `docs/<name>`), open pull requests back to `develop`, and keep commits focused. Promote an integration release from `develop` to `main` through a reviewed pull request. Do not commit `.env`, credentials, or build outputs.

Pull requests should explain the change, link related work, and include relevant verification results. Require at least one teammate review and all CI checks to pass before merging. Keep branches current and resolve review conversations.

### Enable branch protection on GitHub

A repository administrator must configure this in GitHub; it is not set automatically by this project. Open **Settings ? Rules ? Rulesets** (or **Branches ? Branch protection rules**) and add rules targeting `main`; require a pull request, at least one approval, and status checks. After the first CI run, select the backend, frontend, and Docker image jobs as required checks. Apply equivalent PR and CI requirements to `develop` if desired. Disable direct pushes and force pushes to `main`.

## Documentation

See [architecture](docs/architecture.md), [infrastructure](docs/infrastructure.md), [Phase 1 notes](docs/phase-1.md), and [architecture decisions](docs/adr/).
