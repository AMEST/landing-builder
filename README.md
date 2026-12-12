# Конструктор лендингов

[🇷🇺 Русский](README.md) · [🇬🇧 English](README_EN.md)

Самостоятельно размещаемый конструктор лендингов: backend .NET 10 + MongoDB, SPA-админка (React + Vite) и публичная отдача опубликованных страниц. Лендинги собираются из блоков перетаскиванием в веб-редакторе, блок-схема страницы хранится в MongoDB в виде дерева узлов.

Проект выложен в общественное достояние (license: Unlicense) — см. [LICENSE](LICENSE).

---

## Возможности

- **Визуальный конструктор страниц**: canvas с drag & drop, дерево блоков, инспектор свойств, превью черновика.
- **Библиотека блоков**: текст, заголовок, изображение, кнопка, ссылка, секция, колонки, слайдер, разделитель, HTML, iframe, таблица, форма обратной связи.
- **Страницы**: CRUD, публикация/снятие с публикации, дублирование, «заменить страницу», назначение главной страницы.
- **Формы с заявками**: конструктор полей, уведомления в Telegram, анти-спам (honeypot + минимальное время отправки), таблица заявок с фильтрами/статусами и экспортом в CSV.
- **Медиатека**: загрузка файлов в GridFS, лимиты по размеру и MIME, раздача изображений из метаданных GridFS.
- **Резервное копирование**: экспорт содержимого (страницы, формы, заявки, настройки) в JSON и медиа в ZIP, импорт с полной заменой — для переноса и восстановления сайта.
- **Настройки сайта**: название, favicon, глобальный CSS, meta-description и og:image.
- **SEO для краулеров без JS**: при отдаче `index.html` сервер подставляет `<title>`, `description` и Open Graph-теги (общие из настроек, либо SEO конкретной страницы для `/` и `/:slug`); значения кешируются на 5 минут.
- **Пользователи и доступ**: роли admin/editor/manager, управление пользователями и паролями, защищённый первый admin, отзыв сессий при изменениях доступа. Editor управляет содержимым и заявками; manager работает только с заявками.
- **Монолит в одном образе**: `frontend/` собирается в `wwwroot` при сборке Docker-образа `web`.

## Технологии

| Слой | Стек |
|---|---|
| Backend | .NET 10 (ASP.NET Core), MongoDB (MongoDB.Driver), Riok.Mapperly, Scrypt.NET, Serilog, Skidbladnir.DataProtection.MongoDB |
| Frontend | React 18, Vite 5, TypeScript, TanStack Query, zustand, react-router, Tailwind CSS, @dnd-kit, Tiptap, react-hook-form, zod |
| Инфраструктура | Docker или Podman (сервисы `web` + `mongo`), Compose-сеть, health-check MongoDB |

