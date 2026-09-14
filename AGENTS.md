# Инструкции для агента (этот репозиторий)

## Обзор проекта

Конструктор лендингов: backend .NET 8 + MongoDB, управляется из SPA-админки (React + Vite), публично отдаёт лендинги. Блок-схема хранится в MongoDB как дерево `BlockNode`; props блоков — `Dictionary<string, object>` с BSON-сериализацией `JsonElement`.

Монолит в одном подпроекте: `frontend/` собирается в `wwwroot` во время сборки образа web-контейнера.

## Карта проекта

```
landing-constructor/
├── docker-compose.yml            # web (host-network, :8080) + mongodb; данные mongodb в volume
├── Dockerfile                    # 3 стадии: backend publish, frontend build, final (копирует dist в wwwroot)
├── frontend/                     # React 18 + Vite 5 + TanStack Query + zustand
│   └── src/
│       ├── app/                  # main.tsx (SiteSettingsApplier), router.tsx, RequireAuth.tsx
│       ├── blocks/<type>/        # зарегистрированные блоки: index.ts + Editor.tsx + Renderer.tsx
│       ├── editor/               # EditorPage, Canvas (drag&drop), Inspector, Sidebar, store (zustand)
│       ├── features/             # pages, forms, submissions, media, settings, auth
│       ├── pages/                # HomePage, PublicPage, PreviewPage, Admin/AdminLayout/ChangePasswordPage, Login
│       ├── renderer/             # BlockRenderer (порядок блоков в index.ts)
│       └── shared/               # api.ts, types.ts, blocks/registry.ts, ui/
└── src/
    ├── LandingBuilder.Api/       # Composition root: Program.cs, Controllers/ (тонкие), GlobalExceptionHandler,
    │                             #   Services/ (AppServices — application слой), Mappers/ (Mapperly), Seeding/
    ├── LandingBuilder.Core/      # Только домен: Модели, интерфейсы репозиториев, доменные сервисы
    │                             #   (валидаторы, антиспам, telegram, RateLimiter), Settings/, исключение DomainValidationException
    ├── LandingBuilder.Data/      # MongoDB-репозитории (Repositories/), Bson/ (кастомные BSON-сериализаторы)
    └── LandingBuilder.Shared/    # Только DTO (позиционные record, одна строка). Никакой логики.
```

### Ключевые слои и зависимости
- `Shared` ничего не референсит; `Data` → `Core`; `Core` — автономен (только домен, без DTO/маппингов);
- `Api` → `Core`, `Data`, `Shared` + Mapperly/Scrypt (composition root, HTTP, DI, application-слой Services/, мапперы/);
- AppServices и их интерфейсы — application-слой, живут в `Api/Services/`; мапперы (Mapperly) — в `Api/Mappers/`;
  в `Core` — только доменные сущности и доменные сервисы, никаких маппингов и DTO.
- Collection-именование Mongo: lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  имена BSON-полей — camelCase через `[BsonElement("...")]`; служебные: `data_protection_keys`, GridFS `fs.files`.
- Весь DI — в `Api/Program.cs` (опции — через `AddOptions<T>().Bind(...).ValidateOnStart()`); репозитории — `AddScoped`, stateless-helpers — `AddSingleton`, `TelegramNotifier` — `AddHttpClient<T>`.

## Сборка, запуск, проверка (podman — без встроенных кредов)

Креды админки и доступ к БД НЕ хранить в коде/доках — при необходимости уточнять у пользователя интерактивно.

Процедура деплоя (важно: контейнер не пересоздаётся сам по себе):

```bash
docker-compose build web          # или: podman-compose build web
# обязательно пересоздать контейнер, иначе работает старый образ:
podman stop landing-constructor_web_1
podman rm landing-constructor_web_1
podman-compose up -d
```

- Реализация контейнера: host-network, web → `mongodb://localhost:27017`, слушает `:8080`.
- Смoke-проверка после деплоя:
  - `curl -s http://localhost:8080/health` → `Healthy`;
  - логин `POST /api/auth/login` (jq cookie) → 200, кука `lb_session`;
  - ключевые эндпоинты см. ниже.
- Backend отдельно: `dotnet build src/LandingBuilder.Api/LandingBuilder.Api.csproj` (0 ошибок обязательно).
- Frontend отдельно: `npm run build` из `frontend/` (tsc + vite; образ подхватит свежий `dist`).
- Mongo напрямую: контейнер `landing-constructor_mongodb_1`, `podman exec -it ... mongosh landing_constructor`.

## Основные API-эндпоинты

