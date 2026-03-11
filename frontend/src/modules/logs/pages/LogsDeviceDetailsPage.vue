<script setup lang="ts">
import dayjs from "dayjs";
import { computed, onMounted, ref, watch } from "vue";
import { useRoute } from "vue-router";

import {
  getMonitoringDeviceDetails,
  getRecentLogEvents,
  type LogEvent,
  type MonitoringDeviceDetails
} from "@/modules/logs/api/logsApi";

const route = useRoute();
const deviceId = computed(() => String(route.params.id ?? ""));

const loading = ref(true);
const details = ref<MonitoringDeviceDetails | null>(null);
const events = ref<LogEvent[]>([]);
const errorMessage = ref("");
const query = ref("");

const hasDevice = computed(() => details.value !== null);

const locationLabel = computed(() => {
  if (!details.value) {
    return "—";
  }

  return `${details.value.regionName} / ${details.value.datacenterName}${details.value.rackName ? ` / ${details.value.rackName}` : ""}`;
});

const statusClass = computed(() => {
  const status = details.value?.status.toLowerCase() ?? "";
  if (status.includes("крит")) return "critical";
  if (status.includes("ошиб")) return "error";
  if (status.includes("вним")) return "warning";
  if (status.includes("неактив")) return "inactive";
  if (status.includes("нет логов")) return "empty";
  return "ok";
});

function severityClass(severity: string): string {
  const value = severity.toLowerCase();
  if (value.includes("critical")) return "critical";
  if (value.includes("error")) return "error";
  if (value.includes("warn")) return "warning";
  if (value.includes("debug")) return "debug";
  return "info";
}

async function loadDevice() {
  if (!deviceId.value) {
    errorMessage.value = "Не указан идентификатор устройства.";
    return;
  }

  loading.value = true;
  errorMessage.value = "";

  const [deviceDetails, recentEvents] = await Promise.all([
    getMonitoringDeviceDetails(deviceId.value),
    getRecentLogEvents(350, query.value || undefined, deviceId.value)
  ]);

  details.value = deviceDetails;
  events.value = recentEvents;

  if (!deviceDetails) {
    errorMessage.value = "Не удалось загрузить карточку устройства Monitoring.";
  }

  loading.value = false;
}

watch(
  () => route.params.id,
  () => {
    query.value = "";
    loadDevice();
  }
);

onMounted(loadDevice);
</script>

<template>
  <section class="details-page">
    <header class="header">
      <div class="title">
        <p class="eyebrow">Monitoring / Устройство</p>
        <h2>{{ details?.deviceName ?? "Карточка устройства" }}</h2>
        <small>{{ locationLabel }}</small>
      </div>

      <div class="toolbar">
        <input v-model="query" type="search" placeholder="Поиск по логам устройства" />
        <button type="button" @click="loadDevice">Обновить</button>
      </div>
    </header>

    <div v-if="loading" class="state">Загрузка карточки устройства...</div>
    <div v-else-if="!hasDevice" class="state error">{{ errorMessage }}</div>
    <template v-else>
      <section class="summary-grid">
        <article class="summary-card">
          <h3>Общая информация</h3>
          <dl>
            <div>
              <dt>Категория</dt>
              <dd>{{ details?.category || "—" }}</dd>
            </div>
            <div>
              <dt>IP источника логов</dt>
              <dd class="mono">{{ details?.sourceIp || "—" }}</dd>
            </div>
            <div>
              <dt>Mgmt IP</dt>
              <dd class="mono">{{ details?.managementIp || "—" }}</dd>
            </div>
            <div>
              <dt>Интерфейсы</dt>
              <dd>{{ details?.interfaceCount }}</dd>
            </div>
            <div>
              <dt>Статус</dt>
              <dd>
                <span class="status-pill" :class="statusClass">{{ details?.status }}</span>
              </dd>
            </div>
            <div>
              <dt>Подключен</dt>
              <dd>
                <span class="connected-pill" :class="{ off: !details?.isConnected }">
                  {{ details?.isConnected ? "Да" : "Нет" }}
                </span>
              </dd>
            </div>
            <div>
              <dt>Последний лог</dt>
              <dd>{{ details?.lastLogAt ? dayjs(details.lastLogAt).format("YYYY-MM-DD HH:mm:ss") : "—" }}</dd>
            </div>
            <div>
              <dt>Описание</dt>
              <dd>{{ details?.description || "—" }}</dd>
            </div>
          </dl>
        </article>

        <article class="summary-card">
          <h3>AI категории</h3>
          <div class="ai-stats">
            <div v-for="item in details?.aiCategoryStats" :key="item.category" class="ai-row">
              <span>{{ item.category }}</span>
              <strong>{{ item.count }}</strong>
            </div>
            <div v-if="!details?.aiCategoryStats.length" class="ai-empty">Статистика пока не накоплена.</div>
          </div>

          <h4>Типы логов</h4>
          <div class="types">
            <span v-for="type in details?.logTypes" :key="type" class="type-chip">{{ type }}</span>
          </div>
        </article>
      </section>

      <section class="logs-card">
        <header class="logs-card-head">
          <h3>Логи устройства</h3>
          <small>Всего: {{ events.length }}</small>
        </header>

        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Время</th>
                <th>Уровень</th>
                <th>Источник</th>
                <th>Событие</th>
                <th>Сообщение</th>
                <th>AI</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="event in events" :key="event.id">
                <td class="mono">{{ dayjs(event.timestamp).format("YYYY-MM-DD HH:mm:ss") }}</td>
                <td>
                  <span class="severity-pill" :class="severityClass(event.severity)">{{ event.severity }}</span>
                </td>
                <td>
                  <div>{{ event.source }}</div>
                  <small>{{ event.vendor }} / {{ event.parser }}</small>
                </td>
                <td class="mono">{{ event.eventCode }}</td>
                <td class="message">{{ event.message }}</td>
                <td>
                  <div><strong>{{ event.aiInsight.category }}</strong></div>
                  <small>{{ event.aiInsight.model }} / {{ event.aiInsight.confidence.toFixed(2) }}</small>
                </td>
              </tr>
              <tr v-if="!events.length">
                <td colspan="6" class="empty-row">Логи для этого устройства пока не найдены.</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </section>
