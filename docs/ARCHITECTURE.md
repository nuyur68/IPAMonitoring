# Architecture Decision: IPAM + Log Monitoring Platform

## Goal
Build a large, understandable enterprise platform that combines:
- IP address management capabilities (NetBox-like)
- Log parsing, ingestion and search workflows (Elastic/Splunk/Graylog/Datadog Logs-like)

## Popular architecture options reviewed

### 1) Layered monolith (`API -> Service -> Repository`)
- Pros: fastest initial delivery, simple local development.
- Cons: weak domain boundaries over time, hard module extraction, high coupling risk in large teams.

### 2) Clean Architecture monolith
- Pros: strong separation of business rules and infrastructure, testable domains.
- Cons: can still become one large deployment unit if module boundaries are not explicit.

### 3) Microservices from day one
- Pros: independent deployments and scaling.
- Cons: expensive at early phase, high ops complexity, distributed debugging overhead, slower product iteration.

### 4) Event-driven microservices platform
- Pros: best for very large throughput and polyglot scaling.
- Cons: highest complexity; overkill before product-domain boundaries and load profile stabilize.

## Selected approach
### Modular Monolith + Clean Architecture + Queue-based Ingestion

This template chooses:
- Modular monolith boundaries by domain (`Ipam`, `LogAnalytics`).
- Clean Architecture inside each module (`Domain`, `Application`, `Infrastructure`, `Contracts`).
- Queue-backed ingestion flow (`API/producer -> queue -> consumer -> parser -> store`).
- Dedicated worker process for synthetic producers, polling jobs and pipeline extensions.

Why this is best for the current stage:
- Keeps development speed high while system is still being shaped.
- Preserves strict domain boundaries and team ownership.
- Allows later extraction of modules into microservices with minimal rework.
- Introduces asynchronous ingestion early, which is mandatory for real log volume.

## Infrastructure baseline added
- PostgreSQL for transactional domain model (IPAM and service metadata).
- ClickHouse for high-volume log analytics and retention-oriented queries.
- RabbitMQ as ingest queue backbone.
- Redis for caching and lightweight coordination.

## Domain baseline added
- IPAM entities: `VRF`, `VLAN`, `Prefix`, `IP Address`.
- Log ingestion queue abstractions and in-memory channel adapter.

## Scaling path (future)
1. Persist IPAM reads/writes in PostgreSQL repositories and migrations.
2. Replace queue adapter with RabbitMQ transport implementation.
3. Persist parsed log events and batch metrics in ClickHouse repositories.
4. Split `LogAnalytics` into separate services first (ingest/query/indexer).
5. Add API gateway and auth provider (OIDC) for multi-tenant access control.

## Repository structure
- `backend/`: C# solution with module-oriented architecture, worker and infra manifests.
- `frontend/`: Vue 3 + TypeScript application using feature modules and typed API clients.
- `docs/`: architecture decisions and implementation notes.
