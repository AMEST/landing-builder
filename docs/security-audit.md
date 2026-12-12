# Аудит безопасности API (landing-constructor)

Дата: 2026-11-11
Область: бэкенд (`LandingBuilder.Api/Core/Data/Shared`), конфигурация
(`appsettings.json`, `docker-compose.yml`, `Dockerfile`), серверный рендеринг SPA.
Метод: статический разбор кода.

Находки отсортированы по убыванию критичности.

---

## 🔴 HIGH

### 1. Доверие произвольным `X-Forwarded-*` → обход rate-limit и брутфорс
`backend/LandingBuilder.Api/Program.cs:52-59`

```csharp
forwardedHeadersOptions.KnownNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);
```

Очистка `KnownProxies/KnownNetworks` заставляет приложение принимать заголовки
`X-Forwarded-For / Proto / Host` **от любого клиента**. При этом в `docker-compose.yml`
сервис `web` публикуется напрямую (`ports: 8080:8080`), без nginx/прокси. Последствия:

- `RemoteIpAddress` становится управляемым злоумышленником, а он — ключ лимитера:
  `login:{ClientIp()}` (`AuthController.cs:31`) и `submit:{ip}` (`FormsAppService.cs:125`).
  Меняя `X-Forwarded-For` на каждый запрос, атакующий получает неограниченные попытки
  входа (лимит 5/15 мин) и неограниченный спам через публичные формы (3/10 мин)
  с записью в БД.
- `X-Forwarded-Proto: https` управляет `CookieSecurePolicy.SameAsRequest`.

**Рекомендация:** либо убрать `UseForwardedHeaders` (если прокси нет), либо задать
`KnownProxies`/`KnownNetworks` адресом реального прокси/сети, а не очищать их;
плюс вынести rate-limit ключ из одного лишь IP (например, IP+login).

**Статус:** частично закрыто — добавлена настройка `Security:TrustedProxies`
(IP или CIDR через запятую, `Program.cs`), которая заполняет `KnownProxies`/`KnownIPNetworks`.
Пустое значение сохраняет прежнее поведение (доверие всем заголовкам); в проде
следует задать реальные адреса прокси/подсети. Вынос ключа rate-limit из одного IP — отдельная задача.

---

## 🟠 MEDIUM

### 2. Cookie сессии не принудительно Secure, нет HSTS/редиректа на HTTPS
`ServiceCollectionExtensions.cs:53-56`, `appsettings.json` (`Session.Secure=false`),
`docker-compose.yml` (переменная `Session__Secure` не задана).

`CookieSecurePolicy.SameAsRequest` означает, что при работе по HTTP cookie `lb_session`
уходит в открытом виде. В `Program.cs` нет `UseHttpsRedirection()`/`UseHsts()`.

**Рекомендация:** в проде `Session__Secure=true` + `UseHsts()`/`UseHttpsRedirection()`
на периметре.

### 3. Тайминговая утечка → перечисление логинов
`AuthService.cs:28-34`

```csharp
var user = await _userRepository.GetByLoginAsync(login);
if (user is null || !user.IsActive) return null;   // выход ДО scrypt
if (!_encoder.Compare(password, user.PasswordHash)) return null;
```

Комментарий в `AuthController.cs:37` обещает «одинаковый ответ и время», но при
несуществующем логине scrypt-сравнение не выполняется → ответ заметно быстрее.
Это позволяет отличать существующие логины от несуществующих.

**Рекомендация:** при `user is null` выполнять фиктивное сравнение с заранее
сгенерированным hash.

### 4. Нет серверного верхнего лимита длины значений полей формы
`FormsAppService.cs:186-251` — `MaxLength` проверяется только если он задан в конфиге
поля; иначе значение сохраняется целиком. При отключённом лимите запроса (Kestrel
default 30 МБ) и обходе rate-limit (см. п.1) возможна заливка больших объёмов данных.

**Рекомендация:** жёсткий серверный cap на длину значения (например, 5–10 КБ) и
общий размер `SubmitAsync`-тела (`[RequestSizeLimit]`).

### 5. Нет антифорджери-токенов и security-заголовков
`Program.cs` / `AddControllers()` — нет `AddAntiforgery`/`[ValidateAntiForgeryToken]`.
Частично компенсируется `SameSite=Lax` (POST/PUT/DELETE кросс-сайтно cookie не
отправят), но защиты «в глубину» нет. Также отсутствуют `X-Frame-Options`/`CSP`/
`Referrer-Policy` — админ-SPA можно встроить в iframe (кликджекинг); `nosniff`
выставлен только в `MediaController.cs:42`.

---

## 🟡 LOW / INFO

### 6. Публичная выдача медиа без контроля владельца
`MediaController.cs:34-44` (`/api/media/{id}` без `[Authorize]`). Осознанно (публичные
ассеты), но любой, кто знает ObjectId, скачает файл; MIME берётся из метаданных GridFS,
но предварительно валидируется по allowlist (`MediaAppService.cs:35`) — поэтому XSS
через загрузку SVG/HTML невозможен при текущем `AllowedMime`.

