<script setup lang="ts">
import dayjs from "dayjs";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink } from "vue-router";

import { getMonitoringDevices, type MonitoringDeviceSummary } from "@/modules/logs/api/logsApi";

const loading = ref(true);
const errorMessage = ref("");
const devices = ref<MonitoringDeviceSummary[]>([]);

const query = ref("");
const selectedRegion = ref("all");
const selectedDatacenter = ref("all");
const selectedRack = ref("all");
const selectedIds = ref<Set<string>>(new Set());

const regionOptions = computed(() => {
  return Array.from(new Set(devices.value.map((device) => device.regionName))).sort((left, right) =>
    left.localeCompare(right, "ru")
  );
});

const datacenterOptions = computed(() => {
  return Array.from(
    new Set(
      devices.value
        .filter((device) => selectedRegion.value === "all" || device.regionName === selectedRegion.value)
        .map((device) => device.datacenterName)
    )
  ).sort((left, right) => left.localeCompare(right, "ru"));
});

const rackOptions = computed(() => {
  return Array.from(
    new Set(
      devices.value
        .filter((device) => selectedRegion.value === "all" || device.regionName === selectedRegion.value)
        .filter((device) => selectedDatacenter.value === "all" || device.datacenterName === selectedDatacenter.value)
        .map((device) => device.rackName)
        .filter((value): value is string => Boolean(value))
    )
  ).sort((left, right) => left.localeCompare(right, "ru"));
});

const filteredDevices = computed(() => {
  const normalizedQuery = query.value.trim().toLowerCase();

  return devices.value.filter((device) => {
    if (selectedRegion.value !== "all" && device.regionName !== selectedRegion.value) {
      return false;
    }

    if (selectedDatacenter.value !== "all" && device.datacenterName !== selectedDatacenter.value) {
      return false;
    }

    if (selectedRack.value !== "all" && device.rackName !== selectedRack.value) {
      return false;
    }

    if (!normalizedQuery) {
      return true;
    }

    const payload = [
      device.deviceName,
      device.sourceIp ?? "",
      device.managementIp ?? "",
      device.regionName,
      device.datacenterName,
      device.rackName ?? "",
      device.status,
      device.lastSeverity ?? "",
      device.logTypes.join(" ")
    ]
      .join(" ")
      .toLowerCase();

    return payload.includes(normalizedQuery);
  });
});

const allVisibleSelected = computed(() => {
  if (!filteredDevices.value.length) {
    return false;
  }

  return filteredDevices.value.every((device) => selectedIds.value.has(device.deviceId));
});

const selectedCount = computed(() => selectedIds.value.size);

function severityClass(value: string | null): string {
  const normalized = (value ?? "").toLowerCase();
  if (normalized.includes("critical")) return "critical";
  if (normalized.includes("error")) return "error";
  if (normalized.includes("warning")) return "warning";
  if (normalized.includes("debug")) return "debug";
  return "info";
}

function statusClass(status: string): string {
  const normalized = status.toLowerCase();
  if (normalized.includes("крит")) return "critical";
  if (normalized.includes("ошиб")) return "error";
  if (normalized.includes("вним")) return "warning";
  if (normalized.includes("неактив")) return "inactive";
  if (normalized.includes("нет логов")) return "empty";
  return "ok";
}

function toggleRowSelection(deviceId: string) {
  const next = new Set(selectedIds.value);
  if (next.has(deviceId)) {
    next.delete(deviceId);
  } else {
    next.add(deviceId);
  }

  selectedIds.value = next;
}

function toggleAllVisible() {
  const next = new Set(selectedIds.value);

  if (allVisibleSelected.value) {
    filteredDevices.value.forEach((device) => next.delete(device.deviceId));
  } else {
    filteredDevices.value.forEach((device) => next.add(device.deviceId));
  }

  selectedIds.value = next;
}

async function loadDevices() {
  loading.value = true;
  errorMessage.value = "";

  const data = await getMonitoringDevices();
  devices.value = data;

  if (!data.length) {
    errorMessage.value = "Данные Monitoring пока не найдены. Проверьте ingestion логов и корреляцию с IPAM.";
  }

  loading.value = false;
}

