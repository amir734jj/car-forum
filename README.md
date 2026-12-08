# Car Forum

Car Forum is a Blazor WebAssembly forum backed by a native-AOT ASP.NET Core API,
PostgreSQL, Dapper.AOT, ASP.NET Core Identity, and
`amir734jj/sql-query-builder-aot`.

## Projects

- `Api` exposes HTTP endpoints and composition only.
- `Logic` contains application services and Identity stores.
- `Data` owns Dapper execution extensions and PostgreSQL connection creation.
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
native compiler toolchain, and the chiseled-extra runtime includes ICU and time
zone data for globalization.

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
The regular build completes with zero warnings, and the native publish removes
the MVC controller trimming warning.
