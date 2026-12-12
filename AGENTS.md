# Agent Instructions (this repository)

## Project Overview

Landing page constructor: .NET 10 backend + MongoDB, managed via a SPA admin panel (React + Vite), publicly serves landing pages. The block schema is stored in MongoDB as a `BlockNode` tree; block props are `Dictionary<string, object>` with BSON serialization of `JsonElement`.

Monolith in a single subproject: `frontend/` is built into `wwwroot` during the web container image build.

## Project Map

```
landing-constructor/
├── docker-compose.yml            # web (:8080) + mongo in a Compose network; MongoDB data in volume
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
└── backend/
    ├── LandingBuilder.Api/       # Composition root: Program.cs, Controllers/ (thin), GlobalExceptionHandler,
    │                             #   Services/ (AppServices — application layer), Mappers/ (Mapperly), Seeding/
    ├── LandingBuilder.Core/      # Domain only: Models, repository interfaces, domain services
    │                             #   (validators, anti-spam, telegram, RateLimiter), Settings/, DomainValidationException
    ├── LandingBuilder.Data/      # MongoDB repositories (Repositories/), Bson/ (custom BSON serializers)
    ├── Skidbladnir.DataProtection.MongoDb/ # Local upstream provider adaptation for .NET 10 / MongoDB.Driver 3
    └── LandingBuilder.Shared/    # DTO only (positional records, one line). No logic.
```

### Key Layers and Dependencies
- `Shared` references nothing; `Data` → `Core`; `Core` is autonomous (domain only, no DTO/mappers);
- The Data Protection provider is temporarily copied from Skidbladnir into `backend/Skidbladnir.DataProtection.MongoDb/` (see its README).
  It is derived from the author's own Skidbladnir work and relicensed to the public domain (Unlicense);
  do not reintroduce GPL-only dependencies. Preserve its legacy key document format. Its `IXmlRepository`
  contract requires synchronous driver calls; this upstream framework boundary is the exception to the
  async-only rule below.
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

Use Docker with Compose or Podman 4+ with podman-compose. Deployment procedure (rebuild and recreate `web`):

```bash
# Docker
docker compose build web
docker compose up -d --force-recreate web

# Podman
podman-compose build web
podman-compose up -d --force-recreate web
```

- Container setup: Compose service DNS, web → `mongodb://mongo:27017`, published on `:8080` (override with `WEB_PORT`).
- Smoke check after deployment:
  - `curl -s http://localhost:8080/health` → `Healthy`;
  - login `POST /api/auth/login` (jq cookie) → 200, cookie `lb_session`;
  - key endpoints listed below.
- Backend standalone: `dotnet build backend/LandingBuilder.Api/LandingBuilder.Api.csproj` (0 errors required).
- Frontend standalone: `npm run build` from `frontend/` (tsc + vite; the image picks up the fresh `dist`).
- Mongo directly: `docker compose exec mongo mongosh landing` or `podman-compose exec mongo mongosh landing` (use the configured database name).

## Key API Endpoints

- `api/auth`: `login`, `logout`, `me`, `change-password` (all `[Authorize]` except login/logout).
- `api/users` (admin only): list/create/get, change role, set password, delete.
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
8. **Never commit or log secrets.** Credentials normally come from env/user-secrets. Explicit user-approved
   exception: on an empty database, generate missing initial admin credentials and log the generated values
   once, only after successful creation. Never log a configured password, repeat bootstrap credentials on
   restart, or log credentials from normal authentication, password changes, or recovery.
9. **Async-only code, no synchronous blocking.** No `Thread.Sleep`, `.Wait()`, `.Result`,
   `.GetAwaiter().GetResult()`, `lock {}`, `Monitor`, `Thread.Join` — where there is no alternative, use
   `SemaphoreSlim` (`await Gate.WaitAsync()`), release MUST be in `finally`.
   Contract in `Core` — only `async Task`/`ValueTask` methods.
