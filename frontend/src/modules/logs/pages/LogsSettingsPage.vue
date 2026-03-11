<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";

import {
  getMonitoringDevices,
  getMonitoringDeviceSettings,
  updateMonitoringDeviceSettings,
  type MonitoringDeviceSettings,
  type MonitoringDeviceSummary
} from "@/modules/logs/api/logsApi";

const loading = ref(true);
const saving = ref(false);
const devices = ref<MonitoringDeviceSummary[]>([]);
const selectedDeviceId = ref("");
const settings = ref<MonitoringDeviceSettings | null>(null);
const message = ref("");

const selectedDevice = computed(() => devices.value.find(item => item.deviceId === selectedDeviceId.value) ?? null);

async function loadDevices() {
  loading.value = true;
  devices.value = await getMonitoringDevices();
  if (!selectedDeviceId.value && devices.value.length > 0) {
    selectedDeviceId.value = devices.value[0].deviceId;
  }
  loading.value = false;
}

async function loadSettings() {
  if (!selectedDeviceId.value) {
    settings.value = null;
    return;
  }

  settings.value = await getMonitoringDeviceSettings(selectedDeviceId.value);
}

async function saveSettings() {
  if (!selectedDeviceId.value || !settings.value) {
    return;
  }

  saving.value = true;
  message.value = "";

  const updated = await updateMonitoringDeviceSettings(selectedDeviceId.value, {
    monitoringEnabled: settings.value.monitoringEnabled,
    snmpEnabled: settings.value.snmpEnabled,
    snmpVersion: settings.value.snmpVersion,
    snmpHost: settings.value.snmpHost,
    snmpPort: settings.value.snmpPort,
    snmpCommunity: settings.value.snmpCommunity
  });

  saving.value = false;
  if (!updated) {
    message.value = "Не удалось сохранить настройки мониторинга.";
    return;
  }

  settings.value = updated;
  message.value = "Настройки сохранены.";
  await loadDevices();
}

watch(selectedDeviceId, loadSettings);

onMounted(async () => {
  await loadDevices();
  await loadSettings();
});
</script>

<template>
  <section class="settings-page">
    <header class="head">
      <div>
        <p class="eyebrow">Мониторинг</p>
        <h2>Настройка мониторинга</h2>
      </div>
    </header>

    <div v-if="loading" class="state">Загрузка списка устройств...</div>
    <div v-else-if="!devices.length" class="state">Устройства для настройки мониторинга не найдены.</div>

    <div v-else class="layout">
      <aside class="list">
        <button
          v-for="device in devices"
          :key="device.deviceId"
          type="button"
          class="device-item"
          :class="{ active: selectedDeviceId === device.deviceId }"
          @click="selectedDeviceId = device.deviceId"
        >
          <strong>{{ device.deviceName }}</strong>
          <small>{{ device.regionName }} / {{ device.datacenterName }}</small>
        </button>
      </aside>

      <section class="form-card" v-if="settings && selectedDevice">
        <h3>{{ selectedDevice.deviceName }}</h3>
        <small>{{ selectedDevice.regionName }} / {{ selectedDevice.datacenterName }}</small>

        <label class="switch-row">
          <span>Мониторинг включен</span>
          <input v-model="settings.monitoringEnabled" type="checkbox" />
        </label>

        <label class="switch-row">
          <span>SNMP включен</span>
          <input v-model="settings.snmpEnabled" type="checkbox" :disabled="!settings.monitoringEnabled" />
        </label>

        <div class="grid">
          <label>
            Версия SNMP
            <select v-model="settings.snmpVersion" :disabled="!settings.snmpEnabled || !settings.monitoringEnabled">
              <option value="1">1</option>
              <option value="2c">2c</option>
              <option value="3">3</option>
            </select>
          </label>
          <label>
            SNMP host
            <input v-model="settings.snmpHost" type="text" :disabled="!settings.snmpEnabled || !settings.monitoringEnabled" />
          </label>
          <label>
            SNMP порт
            <input v-model.number="settings.snmpPort" type="number" min="1" max="65535" :disabled="!settings.snmpEnabled || !settings.monitoringEnabled" />
          </label>
          <label>
            Community
            <input v-model="settings.snmpCommunity" type="text" :disabled="!settings.snmpEnabled || !settings.monitoringEnabled" />
          </label>
        </div>

        <footer class="actions">
          <button type="button" :disabled="saving" @click="saveSettings">
            {{ saving ? "Сохранение..." : "Сохранить" }}
          </button>
          <small v-if="message">{{ message }}</small>
        </footer>
      </section>
    </div>
  </section>
</template>

<style scoped>
.settings-page { padding: 1rem; }
.head { margin-bottom: 0.7rem; }
.eyebrow { margin: 0; font-family: var(--font-mono); text-transform: uppercase; letter-spacing: 0.1rem; font-size: 0.72rem; color: var(--accent-cyan-soft); }
h2 { margin: 0.2rem 0 0; }
.state { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.8rem; background: rgba(255,255,255,0.03); padding: 0.75rem; color: var(--text-subtle); }
.layout { display: grid; grid-template-columns: 320px minmax(0, 1fr); gap: 0.8rem; }
.list { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.9rem; padding: 0.5rem; background: linear-gradient(152deg, rgba(9,28,51,0.84), rgba(5,14,25,0.9)); max-height: calc(100vh - 220px); overflow: auto; display: grid; gap: 0.3rem; }
.device-item { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.62rem; padding: 0.45rem 0.55rem; background: rgba(255,255,255,0.02); color: var(--text-main); text-align: left; cursor: pointer; }
.device-item.active { border-color: rgba(6,182,212,0.45); background: linear-gradient(130deg, rgba(6,182,212,0.16), rgba(250,204,21,0.12)); }
.device-item small { display: block; margin-top: 0.15rem; color: var(--text-subtle); }
.form-card { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.9rem; background: linear-gradient(152deg, rgba(9,28,51,0.84), rgba(5,14,25,0.9)); padding: 0.75rem; display: grid; gap: 0.65rem; }
.form-card h3 { margin: 0; }
.form-card > small { color: var(--text-subtle); }
.switch-row { display: flex; align-items: center; justify-content: space-between; border: 1px solid rgba(255,255,255,0.08); border-radius: 0.62rem; padding: 0.42rem 0.52rem; background: rgba(255,255,255,0.02); }
.grid { display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem; }
label { display: grid; gap: 0.25rem; }
input, select { border: 1px solid rgba(255,255,255,0.14); border-radius: 0.66rem; background: rgba(6,20,36,0.88); color: var(--text-main); font: inherit; padding: 0.48rem 0.58rem; }
.actions { display: flex; align-items: center; gap: 0.6rem; }
.actions button { border: 1px solid rgba(103,232,249,0.26); border-radius: 0.66rem; background: linear-gradient(130deg, rgba(6,182,212,0.2), rgba(250,204,21,0.18)); color: var(--text-main); font: inherit; padding: 0.5rem 0.82rem; cursor: pointer; }
.actions small { color: var(--text-subtle); }
@media (max-width: 1150px) { .layout { grid-template-columns: 1fr; } .grid { grid-template-columns: 1fr; } }
</style>
