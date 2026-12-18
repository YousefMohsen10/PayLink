# Phase 1 architecture

```mermaid
flowchart LR
    Browser[Browser :8080] -->|HTML and /api requests| Frontend[Nginx + React]
    Frontend -->|/api/* proxy| API[ASP.NET Core API :8080]
    API -.->|ConnectionStrings:PayLink, reserved for data access| DB[(SQL Server :1433)]
    DB --- Volume[(sqlserver_data volume)]
```

Nginx serves the static Vite production build and forwards `/api/` requests over the Compose network to `backend`. The API provides a health endpoint. The SQL Server service persists its data in the named volume and must pass its health check before Compose starts the API. Database connectivity is configured by environment variable for future data-access work; Phase 1 does not create schemas or open database connections.
