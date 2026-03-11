# Интеграция IPAM и Monitoring

## Цель
Сделать так, чтобы логи были связаны с объектами IPAM (устройства, интерфейсы, IP, префиксы, VLAN, VRF, ЦОД, регион) и поддерживали удобный pivot из любого места интерфейса.

## Базовый принцип
- IPAM (PostgreSQL) — источник истины по инвентарю.
- Monitoring (ClickHouse) — быстрый слой аналитики по событиям.
- RabbitMQ — транспорт событий и буферизация ingestion.
- Redis — кэш индексов соответствия для быстрой корреляции.

## Каноническая модель события (Normalized Event)
Обязательные поля:
- `timestamp_utc`
- `vendor`
- `product`
- `event_code`
- `severity`
- `message_raw`
- `message_normalized`

Поля корреляции с IPAM:
- `ipam.device_id`
- `ipam.device_name`
- `ipam.interface_id`
- `ipam.ip_address_id`
- `ipam.prefix_id`
- `ipam.vlan_id`
- `ipam.vrf`
- `ipam.datacenter_id`
- `ipam.region_id`
- `correlation_confidence` (0..1)

## Как связывать IPAM и логи
1. На каждое изменение в IPAM публиковать событие `ipam.entity.changed` в RabbitMQ.
2. Monitoring-консьюмер обновляет кэши соответствия в Redis:
- `hostname -> device_id`
- `mgmt_ip -> device_id`
- `interface_ip -> interface_id`
- `prefix -> prefix_id`
3. Ingestion worker при приеме лога:
- парсит формат (syslog/CEF/JSON и т.д.),
- строит normalized event,
- обогащает event через Redis-кэши и fallback к PostgreSQL,
- пишет результат в ClickHouse.

## Рекомендуемый ingestion pipeline
1. `input` (syslog/http/agent) -> `rabbitmq.exchange`.
2. Очереди:
- `logs.raw` (основная),
- `logs.retry` (повтор),
- `logs.dlq` (ошибки парсинга/обогащения).
3. Worker-и:
- parser worker,
- enricher worker,
- indexer worker (ClickHouse).

## Хранение
- ClickHouse:
- `logs.log_events_raw`
- `logs.log_events_normalized`
- `logs.log_events_correlated`
- `logs.ingestion_batches`
- PostgreSQL:
- конфигурация parser rules,
- saved queries,
- RBAC,
- журнал действий пользователей.

## Что сделать в этом проекте первым этапом
1. Ввести schema контракт normalized event в `LogAnalytics`.
2. Добавить публикацию `ipam.entity.changed` из IPAM write-path.
3. Добавить сервис корреляции в ingestion worker (Redis + fallback PostgreSQL).
4. Добавить колонки корреляции в ClickHouse таблицу событий.
5. Во фронте Logs: фильтры и переходы по ссылкам на сущности IPAM.

## Критерии готовности этапа
- Из карточки устройства IPAM видны связанные логи.
- Из лога есть переход в карточку устройства/IP/интерфейса.
- Корреляция не менее 90% для источников с известным hostname/mgmt IP.
- Ошибки парсинга и нераспознанные события видны в отдельном представлении (DLQ/Unmatched).
