# LiftAndShift

A family-hosted Starting Strength progression tracker. Each family member follows the same fixed novice barbell programme, logs their sets, and the app derives progression and deloads automatically. See [CONTEXT.md](CONTEXT.md) for the domain language and [docs/adr](docs/adr) for design decisions.

## Getting started

Prerequisites: .NET SDK 10 (see `global.json`), Node 22, and a container runtime (Docker or Podman) for the Aspire-managed Postgres.

- Run everything (API, Nuxt frontend, Postgres, Papercut SMTP) through Aspire:
  ```sh
  dotnet run --project src/LiftAndShift.AspireHost
  ```
  Migrations and seed data are applied automatically in Development.
- Run the frontend on its own:
  ```sh
  cd src/LiftAndShift.Web/ClientApp
  npm ci
  npm run dev
  ```

## Tests

```sh
dotnet test                                  # unit, integration and functional tests
cd src/LiftAndShift.Web/ClientApp
npm test                                     # Vitest
npx nuxt typecheck && npx eslint app         # typecheck and lint
```

## Solution structure

- **Core**: domain entities, value objects, interfaces
- **UseCases**: application logic, CQRS handlers
- **Infrastructure**: EF Core / PostgreSQL data access, external services
- **Web**: API endpoints (FastEndpoints), plus the Nuxt 3 SSR frontend in `ClientApp/`
- **AspireHost** / **ServiceDefaults**: local orchestration and shared telemetry

## Deployment

The app runs as two containers (API and Nuxt) on the Ubuntu server at `192.168.1.135`, using its existing Postgres container. Images are stored in the private registry `registry.taylor.lan`.

| Piece    | Image                                                     | Port |
| -------- | --------------------------------------------------------- | ---- |
| API      | `registry.taylor.lan/myapp/liftandshift-web:latest`       | 5100 |
| Frontend | `registry.taylor.lan/myapp/liftandshift-clientapp:latest` | 3100 |

Both are served over plain HTTP: http://192.168.1.135:3100 is the app, and the browser calls the API at http://192.168.1.135:5100.

### Releasing

Log in to the registry once (`podman login registry.taylor.lan`), then from the repository root:

```sh
podman build -t registry.taylor.lan/myapp/liftandshift-web:latest -f src/LiftAndShift.Web/Dockerfile .
podman build -t registry.taylor.lan/myapp/liftandshift-clientapp:latest src/LiftAndShift.Web/ClientApp
podman push registry.taylor.lan/myapp/liftandshift-web:latest
podman push registry.taylor.lan/myapp/liftandshift-clientapp:latest

ssh craigt@192.168.1.135 'cd ~/liftandshift && docker compose pull && docker compose up -d'
```

The server also runs Watchtower, which may pick up a new `:latest` on its own.

### Server layout

Everything lives in `~/liftandshift/` as a Docker Compose project:

- `docker-compose.yml` runs both containers on the existing `pgnet` network, so the API reaches Postgres at host `postgres`. Nothing new is exposed on the host beyond ports 5100 and 3100.
- `.env` holds `POSTGRES_CONN`, the connection string for the `liftandshift` database and role. It is readable only by its owner and is not in the repository.
- `Database__ApplyMigrationsOnStartup=true` makes the API apply EF migrations when it starts.
- The API's CORS origin (`Cors__AllowedOrigins__0`) and the frontend's `NUXT_PUBLIC_API_BASE` are set to the server's IP. Change both if the app moves behind a hostname.

Before a risky change to production data, back up the database:

```sh
ssh craigt@192.168.1.135 'docker exec postgres pg_dump -U postgres liftandshift > ~/postgres/backups/liftandshift-$(date +%Y%m%d-%H%M%S).sql'
```
