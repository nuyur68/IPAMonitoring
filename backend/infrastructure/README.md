# Инфраструктурный стек

`docker-compose.infrastructure.yml` поднимает базовые сервисы платформы:

- `PostgreSQL` для IPAM-данных и связей между сущностями.
- `ClickHouse` для хранения и чтения логов.
- `RabbitMQ` для ingest pipeline и очереди обработки.
- `Redis` для кеша и быстрых служебных данных.

## Первый запуск

```powershell
cd backend/infrastructure
copy .env.example .env
docker compose -f docker-compose.infrastructure.yml up -d
```

`.env` теперь опционален: в `docker-compose` есть значения по умолчанию.
Но для своего окружения лучше создать `.env` и задать свои пароли.

## Перезапуск после смены схемы IPAM

Если база уже запускалась ранее и вы меняли SQL init-скрипты:

```powershell
cd backend/infrastructure
docker compose -f docker-compose.infrastructure.yml down -v
docker compose -f docker-compose.infrastructure.yml up -d
```

Команда `down -v` удаляет volumes и полностью пересоздает данные PostgreSQL/ClickHouse/RabbitMQ/Redis.

## Точки доступа

- `PostgreSQL`: `localhost:5432`
- `ClickHouse HTTP`: `localhost:8123`
- `ClickHouse native`: `localhost:9000`
- `RabbitMQ AMQP`: `localhost:5672`
- `RabbitMQ UI`: `http://localhost:15672`
- `Redis`: `localhost:6379`

## Частые проблемы

1. `open //./pipe/dockerDesktopLinuxEngine: The system cannot find the file specified`

   Docker Desktop не запущен (или не поднят Linux engine). Запустите Docker Desktop и дождитесь статуса `Engine running`.

2. Предупреждения вида `The "POSTGRES_DB" variable is not set`

   Либо нет файла `.env`, либо в нем нет нужных переменных. После обновления compose это не блокирует запуск (есть дефолты), но лучше сделать `copy .env.example .env`.
