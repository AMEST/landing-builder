# Конструктор лендингов

[🇷🇺 Русский](README.md) · [🇬🇧 English](README_EN.md)

Самостоятельно размещаемый конструктор лендингов: backend .NET 8 + MongoDB, SPA-админка (React + Vite) и публичная отдача опубликованных страниц. Лендинги собираются из блоков перетаскиванием в веб-редакторе, блок-схема страницы хранится в MongoDB в виде дерева узлов.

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
- **Аутентификация**: cookie-сессии (Data Protection keys в MongoDB), смена пароля, права по ролям.
- **Монолит в одном образе**: `frontend/` собирается в `wwwroot` при сборке Docker-образа `web`.

## Технологии

| Слой | Стек |
|---|---|
| Backend | .NET 8 (ASP.NET Core), MongoDB (MongoDB.Driver), Riok.Mapperly, Scrypt.NET, Serilog, Skidbladnir.DataProtection.MongoDB |
| Frontend | React 18, Vite 5, TypeScript, TanStack Query, zustand, react-router, Tailwind CSS, @dnd-kit, Tiptap, react-hook-form, zod |
| Инфраструктура | Docker/podman (образ `web` + `mongodb`), host-сеть, health-check |

Полный перечень зависимостей и их лицензий: [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

## Требования

- **Runtime**: Docker или podman (рекомендуется podman >= 4, при podman 3.4 используется host-сеть — см. `docker-compose.yml`).
- **Для сборки из исходников**: .NET SDK 8 и Node.js 20+ (npm).
- **База данных**: MongoDB 7 (поднимается отдельным контейнером из `docker-compose.yml`; порт 27017 на хосте).
- Креды админки задаются через env-переменные (см. ниже) и не хранятся в коде.

## Развёртывание

Данные MongoDB держатся в volume `mongo_data` — при пересоздании контейнера `web` они сохраняются.

```bash
# сборка образа web (внутри: publish .NET + сборка frontend в wwwroot)
docker-compose build web          # или: podman-compose build web

# важный момент: контейнер не пересоздаётся сам по себе, собрать образ недостаточно
podman stop landing-constructor_web_1
podman rm landing-constructor_web_1
podman-compose up -d
```

После старта:

- SPA-админка и публичные лендинги — `http://localhost:8080`;
- health-check — `http://localhost:8080/health`;
- web ходит в Mongo по `mongodb://localhost:27017` (host-сеть).

### Переменные окружения (контейнер `web`)

| Переменная | Описание | По умолчанию |
|---|---|---|
| `Mongo__ConnectionString` | Подключение к MongoDB | `mongodb://localhost:27017` |
| `Mongo__DatabaseName` | Имя БД | берётся из connection string |
| `Session__TtlDays` | Срок жизни cookie-сессии (1..90) | `7` |
| `Session__Secure` | Форсировать флаг `Secure` у cookie-сессии (HTTPS-only); `false` — Secure только при HTTPS-запросе | `false` |
| `Security__AllowUnsafeHtml` | Разрешить произвольный HTML/CSS/JS в html-блоках без санитайзинга (выполнение JS на фронте) | `false` |
| `Media__MaxSizeMb` | Макс. размер файла при загрузке (1..100) | `10` |
| `Media__AllowedMime` | Разрешённые MIME-типы (через запятую) | пусто |
| `Telegram__BotToken` | Токен бота Telegram для уведомлений форм | пусто |
| `AdminSeed__LoginSeed` | Логин супер-админа при сидинге | генерируется |
| `AdminSeed__PasswordSeed` | Пароль супер-админа при сидинге | генерируется |

## Первый вход супер-админа

При первом старте (когда в коллекции `users` нет пользователей) автоматически создаётся аккаунт `superadmin`:

1. Если заданы `AdminSeed__LoginSeed` и/или `AdminSeed__PasswordSeed` — используются они.
2. Иначе логин и пароль **генерируются случайно** и выводятся **один раз при создании** в лог контейнера `web` в виде баннера `SUPERADMIN CREATED` (логин и пароль сохрани сейчас — повторно они показаны не будут).

Проверить логин:

```bash
podman logs landing-constructor_web_1 2>&1 | grep -A3 "SUPERADMIN CREATED"
```

Вход — на странице `http://localhost:8080/admin/login` (`POST /api/auth/login`). После входа выдаётся cookie-сессия `lb_session`.

## Сброс пароля супер-админа

Если пароль утерян, есть два способа:

**Способ 1 — аргумент `reset-admin`** (без доступа к БД). Удаляет всех супер-админов и создаёт нового (логин/пароль — из `AdminSeed__*` или сгенерированные, выводятся в лог один раз):

```bash
podman run --rm --network host \
  -e Mongo__ConnectionString=mongodb://localhost:27017 \
  -e Mongo__DatabaseName=landing \
  localhost/landing-constructor_web:latest \
  dotnet LandingBuilder.Api.dll reset-admin
```

**Способ 2 — сброс коллекции `users`.** Останавливаем `web`, удаляем коллекцию, снова поднимаем (сидинг создаст админа заново):

```bash
podman stop landing-constructor_web_1
podman exec -it landing-constructor_mongo_1 mongosh landing_constructor --eval 'db.users.drop()'
podman-compose up -d
```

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
├── docker-compose.yml            # web (host-network, :8080) + mongodb; данные mongodb в volume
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
    └── LandingBuilder.Shared/    # Только DTO (позиционные record, одна строка), никакой логики
```

### Слои и зависимости

- `Shared` ничего не референсит; `Data` → `Core`; `Core` — автономен (только домен).
- `Api` → `Core`, `Data`, `Shared` (+ Mapperly/Scrypt): composition root, HTTP, application-слой `Services/`, мапперы.
- DI-регистрации сгруппированы в extension-методы: `Api/ServiceCollectionExtensions`
  (`AddApplicationOptions`, `AddAuth`, `AddAppServices`, `AddApiInfrastructure`)
  и `Data/DataServiceCollectionExtensions` (`AddRepositories`); в `Program.cs` — только
  composition-root подробности (Mongo-клиент, BSON-сериализаторы, Data Protection).
- Коллекции Mongo — lowercase plural (`users`, `pages`, `forms`, `submissions`, `settings`);
  имена BSON-полей — camelCase через `[BsonElement]`; служебные коллекции: `data_protection_keys`, GridFS `fs.files`.

### Основные API

- `api/auth`: `login`, `logout`, `me`, `change-password`.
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

🔓 **Важно:** креды админки и доступ к БД не хранить в коде и не коммитить — только через env / user-secrets.

### Development-режим (без Docker)

Mongo поднимается контейнером, backend — `dotnet run` из `backend/LandingBuilder.Api/` (по умолчанию `http://localhost:5000`; в `wwwroot` лежит индекс-заглушка), frontend dev-сервер — `npm run dev` в `frontend/` (порт 5173; для dev настроен CORS и Vite proxy `/api` → `http://localhost:5000`). API в dev доступен через прокси: `http://localhost:5173/api`.

### Конвенции (кратко)

- Контроллеры тонкие: принимают запрос → вызывают метод AppService (с `userId` аргументом) → возвращают HTTP-ответ.
- Валидация/бизнес-ошибки — `DomainValidationException(code, message, statusCode)`, обрабатывает `GlobalExceptionHandler`; «не найдено» — AppService возвращает `null`, контроллер отвечает `NotFound()`.
- Мапперы (Mapperly) — только в `Api/Mappers/`, DTO — только в `Shared`; пути вложенных свойств в Mapperly — строкой, не `nameof()`.
- Кастомные BSON-сериализаторы — только в `Data/Bson/`, регистрируются через `builder.Services.AddMongoBsonSerializers()`.
- Анти-спам форм: honeypot + минимальное время отправки; при срабатывании submit возвращает `{ success: true }`, но заявка не сохраняется.

## Лицензия

Проект — общественное достояние (Unlicense) — [LICENSE](LICENSE). Подробности и мотивация в самом файле. Сторонние пакеты и образы распространяются под собственными лицензиями — см. [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).