10. **RateLimiter** (`Core/Services/RateLimiter.cs`): keys — in `ConcurrentDictionary`, critical section — on
    `SemaphoreSlim(1,1)` per key, release in `finally`. Callers use `await AllowAsync(...)`.
    Do NOT forget to wire up `CleanupAsync`: periodically cleaned by the background service `RateLimiterCleanupService`
    (`AddHostedService` in `AddAppServices`); idle threshold >= max rate-limit window (30 min for windows up to 15 min),
    so cleanup does not zero out still-active windows.

## Testing Conventions

- Tests that require external dependencies, such as a database, RabbitMQ, `Integration.Client`, or other networked infrastructure, must be marked with `[Trait("Category", "Integration")]`.
- Test files must be named `{ClassUnderTest}Tests.cs`.
- Test methods must use the pattern `Should{Not|Throw}_{ExpectedOutcome}_When{Scenario}()`.
- Use FakeItEasy as the preferred mocking framework for new tests and AwesomeAssertions for assertions.

## Browser / E2E Checks (Puppeteer + Chromium)

The runtime image is **Alpine / musl on aarch64**. Puppeteer's bundled Chrome-for-Testing is **x86_64 and
does not run here** (`rosetta error: failed to open elf at /lib64/ld-linux-x86-64.so.2`). Use Alpine's
native **aarch64 Chromium** instead and point Puppeteer at it via `executablePath`.

Image prerequisites (add to the agent's own Dockerfile — Node/npm assumed present):

```dockerfile
# Chromium + Puppeteer for headless browser checks
ENV PUPPETEER_SKIP_DOWNLOAD=1 \
    PUPPETEER_EXECUTABLE_PATH=/usr/bin/chromium
RUN apk add --no-cache chromium \
 && mkdir -p /opt/e2e && cd /opt/e2e \
 && npm init -y >/dev/null && npm i puppeteer@23
```

- `PUPPETEER_SKIP_DOWNLOAD=1` avoids pulling the unusable x64 Chrome. `apk add chromium` is ~2.4 GB of deps
  but is the only working browser on this platform.
- Install Puppeteer under `/opt/e2e` so scripts there resolve `require('puppeteer')`; run scripts from `/opt/e2e`
  (or set `NODE_PATH=/opt/e2e/node_modules`).

Launch options that work here:

```js
const browser = await puppeteer.launch({
  executablePath: '/usr/bin/chromium',        // or process.env.PUPPETEER_EXECUTABLE_PATH
  headless: true,
  args: ['--no-sandbox', '--disable-gpu', '--disable-dev-shm-usage'],
});
```

Fast workflow without backend/Mongo — Vite dev server + API request interception:

1. `cd frontend && npm run dev` (serves `http://localhost:5173`, proxies `/api` to :5000 — intercept instead).
2. In Puppeteer: `page.setRequestInterception(true)` and `req.respond(...)` for `/api/public/pages/home`,
   `/api/public/settings`, `/api/auth/me`, etc.; everything else `req.continue()`.
3. `page.goto('http://localhost:5173/')`, then assert DOM/geometry (`getBoundingClientRect`, `getComputedStyle`)
   and scroll (`window.scrollTo`) to test scroll-dependent behavior (sticky/fixed, lazy UI).
4. Stop the dev server when done (`pkill -f vite`).

Layout/CSS regressions (e.g. sticky/fixed headers) must be checked this way — unit tests can't observe layout.
For routes behind auth (`/preview/:id`, `/admin/editor/:id`) mock `GET /api/auth/me` with a user object.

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
- **`position: sticky` is bounded by the parent block** — a sticky block inside a short section (or inside
  the editor canvas, where dnd-kit wraps each block) silently never pins. `NavbarRenderer` therefore uses
  `position: fixed` + a spacer and a scroll listener when `sticky` is enabled; `editing` is passed only in
  the editor canvas to keep the menu from overlaying the editor UI.

## Verification Checklist (order)

1. Backend: `dotnet build backend/LandingBuilder.Api/LandingBuilder.Api.csproj`.
2. Frontend: `npm run build` in `frontend/`.
3. Rebuild image and deploy (see above), then smoke-test key endpoints.
4. If AppService/controllers were changed — verify with a real curl request using a session cookie.
