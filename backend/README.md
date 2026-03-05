# IpaMonitoring Backend Template

## Chosen architecture
- **Base**: Modular Monolith
- **Internal style**: Clean Architecture per module (`Domain`, `Application`, `Infrastructure`, `Contracts`)
- **Integration pattern**: API host + queue-based ingestion pipeline + dedicated worker

This keeps high delivery speed and clear module boundaries, while preserving a direct migration path to microservices.

## Modules
- `Ipam`: real network entities (`VRF`, `VLAN`, `Prefix`, `IP Address`)
- `LogAnalytics`: queued ingest, parsing, storage and recent feed queries

## Solution layout
- `src/BuildingBlocks`: shared abstractions and infrastructure defaults
- `src/Modules`: business modules isolated by capability
- `src/IpaMonitoring.Api`: HTTP host with module endpoints
- `src/IpaMonitoring.Workers.LogIngestion`: log producer worker and queue consumer registration
- `infrastructure`: docker-compose stack and DB init scripts
- `tests`: placeholders for unit/integration test suites

## Infrastructure services
- PostgreSQL (`localhost:5432`) for operational/IPAM data
- ClickHouse (`localhost:8123`) for log analytics storage
- RabbitMQ (`localhost:5672`, UI `:15672`) for ingest queue backbone
- Redis (`localhost:6379`) for cache/coordination

Start infra:
```powershell
cd infrastructure
copy .env.example .env
docker compose -f docker-compose.infrastructure.yml up -d
```

## API endpoints
- `GET /api/v1/system/info`
- `GET /api/v1/health`
- `GET /api/v1/ipam/snapshot`
- `GET /api/v1/ipam/vrfs`
- `GET /api/v1/ipam/vlans`
- `GET /api/v1/ipam/prefixes?vrfId=`
- `GET /api/v1/ipam/ips?prefixId=&vrfId=`
- `GET /api/v1/ipam/segments`
- `GET /api/v1/logs/events?take=100`
- `POST /api/v1/logs/ingest` (puts batch into queue)

## Run backend services
```powershell
dotnet restore IpaMonitoring.slnx
dotnet run --project src/IpaMonitoring.Api
dotnet run --project src/IpaMonitoring.Workers.LogIngestion
```

## Next technical steps
1. Replace in-memory stores with PostgreSQL/ClickHouse repositories.
2. Switch queue adapter from in-memory channel to RabbitMQ transport.
3. Add authn/authz (`OIDC`, roles, tenant scopes).
4. Add testing stack (`xUnit`, Testcontainers) and architectural fitness tests.