watch(selectedRegion, () => {
  selectedDatacenter.value = "all";
  selectedRack.value = "all";
});

watch(selectedDatacenter, () => {
  selectedRack.value = "all";
});

onMounted(loadDevices);
</script>

<template>
  <section class="logs-page">
    <header class="page-header">
      <div class="title-block">
        <p class="eyebrow">Monitoring</p>
        <h2>Устройства</h2>
      </div>

      <div class="toolbar">
        <input v-model="query" type="search" placeholder="Поиск по устройствам и логам" />

        <select v-model="selectedRegion">
          <option value="all">Все регионы</option>
          <option v-for="region in regionOptions" :key="region" :value="region">{{ region }}</option>
        </select>

        <select v-model="selectedDatacenter" :disabled="!datacenterOptions.length">
          <option value="all">Все ЦОДы</option>
          <option v-for="datacenter in datacenterOptions" :key="datacenter" :value="datacenter">{{ datacenter }}</option>
        </select>

        <select v-model="selectedRack" :disabled="!rackOptions.length">
          <option value="all">Все стойки</option>
          <option v-for="rack in rackOptions" :key="rack" :value="rack">{{ rack }}</option>
        </select>

        <button type="button" @click="loadDevices">Обновить</button>
      </div>
    </header>

    <div class="meta-row">
      <span>Объектов: <strong>{{ filteredDevices.length }}</strong></span>
      <span>Выбрано: <strong>{{ selectedCount }}</strong></span>
    </div>

    <div class="panel">
      <div v-if="loading" class="state">Загрузка устройств Monitoring...</div>
      <div v-else-if="!filteredDevices.length" class="state">{{ errorMessage || "По текущим фильтрам данных нет." }}</div>

      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th class="checkbox-col">
                <input :checked="allVisibleSelected" type="checkbox" @change="toggleAllVisible" />
              </th>
              <th>Название</th>
              <th>IP-адрес логов</th>
              <th>Состояние</th>
              <th>Подключен</th>
              <th>Мониторинг</th>
              <th>Вид логов</th>
            </tr>
          </thead>

          <tbody>
            <tr v-for="device in filteredDevices" :key="device.deviceId" :class="{ 'row-alert': device.hasProblems }">
              <td class="checkbox-col">
                <input
                  :checked="selectedIds.has(device.deviceId)"
                  type="checkbox"
                  @change="toggleRowSelection(device.deviceId)"
                />
              </td>

              <td>
                <RouterLink :to="{ name: 'logsDeviceDetails', params: { id: device.deviceId } }" class="device-link">
                  {{ device.deviceName }}
                </RouterLink>
                <small>{{ device.regionName }} / {{ device.datacenterName }}<span v-if="device.rackName"> / {{ device.rackName }}</span></small>
              </td>

              <td class="mono">
                <div>{{ device.sourceIp ?? "—" }}</div>
                <small>mgmt: {{ device.managementIp ?? "—" }}</small>
              </td>

              <td>
                <span class="status-pill" :class="statusClass(device.status)">{{ device.status }}</span>
                <div v-if="device.lastSeverity" class="severity-mark">
                  <span class="severity-dot" :class="severityClass(device.lastSeverity)"></span>
                  <small>{{ device.lastSeverity }}</small>
                </div>
              </td>

              <td>
                <span class="connected-pill" :class="{ off: !device.isConnected }">
                  {{ device.isConnected ? "Да" : "Нет" }}
                </span>
                <small v-if="device.lastLogAt">{{ dayjs(device.lastLogAt).format("YYYY-MM-DD HH:mm:ss") }}</small>
              </td>

              <td>
                <span class="monitoring-pill" :class="{ off: !device.monitoringEnabled }">
                  {{ device.monitoringEnabled ? "Включен" : "Выключен" }}
                </span>
                <small>
                  SNMP:
                  <span :class="device.snmpEnabled && device.snmpConnected ? 'snmp-ok' : 'snmp-off'">
                    {{ device.snmpEnabled ? (device.snmpConnected ? "подключен" : "нет связи") : "выкл." }}
                  </span>
                </small>
              </td>

              <td>
                <div class="types">
                  <span v-for="type in device.logTypes" :key="`${device.deviceId}-${type}`" class="type-chip">{{ type }}</span>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>

