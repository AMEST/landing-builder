# Landing Page Constructor

[🇷🇺 Русский](README.md) · [🇬🇧 English](README_EN.md)

A self-hosted landing page builder: .NET 10 + MongoDB backend, a SPA admin panel (React + Vite), and public serving of published pages. Landing pages are built by dragging blocks in a web editor; the page block-tree is stored in MongoDB.

Released into the public domain under the Unlicense — see [LICENSE](LICENSE).

---

## Features

- **Visual page builder**: drag & drop canvas, block tree, property inspector, draft preview.
- **Block library**: text, heading, image, button, link, section, columns, slider, divider, HTML, iframe, table, feedback form.
- **Pages**: CRUD, publish/unpublish, duplicate, "replace page", set home page.
- **Forms with submissions**: field builder, Telegram notifications, anti-spam (honeypot + minimum submit time), submissions table with filters/statuses and CSV export.
- **Media library**: upload to GridFS with size/MIME limits, images served from GridFS metadata.
- **Backup**: export content (pages, forms, submissions, settings) to JSON and media to ZIP, import with a full replace — for site migration and restore.
- **Site settings**: site title, favicon, global CSS, meta-description and og:image.
- **SEO for crawlers without JS**: when serving `index.html` the server injects `<title>`, `description` and Open Graph tags (site-wide from settings, or the specific page's SEO for `/` and `/:slug`); values are cached for 5 minutes.
- **Users and access**: admin/editor/manager roles, user and password management, a protected original admin, and session revocation after access changes. Editors manage content and submissions; managers work with submissions only.
- **Single image monolith**: `frontend/` is built into `wwwroot` during the `web` Docker image build.

## Technology stack

| Layer | Stack |
|---|---|
| Backend | .NET 10 (ASP.NET Core), MongoDB (MongoDB.Driver), Riok.Mapperly, Scrypt.NET, Serilog, Skidbladnir.DataProtection.MongoDB |
| Frontend | React 18, Vite 5, TypeScript, TanStack Query, zustand, react-router, Tailwind CSS, @dnd-kit, Tiptap, react-hook-form, zod |
| Infrastructure | Docker or Podman (`web` + `mongo` services), Compose networking, MongoDB health-check |

A full list of dependencies and their licenses: [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

## Requirements

- **Choose one container runtime**: Docker Engine/Docker Desktop with Compose (`docker compose`), or Podman 4+ with `podman-compose` installed. The runtime must be running; on macOS/Windows, start the Podman machine when using Podman.
- **For local development outside containers**: .NET SDK 10 and Node.js 20+ (npm). Compose builds use SDKs from the build images.
- **Database**: MongoDB 7 runs as the `mongo` service from `docker-compose.yml`; its port is accessible within the Compose network.
- Admin credentials come from the environment, or are generated on the first start for demo/test installations (see below).

## Deployment

MongoDB data lives in the `mongo_data` volume — it survives `web` container recreation.

When updating, keep the existing Compose project name (`-p` or `COMPOSE_PROJECT_NAME`) to reuse the existing data volume.

Docker:

```bash
docker compose up -d --build
docker compose ps
```

Podman:

```bash
podman-compose up -d --build
podman-compose ps
```

With an external Compose provider configured, [`podman compose`](https://docs.podman.io/en/latest/markdown/podman-compose.1.html) can replace `podman-compose`. Run all commands from the repository root.

To apply source changes, rebuild the image and explicitly recreate `web`:

```bash
# Docker
docker compose build web
docker compose up -d --force-recreate web

# Podman
podman-compose build web
podman-compose up -d --force-recreate web
```

After startup:

- SPA admin and public landing pages — `http://localhost:8080`;
- health-check — `http://localhost:8080/health`;
- web reaches Mongo at `mongodb://mongo:27017` through [Compose service networking and DNS](https://docs.docker.com/compose/how-tos/networking/). The `web` service waits for MongoDB's health-check to succeed.

### Environment variables (`web` container)

| Variable | Description | Default |
|---|---|---|
| `WEB_PORT` | Application port published on the host | `8080` |
| `Mongo__ConnectionString` | MongoDB connection string | `mongodb://mongo:27017` |
| `Mongo__DatabaseName` | Database name | `landing` |
| `Session__TtlDays` | Session cookie lifetime (1..90) | `7` |
| `Session__Secure` | Force the `Secure` flag on the session cookie (HTTPS-only); `false` — Secure only on HTTPS requests | `false` |
| `Security__AllowUnsafeHtml` | Allow arbitrary HTML/CSS/JS in html blocks without sanitization (JS execution on the frontend) | `false` |
| `Security__TrustedProxies` | Trusted proxies and subnets for `X-Forwarded-*` headers — comma-separated IPs or CIDRs; empty trusts any client | empty |
| `Media__MaxSizeMb` | Max upload size in MB (1..100) | `10` |
| `Media__AllowedMime__0`, `Media__AllowedMime__1`, … | Allowed MIME types; edit the `web` service's `environment` | PNG, JPEG, WebP, GIF, PDF, MP4 |
| `Telegram__BotToken` | Telegram bot token for form notifications | empty |
| `AdminSeed__LoginSeed` | Original protected administrator's login | generated |
| `AdminSeed__PasswordSeed` | Original protected administrator's password | generated |
| `AdminSeed__ProtectedAdminId` | Original admin ID for an ambiguous legacy migration | inferred from a single legacy superadmin |

Compose forwards values from the environment or a local `.env` file. Do not commit secrets. `AdminSeed__LoginSeed` and `AdminSeed__PasswordSeed` apply when creating an empty database; restarting does not change an existing password.

### Trusted proxies and `X-Forwarded-*` headers

The app determines the real client IP and scheme (`http`/`https`) from the `X-Forwarded-For`, `X-Forwarded-Proto`, and `X-Forwarded-Host` headers. Clients can forge these headers, so they must only be trusted from your own proxies/load balancers. Otherwise, spoofing `X-Forwarded-For` bypasses rate limiting — password brute force on login and spam through public forms.

Set the balancer addresses via `Security__TrustedProxies` (in `appsettings.json` — `Security:TrustedProxies`): comma-separated IP addresses and CIDR subnets.

```bash
# docker compose / podman-compose — in the environment or a .env file
Security__TrustedProxies=10.0.0.0/8,192.168.1.10,2001:db8::/32
```

```jsonc
// backend/LandingBuilder.Api/appsettings.json (or appsettings.Production.json)
"Security": {
  "TrustedProxies": "10.0.0.0/8, 192.168.1.10, 2001:db8::/32"
}
```

- **Empty (default)** — the app trusts these headers from any client. Convenient for local development and demos, but in production it allows bypassing rate limiting if the app is reachable directly.
- **Set the real proxy/balancer addresses in production** — only their headers will be honored. The app is designed to run behind a reverse proxy/load balancer; with direct public access and no proxy the setting is pointless.
- An invalid IP or subnet makes the app **fail to start** with a clear error message.

## First administrator login

On the first start (when the `users` collection is empty), a protected `admin` account is created automatically. It cannot be deleted or demoted.

1. The primary setup uses `AdminSeed__LoginSeed` and `AdminSeed__PasswordSeed` from the environment or user-secrets. The configured password is never logged.
2. Demo/test installations may leave either or both values empty. Missing values are **generated randomly**: an `admin_<word>` login and a password containing 48 hexadecimal characters.
3. After successful creation with generated values, the `web` log prints a `SUPERADMIN CREATED` banner **once**, containing the login and generated password. A configured password is replaced with a configuration notice. No credential banner is printed when both values are configured.
4. Save generated credentials on the first start and change the password in the interface. Restarting does not print the credentials again or modify an existing account.

Retrieve the credentials from logs:

```bash
# Docker
docker compose logs web

# Podman
podman-compose logs web
```

Find `SUPERADMIN CREATED` in the output. Sign in at `http://localhost:8080/admin/login` (`POST /api/auth/login`). After login a `lb_session` cookie is issued.

## Recovering the original administrator's password

If the password is lost, set a new password through `AdminSeed__PasswordSeed` and start the application with `reset-admin`. This updates the protected account in place, preserves its ID and login, and revokes old sessions. Other users are preserved. The new password is required, is not generated automatically, and is never logged.

With `AdminSeed__PasswordSeed` already set and exported in the current environment, run a temporary container on the same Compose network and database:

```bash
# Docker
docker compose stop web
docker compose run --rm --no-deps -e AdminSeed__PasswordSeed web reset-admin
# After the recovery message, stop the temporary process with Ctrl+C.
docker compose up -d web

# Podman
podman-compose stop web
podman-compose run --rm --no-deps -e AdminSeed__PasswordSeed web reset-admin
# After the recovery message, stop the temporary process with Ctrl+C.
podman-compose up -d web
```

The recovery process continues normal application startup, so keep the main `web` container stopped until recovery has finished, then start it again.

## Smoke test after deployment

```bash
curl -s http://localhost:8080/health                                    # -> Healthy
curl -s -c /tmp/c.txt -X POST http://localhost:8080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"<login>","password":"<password>"}'                      # -> 200 + lb_session cookie
curl -s -b /tmp/c.txt http://localhost:8080/api/pages                   # -> 200 (authorized)
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:8080/api/pages # without cookie -> 401
```

## Project structure

```
landing-constructor/
├── docker-compose.yml            # web (:8080) + mongo on a Compose network; database data in volume
├── Dockerfile                    # 3 stages: backend publish, frontend build, final (dist into wwwroot)
├── frontend/                     # React 18 + Vite 5 + TanStack Query + zustand
│   └── src/
│       ├── app/                  # main.tsx (SiteSettingsApplier), router.tsx, RequireAuth.tsx
│       ├── blocks/<type>/        # registered blocks: index.ts + Editor.tsx + Renderer.tsx
│       ├── editor/               # EditorPage, Canvas (drag & drop), Inspector, Sidebar, store (zustand)
│       ├── features/             # pages, forms, submissions, media, settings, auth
│       ├── pages/                # HomePage, PublicPage, PreviewPage, Admin/AdminLayout, Login
│       ├── renderer/             # BlockRenderer (block order in index.ts)
│       └── shared/               # api.ts, types.ts, blocks/registry.ts, ui/, usePageTitle.ts
└── backend/
    ├── LandingBuilder.Api/       # Composition root: Program.cs, Controllers/ (thin), GlobalExceptionHandler,
    │                             #   Services/ (AppServices — application layer), Mappers/ (Mapperly),
    │                             #   Seeding/, Spa/ (meta tags for index.html)
    ├── LandingBuilder.Core/      # Domain only: models, repository interfaces, domain services,
    │                             #   Settings/, DomainValidationException
    ├── LandingBuilder.Data/      # MongoDB repositories (Repositories/), Bson/ (custom BSON serializers)
    ├── Skidbladnir.DataProtection.MongoDb/ # Local provider adaptation for .NET 10 / MongoDB.Driver 3
    └── LandingBuilder.Shared/    # DTOs only (positional one-line records), no logic
```

### Layers and dependencies

- `Shared` references nothing; `Data` → `Core`; `Core` is self-contained (domain only).
- `Api` → `Core`, `Data`, `Shared` (+ Mapperly/Scrypt): composition root, HTTP, application layer `Services/`, mappers.
- Data Protection temporarily references `backend/Skidbladnir.DataProtection.MongoDb` to preserve
  existing keys and sessions when upgrading to MongoDB.Driver 3.14.0. Changes to move back
  to Skidbladnir are listed in the [provider README](backend/Skidbladnir.DataProtection.MongoDb/README.md).
- DI registrations are grouped into extension methods: `Api/ServiceCollectionExtensions`
  (`AddApplicationOptions`, `AddAuth`, `AddAppServices`, `AddApiInfrastructure`)
  and `Data/DataServiceCollectionExtensions` (`AddRepositories`); `Program.cs` keeps only
  composition-root details (Mongo client, BSON serializers, Data Protection).
- Mongo collections are lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  BSON field names are camelCase via `[BsonElement]`; service collections: `data_protection_keys`, GridFS `fs.files`.

### Main API endpoints

- `api/auth`: `login`, `logout`, `me`, `change-password`.
- `api/users` (admin): list, create, delete, change role, and reset password.
- `api/pages`: CRUD, `{id}/publish`, `{id}/home`, `{id}/duplicate`, `{id}/replace`.
- `api/forms`: CRUD; `{id}/submissions`, `{id}/submissions/export.csv`.
- `api/submissions`: list with filters/pagination, `export.csv`, `PATCH {id}` (status/notes), `DELETE {id}`.
- `api/backup` (authorized): `GET/POST content` — export/import of content (JSON, full replace); `GET/POST media` — export/import of media (ZIP, id-preserving GridFS restore).
- `api/media`: upload (authorized), `GET {id}` (public stream), `{id}/meta`, list, delete.
- `api/settings` (authorized) and `api/public/settings` (public).
- `api/public/pages`: `home`, `{slug}`, `preview/{id}` (authorized — draft preview).
- `api/public/forms/{formId}` and `{formId}/submit`.

## Development

### Build and checks

```bash
# backend
dotnet build backend/LandingBuilder.Api/LandingBuilder.Api.csproj     # 0 errors required

# frontend (tsc + vite; the image picks up fresh dist on the next build)
cd frontend && npm run build
```

Change verification order: backend build → frontend build → image rebuild and redeploy → smoke tests of key endpoints (above). If AppServices/controllers were changed, verify a real request with a session cookie via curl.

Run unit, component, and integration tests:

```bash
dotnet test tests/LandingBuilder.Tests/LandingBuilder.Tests.csproj
dotnet test tests/LandingBuilder.IntegrationTests/LandingBuilder.IntegrationTests.csproj
npm --prefix frontend test
```

Integration tests start a temporary MongoDB through Testcontainers. They require an available Docker API or a configured compatible Podman socket and do not use the application database.

🔓 **Important:** never store admin credentials or DB access in code or commit them — use env / user-secrets only.

### Development mode (without an application container)

Mongo runs in a container, backend via `dotnet run` from `backend/LandingBuilder.Api/` (by default `http://localhost:5000`; `wwwroot` holds an index stub), frontend dev server via `npm run dev` in `frontend/` (port 5173; dev CORS and a Vite proxy `/api` → `http://localhost:5000` are configured). In dev the API is reached through the proxy at `http://localhost:5173/api`.

### Conventions (brief)

- Thin controllers: accept request → call an AppService method (with `userId` argument) → return an HTTP response.
- Validation/business errors use `DomainValidationException(code, message, statusCode)` handled by `GlobalExceptionHandler`; "not found" — AppService returns `null`, controller responds with `NotFound()`.
- Mappers (Mapperly) live only in `Api/Mappers/`, DTOs only in `Shared`; nested mapping paths are written as strings, not `nameof()`.
- Custom BSON serializers live only in `Data/Bson/` and are registered via `builder.Services.AddMongoBsonSerializers()`.
- Form anti-spam: honeypot + minimum submit time; on a hit the submit returns `{ success: true }` but the submission is not saved.

## License

The project is public domain (Unlicense) — [LICENSE](LICENSE). Details and motivation are in the file itself. Third-party packages and images are distributed under their own licenses — see [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).
