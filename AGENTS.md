# Agent Instructions (this repository)

## Project Overview

Landing page constructor: .NET 8 backend + MongoDB, managed via a SPA admin panel (React + Vite), publicly serves landing pages. The block schema is stored in MongoDB as a `BlockNode` tree; block props are `Dictionary<string, object>` with BSON serialization of `JsonElement`.

Monolith in a single subproject: `frontend/` is built into `wwwroot` during the web container image build.

## Project Map

```
landing-constructor/
├── docker-compose.yml            # web (host-network, :8080) + mongodb; mongodb data in volume
├── Dockerfile                    # 3 stages: backend publish, frontend build, final (copies dist into wwwroot)
├── frontend/                     # React 18 + Vite 5 + TanStack Query + zustand
│   └── src/
│       ├── app/                  # main.tsx (SiteSettingsApplier), router.tsx, RequireAuth.tsx
│       ├── blocks/<type>/        # registered blocks: index.ts + Editor.tsx + Renderer.tsx
│       ├── editor/               # EditorPage, Canvas (drag&drop), Inspector, Sidebar, store (zustand)
│       ├── features/             # pages, forms, submissions, media, settings, auth
│       ├── pages/                # HomePage, PublicPage, PreviewPage, Admin/AdminLayout/ChangePasswordPage, Login
│       ├── renderer/             # BlockRenderer (block order in index.ts)
│       └── shared/               # api.ts, types.ts, blocks/registry.ts, ui/
└── src/
    ├── LandingBuilder.Api/       # Composition root: Program.cs, Controllers/ (thin), GlobalExceptionHandler,
    │                             #   Services/ (AppServices — application layer), Mappers/ (Mapperly), Seeding/
    ├── LandingBuilder.Core/      # Domain only: Models, repository interfaces, domain services
    │                             #   (validators, anti-spam, telegram, RateLimiter), Settings/, DomainValidationException
    ├── LandingBuilder.Data/      # MongoDB repositories (Repositories/), Bson/ (custom BSON serializers)
    └── LandingBuilder.Shared/    # DTO only (positional records, one line). No logic.
```

### Key Layers and Dependencies
- `Shared` references nothing; `Data` → `Core`; `Core` is autonomous (domain only, no DTO/mappers);
- `Api` → `Core`, `Data`, `Shared` + Mapperly/Scrypt (composition root, HTTP, DI, application-layer Services/, mappers/);
- AppServices and their interfaces — application layer, live in `Api/Services/`; mappers (Mapperly) — in `Api/Mappers/`;
  in `Core` — domain entities and domain services only, no mappers or DTO.
- Mongo collection naming: lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  BSON field names — camelCase via `[BsonElement("...")]`; reserved: `data_protection_keys`, GridFS `fs.files`.
- DI registrations — grouped in extension methods, called from `Api/Program.cs`:
  `Api/ServiceCollectionExtensions` (`AddApplicationOptions`, `AddAuth`, `AddAppServices`, `AddApiInfrastructure`)
  and `Data/DataServiceCollectionExtensions` (`AddRepositories`). In `Program.cs` only composition-root
  details remain: Mongo client creation, `AddMongoBsonSerializers()`, DataProtection. Options — via
  `AddOptions<T>().Bind(...).ValidateOnStart()`; repositories — `AddScoped`, stateless helpers — `AddSingleton`,
  `TelegramNotifier` — `AddHttpClient<T>`.

## Build, Run, Verify (podman — no built-in credentials)

Admin credentials and DB access must NOT be stored in code/docs — ask the user interactively if needed.

Deployment procedure (important: the container is not recreated automatically):

```bash
docker-compose build web          # or: podman-compose build web
# must recreate the container, otherwise the old image is running:
podman stop landing-constructor_web_1
podman rm landing-constructor_web_1
podman-compose up -d
```

- Container setup: host-network, web → `mongodb://localhost:27017`, listens on `:8080`.
- Smoke check after deployment:
  - `curl -s http://localhost:8080/health` → `Healthy`;
  - login `POST /api/auth/login` (jq cookie) → 200, cookie `lb_session`;
  - key endpoints listed below.
- Backend standalone: `dotnet build src/LandingBuilder.Api/LandingBuilder.Api.csproj` (0 errors required).
- Frontend standalone: `npm run build` from `frontend/` (tsc + vite; the image picks up the fresh `dist`).
- Mongo directly: container `landing-constructor_mongodb_1`, `podman exec -it ... mongosh landing_constructor`.

## Key API Endpoints

