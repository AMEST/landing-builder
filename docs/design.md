# Дизайн-документ: Конструктор лендингов (MVP)

**Версия:** 2.0 (финальная)
**Цель документа:** единый источник правды для ИИ-агентов и джуниоров. Каждая задача ссылается на соответствующий раздел.

Документы расширений для следующей реализации:

- [Управление пользователями и ролевой доступ](user-management-design.md) — роли admin/editor/manager, защищённый первый администратор, административный API, frontend и тестирование.
- [MCP для управления содержимым сайта](mcp-design.md) — подключение агента, токен, каталог блоков и управление содержимым.

Эти документы описывают целевое поведение. При реализации новой ролевой модели и MCP они заменяют соответствующие ограничения и контракты исходного MVP, включая роли superadmin/admin и порядок первоначальной настройки доступа.

---

## Оглавление

1. Обзор продукта
2. Архитектура
3. Модель данных
4. Backend (C#)
5. Frontend
6. Безопасность
7. Операционные процедуры
8. План работ
9. Переменные окружения
10. Правила для агентов и джунов
11. Открытые вопросы

---

## 1. Обзор продукта

### 1.1. Что строим
Однодоменный конструктор лендингов с тремя режимами работы:

| Режим | URL | Доступ | Описание |
|---|---|---|---|
| **Публичный** | `/{slug}` | Все | Рендер опубликованной страницы |
| **Конструктор** | `/admin/editor/{pageId}` | Авторизованные | Визуальный редактор |
| **Панель админа** | `/admin` | Авторизованные | Управление страницами, формами, заявками, настройками |

### 1.2. Что НЕ входит в MVP
- Мультитенантность, мультидомены
- Совместное редактирование в реальном времени
- A/B тесты, аналитика, SEO-оптимизация (кроме базовых SEO-полей)
- Медиатека с обработкой изображений (загрузка «как есть»)
- Версионирование страниц (кроме черновик/публикация)
- Мультиадминность (только суперадмин, интерфейс добавления других админов — в v2)

### 1.3. Критерии готовности MVP
- Админ может создать страницу, собрать из компонентов, опубликовать
- Гость открывает `/{slug}` и видит результат за < 1 сек
- Компоненты: заголовок, текст, картинка, слайдер, таблица, кнопка, ссылка, iframe, HTML-блок, WYSIWYG-текст, контейнер/секция, **форма обратной связи**
- Админ видит заявки из форм, может фильтровать и экспортировать
- Заявки опционально уходят в Telegram

---

## 2. Архитектура

### 2.1. Схема
```
┌─────────────────────────────────────────────────────┐
│                      Browser                         │
│  React SPA (Vite + TS)                               │
│  ┌──────────────┬──────────────┬──────────────────┐ │
│  │ Public       │ Editor       │ Admin            │ │
│  └──────────────┴──────────────┴──────────────────┘ │
└────────────────────────┬────────────────────────────┘
                         │ REST /api/* (cookie-based auth)
┌────────────────────────▼────────────────────────────┐
│        C# ASP.NET Core 8 Web API (+ SPA из wwwroot) │
│  Controllers → Services → Repositories               │
│  Cookie Auth │ Sanitization │ Validation │ GridFS   │
│  UseStaticFiles + MapFallbackToFile("index.html")    │
└────────────────────────┬────────────────────────────┘
                         │ MongoDB Driver
┌────────────────────────▼────────────────────────────┐
│                    MongoDB                            │
│  collections: pages, users, data_protection_keys, forms,  │
│               submissions                             │
│  GridFS: fs.files, fs.chunks (media)                  │
└───────────────────────────────────────────────────────┘
                         │
                         └─→ Telegram Bot API (опц.)
```

### 2.2. Технологический стек (зафиксирован)

**Backend:**
- .NET 8, ASP.NET Core Web API
- MongoDB.Driver 2.24+ (включая `MongoDB.Driver.GridFS`)
- Riok.Mapperly (маппинг DTO, source generation)
- Skidbladnir.DataProtection.MongoDB (ключи шифрования cookie в Mongo)
- Serilog (логи)
- Ganss.Xss (санитизация HTML)
- Scrypt.NET (хэши паролей)

**Frontend:**
- React 18 + TypeScript 5
- Vite (сборка)
- React Router 6
- TanStack Query (серверное состояние)
- Zustand (локальное состояние редактора)
- @dnd-kit (drag-n-drop)
- TipTap (WYSIWYG на базе ProseMirror)
- react-hook-form + zod (формы)
- TailwindCSS + shadcn/ui (UI-kit админки)

**Инфраструктура:**
- Docker + docker-compose (один контейнер `web`: backend + SPA в `wwwroot/`; плюс `mongo`)
- Backend раздаёт SPA: `UseDefaultFiles` + `UseStaticFiles` + SPA fallback на `index.html` (кроме `/api` и `/health`)
- В dev фронт и бэк запускаются отдельно: Vite на `:5173` проксирует `/api` → бэк (`http://localhost:5000`), в репозитории `wwwroot/index.html` — заглушка
- Dockerfile — мульти-стейдж (jutco-паттерн): сборка бэка → publish, сборка фронта (`npm run build`), финальный образ копирует `frontend/dist` в `wwwroot`
- GitHub Actions (CI, Спринт 6)

### 2.3. Принципы, которые НЕ обсуждаются

1. **Единый источник правды для страницы** — JSON-документ. Никакого «HTML от редактора для публичной страницы».
2. **Один рендерер компонентов** на редактор и публичную часть. Различие — только в обёртках (обводки, drag-handles).
3. **Санитизация на бэкенде** обязательна. Фронт санитизирует для превью, но не доверяется.
4. **Все секреты** — только в переменных окружения бэкенда. Никогда в бандле.
5. **Типы shared** между фронтом и бэком — генерировать из C# через `NSwag` или вести вручную TS-типы в `/shared/types`.
6. **Аутентификация — cookie на базе claims (ASP.NET Core Cookie Authentication).** Ключи Data Protection хранятся в MongoDB (`Skidbladnir.DataProtection.MongoDB`), чтобы cookie дешифровались любым экземпляром из нескольких реплик. Никаких JWT в localStorage.
7. **Все файлы — в GridFS.** Отдача только по `_id`, никогда по имени.

---

## 3. Модель данных

### 3.1. Коллекция `pages`

```jsonc
{
  "_id": "ObjectId",
  "slug": "about-us",           // уникальный, URL-safe
  "title": "О нас",             // внутреннее имя + <title>
  "status": "draft",            // draft | published
  "createdAt": "ISODate",
  "updatedAt": "ISODate",
  "publishedAt": "ISODate | null",
  "seo": {
    "title": "string",
    "description": "string",
    "ogImage": "string (url)"
  },
  "root": {                     // корневой контейнер — Block
    "id": "blk_root",
    "type": "section",
    "props": { "padding": "md", "background": "#ffffff" },
    "children": [ /* Block[] */ ]
  }
}
```

**Индексы:** `{ slug: 1 }` (unique), `{ status: 1, updatedAt: -1 }`.

### 3.2. Схема `Block` (рекурсивная)

```ts
interface Block {
  id: string;                     // nanoid, генерируется на клиенте
  type: BlockType;                // см. реестр
  props: Record<string, unknown>; // специфичны для типа
  children?: Block[];             // только для контейнеров (section, columns)
}
```

### 3.3. Реестр типов блоков (единственный источник истины)

Каждый тип описан в `shared/blocks/{type}.ts`:

```ts
export const HeadingBlock = defineBlock({
  type: 'heading',
  label: 'Заголовок',
  icon: 'Heading',
  isContainer: false,
  defaultProps: { text: 'Заголовок', level: 2, align: 'left' },
  schema: z.object({
    text: z.string().max(500),
    level: z.union([z.literal(1), z.literal(2), z.literal(3)]),
    align: z.enum(['left', 'center', 'right']),
  }),
  render: HeadingRenderer,      // React-компонент
  editor: HeadingEditor,        // панель настроек в сайдбаре
});
```

**Полный список типов для MVP:**

| type | Контейнер | Ключевые props |
|---|---|---|
| `section` | ✅ | padding, background, maxWidth |
| `columns` | ✅ | gap, ratio (50/50, 30/70, 70/30) |
| `heading` | ❌ | text, level, align |
| `text` | ❌ | html (rich), align |
| `image` | ❌ | src, alt, width, radius |
| `button` | ❌ | label, href, variant, size |
| `link` | ❌ | label, href, target |
| `divider` | ❌ | style, color |
| `slider` | ❌ | images[], autoplay, interval |
| `table` | ❌ | rows[][], header, border |
| `iframe` | ❌ | src, height, allowFullscreen |
| `html` | ❌ | raw (санитизируется) |
| `feedback` | ❌ | formId, title, layout |

> ⚠️ **Правило:** добавление нового блока = правка только файла в `shared/blocks/`. Реестр собирается автоматически через `import.meta.glob`.

### 3.4. Коллекция `users`

```jsonc
{
  "_id": "ObjectId",
  "login": "admin_falcon",      // уникальный, ^[a-z0-9_-]{3,32}$
  "passwordHash": "string",     // Scrypt (Scrypt.NET)
  "role": "superadmin",         // superadmin | admin
  "createdAt": "ISODate",
  "lastLoginAt": "ISODate | null",
  "isActive": true
}
```

### 3.5. Ключи Data Protection (вместо коллекции sessions)

Коллекция `data_protection_keys` хранит ключи шифрования cookie аутентификации.
Состояние аутентификации целиком в Cookie `lb_session` (claims: sub, name, role).
Для нормальной работы с несколькими репликами API ключи шарятся в MongoDB через `Skidbladnir.DataProtection.MongoDB`.

```jsonc
// Коллекция: data_protection_keys
{
  "_id": "ObjectId",
  "friendlyName": "DataProtectionKey-...",
  "xml": "<key ...>...</key>",
  "creationDate": "ISODate",
  "activationDate": "ISODate | null",
  "expirationDate": "ISODate | null"
}
```

Опции аутентификации (cookie) привязаны к секции `Session` (`Session:TtlDays`).

### 3.6. Медиа через GridFS

Два бакета GridFS:
- `fs.files` — метаданные
- `fs.chunks` — бинарные чанки (255 КБ по умолчанию)

Метаданные файла:

```jsonc
{
  "_id": "ObjectId",
  "filename": "aBc123.png",       // nanoid + расширение
  "originalName": "photo.png",
  "contentType": "image/png",
  "length": 245123,
  "uploadDate": "ISODate",
  "metadata": {
    "uploadedBy": "ObjectId",
    "width": 1920,                // опционально
    "height": 1080
  }
}
```

**Правила:**
- Всегда отдаём файл по `/api/media/{id}`, а не по имени.
- Публичный доступ к файлам на MVP — по ID (ID достаточно случайный).
- Максимальный размер — 10 МБ, тип — из whitelist (`image/*`, `application/pdf`, `video/mp4`).
- Отдача с `Content-Disposition: inline` и `X-Content-Type-Options: nosniff`.

### 3.7. Коллекция `forms` — конфигурация форм обратной связи

```jsonc
{
  "_id": "ObjectId",
  "name": "Заявка с главной",
  "createdAt": "ISODate",
  "fields": [
    {
      "key": "name",             // уникален в форме, ^[a-z][a-z0-9_]{1,32}$
      "label": "Имя",
      "type": "text",            // text | email | phone | textarea | select | checkbox | number | date
      "required": true,
      "placeholder": "Ваше имя",
      "options": [],             // для select
      "validation": { "maxLength": 100 }
    },
    {
      "key": "message",
      "label": "Сообщение",
      "type": "textarea",
      "required": true,
      "validation": { "maxLength": 2000 }
    },
    {
      "key": "agree",
      "label": "Согласен с обработкой данных",
      "type": "checkbox",
      "required": true
    }
  ],
  "submitLabel": "Отправить",
  "successMessage": "Спасибо! Мы свяжемся с вами.",
  "notifications": {
    "telegram": {
      "enabled": false,
      "chatId": "-1001234567890",
      "template": "Новая заявка:\nИмя: {{name}}\nСообщение: {{message}}"
    }
  },
  "antiSpam": {
    "honeypotField": "website",
    "minSubmitTimeMs": 2000
  }
}
```

### 3.8. Коллекция `submissions` — ответы пользователей

```jsonc
{
  "_id": "ObjectId",
  "formId": "ObjectId",           // ref forms
  "pageId": "ObjectId",           // ref pages — где именно отправлено
  "data": {
    "name": "Иван",
    "message": "Хочу заказать...",
    "agree": true
  },
  "meta": {
    "ip": "1.2.3.4",
    "userAgent": "Mozilla/5.0...",
    "referer": "https://example.com/",
    "createdAt": "ISODate"
  },
  "status": "new",                // new | processed | spam
  "notes": ""                     // заметка админа
}
```

**Индексы:** `{ formId: 1, createdAt: -1 }`, `{ status: 1 }`.

---

## 4. Backend (C#)

### 4.1. Структура решения

```
LandingBuilder.sln
├── backend/
│   ├── LandingBuilder.Api/         # контроллеры, middleware
│   ├── LandingBuilder.Core/        # домен, интерфейсы, сервисы
│   ├── LandingBuilder.Data/        # Mongo-репозитории
│   └── LandingBuilder.Shared/      # DTO
└── tests/
    └── LandingBuilder.Tests/
```

### 4.2. Аутентификация

**Схема:**
1. Первый старт → в БД нет ни одного пользователя → сид создаёт защищённого admin по [актуальной модели доступа](user-management-design.md).
2. В первую очередь используются `AdminSeed__LoginSeed` и `AdminSeed__PasswordSeed` из окружения/user-secrets. Незаданные значения генерируются:
   - Логин: `admin_<случайное_слово>`.
   - Пароль: 48 шестнадцатеричных символов из 24 криптографически случайных байтов.
3. При генерации итоговый логин и сгенерированный пароль **выводятся в консоль один раз после успешной записи** через `ILogger.LogWarning`. Заданный вручную пароль не выводится. В БД — только Scrypt-хэш.

**Формат вывода в консоль:**
```
====================================================
  SUPERADMIN CREATED (protected admin)
  User ID: <id созданной записи>
  Login: <итоговый логин>
  Password: <сгенерированный пароль или отметка о заданном пароле>
  Save the generated credentials now. They will not be shown again.
  You can change the password after signing in.
====================================================
```

**Аутентификация (cookie + claims):**
- Cookie `lb_session`: `HttpOnly; SameSite=Lax; Max-Age` = `Session:TtlDays`
- При логине: создание claims (sub, name, role), шифрование через ASP.NET Core Data Protection
- Cookie дешифруется любой репликой, т.к. ключи хранятся в MongoDB (`Skidbladnir.DataProtection.MongoDB`, коллекция `data_protection_keys`)
- Logout: `SignOutAsync()` — удаляет cookie
- Никаких JWT, никаких access/refresh-токенов

**Защита логина:**
- Rate limit: 5 попыток / 15 минут на IP + на логин
- Постоянное время ответа (не палим существование логина)
- Логирование неудачных попыток

### 4.3. API (полный контракт)

**Auth:**
- `POST /api/auth/login` — body `{ login, password }`, ставит cookie
- `POST /api/auth/logout` — очищает cookie
- `GET  /api/auth/me` — текущий пользователь (claims)

**Pages:**
- `GET    /api/pages` — список (админка)
- `GET    /api/pages/{id}` — полная страница (админ)
- `GET    /api/public/pages/{slug}` — опубликованная страница (без авторизации)
- `POST   /api/pages` — создать
- `PUT    /api/pages/{id}` — обновить черновик
- `POST   /api/pages/{id}/publish` — опубликовать
- `DELETE /api/pages/{id}`
- `POST   /api/pages/{id}/duplicate`

**Media (GridFS):**
- `POST   /api/media` — multipart upload → `{ id, url, originalName, size, contentType }`
- `GET    /api/media/{id}` — стрим из GridFS
- `GET    /api/media/{id}/meta` — метаданные
- `GET    /api/media` — список (медиатека)
- `DELETE /api/media/{id}`

**Forms (админские):**
- `GET    /api/forms` — список форм
- `GET    /api/forms/{id}`
- `POST   /api/forms` / `PUT /api/forms/{id}` / `DELETE /api/forms/{id}`
- `GET    /api/forms/{id}/submissions?page=1&pageSize=50&status=new`
- `GET    /api/submissions?formId=&status=&from=&to=` — сводный список
- `PATCH  /api/submissions/{id}` — `{ status, notes }`
- `DELETE /api/submissions/{id}`
- `GET    /api/forms/{id}/submissions/export.csv`

**Forms (публичные):**
- `GET  /api/public/forms/{formId}` — схема полей (без `notifications` и `antiSpam`)
- `POST /api/public/forms/{formId}/submit` — сохранить заявку

### 4.4. Правила валидации

1. **Slug** — `^[a-z0-9-]{3,64}$`, уникален.
2. **Дерево блоков** — максимум глубина 5, максимум 200 блоков на страницу.
3. **Каждый блок** валидируется по своей zod-схеме (продублирована на бэке через `JsonSchema.Net` или вручную).
4. **HTML-блок** прогоняется через `Ganss.Xss` с whitelist.
5. **iframe** — только `src` с хостов из whitelist в `appsettings.json`.
6. **Поля формы** — `key` уникален, `type` из фиксированного набора, `validation.maxLength` соблюдён.
7. **Значения заявок** — санитизация строк, проверка типов, проверка `required`.

### 4.5. Логика `submit` формы

1. Rate limit: 3 отправки / 10 минут на IP
2. Honeypot — если заполнен, тихо вернуть 200
3. Проверка `minSubmitTimeMs`
4. Валидация `data` по схеме `fields`
5. Санитизация строковых значений
6. Сохранить `submission`
7. Если Telegram включён → отправить в фоне (не блокируя ответ)
8. Ответ: `{ success: true, message: successMessage }`

### 4.6. Telegram-уведомления

- `POST https://api.telegram.org/bot{token}/sendMessage` с `chat_id` из формы
- Шаблон с подстановкой `{{key}}` из `data`
- Таймаут 5 сек, 3 попытки с backoff
- Ошибки логируем, но **не роняем submit**
- Токен — только на бэке, никогда во фронте
- **Не отправляем** `meta.ip` и `userAgent`

### 4.7. Middleware

- `UseAuthentication()` — чтение cookie → распаковка claims через Data Protection
- `UseAuthorization()` — проверка роли (`[Authorize]`)
- Rate limiting: 100 req/min на IP для публичных, 5/15мин на login
- Глобальный exception handler → RFC 7807 ProblemDetails

---

## 5. Frontend

### 5.1. Структура

```
src/
├── app/                    # роутинг, провайдеры
├── pages/
│   ├── PublicPage/         # /:slug
│   ├── Login/              # /admin/login
│   ├── Admin/              # /admin/*
│   └── Editor/             # /admin/editor/:id
├── features/
│   ├── auth/
│   ├── pages/              # CRUD через TanStack Query
│   ├── forms/              # CRUD форм, таблица заявок
│   └── media/
├── blocks/                 # 🔑 реестр блоков
│   ├── index.ts            # автосбор через glob
│   ├── heading/
│   │   ├── index.ts        # defineBlock
│   │   ├── Renderer.tsx
│   │   └── Editor.tsx
│   └── feedback/
├── editor/
│   ├── Canvas.tsx          # рендер дерева в режиме редактора
│   ├── BlockWrapper.tsx    # обводка, handle, кнопки ↑↓🗑
│   ├── Sidebar.tsx         # палитра блоков
│   ├── Inspector.tsx       # настройки выделенного блока
│   └── store.ts            # Zustand: tree, selectedId, undo/redo
├── renderer/
│   └── BlockRenderer.tsx   # рекурсивный рендер (общий)
└── shared/
    ├── types.ts            # Block, Page
    └── api.ts              # fetch-клиент с credentials: include
```

### 5.2. Ключевые компоненты

**`BlockRenderer.tsx`** — единая точка рендера, используется и в редакторе, и на публичной странице:

```tsx
function BlockRenderer({ block }: { block: Block }) {
  const def = registry[block.type];
  if (!def) return <UnknownBlock type={block.type} />;
  return <def.render props={block.props}>
    {block.children?.map(c => <BlockRenderer key={c.id} block={c} />)}
  </def.render>;
}
```

**`store.ts` (Zustand):**

```ts
interface EditorStore {
  tree: Block;
  selectedId: string | null;
  history: { past: Block[], future: Block[] };
  select: (id: string) => void;
  updateBlock: (id: string, props: object) => void;
  addBlock: (parentId: string, index: number, block: Block) => void;
  removeBlock: (id: string) => void;
  moveBlock: (id: string, newParentId: string, index: number) => void;
  undo: () => void;
  redo: () => void;
}
```

### 5.3. Автосохранение

- Debounce 1.5 сек после последнего изменения
- `PUT /api/pages/{id}` в фоне
- Индикатор «Сохранено / Сохранение... / Ошибка» в шапке
- Сохранение перед `publish` — принудительное

### 5.4. Горячие клавиши

- `Ctrl+Z` / `Ctrl+Shift+Z` — undo/redo
- `Delete` — удалить выделенный блок
- `Ctrl+S` — форс-сохранение
- `Esc` — снять выделение

### 5.5. Блок `feedback`

```ts
export const FeedbackBlock = defineBlock({
  type: 'feedback',
  label: 'Обратная связь',
  isContainer: false,
  defaultProps: {
    formId: null,
    title: 'Оставьте заявку',
    layout: 'stack',            // stack | two-columns
  },
  schema: z.object({
    formId: z.string().nullable(),
    title: z.string().max(200),
    layout: z.enum(['stack', 'two-columns']),
  }),
  render: FeedbackRenderer,
  editor: FeedbackEditor,
});
```

**При добавлении блока:** если `formId` пуст — открывается диалог «Создать форму» с дефолтными полями (`name`, `phone`, `message`).

**`FeedbackEditor`** позволяет:
- Редактировать `title`, `layout`
- Открыть модалку «Поля формы»
- Настроить `successMessage`, `submitLabel`
- Включить Telegram и указать `chatId`
- Кнопка «Посмотреть заявки» → `/admin/forms/{formId}/submissions`

**`FeedbackRenderer` (публичная часть):**
- Загружает схему через TanStack Query
- Рендерит поля по типам
- Валидация: react-hook-form + zod (схема строится из `fields`)
- Honeypot-поле, скрытое CSS
- Замер времени от маунта
- Состояния: idle / submitting / success / error

### 5.6. Админка — раздел «Заявки»

**Маршруты:**
- `/admin/forms` — список форм
- `/admin/forms/:id` — редактор формы (`:id` = `new` для создания)
- `/admin/submissions` — сводная таблица заявок (фильтр по форме/статусу)

**Таблица заявок:**
- Колонки формируются динамически по `fields` формы
- Фильтры: статус, диапазон дат, поиск
- Пагинация серверная (50/стр)
- Действия: изменить статус, заметка, удалить
- Экспорт CSV (с BOM для Excel)
- Опционально: polling каждые 30 сек

**Редактор формы:**
- Drag-n-drop полей (@dnd-kit)
- Валидация `key`: уникален, latin lowercase
- Предпросмотр формы справа
- Вкладка «Уведомления» → Telegram
- Вкладка «Анти-спам»

### 5.7. Страница логина

- `/admin/login` — форма логин/пароль
- «Забыли пароль» — нет (см. §7.1)
- После логина — редирект на `/admin`

### 5.8. Защищённые маршруты

- `<RequireAuth>` на всех `/admin/*` кроме `/admin/login`
- При `401` — редирект на логин
- `GET /api/auth/me` на старте приложения

---

## 6. Безопасность (обязательный чек-лист)

| Угроза | Мера |
|---|---|
| XSS через HTML-блок | Санитизация `Ganss.Xss` на бэке + DOMPurify на фронте для превью |
| XSS через iframe | Whitelist хостов в конфиге бэка |
| Утечка суперадмин-креды | Вывод один раз в консоль, пароль только в виде хэша |
| Перебор пароля | Rate limit 5/15мин + логирование |
| Угон cookie | `HttpOnly`, `Secure`, `SameSite=Lax`, ротация при логине |
| CSRF | `SameSite=Lax` + проверка заголовка `Origin` на мутирующих запросах |
| XSS через данные формы | Санитизация значений до сохранения, экранирование при выводе |
| Массовый спам | Honeypot + время + rate limit |
| Утечка токена Telegram | Только в `.env` бэка |
| GridFS-зловред | Whitelist MIME, лимит размера, `nosniff`, `inline` |
| Path traversal в загрузке | Переименование в nanoid, проверка MIME |
| Несанкционированное редактирование | Проверка роли в каждом мутирующем эндпоинте |

**Тест-кейсы для каждого пункта — обязательны в PR.**

---

## 7. Операционные процедуры

### 7.1. Восстановление доступа суперадмина

```bash
docker compose exec api dotnet LandingBuilder.Api.dll reset-admin
```

Команда:
- Удаляет всех `users` со `role=superadmin`
- Сидирует нового суперадмина
- Печатает креды в консоль

### 7.2. Резервное копирование

- `mongodump` всего инстанса (покрывает данные и GridFS)
- Cron-задача в контейнере, retention 7 дней

---

## 8. План работ

Каждая задача = отдельный PR. Формат: `[модуль] описание`.

### Спринт 1: Фундамент (1 неделя)
1. **[infra]** Скелет монорепы, docker-compose (mongo, api)
2. **[backend]** ASP.NET Core + Mongo + health-check
3. **[frontend]** Vite + React + TS + Tailwind + роутинг
4. **[backend]** Модель `Page`, репозиторий, `GET /api/public/pages/{slug}`
5. **[frontend]** `PublicPage` — рендер тестового JSON

### Спринт 2: Auth + cookie (0.5 недели)
6. **[backend]** Модель `User`, сид суперадмина с выводом в консоль, Data Protection + MongoDB
7. **[backend]** `POST /login`, `POST /logout`, `GET /me` (claims-based cookie auth)
8. **[frontend]** Страница логина, `<RequireAuth>`, клиент API с `credentials: include`

### Спринт 3: Реестр блоков + медиа (1 неделя)
9. **[shared]** `Block`, `defineBlock`, реестр с glob — ✅
10. **[backend]** GridFS: загрузка, отдача, список — ✅ (`MediaController`, `IMediaRepository`, whitelist MIME + лимит размера)
11. **[frontend]** Медиатека, компонент выбора файла — ✅ (`/admin/media`, `MediaPickerModal` подключён к блоку `image`)
12. **[blocks]** heading, text, image, divider + Editors — ✅
13. **[frontend]** `BlockRenderer`, `Canvas`, простой список страниц — ⏳ `BlockRenderer` и список готовы, `Canvas` — в Спринте 4

### Спринт 4: Редактор (1.5 недели)
14. **[editor]** Zustand-store + undo/redo — ✅ (`editor/store.ts`: история 100 шагов, `commit`-обёртка для всех мутаций)
15. **[editor]** Sidebar, добавление блоков — ✅ (`editor/Sidebar.tsx`, вставка в выбранный контейнер / корень)
16. **[editor]** dnd-kit — ✅ (`editor/Canvas.tsx`: multi-container через `useDroppable` на контейнерах + `useSortable`, DragOverlay)
17. **[editor]** Inspector — ✅ (`editor/Inspector.tsx` гридит `def.editor` выбранного блока + удаление)
18. **[editor]** Автосохранение — ✅ (debounce 1.5 c + Ctrl+S, hotkeys Ctrl+Z / Ctrl+Shift+Z / Delete / Escape, кнопка «Опубликовать»)

### Спринт 5: Остальные блоки + feedback (1.5 недели)
19. **[blocks]** section, columns (контейнеры) — ✅
20. **[blocks]** button, link, slider, table, iframe, html — ✅
21. **[blocks]** WYSIWYG-блок (TipTap) — ✅ (`shared/ui/RichTextEditor.tsx`, StarterKit, DOMPurify в renderer для `text` и `html`)
22. **[backend]** Модели `Form`, `Submission`, CRUD форм — ✅ (Create/Update на `FormFullDto`, валидация: ключи полей уникальны, типы из whitelist, select ≥ 2 вариантов)
23. **[blocks]** Блок `feedback` + `FeedbackRenderer` — ✅
24. **[backend]** Публичный `submit` со всей защитой — ✅ (honeypot, время ответа, rate limit, санитизация, Telegram)
25. **[frontend]** Страница редактирования формы — ✅ (`FormEditor.tsx`: вкладки Общее/Поля/Уведомления/Анти-спам, up/down полей, автоключ)
26. **[frontend]** Таблица заявок + фильтры + CSV — ✅ (`SubmissionsTable.tsx`: пагинация 50, фильтр по форме/статусу, динамические колонки, статус/заметка inline, CSV)
27. **[backend]** Telegram-нотификации — ✅

### Спринт 6: Безопасность и публикация (1 неделя)
28. **[backend]** Санитизация HTML, whitelist iframe, rate limiting
29. **[editor]** Publish + публичный рендер
30. **[infra]** CI (GitHub Actions). Nginx убрали: SPA + `/api` раздаёт единый контейнер из `wwwroot`

### Спринт 7: Полировка (0.5 недели)
31. **[frontend]** SEO-поля
32. **[qa]** Тесты безопасности + ручное тестирование
33. **[infra]** Бэкапы, процедура reset-admin

**Итого: ~6-7 недель для команды из 1-2 человек + агенты.**

---

## 9. Переменные окружения

Конфигурация backend построена по гайдам Microsoft: **секции-bind в `IOptions<T>`**.
Источники в порядке приоритета: `appsettings.json` → `appsettings.{Environment}.json` → env-переменные → user-secrets (`Development`).
Соответствие секций и env-переменных — иерархические ключи с `__` (например `Mongo__ConnectionString`).

**Backend (`.env`):**
```
Mongo__ConnectionString=mongodb://mongo:27017   # имя БД можно опустить — берётся из MongoUrl.Parse
Mongo__DatabaseName=landing                     # опционально, переопределяет имя из connection string
Session__TtlDays=7
AdminSeed__LoginSeed=                           # опционально
AdminSeed__PasswordSeed=                        # опционально
Security__AllowUnsafeHtml=false                     # разрешить произвольный HTML/CSS/JS в html-блоках
Media__MaxSizeMb=10
Media__AllowedMime=image/png,image/jpeg,image/webp,image/gif,application/pdf,video/mp4
Telegram__BotToken=                             # опционально
```

Опции валидируются при старте (`ValidateOnStart`) и живут в `LandingBuilder.Core/Settings`.

**Frontend (`.env`):**
```
VITE_API_URL=/api
```

---

## 10. Правила для агентов и джунов

### 10.1. Перед началом любой задачи
1. Прочитать раздел документа, на который ссылается задача
2. Проверить, что изменение не нарушает §2.3 Принципы
3. Если задача требует нового типа блока — сначала PR в `shared/blocks/`, потом использование

### 10.2. Definition of Done для PR
- [ ] Код компилируется, `dotnet build` / `npm run build` без ошибок
- [ ] Нет `any` в TS (кроме явно помеченных)
- [ ] Есть минимальный тест (xUnit / vitest)
- [ ] Если PR трогает `submit` формы — тест на honeypot и rate limit
- [ ] Если PR трогает медиа — тест на лимит размера и неверный MIME
- [ ] Обновлён этот документ, если изменился контракт
- [ ] Скриншот/видео для UI-изменений

### 10.3. Что НЕ делать без согласования
- Добавлять новые npm/NuGet-зависимости
- Менять схему `Block` или формат `Page` в Mongo
- Трогать `BlockRenderer.tsx` (общий для редактора и публички)
- Ослаблять санитизацию HTML «временно»

### 10.4. Anti-patterns (явные запреты)
- ❌ Хранить HTML, сгенерированный редактором, как финальный вид страницы
- ❌ Смешивать `draft` и `published` без флага `status`
- ❌ Писать в БД из React напрямую (только через API)
- ❌ Использовать `dangerouslySetInnerHTML` без санитизации
- ❌ Логировать пароли, ключи Data Protection, `TELEGRAM_BOT_TOKEN`
- ❌ Хранить токен/сессию в localStorage
- ❌ Отдавать файлы из GridFS по имени — только по `_id`
- ❌ Читать весь файл в память перед стримингом
- ❌ Отправлять в Telegram `meta.ip` / `userAgent`
- ❌ Падать с ошибкой при недоступности Telegram — заявка должна сохраниться

---

## 11. Открытые вопросы

1. **Мультиадминность:** нужна ли возможность создавать других админов? *Рекомендация: на MVP — нет, только суперадмин. Интерфейс — в v2.*
2. **Версионирование форм:** что с submissions при изменении схемы? *Рекомендация: `data` как есть, при рендере таблицы показывать актуальные поля; удалённые — по флагу «показать устаревшие».*
3. **Хранение медиа:** GridFS проще в бэкапе, но медленнее на больших файлах. *Для MVP — GridFS, порог 10 МБ это позволяет.*
4. **Telegram:** только исходящие `sendMessage`. Вебхуки (бот отвечает на команды) — в v2.
5. **Капча для форм:** пока honeypot + rate limit. *Реальная капча — в v2, если спам станет проблемой.*

---

**Конец документа v2.0.**
Любое изменение контракта (API, схема Block, реестр типов, коллекции) — через PR в этот файл с описанием причины.