</template>

<style scoped>
.details-page {
  padding: 1rem;
  min-width: 0;
  display: grid;
  gap: 0.8rem;
}

.header {
  display: flex;
  justify-content: space-between;
  gap: 0.8rem;
  align-items: end;
  flex-wrap: wrap;
}

.eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.1rem;
  font-size: 0.72rem;
  color: var(--accent-cyan-soft);
}

h2 {
  margin: 0.2rem 0 0.1rem;
}

.toolbar {
  display: flex;
  gap: 0.45rem;
}

.toolbar input {
  min-width: 280px;
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.66rem;
  background: rgba(6, 20, 36, 0.88);
  color: var(--text-main);
  font: inherit;
  padding: 0.5rem 0.65rem;
}

.toolbar button {
  border: 1px solid rgba(103, 232, 249, 0.26);
  border-radius: 0.66rem;
  background: linear-gradient(130deg, rgba(6, 182, 212, 0.2), rgba(250, 204, 21, 0.18));
  color: var(--text-main);
  font: inherit;
  padding: 0.5rem 0.82rem;
  cursor: pointer;
}

.summary-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.3fr) minmax(0, 1fr);
  gap: 0.75rem;
}

.summary-card {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.9rem;
  background: linear-gradient(152deg, rgba(9, 28, 51, 0.84), rgba(5, 14, 25, 0.9));
  padding: 0.72rem;
}

.summary-card h3 {
  margin: 0 0 0.55rem;
}

.summary-card h4 {
  margin: 0.7rem 0 0.4rem;
  font-size: 0.92rem;
}

dl {
  margin: 0;
  display: grid;
  gap: 0.4rem;
}

dt {
  font-size: 0.75rem;
  color: var(--text-subtle);
  text-transform: uppercase;
  letter-spacing: 0.06rem;
}

dd {
  margin: 0.08rem 0 0;
}

.mono {
  font-family: var(--font-mono);
}

.status-pill,
.connected-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  border: 1px solid rgba(255, 255, 255, 0.16);
  padding: 0.15rem 0.46rem;
  font-size: 0.78rem;
}

.status-pill.ok {
  background: rgba(34, 197, 94, 0.2);
}

.status-pill.warning {
  background: rgba(250, 204, 21, 0.2);
}

.status-pill.error,
.status-pill.critical {
  background: rgba(248, 113, 113, 0.2);
}

.status-pill.inactive,
.status-pill.empty {
  background: rgba(148, 163, 184, 0.22);
}

.connected-pill {
  background: rgba(34, 197, 94, 0.2);
}

.connected-pill.off {
  background: rgba(148, 163, 184, 0.22);
}

.ai-stats {
  display: grid;
  gap: 0.32rem;
}

.ai-row {
  display: flex;
  justify-content: space-between;
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 0.6rem;
  padding: 0.35rem 0.5rem;
  background: rgba(255, 255, 255, 0.02);
}

.ai-empty {
  color: var(--text-subtle);
}

.types {
  display: flex;
  gap: 0.26rem;
  flex-wrap: wrap;
}

.type-chip {
  border: 1px solid rgba(103, 232, 249, 0.24);
  background: rgba(6, 182, 212, 0.12);
  border-radius: 999px;
  font-size: 0.74rem;
  padding: 0.14rem 0.42rem;
}

.logs-card {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.9rem;
  background: linear-gradient(152deg, rgba(9, 28, 51, 0.84), rgba(5, 14, 25, 0.9));
  padding: 0.72rem;
  min-width: 0;
}

.logs-card-head {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 0.4rem;
}

.logs-card-head h3 {
  margin: 0;
}

.table-wrap {
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 0.7rem;
  overflow: auto;
}

table {
  width: 100%;
  min-width: 1100px;
  border-collapse: collapse;
}

th,
td {
  text-align: left;
  vertical-align: top;
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
  padding: 0.52rem 0.6rem;
}

th {
  font-size: 0.72rem;
  text-transform: uppercase;
  letter-spacing: 0.08rem;
  color: var(--text-subtle);
}

.severity-pill {
  border-radius: 999px;
  padding: 0.16rem 0.46rem;
  font-size: 0.75rem;
  border: 1px solid rgba(255, 255, 255, 0.12);
}

.severity-pill.critical {
  background: rgba(248, 113, 113, 0.28);
}

.severity-pill.error {
  background: rgba(251, 146, 60, 0.28);
}

.severity-pill.warning {
  background: rgba(250, 204, 21, 0.28);
}

.severity-pill.info {
  background: rgba(34, 197, 94, 0.22);
}

.severity-pill.debug {
  background: rgba(148, 163, 184, 0.25);
}

.message {
  max-width: 620px;
}

.empty-row {
  text-align: center;
  color: var(--text-subtle);
}

.state {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.8rem;
  background: rgba(255, 255, 255, 0.03);
  padding: 0.75rem;
  color: var(--text-subtle);
}

.state.error {
  border-color: rgba(248, 113, 113, 0.3);
  color: #fecaca;
}

@media (max-width: 1240px) {
  .summary-grid {
    grid-template-columns: 1fr;
  }

  .toolbar {
    width: 100%;
  }

  .toolbar input {
    min-width: 0;
    width: 100%;
  }
}
</style>