- `api/auth`: `login`, `logout`, `me`, `change-password` (all `[Authorize]` except login/me/logout).
- `api/pages`: CRUD, `{id}/publish`, `{id}/home`, `{id}/duplicate`, `{id}/replace`.
- `api/forms`: CRUD; `{id}/submissions`, `{id}/submissions/export.csv`.
- `api/submissions`: list with filters/pagination, `export.csv`, `PATCH {id}` (status/notes), `DELETE {id}`.
- `api/backup` (authorized): `GET content` (JSON), `POST content` (import, full replace), `GET media` (ZIP), `POST media` (import with id-preserving GridFS restore).
- `api/media`: upload (authorized), `GET {id}` (public, streaming), `{id}/meta`, list, delete.
- `api/settings` (authorized) and `api/public/settings` (public).
- `api/public/pages`: `home`, `{slug}`, `preview/{id}` (authorized — draft preview).
- `api/public/forms/{formId}` and `{formId}/submit`.

## Iron-Clad Rules (NON-NEGOTIABLE)

1. **Controllers are thin.** They contain no business logic and do not know repository/mapper implementations.
   They: accept a request → call an AppService method (passing the current user as an argument) →
   return an HTTP response. Exception: `AuthController` (works directly with `IAuthService`).
2. **AppServices live in `Api/Services/`** (application layer), each MUST have its own interface (`IXxxAppService`).
   Methods accept `userId` (current user, from `User.FindFirstValue(ClaimTypes.NameIdentifier)`)
   as an argument, even if not currently used (for future auditing). Public services — no userId,
   but pass request context (ip/userAgent/referer) where needed (form submissions).
3. **Validation/conflicts in AppService** — throw `DomainValidationException(code, message, statusCode)`;
   it is handled by `GlobalExceptionHandler` (the controller itself knows nothing about error codes).
   "Not found" — return `null` from AppService, controller responds with `NotFound()` without a body.
4. **Mappers (Mapperly) — only in `Api/Mappers/`**, DTO — only in `Shared`. Controllers do not use mappers.
5. **Custom BSON serializers — only in `Data/Bson/`**, registration — via
   `builder.Services.AddMongoBsonSerializers()` (extension in `Data/Bson/`), called with one line from `Program.cs`.
6. **Seeding — only via `Api/Seeding/` extension**: `await app.SeedAdminUserAsync(args)` in `Program.cs`.
   Program.cs knows nothing about seeding/BSON/serialization details — it only calls ready-made extension methods.
7. **Nested property paths in Mapperly must be written as strings**, not `nameof()`: `nameof(A.B.C)` yields only
   the leaf segment `"C"` and the mapping silently drops (known gotcha — see `SubmissionMapper` — path `"Meta.CreatedAt"`).
8. **Never commit or log secrets.** Credentials — only via env/user-secrets and from the user.
9. **Async-only code, no synchronous blocking.** No `Thread.Sleep`, `.Wait()`, `.Result`,
   `.GetAwaiter().GetResult()`, `lock {}`, `Monitor`, `Thread.Join` — where there is no alternative, use
   `SemaphoreSlim` (`await Gate.WaitAsync()`), release MUST be in `finally`.
   Contract in `Core` — only `async Task`/`ValueTask` methods.
10. **RateLimiter** (`Core/Services/RateLimiter.cs`): keys — in `ConcurrentDictionary`, critical section — on
    `SemaphoreSlim(1,1)` per key, release in `finally`. Callers use `await AllowAsync(...)`.
    Do NOT forget to wire up `CleanupAsync`: periodically cleaned by the background service `RateLimiterCleanupService`
    (`AddHostedService` in `AddAppServices`); idle threshold >= max rate-limit window (30 min for windows up to 15 min),
    so cleanup does not zero out still-active windows.

## Known Gotchas and Behavior

- **Form anti-spam**: `AntiSpam.HoneypotField` (default `website`) + `MinSubmitTimeMs` (default 2000).
  When the honeypot triggers or submission is too fast, it returns `{ success: true }`, BUT the submission is NOT saved
  (fake success). For tests requiring actual saves, send `_pageOpenedAt` > 2s in the past or omit it entirely.
- **Form submission** → `Submission.FormId`, `PageId` (nullable, `ObjectId.TryParse`), `Data`, `Status`, `Meta(ip,userAgent,referer,createdAt)`.
- **Submissions table**: form fields have a `key` (identifier in `Submission.Data`) and a `label` (human-readable heading).
  When filtering by a specific form, columns show labels, but data must be read by `key`. Do not mix them up.
- **Media upload**: size limit and MIME validation in `MediaOptions`; file Content-Type is taken from GridFS metadata
  (`meta.ContentType`), not from the static response — otherwise images are served incorrectly.
- **Draft preview** — via `PreviewPage` (request `pageId` looks up the page by id, no `published` requirement).
- **Global site title**: `SiteSettings.siteTitle` — fallback for `document.title` on public pages;
  settings are applied by the `SiteSettingsApplier` component (favicon + global CSS + title).

## Verification Checklist (order)

1. Backend: `dotnet build src/LandingBuilder.Api/LandingBuilder.Api.csproj`.
2. Frontend: `npm run build` in `frontend/`.
3. Rebuild image and deploy (see above), then smoke-test key endpoints.
4. If AppService/controllers were changed — verify with a real curl request using a session cookie.
