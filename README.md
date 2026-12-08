# Car Forum

Car Forum is a Blazor WebAssembly forum backed by a native-AOT ASP.NET Core API,
PostgreSQL, Dapper.AOT, ASP.NET Core Identity, and
`amir734jj/sql-query-builder-aot`.

## Projects

- `Api` exposes HTTP endpoints and composition only.
- `Logic` contains application services and Identity stores.
- `Data` owns Dapper parameter binding, execution helpers, and PostgreSQL connection creation.
- `Migrations` owns typed database schema creation and seed migrations.
- `Models` contains all database entities and role constants.
- `Shared` contains API/UI contracts.
- `UI` is the Blazor WebAssembly client.

## Features

- Search cars through the NHTSA vehicle catalog.
- Create vehicle discussions and comments.
- Load a vehicle photo by VIN through the Auto.dev Vehicle Photos API.
- Use ASP.NET Core Identity with custom Dapper-backed stores.
- Make the first registered account an administrator; later accounts are regular users.
- Promote or demote users from the administration page.
- Store the protected Auto.dev API key in PostgreSQL-backed global configuration.

## Run with Docker

The Docker build uses .NET 11 Ubuntu Resolute images: the AOT SDK includes the
native compiler toolchain, and the standard runtime-deps image includes ICU and
time zone data for globalization. The final image installs curl for health checks.

The image checks `http://127.0.0.1:8080/health` every 30 seconds, with a
60-second startup grace period. The anonymous endpoint checks HTTP liveness,
not database or external-service availability. Docker runs curl directly to
probe the endpoint; no custom API command-line mode is needed.
Keep the container's HTTP listener on port 8080. For a Coolify HTTP health check,
use `GET /health` on port 8080 and expect status 200.

```powershell
docker compose up --build
```

Open <http://localhost:8080>, create the first account, then open **Admin** to save
the Auto.dev API key. Database data is persisted in a named volume.

The PostgreSQL credentials in `docker-compose.yml` are development defaults.
Replace them for a real deployment.

## Local development

Provide a standard PostgreSQL URL through `DATABASE_URL`, then run the projects:

```powershell
dotnet run --project Api
dotnet run --project UI
```

The development client expects the API at `http://localhost:5150`.
The generated OpenAPI document is available at
`http://localhost:5150/openapi/v1.json`, with the Scalar API reference at
`http://localhost:5150/scalar/v1`.

## Native AOT

The backend uses ASP.NET Core minimal APIs and is published with Native AOT.
String validation uses `StringLength` to avoid reflection-based collection checks.
Dapper reads use concrete result types at their call sites so Dapper.AOT can
generate row mappings. Its shared command factory binds SQL-builder parameters
and forwards cancellation tokens; do not wrap reads in generic Dapper helpers or
use `CommandDefinition`, which bypass source generation.
Mapped model properties opt into their `[Column]` names with `[Dapper.UseColumnAttribute]`.
A compile-time `DateTimeOffset` handler delegates timestamp conversion to the database provider.
The regular build completes with zero warnings, and the native publish removes
the MVC controller trimming warning.
