# Infrastructure Stack

`docker-compose.infrastructure.yml` deploys the baseline platform dependencies:
- PostgreSQL: operational domain data (IPAM, configs, metadata)
- ClickHouse: high-volume log analytics storage
- RabbitMQ: ingest queue and async processing backbone
- Redis: caching and lightweight coordination

## Start
```powershell
cd backend/infrastructure
copy .env.example .env
docker compose -f docker-compose.infrastructure.yml up -d
```

## Endpoints
- PostgreSQL: `localhost:5432`
- ClickHouse HTTP: `localhost:8123`
- ClickHouse native: `localhost:9000`
- RabbitMQ AMQP: `localhost:5672`
- RabbitMQ UI: `http://localhost:15672`
- Redis: `localhost:6379`
