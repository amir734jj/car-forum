# Car Forum

Car Forum is a Blazor WebAssembly forum backed by a native-AOT ASP.NET Core API,
PostgreSQL, Dapper.AOT, ASP.NET Core Identity, and
`amir734jj/sql-query-builder-aot`.

## Projects

- `Api` exposes HTTP endpoints and composition only.
- `Logic` contains application services and Identity stores.
- `Data` owns the database context, Dapper parameter binding, and PostgreSQL connection creation.
- `Migrations` owns numbered, tracked, typed database schema creation and seed migrations.
- `Models` contains all database entities and role constants.
- `Shared` contains API/UI contracts.
- `UI` is the Blazor WebAssembly client.

## Features

- Search the NHTSA vehicle catalog with one quick-search field such as
  `Honda Civic 2026`, then choose from a dropdown of matching cars.
- Browse discussions and comments without an account; sign in to create posts
  or add comments.
- Use discussion breadcrumbs in manufacturer → model → year → discussion order.
- Open an author profile from any post or comment to see their posts, comments,
  generated/custom avatar, and garage.
- Add catalog cars to a personal garage.
- Upload a custom S3-backed photo for each garage car; the catalog photo remains
  the fallback until an override is uploaded.
- Use ASP.NET Core Identity with custom Dapper-backed stores.
- Make the first registered account an administrator; later accounts are regular users.
- Promote or demote users from the administration page.
- Administrators can delete discussions and their comments, or individual comments,
  after confirming the action.
- Attach up to five images (5 MB each) to a discussion or comment using Havit uploads,
  backed by private S3-compatible storage and application-proxied image URLs.
- Store the protected Auto.dev API key in PostgreSQL-backed global configuration.
  Vehicle photos come from matching Auto.dev listings and are cached on disk.
- Toggle light/dark appearance with a sun/moon icon button; the default follows
  the system, and an override is saved for the browser tab's session.

New discussions do not accept VINs or perform VIN-based photo lookups.
Existing stored discussion data and photos are preserved.

## Run with Docker

The Docker build uses .NET 11 Alpine images: the AOT SDK builds a musl-compatible
binary, and the runtime-deps extra image includes ICU and time zone data for
globalization. The final image uses Alpine's built-in wget for health checks.

The image checks `http://127.0.0.1:8080/health` every 30 seconds, with a
60-second startup grace period. The anonymous endpoint checks HTTP liveness,
not database or external-service availability. Docker runs wget directly to
probe the endpoint; no custom API command-line mode is needed.
Keep the container's HTTP listener on port 8080. For a Coolify HTTP health check,
use `GET /health` on port 8080 and expect status 200.

```powershell
docker compose up --build
```

Open <http://localhost:8080>, create the first account, then open **Admin** to save
the Auto.dev API key. Mount `/app/data` to persist the vehicle-photo cache.
The cache retains at most 100 photos and evicts the least recently used entries.

The PostgreSQL credentials in `docker-compose.yml` are development defaults.
Replace them for a real deployment.

## Image storage

Set these server-side environment variables (never in the WebAssembly configuration):

```text
SPACES_ENDPOINT=https://YOUR_BUCKET.YOUR_REGION.digitaloceanspaces.com
SPACES_KEY=YOUR_ACCESS_KEY
SPACES_SECRET=YOUR_SECRET_KEY
```

Only these three variables are needed. The application always uses the
`car-forum` bucket, regardless of a bucket embedded in the configured endpoint.
For DigitalOcean Spaces, use either the regional endpoint or a bucket hostname;
the service URL is normalized to the regional endpoint.
The signing region is derived from the Spaces hostname (`sfo3`, `nyc3`, and so on).
Cloudflare R2 uses the default `auto` signing region. For other S3-compatible
providers, set optional `SPACES_REGION` explicitly.
Use the origin endpoint, not a Spaces CDN hostname, and create the bucket in advance.
Grant the key GetObject, PutObject and DeleteObject access to `car-forum/images/*`
and `car-forum/avatars/*`, plus `car-forum/garage/*`.
The application does not create buckets or change their access policy; keep the bucket private.
Uploads go through the authenticated API, so browser-to-bucket CORS configuration is unnecessary.

