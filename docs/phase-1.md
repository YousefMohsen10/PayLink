# Phase 1 implementation notes

Phase 1 establishes the monorepo runtime foundation only. The React page makes a browser-side request to `/api/health`, and the ASP.NET Core API returns a static health payload. Compose starts Nginx, the API, and SQL Server with persistent database storage. GitHub Actions restores/builds/tests .NET, lints/builds the frontend, and builds both application images.

No payment flows, identity/authentication, billers, wallets, database entities, migrations, or business behavior are implemented in this phase. The existing modular project scaffold remains available for later phases.