Полный перечень зависимостей и их лицензий: [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

## Требования

- **Контейнерный runtime — один на выбор**: Docker Engine/Docker Desktop с Compose (`docker compose`) либо Podman 4+ с установленным `podman-compose`. Runtime должен быть запущен; на macOS/Windows для Podman запустите Podman machine.
- **Для локальной разработки вне контейнеров**: .NET SDK 10 и Node.js 20+ (npm). При сборке через Compose они устанавливаются внутри build-образов.
- **База данных**: MongoDB 7 поднимается сервисом `mongo` из `docker-compose.yml`; порт БД доступен внутри Compose-сети.
- Учётные данные админки задаются через окружение или генерируются при первом старте для демо/тестов (см. ниже).

## Развёртывание

Данные MongoDB держатся в volume `mongo_data` — при пересоздании контейнера `web` они сохраняются.

При обновлении используйте прежнее имя Compose-проекта (`-p` или `COMPOSE_PROJECT_NAME`), чтобы подключить существующий том с данными.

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

Если для Podman настроен внешний Compose provider, можно использовать [`podman compose`](https://docs.podman.io/en/latest/markdown/podman-compose.1.html) вместо `podman-compose`. Все команды выполняются из корня репозитория.

Для обновления после изменения исходников соберите образ и явно пересоздайте `web`:

```bash
# Docker
docker compose build web
docker compose up -d --force-recreate web

# Podman
podman-compose build web
podman-compose up -d --force-recreate web
```

После старта:

- SPA-админка и публичные лендинги — `http://localhost:8080`;
- health-check — `http://localhost:8080/health`;
- web ходит в Mongo по `mongodb://mongo:27017` через [сеть и DNS сервисов Compose](https://docs.docker.com/compose/how-tos/networking/). Запуск `web` ожидает успешный health-check MongoDB.

### Переменные окружения (контейнер `web`)

| Переменная | Описание | По умолчанию |
|---|---|---|
| `WEB_PORT` | Публикуемый порт приложения на хосте | `8080` |
| `Mongo__ConnectionString` | Подключение к MongoDB | `mongodb://mongo:27017` |
| `Mongo__DatabaseName` | Имя БД | `landing` |
| `Session__TtlDays` | Срок жизни cookie-сессии (1..90) | `7` |
| `Session__Secure` | Форсировать флаг `Secure` у cookie-сессии (HTTPS-only); `false` — Secure только при HTTPS-запросе | `false` |
| `Security__AllowUnsafeHtml` | Разрешить произвольный HTML/CSS/JS в html-блоках без санитайзинга (выполнение JS на фронте) | `false` |
| `Security__TrustedProxies` | Доверенные прокси и подсети для заголовков `X-Forwarded-*` — IP или CIDR через запятую; пусто — доверять любому клиенту | пусто |
| `Media__MaxSizeMb` | Макс. размер файла при загрузке (1..100) | `10` |
| `Media__AllowedMime__0`, `Media__AllowedMime__1`, … | Разрешённые MIME-типы; изменяются в `environment` сервиса `web` | PNG, JPEG, WebP, GIF, PDF, MP4 |
| `Telegram__BotToken` | Токен бота Telegram для уведомлений форм | пусто |
| `AdminSeed__LoginSeed` | Логин первого защищённого администратора | генерируется |
| `AdminSeed__PasswordSeed` | Пароль первого защищённого администратора | генерируется |
| `AdminSeed__ProtectedAdminId` | ID исходного admin при неоднозначной миграции старой БД | определяется по единственному legacy superadmin |

Compose передаёт значения из окружения или локального файла `.env`. Файл с секретами не коммитьте. Параметры `AdminSeed__LoginSeed` и `AdminSeed__PasswordSeed` используются при создании пустой БД; повторный запуск не меняет существующий пароль.

### Доверенные прокси и заголовки `X-Forwarded-*`

Приложение определяет реальный IP клиента и схему (`http`/`https`) из заголовков `X-Forwarded-For`, `X-Forwarded-Proto` и `X-Forwarded-Host`. Эти заголовки подделываются клиентом, поэтому доверять им можно только от своих прокси/балансировщиков. Иначе подменой `X-Forwarded-For` обходится rate-limit — перебор паролей на входе и спам через публичные формы.

Задайте адреса балансировщиков через `Security__TrustedProxies` (в `appsettings.json` — `Security:TrustedProxies`): IP-адреса и подсети в формате CIDR через запятую.

```bash
# docker compose / podman-compose — в окружении или в .env
Security__TrustedProxies=10.0.0.0/8,192.168.1.10,2001:db8::/32
```

```jsonc
// backend/LandingBuilder.Api/appsettings.json (или appsettings.Production.json)
"Security": {
  "TrustedProxies": "10.0.0.0/8, 192.168.1.10, 2001:db8::/32"
}
```

- **Пусто (по умолчанию)** — заголовкам доверяет любой клиент. Это удобно для локальной разработки и демо, но в продакшене открывает обход rate-limit, если приложение доступно напрямую.
- **В проде укажите реальные адреса** прокси/балансировщиков — только их заголовки будут учитываться. Приложение рассчитано на работу за reverse-proxy/балансировщиком; при прямом публичном доступе без прокси настройка смысла не имеет.
- Некорректный IP или подсеть — приложение **не стартует** с понятным сообщением об ошибке.

## Первый вход администратора

При первом старте (когда в коллекции `users` нет пользователей) автоматически создаётся защищённый аккаунт с ролью `admin`. Его нельзя удалить или лишить роли администратора.

1. Основной сценарий — задать `AdminSeed__LoginSeed` и `AdminSeed__PasswordSeed` через окружение или user-secrets. Эти значения используются при создании, заданный пароль в логи не выводится.
2. Для демо и тестовых установок можно оставить один или оба параметра пустыми: недостающие значения **генерируются случайно**. Логин имеет вид `admin_<слово>`, пароль содержит 48 шестнадцатеричных символов.
3. После успешного создания со сгенерированными значениями в лог контейнера `web` **один раз** выводится баннер `SUPERADMIN CREATED` с логином и сгенерированным паролем. Если пароль задан вручную, баннер сообщает об этом без самого пароля. При обоих заданных параметрах баннера нет.
4. Сохраните сгенерированные данные при первом старте и смените пароль через интерфейс. Повторный запуск не показывает их снова и не меняет существующую учётную запись.

Проверить логин:

```bash
# Docker
docker compose logs web

# Podman
podman-compose logs web
```

Найдите в выводе `SUPERADMIN CREATED`. Вход — на странице `http://localhost:8080/admin/login` (`POST /api/auth/login`). После входа выдаётся cookie-сессия `lb_session`.

## Восстановление пароля первого администратора

Если пароль утерян, задайте новый через переменную окружения `AdminSeed__PasswordSeed`, затем запустите приложение с аргументом `reset-admin`. Операция меняет пароль защищённой записи на месте, сохраняет её id и логин и отзывает прежние сессии. Другие пользователи сохраняются. Новый пароль обязателен, автоматически не генерируется и в лог не выводится.

Пример для переменной `AdminSeed__PasswordSeed`, уже заданной и экспортированной в текущем окружении. Одноразовый контейнер использует ту же Compose-сеть и БД:

```bash
# Docker
docker compose stop web
docker compose run --rm --no-deps -e AdminSeed__PasswordSeed web reset-admin
# После сообщения о восстановлении остановите одноразовый процесс через Ctrl+C.
docker compose up -d web

# Podman
podman-compose stop web
podman-compose run --rm --no-deps -e AdminSeed__PasswordSeed web reset-admin
# После сообщения о восстановлении остановите одноразовый процесс через Ctrl+C.
podman-compose up -d web
```

Поскольку после восстановления приложение продолжает обычный запуск, выполняйте его при остановленном основном контейнере `web`, а затем запускайте основной контейнер снова.

## Smoke-тест после деплоя

```bash
curl -s http://localhost:8080/health                                    # -> Healthy
curl -s -c /tmp/c.txt -X POST http://localhost:8080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"<логин>","password":"<пароль>"}'                        # -> 200 + кука lb_session
curl -s -b /tmp/c.txt http://localhost:8080/api/pages                   # -> 200 (авторизован)
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:8080/api/pages # без куки -> 401
```

## Структура проекта

```
landing-constructor/
├── docker-compose.yml            # web (:8080) + mongo в Compose-сети; данные БД в volume
├── Dockerfile                    # 3 стадии: backend publish, frontend build, final (dist в wwwroot)
├── frontend/                     # React 18 + Vite 5 + TanStack Query + zustand
│   └── src/
│       ├── app/                  # main.tsx (SiteSettingsApplier), router.tsx, RequireAuth.tsx
│       ├── blocks/<type>/        # зарегистрированные блоки: index.ts + Editor.tsx + Renderer.tsx
│       ├── editor/               # EditorPage, Canvas (drag&drop), Inspector, Sidebar, store (zustand)
│       ├── features/             # pages, forms, submissions, media, settings, auth
│       ├── pages/                # HomePage, PublicPage, PreviewPage, Admin/AdminLayout, Login
│       ├── renderer/             # BlockRenderer (порядок блоков в index.ts)
│       └── shared/               # api.ts, types.ts, blocks/registry.ts, ui/, usePageTitle.ts
└── backend/
    ├── LandingBuilder.Api/       # Composition root: Program.cs, Controllers/ (тонкие), GlobalExceptionHandler,
    │                             #   Services/ (AppServices — application-слой), Mappers/ (Mapperly),
    │                             #   Seeding/, Spa/ (мета-теги для index.html)
    ├── LandingBuilder.Core/      # Только домен: модели, интерфейсы репозиториев, доменные сервисы,
    │                             #   Settings/, исключение DomainValidationException
    ├── LandingBuilder.Data/      # MongoDB-репозитории (Repositories/), Bson/ (кастомные BSON-сериализаторы)
    ├── Skidbladnir.DataProtection.MongoDb/ # Локальная адаптация провайдера под .NET 10 / MongoDB.Driver 3
    └── LandingBuilder.Shared/    # Только DTO (позиционные record, одна строка), никакой логики
```

### Слои и зависимости

- `Shared` ничего не референсит; `Data` → `Core`; `Core` — автономен (только домен).
- `Api` → `Core`, `Data`, `Shared` (+ Mapperly/Scrypt): composition root, HTTP, application-слой `Services/`, мапперы.
- Провайдер Data Protection временно подключён из `backend/Skidbladnir.DataProtection.MongoDb`,
  чтобы сохранить ключи и сессии при переходе на MongoDB.Driver 3.14.0; изменения для переноса
  в Skidbladnir описаны в [README провайдера](backend/Skidbladnir.DataProtection.MongoDb/README.md).
- DI-регистрации сгруппированы в extension-методы: `Api/ServiceCollectionExtensions`
  (`AddApplicationOptions`, `AddAuth`, `AddAppServices`, `AddApiInfrastructure`)
  и `Data/DataServiceCollectionExtensions` (`AddRepositories`); в `Program.cs` — только
  composition-root подробности (Mongo-клиент, BSON-сериализаторы, Data Protection).
- Коллекции Mongo — lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  имена BSON-полей — camelCase через `[BsonElement]`; служебные коллекции: `data_protection_keys`, GridFS `fs.files`.

### Основные API

- `api/auth`: `login`, `logout`, `me`, `change-password`.
- `api/users` (admin): список, создание, удаление, смена роли и административный сброс пароля.
- `api/pages`: CRUD, `{id}/publish`, `{id}/home`, `{id}/duplicate`, `{id}/replace`.
- `api/forms`: CRUD; `{id}/submissions`, `{id}/submissions/export.csv`.
- `api/submissions`: список с фильтрами/пагинацией, `export.csv`, `PATCH {id}` (status/notes), `DELETE {id}`.
- `api/backup` (авторизовано): `GET/POST content` — экспорт/импорт содержимого (JSON, полная замена); `GET/POST media` — экспорт/импорт медиа (ZIP, восстановление GridFS с сохранением id).
- `api/media`: upload (authorized), `GET {id}` (публично, стрим), `{id}/meta`, list, delete.
- `api/settings` (authorized) и `api/public/settings` (публично).
- `api/public/pages`: `home`, `{slug}`, `preview/{id}` (authorized — превью черновика).
- `api/public/forms/{formId}` и `{formId}/submit`.

## Разработка

### Сборка и проверка

```bash
# backend
dotnet build backend/LandingBuilder.Api/LandingBuilder.Api.csproj     # 0 ошибок обязательно

# frontend (tsc + vite; образ подхватит свежий dist при следующей сборке)
cd frontend && npm run build
```

Порядок проверки изменений: backend build → frontend build → пересборка образа и редеплой → smoke-тесты ключевых эндпоинтов (см. выше). Если менялись AppService/контроллеры — проверить реальный запрос через curl с кукой сессии.

Unit, компонентные и интеграционные тесты:

```bash
dotnet test tests/LandingBuilder.Tests/LandingBuilder.Tests.csproj
dotnet test tests/LandingBuilder.IntegrationTests/LandingBuilder.IntegrationTests.csproj
npm --prefix frontend test
```

Интеграционные тесты поднимают временную MongoDB через Testcontainers. Для них нужен доступный Docker API или настроенный совместимый Podman socket; рабочая БД не используется.

🔓 **Важно:** креды админки и доступ к БД не хранить в коде и не коммитить — только через env / user-secrets.

### Development-режим (без контейнера приложения)

Mongo поднимается контейнером, backend — `dotnet run` из `backend/LandingBuilder.Api/` (по умолчанию `http://localhost:5000`; в `wwwroot` лежит индекс-заглушка), frontend dev-сервер — `npm run dev` в `frontend/` (порт 5173; для dev настроен CORS и Vite proxy `/api` → `http://localhost:5000`). API в dev доступен через прокси: `http://localhost:5173/api`.

### Каталог блоков MCP

При локальном запуске backend использует сохранённый в репозитории каталог `frontend/mcp/block-catalog.json`, если свежий артефакт ещё не собран. После изменения определений блоков обновите сохранённый каталог из корня репозитория и добавьте его в тот же коммит.

```bash
npm --prefix frontend run build:mcp-catalog
cp frontend/artifacts/mcp/block-catalog.json frontend/mcp/block-catalog.json
```

`npm run build` всегда генерирует свежий каталог из определений блоков в `frontend/artifacts/mcp/block-catalog.json`. Docker копирует этот артефакт в образ. Для собственного пути используйте `Mcp__CatalogPath`. После обновления каталога перезапустите backend.

### Конвенции (кратко)

- Контроллеры тонкие: принимают запрос → вызывают метод AppService (с `userId` аргументом) → возвращают HTTP-ответ.
- Валидация/бизнес-ошибки — `DomainValidationException(code, message, statusCode)`, обрабатывает `GlobalExceptionHandler`; «не найдено» — AppService возвращает `null`, контроллер отвечает `NotFound()`.
- Мапперы (Mapperly) — только в `Api/Mappers/`, DTO — только в `Shared`; пути вложенных свойств в Mapperly — строкой, не `nameof()`.
- Кастомные BSON-сериализаторы — только в `Data/Bson/`, регистрируются через `builder.Services.AddMongoBsonSerializers()`.
- Анти-спам форм: honeypot + минимальное время отправки; при срабатывании submit возвращает `{ success: true }`, но заявка не сохраняется.

## Лицензия

Проект — общественное достояние (Unlicense) — [LICENSE](LICENSE). Подробности и мотивация в самом файле. Сторонние пакеты и образы распространяются под собственными лицензиями — см. [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).