JPEG, PNG, GIF and WebP signatures are checked server-side; SVG is not supported.
Each discussion/comment accepts at most five distinct images of up to 5 MB each,
in addition to the existing required text. Selected files upload when submitting.
Only the uploader can attach a pending image, and each upload can be attached once.
Attachment claims and discussion/comment creation commit in one database transaction.
Schema changes are numbered and recorded in the `migrations` table. At startup,
only migration numbers not already present in that table are applied.
Image data is stored in S3, not PostgreSQL or the container filesystem.

Images are served by `GET /api/images/{id}`. The API reads the private object from
S3 and streams it to the browser; it never generates signed S3 URLs or redirects
the browser to the bucket. Image URLs are stable application URLs. Responses may
be cached for five minutes. Published forum images are visible to anonymous readers,
but pending or deleted attachments are not served. Upload previews are generated
locally in the browser so drafts do not need public storage access.
Abandoned uploads expire after 24 hours. Admin deletion queues associated images
for storage removal in the same transaction. A cleanup worker runs every five minutes
and retries failed removals, so storage outages do not silently discard cleanup work.
Without valid Spaces configuration, text-only discussions still work and uploads
return an explicit service-unavailable error.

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

## UI components

Use Havit's Bootstrap components for controls, navigation, cards, badges,
loading indicators, and data grids. Keep standard Blazor `EditForm` and
validation components, ordinary layout and inline links, and the HTML startup
fallback displayed before Blazor loads.

Havit uses Bootstrap's `data-bs-theme` support for dark mode. The sun/moon
icon button reuses Blazored.SessionStorage to save a raw `light` or `dark`
value under `car-forum-color-mode`. Without an override, the theme and icon follow
live OS/browser color-scheme changes. Existing `system` preferences also remain
supported. An early startup script applies the preference before Blazor loads
to avoid flashing the wrong theme. Preferences survive reloads and navigation
in the same tab, not a new independent browser session.

The theme script and app stylesheet use build-generated content fingerprints,
so cached assets cannot leave a new UI calling an older theme API or displaying
both theme icons. The HTML entry page, including SPA fallbacks, must revalidate
before reuse so it references the current deployment's assets.

## Database access

All database access goes through `DatabaseContext`, which receives
`IDbConnectionFactory` and `ILogger<DatabaseContext>`. It logs each SQL statement
at Information level using formatted SQL with placeholders, never inlined
parameter values.

The context and factory contract use the provider-independent `DbConnection`
and `DbTransaction` types. The current factory and SQL dialect still target
PostgreSQL; a future SQLite implementation can reuse the context.

`ExecuteAsync` runs standalone reads and writes in a transaction and commits on
success. Use `ExecuteInTransactionAsync` for an atomic group, executing each
statement through the `DatabaseContext` supplied to the callback. Failures or
cancellation roll back the group. Registration, role changes, configuration
updates, and migrations retain their existing atomic boundaries.

The shared context holds no open connection. Each operation owns and disposes
its connection and transaction; contexts supplied to transaction callbacks must
not be retained or used concurrently.

## Native AOT

The backend uses ASP.NET Core minimal APIs and is published with Native AOT.
String validation uses `StringLength` to avoid reflection-based collection checks.
Dapper reads use concrete result types in callbacks to `DatabaseContext.ExecuteAsync`
so Dapper.AOT can generate row mappings. Its shared command factory binds SQL-builder parameters
and forwards cancellation tokens; do not wrap reads in generic Dapper helpers or
use `CommandDefinition`, which bypass source generation.
Mapped model properties opt into their `[Column]` names with `[Dapper.UseColumnAttribute]`.
A compile-time `DateTimeOffset` handler delegates timestamp conversion to the database provider.
NHTSA response types use source-generated JSON metadata. Model results explicitly
map the upstream `Make_ID`, `Make_Name`, `Model_ID`, and `Model_Name` fields; the
makes endpoint uses different, non-underscored field names.
Image contracts also use source-generated JSON metadata. The AWS SDK S3 and Core
assemblies are explicitly retained for their internal reflection during Native AOT publishing.
`System.IO.Hashing` is explicitly referenced as well as retained so the native
compiler can resolve the checksum assembly even when the AWS SDK version does
not bring it in transitively.
The regular build completes with zero warnings, and the native publish removes
the MVC controller trimming warning.
