# FocusBoard

To-Do менеджер с Pomodoro таймером. Пет-проект для изучения **ASP.NET Core + Vue 3** с JWT-авторизацией, изоляцией данных по пользователю и многоуровневым кэшированием.

## Стек

**Backend**
- ASP.NET Core (.NET 10), Minimal API
- Vertical Slice Architecture
- MS SQL Server 2022 + EF Core (CodeFirst + миграции)
- **JWT** (HMAC-SHA256) + BCrypt для паролей
- HybridCache (L1 in-memory + L2 Redis)
- FluentValidation, RateLimiter, ProblemDetails
- Swagger (Swashbuckle)

**Frontend**
- Vue 3 + Vite + TypeScript
- Pinia, Vue Router (с navigation guard)
- Axios (интерцепторы: Bearer + 401 → /login + retry)
- ECharts (статистика)

**Тесты**
- xUnit + SQLite in-memory
- FluentValidation.TestHelper
- HybridCacheSpy

## Возможности

- ✅ **Регистрация и вход** — JWT-токен в `localStorage`, авто-логаут при 401
- ✅ **Изоляция данных** — каждый пользователь видит только свои проекты, задачи, теги, настройки, сессии
- ✅ **CRUD проектов и задач** — с приоритетом, оценкой в минутах, тегами, статусом
- ✅ **Теги** — глобальные (все проекты) и проектные (1–N проектов); уникальность имени в рамках пользователя
- ✅ **Pomodoro-сессии** — с паузой, skip, heartbeat, авто-стартом, длинным перерывом через N фокусов
- ✅ **Heartbeat** — защита от «накрутки» времени при закрытой вкладке (stale-close через 2 мин)
- ✅ **Статистика** — неделя/месяц/год, стековые столбики по проектам, DayStreak, DaysAccessed, часы фокуса
- ✅ **Настройки** — длительности, автостарт, начало недели, показ кота
- ✅ **Кот в навбаре** — реагирует на состояние сессии (идёт с помидором, пьёт кофе, спит под пальмой)

## Структура решения

```
FocusBoard/
├── FocusBoard.Server/              # ASP.NET Core API
│   ├── Domain/                     # Сущности (User, Project, TaskItem, Tag, PomodoroSession, UserSettings)
│   ├── Data/                       # AppDbContext + IEntityTypeConfiguration
│   ├── Migrations/                 # CodeFirst-миграции
│   ├── Common/                     # CacheKeys, JwtOptions, ICurrentUser, JwtTokenService
│   ├── Extensions/                 # Program.cs разбит на extension-файлы
│   │   ├── InfrastructureExtensions.cs   (БД, Redis, HybridCache, JWT-сервисы)
│   │   ├── AuthExtensions.cs             (JWT-authentication)
│   │   ├── ApiExtensions.cs              (Swagger, CORS, ProblemDetails, RateLimiter)
│   │   ├── FeatureExtensions.cs          (валидаторы + хендлеры)
│   │   └── PipelineExtensions.cs         (middleware + endpoints)
│   └── Features/                   # Вертикальные слайсы
│       ├── Auth/                   # Register, Login
│       ├── Projects/               # Create, Get, Update, Delete
│       ├── Tasks/                  # Create, Get, Update, Delete
│       ├── Tags/                   # Create, Get, Update, Delete
│       ├── Sessions/               # Start, Complete, Interrupt, Skip, Pause, Resume, GetActive, Heartbeat
│       ├── Settings/               # Get, Update
│       └── Stats/                  # Get
│
├── FocusBoard.Server.Tests/        # xUnit-тесты
│   ├── Infrastructure/             # TestDatabase, HybridCacheSpy
│   └── Features/                   # Зеркалит Features/ + Isolation
│
├── focusboard.client/              # Vue 3 + Vite
│   └── src/
│       ├── api/                    # client.ts (axios), auth, projects, tasks, tags, sessions, settings, stats
│       ├── stores/                 # Pinia: auth, projects, tasks, tags, sessions, settings, stats
│       ├── views/                  # Login, Register, Tasks, Projects, Tags, Stats, Settings
│       ├── components/             # AppNav, MiniTimer, MiniCat, TaskForm, TaskItem, TagChip, TagSelector, ProjectForm, SettingsForm, PomodoroTimer
│       ├── router/                 # Router + navigation guard
│       └── types/                  # TypeScript-типы (DTO)
│
├── docker-compose.yaml             # MS SQL + Redis + API
├── DOCKER.md                       # Документация по инфраструктуре
└── README.md                       # Этот файл
```

## Быстрый старт

### 1. Требования

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) и npm
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 2. Клонирование

```bash
git clone <repo-url>
cd FocusBoard
```

### 3. Запуск инфраструктуры

```bash
cp .env.example .env        # укажите пароль SA и секрет JWT
docker compose up -d        # запускать из корня репозитория
docker compose ps           # все три контейнера должны быть healthy
```

