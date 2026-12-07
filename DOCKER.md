# Docker

Кратко про инфраструктуру FocusBoard. Быстрый старт — в [README.md](./README.md).

## Сервисы

| Сервис | Контейнер | Порт на хосте | Назначение |
|---|---|---|---|
| `frontend` | `focusboard-frontend` | `8080` (`FRONTEND_PORT`) | nginx: статика Vue + прокси `/api` |
| `api` | `focusboard-api` | `5131` | ASP.NET Core (`/health`) |
| `mssql` | `focusboard-mssql` | `1433` | MS SQL Server 2022 |
| `redis` | `focusboard-redis` | `6379` | кэш HybridCache |

```text
:8080 frontend (nginx)
        ├── /        → статика Vue
        └── /api/... → http://api:8080 (DNS внутри focusboard-net)
```

Вход в приложение — только через `frontend`. Порты БД, Redis и API опубликованы для хоста (`dotnet run`, SSMS, отладка); на сервере их стоит закрыть фаерволом.

## Порты и конфигурация

- `.env` в корне (шаблон — `.env.example`): `MSSQL_SA_PASSWORD`, `JWT_SECRET`, `FRONTEND_PORT`.
- Локальный `dotnet run` слушает `5130` (туда смотрит прокси Vite), контейнерный API — `5131`: они не конфликтуют.
- Миграции EF Core применяются при старте `api` (`Database__MigrateOnStart=true`, см. `FocusBoard.Server/Program.cs`). Отдельный `dotnet ef database update` нужен только при запуске API без Docker.

## Команды

```bash
docker compose up -d --build     # собрать и запустить (после git pull тоже)
docker compose ps                # статусы, ждём (healthy) у всех четырёх
docker compose logs -f api       # логи API
docker compose restart api       # перезапуск одного сервиса
docker compose down              # остановить (данные сохраняются)
docker compose down -v           # ⚠️ удалить и тома (БД с нуля)
```

## `healthcheck`

Проверка идёт всё время жизни контейнера, а не только при старте:

- `depends_on: condition: service_healthy` — `api` ждёт готовности `mssql` и `redis`, `frontend` ждёт `api`;
- `docker compose ps` показывает `Up (healthy)`, а не просто «процесс жив».

Docker **не перезапускает** контейнер по `unhealthy` — `restart: unless-stopped` реагирует только на выход процесса, статус читают люди и `depends_on`.

## Тома и бэкап

- `focusboard_mssql-data` — данные MS SQL, `focusboard_redis-data` — Redis (AOF).
- Переживают `docker compose down`, удаляются только `down -v`.

Бэкап — через SQL, не копированием файлов тома:

```bash
docker compose exec mssql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C \
  -Q "BACKUP DATABASE focusboarddb TO DISK = '/var/opt/mssql/backup/focusboarddb.bak' WITH FORMAT"
docker cp focusboard-mssql:/var/opt/mssql/backup/focusboarddb.bak ./backup/
```

## Если что-то не поднялось

| Симптом | Причина и решение |
|---|---|
| `bind: Only one usage of each socket address` | порт занят (на Windows `8080` часто держит Oracle XE) → `FRONTEND_PORT=8081` в `.env` |
| `mssql` не становится `healthy` | смотрите `docker compose logs mssql --tail 50`; чаще всего слабый пароль (`Login failed for sa` — пароль в `.env` не совпал с тем, что в томе) |
| `PAL initialization failed` / `owned by root` | испорченные права в томе: `docker run --rm -v focusboard_mssql-data:/data alpine chown -R 10001:0 /data` |
| `Port is already allocated` | занят `1433`/`6379`/`5131` — остановите локальный MS SQL/Redis или измените порт в compose |
| `frontend` падает на старте | `depends_on` ждёт `healthy` у `api`; проверьте `docker compose logs api` |
| `localhost,1433` не подключается | если порт привязан к `127.0.0.1`, а строка подключения говорит `localhost`, .NET пойдёт в `::1` и получит таймаут — укажите `127.0.0.1,1433` |
| пустая страница в браузере | откройте `http://localhost:<FRONTEND_PORT>`, а не `:5173` (это порт dev-сервера Vite) |

```bash
docker compose ps                    # статусы
docker compose logs <service> --tail 100
docker compose exec redis redis-cli ping
```

## Сброс всего

```bash
docker compose down -v
docker compose up -d --build         # чистая БД, миграции применятся сами
```
