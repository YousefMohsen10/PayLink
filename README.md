# PayLink

PayLink is a university team project for utility bill payments and digital wallets. The Phase 2 repository includes a React demo client, an ASP.NET Core API host, SQL Server, controllable mock billers, and RabbitMQ infrastructure.

## Technology stack

- React 19 and Vite, served by Nginx
- ASP.NET Core Web API on .NET 10
- Microsoft SQL Server 2022
- RabbitMQ with the management plugin
- Docker Compose and GitHub Actions
- Mock providers: ElectroCo, AquaCo, TopUpNet, and SmsGateway

## Prerequisites

Install Git and Docker Desktop with Linux containers enabled. Allow Docker enough memory for SQL Server (4 GB or more recommended).

## Clean-clone startup

Run these two commands from the repository root:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

The local services are exposed at:

| Service | URL |
|---|---|
| React frontend | http://localhost:3000 |
| PayLink API health | http://localhost:5080/api/health |
| OpenAPI document | http://localhost:5080/openapi/v1.json |
| SQL Server | localhost:1433 |
| RabbitMQ AMQP | localhost:5672 |
| RabbitMQ Management UI | http://localhost:15672 |
| ElectroCo | http://localhost:5101 |
| AquaCo | http://localhost:5102 |
| TopUpNet | http://localhost:5103 |
| SMS Gateway | http://localhost:5104 |

RabbitMQ's local development credentials and all other sample values are in `.env.example`. Replace them before using a shared environment. Never commit `.env`.

Development startup applies the available database migrations and seeds demo accounts and biller catalog data. The seeded administrator is `admin@paylink.local`; use the value of `DEVELOPMENT_SEED_PASSWORD` from `.env` to sign in. The provider gateway intentionally fails closed with `BILLER_ADAPTER_NOT_CONFIGURED` until the provider-specific adapter is integrated.

To stop the stack, press Ctrl+C or run `docker compose down`. Data remains in the named SQL Server and RabbitMQ volumes. To remove all local data as well, run `docker compose down --volumes`.

## Local checks

Backend (requires .NET 10 SDK):

```bash
dotnet restore PayLink.sln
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

## Deployment options

See [Deployment comparison](docs/deployment-comparison.md) for the trade-offs between local Docker Compose, a cloud VM, and managed containers.

## Repository structure

- `src/Frontend/` — React/Vite client and Nginx configuration
- `src/Backend/PayLink.Api/` — ASP.NET Core API host
- `src/Backend/Modules/` — modular monolith projects
- `mock-billers/` — local provider simulators and integration tests
- `deploy/` — local deployment and rollback scripts
- `docs/` — architecture, integration contracts, task tracking, and deployment notes
- `.github/workflows/ci.yml` — build, test, lint, Compose validation, and Docker build pipeline

## Team Git workflow

Use `develop` as the integration branch and short-lived feature branches for independent work. Open reviewed pull requests back to `develop`; do not merge another member's branch without their review. Require all relevant CI checks to pass before merging. Never commit credentials, `.env`, or build outputs.
