# Infrastructure overview

- **Frontend:** Vite builds the React app in a Node build stage; Nginx serves the resulting static files.
- **API:** .NET 10 multi-stage build produces a small ASP.NET Core runtime image.
- **Database:** official SQL Server 2022 Developer container with a named persistent volume.
- **Compose network:** services resolve each other by service name. The API connection string uses host `db`; Nginx proxies `/api/` to `backend`.
- **Startup:** the API waits for SQL Server's `service_healthy` condition. The API remains deliberately independent of a live database until data access is introduced.
- **Configuration:** copy `.env.example` to `.env`; Compose injects `MSSQL_SA_PASSWORD`. Local `.env` files are ignored by Git.
