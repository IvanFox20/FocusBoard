# 🐳 Docker: инфраструктура FocusBoard

Документ описывает локальную инфраструктуру проекта: **MS SQL Server 2022** и **Redis 7**, запускаемые через Docker Compose.

## Содержание

- [Что запускается](#что-запускается)
- [Требования](#требования)
- [Структура файлов](#структура-файлов)
- [Первый запуск](#первый-запуск)
- [Ежедневные команды](#ежедневные-команды)
- [Подключение к сервисам](#подключение-к-сервисам)
- [Строки подключения для приложения](#строки-подключения-для-приложения)
- [Работа с томами и данными](#работа-с-томами-и-данными)
- [Перенос данных из старого контейнера](#перенос-данных-из-старого-контейнера)
- [Git Bash на Windows: MSYS_NO_PATHCONV](#git-bash-на-windows-msys_no_pathconv)
- [Troubleshooting](#troubleshooting)
- [Полезные ссылки](#полезные-ссылки)
- [Чек-лист первого запуска](#чек-лист-первого-запуска)

---

## Что запускается

| Сервис | Образ | Порт (host) | Назначение |
|---|---|---|---|
| `mssql` | `mcr.microsoft.com/mssql/server:2022-latest` | `1433` | База данных FocusBoard |
| `redis` | `redis:7-alpine` | `6379` | L2-кэш для `HybridCache` |
| `api` | собирается из `FocusBoard.Server/Dockerfile` | `5131` | ASP.NET Core API (`/health`, `/api/*`) |

Все три контейнера работают в общей bridge-сети `focusboard-net` и видят друг друга по именам сервисов (`mssql`, `redis`). Приложение на хосте подключается через опубликованные порты на `localhost`.

> **Два разных `5130` и `5131`.** Локальный `dotnet run` слушает `5130` — на него смотрит прокси Vite (`vite.config.ts`), поэтому разработка идёт через `http://localhost:5130`. Контейнер опубликован на `5131`, чтобы не отбирать порт у студии: их можно держать запущенными одновременно.

### Зачем `healthcheck`

`healthcheck` — это не только проверка «при старте». Docker запускает команду каждые `interval` секунд всё время жизни контейнера и держит статус `healthy` / `unhealthy`:

- **упорядочивание запуска** — `depends_on: condition: service_healthy` у `api` ждёт, пока `mssql` и `redis` начнут реально отвечать (MS SQL поднимается 20–60 с, и `docker compose up -d` без этого возвращал бы управление раньше готовности);
- **наблюдаемость** — `docker compose ps` показывает `Up (healthy)`, а не просто «процесс жив»;
- **диагностика** — `docker compose ps` с `unhealthy` сразу показывает, что контейнер работает, но не отвечает (частый случай: упавшая БД или занятый порт).

Важно: Docker сам **не перезапускает** контейнер по `unhealthy` — `restart: unless-stopped` реагирует только на остановку процесса. Статус читают люди, скрипты и `depends_on`. Поэтому healthcheck полезно держать включённым всегда, а не только для БД.

---

## Требования

- **Docker Desktop** для Windows (или Docker Engine + Compose plugin на Linux/macOS)
- **≥ 4 GB RAM**, доступной Docker (MS SQL требует ≥ 2 GB)
- **≥ 5 GB свободного места** на диске (образы + тома)
- **Git Bash** (опционально, но команды в этом документе написаны под него)

Проверить, что Docker работает:

```bash
docker version
docker compose version
```

---

## Структура файлов

```
FocusBoard/
├── docker-compose.yaml     # описание сервисов
├── .env                    # секреты (пароль SA) — НЕ коммитится в git
├── .env.example            # шаблон переменных (коммитится)
├── .gitignore              # должен содержать .env
└── DOCKER.md               # этот файл
```

### `.env`

Создайте файл `.env` в корне (рядом с `docker-compose.yaml`):

```env
MSSQL_SA_PASSWORD=YourStrong!Passw0rd
JWT_SECRET=OCHEN_DLINNYY_SEKRET_MINIMUM_32_SIMVOLA_DLYA_HMACSHA256
```

> **Требования к паролю MS SQL**: минимум 8 символов, заглавные и строчные буквы, цифры, специальные символы. Иначе контейнер упадёт при старте.

> **`JWT_SECRET` обязателен**: минимум 32 символа. При более коротком или пустом секрете API падает на старте с `Jwt:Secret должен быть не короче 32 символов` (см. `Extensions/AuthExtensions.cs`). Значение должно совпадать с `FocusBoard.Server/.env`, чтобы токены, выданные локальным `dotnet run`, принимались и в контейнере.

Оба ключа читаются при `docker compose up`: `MSSQL_SA_PASSWORD` — в строке подключения к БД, `JWT_SECRET` — в `Jwt__Secret`. Если переменной нет, compose остановится с сообщением `... is required in .env`, а не создаст контейнер с пустым секретом.

**Обязательно** добавьте `.env` в `.gitignore`:

```gitignore
.env
.env.*
!.env.example
```

И создайте `.env.example` (коммитится) — шаблон без секретов:

```env
MSSQL_SA_PASSWORD=ChangeMe!123
JWT_SECRET=ChangeMeMinimum32CharactersLongSecret
```

### `docker-compose.yaml`

Полный и актуальный файл — [`docker-compose.yaml`](docker-compose.yaml). Дублировать его в документации смысла нет, ниже — только то, что легко сломать при ручной правке.

- **Отступы.** Ключи сервиса идут с отступом 4 пробела, вложенные — 6 и 8. Compose не прощает, например, `networks:` с 3 пробелами: файл перестаёт парситься целиком, и `docker compose ps` показывает пустоту — со стороны выглядит как «контейнера `api` нет», хотя его просто не прочитали.
- **Один файл, в корне.** `docker-compose.yaml` лежит только в папке `D:\FocusBoard`, все команды запускаются оттуда. Контекст сборки `context: ./FocusBoard.Server` считается от папки самого файла, поэтому из другой папки `docker compose up` соберёт не то или не найдёт Dockerfile.
- **Секреты.** `${MSSQL_SA_PASSWORD}` и `${JWT_SECRET}` подставляются из `.env` рядом с файлом. Запись `${VAR:?сообщение}` валит запуск с понятным сообщением, если переменной нет, вместо контейнера с пустым паролем или секретом.
- **`$$` внутри команд.** Compose подставляет `${VAR}` и `$VAR` сам, поэтому переменные шелла удваиваются: `$${MSSQL_SA_PASSWORD}` в healthcheck MS SQL, `$$s` в healthcheck API.
- **healthcheck для `api`.** В образе `mcr.microsoft.com/dotnet/aspnet` нет ни `curl`, ни `wget` — только `bash`, поэтому проверка идёт через `/dev/tcp`. Swagger в Production отключён (`Extensions/PipelineExtensions.cs`), так что дёргать `/swagger/v1/swagger.json` бессмысленно: проверяется `/health`.

**Пояснения:**

| Элемент | Зачем |
|---|---|
| `name: focusboard` | Фиксирует имя проекта — тома и сеть будут с префиксом `focusboard_` |
| `container_name` | Явное имя контейнера (иначе Compose сгенерирует `<project>-<service>-<n>`) |
| `healthcheck` | Проверяет, что сервис готов. Без него `docker compose up` вернёт управление раньше, чем MS SQL начнёт принимать подключения |
| `restart: unless-stopped` | Автозапуск после перезагрузки Docker, если контейнер не остановлен вручную |
| `volumes: mssql-data:/var/opt/mssql` | Данные MS SQL сохраняются в именованном томе и переживают `down` |
| `command: redis-server --appendonly yes` | Включает AOF-персистентность Redis (данные сохраняются на диск) |

---

## Первый запуск

### 1. Создать `.env`

```bash
cp .env.example .env
# отредактировать .env, задать реальный пароль
```

### 2. Запустить контейнеры

```bash
docker compose up -d
```

Флаг `-d` (detached) — контейнеры работают в фоне, терминал свободен.

### 3. Дождаться `healthy`

```bash
docker compose ps
```

Первый запуск MS SQL занимает 20–60 секунд. Подождите, пока `STATUS` не станет `Up X seconds (healthy)` у обоих контейнеров.

Если MS SQL так и не стал `healthy` — смотрите логи:

```bash
docker compose logs mssql --tail 50
```

### 4. Применить миграции

Когда MS SQL готов, примените миграции EF Core (один раз, или после новых миграций):

```bash
cd FocusBoard.Server
dotnet ef database update
```

Или, если в `Program.cs` есть `db.Database.Migrate()` в `if (IsDevelopment())`, миграции применятся автоматически при старте приложения.

---

## Ежедневные команды

Все команды — **из папки с `docker-compose.yaml`** (`D:\FocusBoard`).

### Запуск

```bash
docker compose up -d          # запустить всё в фоне
docker compose up             # запустить и смотреть логи (Ctrl+C — остановить)
docker compose start          # запустить уже созданные контейнеры (быстрее)
```

### Остановка

```bash
docker compose stop           # остановить контейнеры (данные сохраняются)
docker compose down           # остановить + удалить контейнеры и сеть (тома сохраняются)
docker compose down -v        # ⚠️ остановить + удалить контейнеры, сеть И ТОМА (данные пропадут)
```

### Проверка

```bash
docker compose ps             # статус сервисов
docker compose logs mssql     # логи MS SQL (последние)
docker compose logs -f redis  # логи Redis в реальном времени
docker compose top            # процессы внутри контейнеров
```

### Перезапуск

```bash
docker compose restart mssql  # перезапустить только MS SQL
docker compose restart        # перезапустить всё
```

### Обновление образов

```bash
docker compose pull           # скачать новые версии образов
docker compose up -d          # пересоздать контейнеры с новыми образами
```

> ⚠️ Обновление MS SQL до новой мажорной версии может сломать данные в томе. Для production фиксируйте точный тег (`2022-CU14-ubuntu-22.04`) вместо `latest`.

---

## Подключение к сервисам

### MS SQL Server

| Параметр | Значение |
|---|---|
| Server | `localhost,1433` |
| User | `sa` |
| Password | из `.env` (`MSSQL_SA_PASSWORD`) |
| Database | `focusboarddb` (после `dotnet ef database update`) |
| Encrypt | `True` (или `Trust Server Certificate = True`) |

**SSMS / Azure Data Studio**: «Trust server certificate» — включить.

**Из `sqlcmd` в контейнере:**

```bash
MSYS_NO_PATHCONV=1 docker compose exec mssql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "YourStrong!Passw0rd" -C \
  -Q "SELECT name FROM sys.databases"
```

### Redis

| Параметр | Значение |
|---|---|
| Host | `localhost` |
| Port | `6379` |
| Password | нет (в dev) |

**Из `redis-cli` в контейнере:**

```bash
docker compose exec redis redis-cli ping
# → PONG
```

**Посмотреть все ключи приложения:**

```bash
docker compose exec redis redis-cli KEYS 'FocusBoard:*'
```

Ожидаемые ключи (с `userId` каждого пользователя):

```
FocusBoard:projects:user=1:all
FocusBoard:tasks:user=1:project=1:status=any
FocusBoard:settings:user=1
FocusBoard:sessions:user=1:active
FocusBoard:tags:user=1:all
FocusBoard:stats:user=1:week:tz=180:ws=Monday:2026-12-07
```

> **Префикс `FocusBoard:`** задаётся в `Program.cs` через `options.InstanceName = "FocusBoard:"` в `AddStackExchangeRedisCache`.

---

## Строки подключения для приложения

### Приложение на хосте (`dotnet run`)

**User Secrets** (рекомендуется):

```bash
cd FocusBoard.Server
dotnet user-secrets set "ConnectionStrings:DataBase" "Server=localhost,1433;Database=focusboarddb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
dotnet user-secrets set "Jwt:Secret" "OCHEN_DLINNYY_SEKRET_MINIMUM_32_SIMVOLA_DLYA_HMACSHA256"
```

Проверить:

```bash
dotnet user-secrets list
```

### Приложение в контейнере (на будущее)

Когда упакуете ASP.NET Core в Docker, строки поменяются на **имена сервисов**:

```json
{
  "ConnectionStrings": {
    "DataBase": "Server=mssql,1433;Database=focusboarddb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True",
    "Redis": "redis:6379"
  }
}
```

Внутри `focusboard-net` DNS резолвит `mssql` и `redis` в IP соответствующих контейнеров.

---

## Работа с томами и данными

### Список томов

```bash
docker volume ls
docker volume ls --filter name=focusboard
```

### Информация о томе

```bash
docker volume inspect focusboard_mssql-data
```

Поле `Mountpoint` — путь к данным на хосте (внутри WSL2 на Windows).

### Резервная копия БД

Через SQL-бэкап, а не копирование файлов (файлы `.mdf` в работе консистентно не скопируешь):

```bash
MSYS_NO_PATHCONV=1 docker compose exec mssql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "YourStrong!Passw0rd" -C \
  -Q "BACKUP DATABASE focusboarddb TO DISK = '/var/opt/mssql/backup/focusboarddb.bak' WITH FORMAT"

# Скопировать .bak на хост
MSYS_NO_PATHCONV=1 docker cp focusboard-mssql:/var/opt/mssql/backup/focusboarddb.bak ./backup/
```

### Восстановление

```bash
# Скопировать .bak в контейнер
MSYS_NO_PATHCONV=1 docker cp ./backup/focusboarddb.bak focusboard-mssql:/var/opt/mssql/backup/

# Выполнить RESTORE
MSYS_NO_PATHCONV=1 docker compose exec mssql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "YourStrong!Passw0rd" -C \
  -Q "RESTORE DATABASE focusboarddb FROM DISK = '/var/opt/mssql/backup/focusboarddb.bak' WITH REPLACE"
```

### Полная очистка

```bash
docker compose down -v        # удалить контейнеры, сеть, тома
docker compose up -d          # создать заново (чистые MS SQL и Redis)
cd FocusBoard.Server
dotnet ef database update     # применить миграции
```

⚠️ **`down -v` удаляет данные безвозвратно.** Используйте только если уверены, что БД можно пересоздать с нуля.

---

## Перенос данных из старого контейнера

Если у вас был старый контейнер MS SQL (созданный вручную через `docker run`, без `-v`), данные лежат в **writable layer** этого контейнера. Перенос в новый именованный том:

### 1. Убедиться, что старый контейнер остановлен

```bash
docker ps -a --filter name=<old_container>
docker stop <old_container>
```

### 2. Проверить, где данные

```bash
docker inspect <old_container> --format='{{json .Mounts}}'
```

- Если массив **пустой** `[]` — данные в writable layer (см. шаг 3а).
- Если есть элемент с `"Destination": "/var/opt/mssql"` — данные в томе (см. шаг 3б).

### 3а. Данные в writable layer

```bash
# 1. Скопировать данные из контейнера на хост
mkdir -p /tmp/mssql-migration
MSYS_NO_PATHCONV=1 docker cp <old_container>:/var/opt/mssql/. /tmp/mssql-migration/

# 2. Создать именованный том и временный контейнер с ним
docker volume create focusboard_mssql-data
docker run -d --name tmp-restore -v focusboard_mssql-data:/var/opt/mssql alpine sleep 3600

# 3. Скопировать данные с хоста в том
MSYS_NO_PATHCONV=1 docker cp /tmp/mssql-migration/. tmp-restore:/var/opt/mssql/

# 4. Проверить структуру (должны быть data, log, secrets, backup в корне)
MSYS_NO_PATHCONV=1 docker run --rm -v focusboard_mssql-data:/data alpine ls -la /data

# 5. Исправить права (важно! иначе PAL initialization failed)
MSYS_NO_PATHCONV=1 docker run --rm -v focusboard_mssql-data:/data alpine chown -R 10001:0 /data

# 6. Удалить повреждённый instance_id (пересоздастся при старте)
MSYS_NO_PATHCONV=1 docker run --rm -v focusboard_mssql-data:/data alpine rm -f /data/.system/instance_id

# 7. Удалить временные контейнеры
docker rm -f tmp-restore <old_container>
rm -rf /tmp/mssql-migration

# 8. Запустить compose
docker compose up -d
```

### 3б. Данные в именованном томе

Если старый контейнер использовал именованный том, укажите его в `docker-compose.yaml`:

```yaml
volumes:
  mssql-data:
    external: true
    name: <old_volume_name>
```

---

## Git Bash на Windows: MSYS_NO_PATHCONV

**Проблема**: Git Bash автоматически преобразует Unix-пути (начинающиеся с `/`) в Windows-пути (`C:/Program Files/Git/...`), даже когда они передаются **внутрь контейнера**. Это ломает команды `docker run`, `docker exec`, `docker cp`.

**Пример**:

```bash
docker run --rm alpine ls /data     # ❌ уйдёт в контейнер как C:/Program Files/Git/data
```

**Решение** — префикс `MSYS_NO_PATHCONV=1`:

```bash
MSYS_NO_PATHCONV=1 docker run --rm alpine ls /data     # ✅ уйдёт как /data
```

Или используйте `//` вместо `/` для путей внутри контейнера:

```bash
docker run --rm alpine ls //data     # ✅
```

**Правило**: любая команда Docker, где есть путь `/...` (в `-v`, `docker cp`, `docker exec`, `docker run`), в Git Bash требует `MSYS_NO_PATHCONV=1`.

**Альтернатива**: используйте PowerShell вместо Git Bash — там этой проблемы нет.

---

## Troubleshooting

### Контейнер `mssql` сразу падает

```bash
docker compose logs mssql --tail 100
```

| Ошибка в логах | Причина | Решение |
|---|---|---|
| `Login failed for sa` | Пароль в `.env` не совпадает с тем, что в томе | См. «Смена пароля SA» ниже |
| `Your master database file is owned by root` / `PAL initialization failed. Error: 101` | Файлы в томе принадлежат `root`, а MS SQL запускается от `mssql` (UID 10001) | `chown -R 10001:0` (см. шаг 3а) |
| `The data directory is not compatible with this version` | Версия MS SQL новее, чем писала данные | Использовать тот же тег образа, что раньше |
| `Port is already allocated` | Порт 1433 занят (например, локальным MS SQL) | Остановить локальный MS SQL или изменить порт в `docker-compose.yaml` |
| `ACCEPT_EULA` not set | Нет `ACCEPT_EULA=Y` | Добавить в `environment` |

### `PalInstanceId: Unable to open instance id file for write`

Следствие ошибки прав. Лечится:

```bash
MSYS_NO_PATHCONV=1 docker run --rm -v focusboard_mssql-data:/data alpine chown -R 10001:0 /data
MSYS_NO_PATHCONV=1 docker run --rm -v focusboard_mssql-data:/data alpine rm -f /data/.system/instance_id
docker compose restart mssql
```

### Смена пароля SA

Переменная `MSSQL_SA_PASSWORD` применяется **только при первом создании** БД. Если БД уже есть — `.env` на пароль не влияет.

**Если помните текущий пароль:**

```bash
MSYS_NO_PATHCONV=1 docker compose exec mssql /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "<old_password>" -C \
  -Q "ALTER LOGIN sa WITH PASSWORD='<new_password>'"
```

Затем обновите `.env` и `dotnet user-secrets`.

**Если не помните текущий пароль, данные не критичны:**

```bash
docker compose down -v
docker compose up -d
cd FocusBoard.Server && dotnet ef database update
```

### Redis не отвечает

```bash
docker compose logs redis --tail 50
docker compose exec redis redis-cli ping
```

Если `PONG` — Redis работает. Если контейнер `Exited` — смотрите логи.

### `Exited (255)` при старте

Это общий код ошибки. Всегда смотрите логи:

```bash
docker compose logs <service> --tail 100
```

### Docker не видит контейнеры, созданные ранее

Проверьте Docker context:

```bash
docker context ls
docker context use desktop-linux   # для Docker Desktop на Windows
```

Docker Desktop создаёт свой context (`desktop-linux`), а CLI в Git Bash может использовать `default` (пустой движок).

### `copying between containers is not supported`

`docker cp` не умеет копировать напрямую «контейнер → контейнер». Всегда через хост:

```bash
docker cp <src>:/path/. /tmp/dump/        # контейнер → хост
docker cp /tmp/dump/. <dst>:/path/        # хост → контейнер
rm -rf /tmp/dump/
```

### `ls: C:/Program Files/Git/...: No such file or directory`

Git Bash конвертировал путь. См. раздел [MSYS_NO_PATHCONV](#git-bash-на-windows-msys_no-pathconv).

### Приложение подключается, но данные не сохраняются

Возможные причины:

1. **Мультикаскадные FK**. SQL Server не разрешает `multiple cascade paths` для таблиц с общим родителем (`User`). В проекте настроено: `UserId → Cascade`, `TaskItemId → NoAction`, `TagId → NoAction` (см. `Data/Configurations/`).
2. **Миграции не применены**. Проверьте: `docker exec focusboard-mssql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "..." -C -Q "SELECT * FROM __EFMigrationsHistory"`.
3. **Redis кэширует пустоту**. Если после создания проекта `GET /api/projects` возвращает `[]`, возможно, в Redis закэшировался пустой ответ до создания. Сбросьте:
   ```bash
   docker compose exec redis redis-cli FLUSHDB
   ```

### Свободное место на диске

```bash
docker system df
```

Очистка:

```bash
docker system prune                    # неиспользуемые контейнеры/образы/сети
docker system prune -a                 # + все образы без контейнеров
docker volume prune                    # ⚠️ все неиспользуемые тома
```

---

## Полезные ссылки

- [Docker Compose file reference](https://docs.docker.com/compose/compose-file/)
- [MS SQL Server on Linux — official image](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-docker-container-deployment)
- [MS SQL Server non-root containers](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-docker-container-security#run-as-non-root)
- [Redis official image](https://hub.docker.com/_/redis)
- [Git Bash MSYS_NO_PATHCONV](https://stackoverflow.com/questions/50608301/docker-mounted-volume-with-msys-no-pathconv)
- [Multiple cascade paths in SQL Server](https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/development/multiple-cascade-paths)

---

## Чек-лист первого запуска

- [ ] Docker Desktop запущен (`docker version` отвечает)
- [ ] `.env` создан, `MSSQL_SA_PASSWORD` задан (минимум 8 символов, заглавные + строчные + цифры + спецсимволы)
- [ ] `.env` в `.gitignore`
- [ ] `docker compose up -d` выполнен без ошибок
- [ ] `docker compose ps` — все три сервиса `(healthy)`
- [ ] `dotnet user-secrets set` для `Jwt:Secret`, `ConnectionStrings:DataBase`, `ConnectionStrings:Redis`
- [ ] `dotnet ef database update` — миграции применены
- [ ] `dotnet run` — backend стартует без ошибок
- [ ] `http://localhost:5130/swagger` открывается
- [ ] `npm run dev` — Vite запускается на `5173`
- [ ] `http://localhost:5173` — редирект на `/login`
- [ ] Регистрация нового пользователя → авто-вход → `/tasks`
- [ ] Создание проекта → задачи → запуск фокуса
- [ ] Проверка второго пользователя → пустое приложение (изоляция работает)
- [ ] `docker compose exec redis redis-cli KEYS 'FocusBoard:*'` — ключи с `user={id}`

Если все пункты выполнены — инфраструктура готова к работе.

---

**Последнее обновление**: 2026-12-07
