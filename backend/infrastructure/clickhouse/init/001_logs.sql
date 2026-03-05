CREATE DATABASE IF NOT EXISTS logs;

CREATE TABLE IF NOT EXISTS logs.log_events
(
    event_id UUID,
    timestamp DateTime64(3, 'UTC'),
    source LowCardinality(String),
    severity LowCardinality(String),
    message String,
    tags_json String
)
ENGINE = MergeTree
PARTITION BY toDate(timestamp)
ORDER BY (source, timestamp, event_id)
TTL timestamp + INTERVAL 90 DAY;

CREATE TABLE IF NOT EXISTS logs.ingestion_batches
(
    batch_id UUID,
    enqueued_at DateTime64(3, 'UTC'),
    processed_at DateTime64(3, 'UTC'),
    source LowCardinality(String),
    received UInt32,
    parsed UInt32,
    stored UInt32,
    dropped UInt32
)
ENGINE = MergeTree
PARTITION BY toDate(enqueued_at)
ORDER BY (source, enqueued_at, batch_id)
TTL enqueued_at + INTERVAL 30 DAY;