Подробнее — в [DOCKER.md](./DOCKER.md).

### 4. Настройка секретов (User Secrets)

```bash
cd FocusBoard.Server
dotnet user-secrets set "Jwt:Secret" "OCHEN_DLINNYY_SEKRET_MINIMUM_32_SIMVOLA_DLYA_HMACSHA256"
dotnet user-secrets set "ConnectionStrings:DataBase" "Server=localhost,1433;Database=focusboarddb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
```

> **Почему User Secrets**: секреты не попадают в git. `Jwt:Secret` — минимум 32 символа (256 бит для HMAC-SHA256).

### 5. Миграции и запуск backend

```bash
cd FocusBoard.Server
dotnet ef database update
dotnet run
```

- API: `http://localhost:5130`
- Swagger: `http://localhost:5130/swagger`

### 6. Запуск frontend

```bash
cd focusboard.client
npm install
npm run dev
```

- UI: `http://localhost:5173`

### 7. Тесты

```bash
cd D:\FocusBoard
dotnet test
```

## Первый вход

1. Открыть `http://localhost:5173` → редирект на `/login`.
2. Нажать «Зарегистрироваться» → ввести email и пароль (минимум 8 символов).
3. После регистрации — авто-вход, редирект на `/tasks`.
4. Создать проект → задачу → запустить фокус.

Данные **изолированы по пользователю**: зарегистрируйте второго пользователя — он увидит пустое приложение.

## Конвенции проекта

### Backend

- **Vertical Slice Architecture**: код по фиче (use case), а не по слоям.
  - Слайс = папка `Features/{Feature}/{UseCase}/` с `Request`, `Validator`, `Handler`, `Endpoint`, `Dto`.
- **DTO принадлежит слайсу**: каждый слайс имеет свою копию `TaskItemDto`, `ProjectDto` и т.д.
  - `Features/Tasks/GetTasks/TaskItemDto.cs`
  - `Features/Tasks/CreateTask/TaskItemDto.cs`
  - `Features/Tasks/UpdateTask/TaskItemDto.cs`
  - Структуры совпадают, но типы **разные** — это позволяет менять их независимо.
- **`Request` / `Dto`**:
  - `Request` — вход операции (write-слайсы)
  - `Dto` — проекция сущности (read-слайсы и ответы write-слайсов)
- **`TaskItemStatus`** (не `TaskStatus`) — чтобы не конфликтовать с `System.Threading.Tasks.TaskStatus`.
- **`TaskItemPriority`** (не `TaskPriority`) — по той же причине.

### Авторизация

- Все эндпоинты, кроме `/api/auth/register` и `/api/auth/login`, требуют `.RequireAuthorization()`.
- Хендлеры принимают `int userId` **первым параметром** и фильтруют **все** запросы по нему.
- `FindAsync` **не используется** для защищённых сущностей — только `FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId)`.

### Кэш

- **Каждый ключ содержит `userId`**:
  - `projects:user=1:all`
  - `tasks:user=1:project=2:status=any`
  - `settings:user=1`
- Инвалидация: `RemoveAsync` в write-слайсах, `RemoveByTagAsync` для групповой инвалидации (stats).
- TTL: 5 минут абсолютный, 1 минута локальный (L1).

### Enum и datetime

- **`DateTimeOffset`** везде (не `DateTime`) — чтобы JS-клиент корректно парсил с `Z` и не сдвигал на часовой пояс.
- Enum как строки (`JsonStringEnumConverter`, `HasConversion<string>()`).

## Тестовые сценарии

```powershell
# Все тесты
dotnet test

# Только тесты авторизации
dotnet test --filter "FullyQualifiedName~Auth"

# Только тесты изоляции данных
dotnet test --filter "FullyQualifiedName~Isolation"
```

**Покрыто**:
- ✅ Валидаторы (все правила, диапазоны, форматы)
- ✅ Хендлеры (happy path + edge cases)
- ✅ Изоляция (пользователь А не видит/не меняет/не удаляет данные Б)
- ✅ Кэш per-user (создание у А не инвалидирует кэш Б)
- ✅ Стейт-машина Pomodoro (start → pause → resume → complete/interrupt/skip)
- ✅ Heartbeat и stale-close
- ✅ Инвалидация кэшей при мутациях

## Полезные ссылки

- [DOCKER.md](./DOCKER.md) — запуск контейнеров, миграции, troubleshooting
- [Swagger](http://localhost:5130/swagger) — интерактивная документация API

## Roadmap

- [ ] Уведомления браузера о конце сессии (Notification API + звук)
- [ ] PWA-манифест для установки на рабочий стол
- [ ] Экспорт статистики в CSV
- [ ] Drag-and-drop задач для изменения порядка
- [ ] Refresh-токены (сейчас JWT живёт 7 дней)
- [ ] Авто-переход `Todo → InProgress` при старте фокуса

## Лицензия

MIT