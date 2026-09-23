# Landing Page Constructor

[🇷🇺 Русский](README.md) · [🇬🇧 English](README_EN.md)

A self-hosted landing page builder: .NET 8 + MongoDB backend, a SPA admin panel (React + Vite), and public serving of published pages. Landing pages are built by dragging blocks in a web editor; the page block-tree is stored in MongoDB.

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
- **Authentication**: cookie sessions (Data Protection keys stored in MongoDB), password change, role-based access.
- **Single image monolith**: `frontend/` is built into `wwwroot` during the `web` Docker image build.

## Technology stack

| Layer | Stack |
|---|---|
| Backend | .NET 8 (ASP.NET Core), MongoDB (MongoDB.Driver), Riok.Mapperly, Scrypt.NET, Serilog, Skidbladnir.DataProtection.MongoDB |
| Frontend | React 18, Vite 5, TypeScript, TanStack Query, zustand, react-router, Tailwind CSS, @dnd-kit, Tiptap, react-hook-form, zod |
| Infrastructure | Docker/podman (`web` + `mongodb` images), host networking, health-check |

A full list of dependencies and their licenses: [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

## Requirements

- **Runtime**: Docker or podman (podman >= 4 is recommended; podman 3.4 uses host networking — see `docker-compose.yml`).
- **To build from source**: .NET SDK 8 and Node.js 20+ (npm).
- **Database**: MongoDB 7 (started as a separate container from `docker-compose.yml`; port 27017 on the host).
- Admin credentials are configured via environment variables (see below) and are never stored in code.

## Deployment

MongoDB data lives in the `mongo_data` volume — it survives `web` container recreation.

```bash
# build the web image (internally: .NET publish + frontend build into wwwroot)
docker-compose build web          # or: podman-compose build web

# important: the container is not recreated on its own — building the image is not enough
podman stop landing-constructor_web_1
podman rm landing-constructor_web_1
podman-compose up -d
```

After startup:

- SPA admin and public landing pages — `http://localhost:8080`;
- health-check — `http://localhost:8080/health`;
- web talks to Mongo via `mongodb://localhost:27017` (host network).

### Environment variables (`web` container)

| Variable | Description | Default |
|---|---|---|
| `Mongo__ConnectionString` | MongoDB connection string | `mongodb://localhost:27017` |
| `Mongo__DatabaseName` | Database name | taken from connection string |
| `Session__TtlDays` | Session cookie lifetime (1..90) | `7` |
| `Session__Secure` | Force the `Secure` flag on the session cookie (HTTPS-only); `false` — Secure only on HTTPS requests | `false` |
| `Security__AllowUnsafeHtml` | Allow arbitrary HTML/CSS/JS in html blocks without sanitization (JS execution on the frontend) | `false` |
| `Media__MaxSizeMb` | Max upload size in MB (1..100) | `10` |
| `Media__AllowedMime` | Allowed MIME types (comma-separated) | empty |
| `Telegram__BotToken` | Telegram bot token for form notifications | empty |
| `AdminSeed__LoginSeed` | Superadmin login used on seeding | generated |
| `AdminSeed__PasswordSeed` | Superadmin password used on seeding | generated |

## First superadmin login

On the first start (when the `users` collection is empty) a `superadmin` account is created automatically:

1. If `AdminSeed__LoginSeed` and/or `AdminSeed__PasswordSeed` are set, they are used.
2. Otherwise the login and password are **generated randomly** and printed **once at creation time** into the `web` container log as a `SUPERADMIN CREATED` banner (save them now — they will not be shown again).

Retrieve the credentials from logs:

```bash
podman logs landing-constructor_web_1 2>&1 | grep -A3 "SUPERADMIN CREATED"
```

Sign in at `http://localhost:8080/admin/login` (`POST /api/auth/login`). After login a `lb_session` cookie is issued.

## Resetting the superadmin password

If the password is lost, there are two options:

**Option 1 — `reset-admin` argument** (no DB access required). Deletes all superadmins and creates a new one (credentials from `AdminSeed__*` or generated; printed to the log once):

```bash
podman run --rm --network host \
  -e Mongo__ConnectionString=mongodb://localhost:27017 \
  -e Mongo__DatabaseName=landing \
  localhost/landing-constructor_web:latest \
  dotnet LandingBuilder.Api.dll reset-admin
```

**Option 2 — drop the `users` collection.** Stop `web`, drop the collection, start again (the seeder recreates the admin):

```bash
podman stop landing-constructor_web_1
podman exec -it landing-constructor_mongo_1 mongosh landing_constructor --eval 'db.users.drop()'
podman-compose up -d
```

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
├── docker-compose.yml            # web (host-network, :8080) + mongodb; mongodb data in volume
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
    └── LandingBuilder.Shared/    # DTOs only (positional one-line records), no logic
```

### Layers and dependencies

- `Shared` references nothing; `Data` → `Core`; `Core` is self-contained (domain only).
- `Api` → `Core`, `Data`, `Shared` (+ Mapperly/Scrypt): composition root, HTTP, application layer `Services/`, mappers.
- DI registrations are grouped into extension methods: `Api/ServiceCollectionExtensions`
  (`AddApplicationOptions`, `AddAuth`, `AddAppServices`, `AddApiInfrastructure`)
  and `Data/DataServiceCollectionExtensions` (`AddRepositories`); `Program.cs` keeps only
  composition-root details (Mongo client, BSON serializers, Data Protection).
- Mongo collections are lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  BSON field names are camelCase via `[BsonElement]`; service collections: `data_protection_keys`, GridFS `fs.files`.

### Main API endpoints

- `api/auth`: `login`, `logout`, `me`, `change-password`.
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

🔓 **Important:** never store admin credentials or DB access in code or commit them — use env / user-secrets only.

### Development mode (without Docker)

Mongo runs in a container, backend via `dotnet run` from `backend/LandingBuilder.Api/` (by default `http://localhost:5000`; `wwwroot` holds an index stub), frontend dev server via `npm run dev` in `frontend/` (port 5173; dev CORS and a Vite proxy `/api` → `http://localhost:5000` are configured). In dev the API is reached through the proxy at `http://localhost:5173/api`.

### Conventions (brief)

- Thin controllers: accept request → call an AppService method (with `userId` argument) → return an HTTP response.
- Validation/business errors use `DomainValidationException(code, message, statusCode)` handled by `GlobalExceptionHandler`; "not found" — AppService returns `null`, controller responds with `NotFound()`.
- Mappers (Mapperly) live only in `Api/Mappers/`, DTOs only in `Shared`; nested mapping paths are written as strings, not `nameof()`.
- Custom BSON serializers live only in `Data/Bson/` and are registered via `builder.Services.AddMongoBsonSerializers()`.
- Form anti-spam: honeypot + minimum submit time; on a hit the submit returns `{ success: true }` but the submission is not saved.

## License

The project is public domain (Unlicense) — [LICENSE](LICENSE). Details and motivation are in the file itself. Third-party packages and images are distributed under their own licenses — see [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).