<style scoped>
.logs-page {
  padding: 1rem;
  min-width: 0;
}

.page-header {
  display: flex;
  justify-content: space-between;
  gap: 0.9rem;
  align-items: flex-end;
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
  margin: 0.2rem 0 0;
}

.toolbar {
  display: grid;
  grid-template-columns: minmax(220px, 360px) repeat(3, minmax(140px, 170px)) auto;
  gap: 0.45rem;
  align-items: center;
}

.toolbar input,
.toolbar select {
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.66rem;
  background: rgba(6, 20, 36, 0.88);
  color: var(--text-main);
  padding: 0.5rem 0.65rem;
  font: inherit;
}

.toolbar button {
  border: 1px solid rgba(103, 232, 249, 0.26);
  border-radius: 0.66rem;
  background: linear-gradient(130deg, rgba(6, 182, 212, 0.2), rgba(250, 204, 21, 0.18));
  color: var(--text-main);
  font: inherit;
  padding: 0.5rem 0.8rem;
  cursor: pointer;
}

.meta-row {
  margin-top: 0.7rem;
  display: flex;
  gap: 1rem;
  color: var(--text-subtle);
}

.panel {
  margin-top: 0.7rem;
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.95rem;
  background: linear-gradient(155deg, rgba(8, 28, 52, 0.82), rgba(6, 17, 31, 0.84));
  padding: 0.75rem;
}

.state {
  padding: 0.8rem;
  border-radius: 0.7rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-subtle);
}

.table-wrap {
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 0.74rem;
  overflow: auto;
}

table {
  width: 100%;
  min-width: 1080px;
  border-collapse: collapse;
}

th,
td {
  text-align: left;
  vertical-align: top;
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
  padding: 0.56rem 0.62rem;
}

tbody tr.row-alert {
  background: rgba(248, 113, 113, 0.08);
  box-shadow: inset 0 0 0 1px rgba(248, 113, 113, 0.18);
}

th {
  font-size: 0.72rem;
  text-transform: uppercase;
  letter-spacing: 0.08rem;
  color: var(--text-subtle);
}

.checkbox-col {
  width: 44px;
}

.device-link {
  color: var(--text-main);
  text-decoration: none;
  font-weight: 600;
}

.device-link:hover {
  color: var(--accent-cyan-soft);
}

small {
  display: block;
  margin-top: 0.15rem;
  color: var(--text-subtle);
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
  padding: 0.18rem 0.5rem;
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
  background: rgba(148, 163, 184, 0.2);
}

.connected-pill {
  background: rgba(34, 197, 94, 0.2);
}

.connected-pill.off {
  background: rgba(148, 163, 184, 0.2);
}

.monitoring-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  border: 1px solid rgba(255, 255, 255, 0.16);
  padding: 0.18rem 0.5rem;
  font-size: 0.78rem;
  background: rgba(34, 197, 94, 0.2);
}

.monitoring-pill.off {
  background: rgba(148, 163, 184, 0.2);
}

.snmp-ok {
  color: #86efac;
}

.snmp-off {
  color: #fca5a5;
}

.severity-mark {
  margin-top: 0.26rem;
  display: inline-flex;
  align-items: center;
  gap: 0.32rem;
}

.severity-dot {
  width: 0.5rem;
  height: 0.5rem;
  border-radius: 50%;
  background: #60a5fa;
}

.severity-dot.critical {
  background: #ef4444;
}

.severity-dot.error {
  background: #f97316;
}

.severity-dot.warning {
  background: #facc15;
}

.severity-dot.debug {
  background: #94a3b8;
}

.types {
  display: flex;
  flex-wrap: wrap;
  gap: 0.28rem;
}

.type-chip {
  border: 1px solid rgba(103, 232, 249, 0.24);
  background: rgba(6, 182, 212, 0.12);
  border-radius: 999px;
  font-size: 0.74rem;
  padding: 0.15rem 0.45rem;
}

@media (max-width: 1320px) {
  .toolbar {
    grid-template-columns: 1fr 1fr;
  }
}
</style>