### 7. Фича `AllowUnsafeHtml`
`SecurityOptions.AllowUnsafeHtml` (по умолчанию `false`) отключает DOMPurify
(`blocks/html/Renderer.tsx:13`) и исполняет произвольный JS на всех страницах сайта.
Это админ-настройка, но её включение = сознательный stored-XSS по всему домену;
стоит ограничить/задокументировать.

### 8. Слабая парольная политика
Только длина ≥ 8 (`AuthService.cs:44`), без сложности и проверки утечек.

### 9. Host header в мета-тегах
`SpaFallbackExtensions.cs:82-104` подставляет `Request.Host` в `og:url`/canonical
(значения HTML-энкодятся, кэш не рендер-зависимый — риск низкий). `AllowedHosts: "*"`.

### 10. Fire-and-forget уведомление
`FormsAppService.cs:177` `_ = Task.Run(...)` (не наблюдаются исключения — надёжность,
не безопасность).

### 11. Mongo без аутентификации
`docker-compose.yml` (нет root-пользователя). В дефолтном профиле порт Mongo не
публикуется и `web` ходит по localhost:27017, но при включении `network_mode: host`
(закомментировано) БД окажется доступна без пароля.

---

## ✅ Что сделано корректно

- Scrypt для паролей; cookie `HttpOnly` + `SameSite=Lax`; ключи DataProtection в Mongo.
- Валидация slug/домена/дерева блоков; allowlist MIME; лимиты размера файлов и бэкапа.
- SSR-мета HTML-энкодится; защита от CSV-injection (`CsvFormat.Escape`); DOMPurify на фронте.
- `GlobalExceptionHandler` не отдаёт внутренние детали; `BackupController`,
  `PagesController`, `SubmissionsController` и т.д. — под `[Authorize]`; `preview` защищён.
- Секретов в репозитории нет (`appsettings.json` с пустыми seed-полями, `.env*` в `.gitignore`).

---

## Приоритетный план

1. Починить trust `ForwardedHeaders` (п.1) — единственная HIGH.
2. Форсировать `Secure` cookie + HTTPS/HSTS (п.2).
3. Устранить тайминг-утечку (п.3) и добавить серверный лимит на данные формы (п.4).
4. Добавить базовые security-заголовки и антифорджери (п.5).

## Саморевью ветки user-management — 17 ноября 2026

Пункты выше относятся к исходному аудиту и остаются отдельными задачами. В этом ревью проверены текущие изменения ролевой модели, административного API, сессий, миграции пользователей, первоначального создания admin, локализации ошибок, frontend и конфигурации контейнеров.

Проверены явные policies всех закрытых endpoints и application-проверки прав до обращения к данным, минимальные справочники для editor/manager, отсутствие секретных полей в DTO, атомарные изменения с revision/securityVersion, защита исходного admin и отсутствие каскадного удаления содержимого. После исправлений блокирующих дефектов в добавляемом функционале не найдено.

Исправления по результатам ревью:

- После удаления последнего пользователя на странице список переходит на существующую страницу. Добавлен компонентный тест для этого сценария.
- Compose и обе версии README используют одну схему сети с DNS имени `mongo`; устранены устаревшие команды с фиксированными именами контейнеров и host-сетью.
- Compose передаёт начальные credentials из окружения, ждёт готовность MongoDB и задаёт MIME allowlist индексированными параметрами массива .NET Configuration.

Подтверждённые проверки:

- 442 backend unit теста, 22 интеграционных теста с настоящей MongoDB и 12 frontend unit/компонентных тестов прошли.
- Backend, TypeScript/Vite и актуальный контейнерный образ собираются. `docker compose config --quiet` проходит.
- Изолированный Compose-проект прошёл HTTP/curl-проверки: health, вход с заданным паролем, создание пользователей, ролевые запреты, защита исходного admin и отзыв сессии после смены роли.
- Пересоздание `web` сохраняет пользователей и действующие сессии. На отдельной пустой БД сгенерированные credentials позволяют войти, баннер появляется один раз и не повторяется при следующем запуске.
- Временные контейнеры, сеть и том удалены. Рабочая БД не использовалась. Puppeteer исключён по решению пользователя.

Ограничения и существующие зависимости:

- Podman в проверочном окружении отсутствует; прямой запуск под Podman не проверен. Конфигурация использует стандартный Compose и рассчитана на Podman 4+ с совместимым Compose provider.
- `npm audit --package-lock-only` от 16 ноября сообщил 12 уязвимостей: 6 moderate, 3 high, 3 critical. У всех затронутых пакетов версии совпадают с `HEAD`, включая DOMPurify, Vite/Vitest, React Router и Zod. Новые тестовые зависимости эти предупреждения не добавили. Обновление исходного набора зависимостей требует отдельной работы и не выполнено в этой ветке.
- В текущем Drone pipeline запускаются backend unit тесты. Интеграционный проект и frontend тесты проверены локально; настройка их обязательного запуска в CI остаётся отдельной задачей.
