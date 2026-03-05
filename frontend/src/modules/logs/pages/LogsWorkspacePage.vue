<script setup lang="ts">
import dayjs from "dayjs";
import { onMounted, ref } from "vue";

import { getRecentLogEvents, type LogEvent } from "@/modules/logs/api/logsApi";

type LogsSection = "overview" | "sources" | "rules";

const sections: Array<{ id: LogsSection; label: string; hint: string }> = [
  { id: "overview", label: "Обзор", hint: "Текущее состояние" },
  { id: "sources", label: "Источники", hint: "После этапа IPAM" },
  { id: "rules", label: "Правила", hint: "Парсинг и корреляция" }
];

const activeSection = ref<LogsSection>("overview");
const loading = ref(true);
const events = ref<LogEvent[]>([]);

function severityClass(severity: string): string {
  const value = severity.toLowerCase();
  if (value.includes("critical")) return "critical";
  if (value.includes("error")) return "error";
  if (value.includes("warn")) return "warning";
  if (value.includes("debug")) return "debug";
  return "info";
}

async function refresh() {
  loading.value = true;
  events.value = await getRecentLogEvents(40);
  loading.value = false;
}

onMounted(refresh);
</script>

<template>
  <section class="page">
    <header class="header">
      <div>
        <p class="eyebrow">Раздел логирования</p>
        <h2>Журналы (Logs Explorer)</h2>
        <p class="subtitle">Пока фокус на IPAM. Этот раздел подготовлен для последующей связки с устройствами из IPAM.</p>
      </div>

      <button type="button" @click="refresh">Обновить</button>
    </header>

    <div class="layout">
      <aside class="sections">
        <button
          v-for="section in sections"
          :key="section.id"
          :class="{ active: activeSection === section.id }"
          @click="activeSection = section.id"
          type="button"
        >
          <span>{{ section.label }}</span>
          <small>{{ section.hint }}</small>
        </button>
      </aside>

      <article class="content">
        <section v-if="activeSection === 'overview'" class="panel">
          <h3>Предварительный обзор логов</h3>
          <p class="note">Основная логика будет связана с объектами IPAM: устройства, интерфейсы, площадки, VRF и VLAN.</p>

          <div v-if="loading" class="loading">Загрузка событий...</div>

          <div v-else class="events">
            <article v-for="event in events" :key="event.id">
              <div class="meta">
                <span class="pill" :class="severityClass(event.severity)">{{ event.severity }}</span>
                <span>{{ event.source }}</span>
                <time>{{ dayjs(event.timestamp).format("YYYY-MM-DD HH:mm:ss") }}</time>
              </div>
              <p>{{ event.message }}</p>
            </article>
          </div>
        </section>

        <section v-if="activeSection === 'sources'" class="panel">
          <h3>Источники логов</h3>
          <p class="note">После завершения описания устройств в IPAM здесь появится каталог источников и их статусы.</p>
        </section>

        <section v-if="activeSection === 'rules'" class="panel">
          <h3>Правила парсинга</h3>
          <p class="note">Здесь будут размещены правила нормализации и корреляции логов по объектам IPAM.</p>
        </section>
      </article>
    </div>
  </section>
</template>

<style scoped>
.page { padding: 1.2rem; }
.header { display: flex; justify-content: space-between; gap: 1rem; flex-wrap: wrap; }
.eyebrow { margin: 0; font-family: var(--font-mono); text-transform: uppercase; letter-spacing: 0.12rem; font-size: 0.72rem; color: var(--accent-cyan-soft); }
h2 { margin: 0.35rem 0; }
.subtitle { margin: 0; color: var(--text-subtle); }
button { border: 1px solid rgba(255,255,255,0.2); background: linear-gradient(135deg, rgba(6,182,212,0.2), rgba(250,204,21,0.22)); color: var(--text-main); border-radius: 0.65rem; padding: 0.55rem 0.85rem; cursor: pointer; }
.layout { margin-top: 1rem; display: grid; grid-template-columns: 240px 1fr; gap: 1rem; }
.sections { display: grid; gap: 0.45rem; align-content: start; }
.sections button { text-align: left; border: 1px solid rgba(255,255,255,0.1); border-radius: 0.7rem; background: rgba(5,17,31,0.7); color: var(--text-main); padding: 0.55rem 0.65rem; display: grid; gap: 0.12rem; }
.sections button small { color: var(--text-subtle); font-size: 0.74rem; }
.sections button.active { border-color: rgba(6,182,212,0.45); background: linear-gradient(130deg, rgba(6,182,212,0.18), rgba(250,204,21,0.14)); }
.panel { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.9rem; padding: 0.85rem; background: linear-gradient(160deg, rgba(8,28,52,0.85), rgba(6,17,31,0.8)); }
.panel h3 { margin-top: 0; }
.note { margin-top: 0; color: var(--text-subtle); }
.loading { margin-top: 1rem; padding: 0.9rem; border-radius: 0.75rem; background: rgba(255,255,255,0.03); }
.events { display: grid; gap: 0.6rem; margin-top: 0.7rem; }
.events article { border: 1px solid rgba(255,255,255,0.08); border-radius: 0.75rem; padding: 0.7rem; background: rgba(255,255,255,0.02); }
.meta { display: flex; gap: 0.55rem; flex-wrap: wrap; font-family: var(--font-mono); color: var(--text-subtle); font-size: 0.76rem; }
.pill { border-radius: 999px; padding: 0.2rem 0.5rem; font-size: 0.72rem; font-weight: 600; }
.pill.critical { background: rgba(248,113,113,0.28); color: #fecaca; }
.pill.error { background: rgba(251,146,60,0.3); color: #fed7aa; }
.pill.warning { background: rgba(250,204,21,0.28); color: #fef08a; }
.pill.info { background: rgba(34,197,94,0.24); color: #bbf7d0; }
.pill.debug { background: rgba(148,163,184,0.25); color: #e2e8f0; }
@media (max-width: 1060px) { .layout { grid-template-columns: 1fr; } .sections { grid-template-columns: repeat(3, minmax(0,1fr)); } }
@media (max-width: 760px) { .sections { grid-template-columns: 1fr; } }
</style>
