<script setup lang="ts">
import dayjs from "dayjs";
import { onMounted, ref } from "vue";

import { getRecentLogEvents, type LogEvent } from "@/modules/logs/api/logsApi";

const loading = ref(true);
const events = ref<LogEvent[]>([]);

function severityClass(severity: string): string {
  const normalized = severity.toLowerCase();

  if (normalized.includes("critical")) {
    return "critical";
  }

  if (normalized.includes("error")) {
    return "error";
  }

  if (normalized.includes("warn")) {
    return "warning";
  }

  if (normalized.includes("debug")) {
    return "debug";
  }

  return "info";
}

async function refresh() {
  loading.value = true;
  events.value = await getRecentLogEvents(120);
  loading.value = false;
}

onMounted(refresh);
</script>

<template>
  <section class="page">
    <header class="page-header">
      <div>
        <p class="eyebrow">Incident Triage</p>
        <h2>Live Log Explorer</h2>
      </div>

      <button type="button" @click="refresh">Refresh</button>
    </header>

    <div v-if="loading" class="loading">Collecting latest event stream...</div>

    <div v-else class="list">
      <article v-for="event in events" :key="event.id">
        <div class="title-row">
          <span class="pill" :class="severityClass(event.severity)">{{ event.severity }}</span>
          <span class="source">{{ event.source }}</span>
          <time>{{ dayjs(event.timestamp).format("YYYY-MM-DD HH:mm:ss") }}</time>
        </div>

        <p>{{ event.message }}</p>
      </article>
    </div>
  </section>
</template>

<style scoped>
.page {
  padding: 1.2rem;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
}

.eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.12rem;
  font-size: 0.72rem;
  color: var(--accent-cyan-soft);
}

h2 {
  margin: 0.35rem 0 0;
}

button {
  border: 1px solid rgba(255, 255, 255, 0.2);
  background: linear-gradient(135deg, rgba(6, 182, 212, 0.2), rgba(250, 204, 21, 0.22));
  color: var(--text-main);
  border-radius: 0.65rem;
  padding: 0.55rem 0.85rem;
  cursor: pointer;
}

.loading {
  margin-top: 1rem;
  padding: 0.9rem;
  border-radius: 0.75rem;
  background: rgba(255, 255, 255, 0.03);
}

.list {
  margin-top: 1rem;
  display: grid;
  gap: 0.7rem;
}

article {
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 0.85rem;
  padding: 0.9rem;
  background: linear-gradient(160deg, rgba(8, 28, 52, 0.8), rgba(6, 17, 31, 0.76));
}

.title-row {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  flex-wrap: wrap;
}

.pill {
  border-radius: 999px;
  padding: 0.2rem 0.6rem;
  font-size: 0.75rem;
  font-weight: 600;
}

.pill.critical {
  background: rgba(248, 113, 113, 0.28);
  color: #fecaca;
}

.pill.error {
  background: rgba(251, 146, 60, 0.3);
  color: #fed7aa;
}

.pill.warning {
  background: rgba(250, 204, 21, 0.28);
  color: #fef08a;
}

.pill.info {
  background: rgba(34, 197, 94, 0.24);
  color: #bbf7d0;
}

.pill.debug {
  background: rgba(148, 163, 184, 0.25);
  color: #e2e8f0;
}

.source,
time {
  font-family: var(--font-mono);
  font-size: 0.76rem;
  color: var(--text-subtle);
}

p {
  margin: 0.65rem 0 0;
  line-height: 1.5;
}
</style>
