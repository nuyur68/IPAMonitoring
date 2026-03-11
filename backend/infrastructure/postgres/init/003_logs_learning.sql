CREATE SCHEMA IF NOT EXISTS logs;

CREATE TABLE IF NOT EXISTS logs.ai_feedback (
    id UUID PRIMARY KEY,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    event_id UUID NULL,
    message TEXT NOT NULL,
    template_key TEXT NOT NULL,
    vendor TEXT NOT NULL,
    parser TEXT NOT NULL,
    corrected_category TEXT NOT NULL,
    corrected_summary TEXT NOT NULL,
    corrected_device_id TEXT NULL,
    corrected_device_name TEXT NULL,
    user_login TEXT NOT NULL,
    user_full_name TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS logs.learned_patterns (
    template_key TEXT NOT NULL,
    vendor TEXT NOT NULL,
    parser TEXT NOT NULL,
    category TEXT NOT NULL,
    summary TEXT NOT NULL,
    confidence DOUBLE PRECISION NOT NULL,
    hit_count INTEGER NOT NULL DEFAULT 1,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    sample_message TEXT NOT NULL,
    PRIMARY KEY (template_key, vendor, parser)
);

CREATE INDEX IF NOT EXISTS idx_ai_feedback_created_at ON logs.ai_feedback(created_at DESC);
CREATE INDEX IF NOT EXISTS idx_learned_patterns_updated_at ON logs.learned_patterns(updated_at DESC);