- `api/auth`: `login`, `logout`, `me`, `change-password` (все `[Authorize]`, кроме login/me/logout).
- `api/pages`: CRUD, `{id}/publish`, `{id}/home`, `{id}/duplicate`, `{id}/replace`.
- `api/forms`: CRUD; `{id}/submissions`, `{id}/submissions/export.csv`.
- `api/submissions`: список с фильтрами/пагинацией, `export.csv`, `PATCH {id}` (status/notes), `DELETE {id}`.
- `api/media`: upload (authorized), `GET {id}` (публично, стрим), `{id}/meta`, list, delete.
- `api/settings` (authorized) и `api/public/settings` (публично).
- `api/public/pages`: `home`, `{slug}`, `preview/{id}` (authorized — превью черновика).
- `api/public/forms/{formId}` и `{formId}/submit`.

## Железобетонные правила (NON-NEGOTIABLE)

1. **Контроллеры тонкие.** Не содержат бизнес-логики и не знают реализации репозиториев/мапперов.
   Они: принимают запрос → вызывают метод AppService (с текущим пользователем аргументом) →
   возвращают HTTP-ответ. Исключение — `AuthController` (работает напрямую со `IAuthService`).
2. **AppServices живут в `Api/Services/`** (application-слой), у каждого ОБЯЗАТЕЛЬНО свой интерфейс (`IXxxAppService`).
   Методы принимают `userId` (текущий пользователь, из `User.FindFirstValue(ClaimTypes.NameIdentifier)`)
   как аргумент, даже если сейчас не используется (для будущего аудита). Публичные сервисы — без userId,
   но передают контекст запроса (ip/userAgent/referer) туда, где он нужен (submit форм).
3. **Валидация/конфликты в AppService** — кидать `DomainValidationException(code, message, statusCode)`;
   его обрабатывает `GlobalExceptionHandler` (сам контроллер не знает про коды ошибок).
   «Не найдено» — возвращать `null` из AppService, контроллер отвечает `NotFound()` без тела.
4. **Мапперы (Mapperly) — только в `Api/Mappers/`**, DTO — только в `Shared`. Контроллеры мапперы не используют.
5. **Кастомные BSON-сериализаторы — только в `Data/Bson/`**, регистрация — через
   `builder.Services.AddMongoBsonSerializers()` (extension в `Data/Bson/`), вызывается одной строкой из `Program.cs`.
6. **Сидинг — только через `Api/Seeding/` extension**: `await app.SeedAdminUserAsync(args)` в `Program.cs`.
   Программ.cs не знает деталей сидинга/BSON/сериализации — он только вызывает готовые extension-методы.
7. **Путь вложенного свойства в Mapperly пиши строкой**, не `nameof()`: `nameof(A.B.C)` даёт только
   листовой сегмент `"C"` и mapping молча теряется (известный грабля — см. `SubmissionMapper` — путь `"Meta.CreatedAt"`).
8. **Не коммитить и не логировать секреты.** Креды — только через env/user-secrets и у пользователя.

## Известные грабли и поведение

- **Антиспам форм**: `AntiSpam.HoneypotField` (по умолчанию `website`) + `MinSubmitTimeMs` (по умолчанию 2000).
  При срабатывании honeypot или слишком быстрой отправке submit возвращает `{ success: true }`, НО заявка НЕ сохраняется
  (fake success). Для тестов реального сохранения слать `_pageOpenedAt` на >2 c в прошлом или вообще без него.
- **Form submission** → `Submission.FormId`, `PageId` (nullable, `ObjectId.TryParse`), `Data`, `Status`, `Meta(ip,userAgent,referer,createdAt)`.
- **Таблица заявок**: у полей формы есть `key` (идентификатор в `Submission.Data`) и `label` (человекочитаемый заголовок).
  При фильтре по конкретной форме колонки — label'ы, но читать данные нужно по `key`. Не путать.
- **Media upload**: валидация лимита размера и MIME в `MediaOptions`; Content-Type файла берётся из GridFS меты
  (`meta.ContentType`), а не из ответа статики — иначе картинки отдаются неправильно.
- **Превью черновика** — через `PreviewPage` (запрос `pageId` ищет страницу по id, без требования published).
- **Общий title сайта**: `SiteSettings.siteTitle` — fallback для `document.title` на публичных страницах;
  настройки применяются компонентом `SiteSettingsApplier` (favicon + глобальный CSS + title).

## Проверка изменений (порядок)

1. Backend: `dotnet build src/LandingBuilder.Api/LandingBuilder.Api.csproj`.
2. Frontend: `npm run build` в `frontend/`.
3. Пересборка образа и деплой (см. выше), затем smoke-тесты ключевых эндпоинтов.
4. Если менял AppService/контроллеры — проверить реальный запрос через curl с кукой сессии.