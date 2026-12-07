# FocusBoard

To-Do менеджер с Pomodoro таймером: **ASP.NET Core (.NET 10) + Vue 3**, MS SQL Server, Redis, JWT-авторизация, изоляция данных по пользователю.

## Быстрый старт

Нужен только [Docker Desktop](https://www.docker.com/products/docker-desktop/) (≥ 4 ГБ RAM для MS SQL).

```bash
git clone <repo-url> FocusBoard
cd FocusBoard
cp .env.example .env        # Windows: Copy-Item .env.example .env
docker compose up -d --build
```

Открыть **http://localhost:8080** → «Зарегистрироваться» → создать проект → задачу → запустить фокус.

Первый запуск занимает 2–5 минут (скачивается образ MS SQL ~1.6 ГБ), миграции БД применяются автоматически. Проверка готовности: `docker compose ps` — все четыре сервиса `(healthy)`.

### Порты

| Порт | Что |
|---|---|
| `8080` (`FRONTEND_PORT`) | UI в nginx: статика + прокси `/api` |
| `5131` | API (для отладки) |
| `1433` / `6379` | MS SQL / Redis (для локального `dotnet run` и SSMS) |

Если `8080` занят — укажите в `.env` другой, например `FRONTEND_PORT=8081`.

Порты БД, Redis и API опубликованы на всех интерфейсах, иначе `localhost` (в .NET резолвится в `::1`) не подключится к контейнеру. На сервере закройте их фаерволом.

### Обновление и остановка

```bash
docker compose up -d --build   # после git pull
docker compose down            # остановить (данные сохраняются)
docker compose down -v         # ⚠️ вместе с томами: БД будет создана с нуля
```

## Переменные `.env`

| Переменная | Обязательна | Значение |
|---|---|---|
| `MSSQL_SA_PASSWORD` | да | пароль `sa`, минимум 8 символов со спецсимволами |
| `JWT_SECRET` | да | секрет подписи JWT, минимум 32 символа |
| `FRONTEND_PORT` | нет | порт UI, по умолчанию `8080` |

Без обязательных переменных `docker compose` остановится с сообщением `... is required in .env`. Перед выкладкой на сервер замените плейсхолдеры из `.env.example` — HTTPS добавляется внешним прокси (см. [DOCKER.md](./DOCKER.md)).

## Разработка без Docker

```bash
docker compose up -d mssql redis     # только инфраструктура

cd FocusBoard.Server                 # backend: http://localhost:5130/swagger
dotnet user-secrets set "Jwt:Secret" "<секрет 32+ символа>"
dotnet user-secrets set "ConnectionStrings:DataBase" "Server=localhost,1433;Database=focusboarddb;User Id=sa;Password=<пароль>;TrustServerCertificate=True"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
dotnet run

cd focusboard.client                 # фронтенд: http://localhost:5173
npm install && npm run dev           # /api проксируется на :5130
```

## Тесты и CI

```bash
dotnet test                    # 229 тестов сервера
cd focusboard.client && npm run build   # type-check + vite build
```

[.github/workflows/ci.yml](./.github/workflows/ci.yml) прогоняет это на каждый push и PR.

## Стек

- **Backend**: ASP.NET Core Minimal API, Vertical Slice, EF Core + миграции, JWT + BCrypt, HybridCache (memory + Redis), FluentValidation, RateLimiter, Swagger
- **Frontend**: Vue 3, Vite, TypeScript, Pinia, Vue Router (guard + страница 404), Axios, ECharts
- **Инфраструктура**: Docker Compose (mssql, redis, api, nginx), GitHub Actions
- **Тесты**: xUnit, SQLite in-memory, FluentValidation.TestHelper

## Структура

```
FocusBoard.Server/         API: Domain, Data, Migrations, Features, Extensions, Dockerfile
FocusBoard.Server.Tests/   xUnit-тесты (зеркалят Features + Isolation)
focusboard.client/         Vue: src/{api,stores,views,components,router,types}, Dockerfile, nginx.conf
docker-compose.yaml        четыре сервиса
DOCKER.md                  инфраструктура и troubleshooting
```

## Roadmap

- [ ] Уведомления браузера о конце сессии
- [ ] PWA-манифест
- [ ] Экспорт статистики в CSV
- [ ] Drag-and-drop задач
- [ ] Refresh-токены

## Лицензия

MIT
