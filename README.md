# Car Forum

A Blazor WebAssembly car forum backed by ASP.NET Core Native AOT, PostgreSQL,
Dapper.AOT, and ASP.NET Core Identity.

## Features

- Search vehicles and browse discussions without signing in
- Create posts, comment, like, and upload images
- Build a personal garage and view the most popular garage cars
- User profiles, avatars, roles, and administrator tools
- Light/dark mode and globally configurable Bootswatch themes
- Private S3-compatible image storage
- Responsive UI and SEO metadata

## Run with Docker

```powershell
docker compose up --build
```

Open <http://localhost:8080>. The first registered account becomes an
administrator.

Development defaults in `docker-compose.yml` should be replaced for production.
Mount `/app/data` to persist the vehicle-photo cache.

## Configuration

`DATABASE_URL` must contain a PostgreSQL URL.

For uploads, configure:

```text
SPACES_ENDPOINT=https://YOUR_ACCOUNT_ID.r2.cloudflarestorage.com
SPACES_KEY=YOUR_R2_ACCESS_KEY_ID
SPACES_SECRET=YOUR_R2_SECRET_ACCESS_KEY
SPACES_REGION=auto
```

Create a private `car-forum` R2 bucket and an S3 API token with read/write
access to it before starting the application. The bucket stores files under
`images/`, `avatars/`, and `garage/`.

Car image API keys can be entered on the **Admin** page and are stored in
PostgreSQL.

## Local development

```powershell
dotnet run --project Api
dotnet run --project UI
```

The development UI expects the API at `http://localhost:5150`.

- OpenAPI: <http://localhost:5150/openapi/v1.json>
- Scalar: <http://localhost:5150/scalar/v1>

## Validation

```powershell
dotnet build
```

Health checks are available at `GET /health`. Image uploads accept JPEG, PNG,
GIF, and WebP files up to 5 MB.
