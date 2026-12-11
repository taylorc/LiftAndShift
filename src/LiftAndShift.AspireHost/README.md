# Clean Architecture Aspire Host

This project uses .NET Aspire to orchestrate the application and its dependencies.

## PostgreSQL Container

The Aspire host runs a PostgreSQL container (persistent data volume) and provides the connection string to the Web application.

### Running the Application

1. Set `LiftAndShift.AspireHost` as the startup project
2. Run the application (F5 or Ctrl+F5)
3. The Aspire Dashboard will open, showing all running resources including the Postgres container
4. The Web application will automatically connect to it

### Connection String

Aspire injects `ConnectionStrings__liftandshift`, overriding the value in appsettings.json.

### Running Without Aspire

If you run the Web project directly, it uses the `liftandshift` connection string from appsettings.json, so you need a Postgres reachable at that address, e.g.:

```bash
podman run -d --name lns-pg -e POSTGRES_PASSWORD=postgres -p 5432:5432 postgres:17
```

### Database Migrations

From the repo root:
```bash
dotnet ef migrations add MigrationName -c AppDbContext -p src/LiftAndShift.Infrastructure -s src/LiftAndShift.Web -o Data/Migrations
dotnet ef database update -c AppDbContext -p src/LiftAndShift.Infrastructure -s src/LiftAndShift.Web
```

### Container Persistence

The container uses `ContainerLifetime.Persistent` plus a data volume, so data survives between runs. To reset, remove the container and its volume (`podman rm <name>`, `podman volume rm <volume>`).

### Tests

Functional tests start a throwaway Postgres via Testcontainers (needs Docker/Podman). Set `FUNCTIONALTESTS_POSTGRES` to a connection string to use an existing server instead. Playwright e2e runs create their own database on the server in `E2E_DB_SERVER` (default `localhost:5432`, `postgres`/`postgres`).
