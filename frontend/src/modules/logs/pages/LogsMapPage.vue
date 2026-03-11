<script setup lang="ts">
import { computed, onMounted, ref } from "vue";

import { getMonitoringDevices, type MonitoringDeviceSummary } from "@/modules/logs/api/logsApi";

const loading = ref(true);
const devices = ref<MonitoringDeviceSummary[]>([]);

const groupedByRegion = computed(() => {
  const map = new Map<string, MonitoringDeviceSummary[]>();
  for (const device of devices.value) {
    const key = device.regionName;
    const existing = map.get(key) ?? [];
    existing.push(device);
    map.set(key, existing);
  }

  return Array.from(map.entries())
    .map(([region, items]) => ({
      region,
      total: items.length,
      online: items.filter(item => item.isConnected).length,
      alerts: items.filter(item => item.hasProblems).length,
      datacenters: Array.from(new Set(items.map(item => item.datacenterName))).length
    }))
    .sort((left, right) => left.region.localeCompare(right.region, "ru"));
});

async function loadMap() {
  loading.value = true;
  devices.value = await getMonitoringDevices();
  loading.value = false;
}

onMounted(loadMap);
</script>

<template>
  <section class="map-page">
    <header class="head">
      <div>
        <p class="eyebrow">Мониторинг</p>
        <h2>Карта</h2>
      </div>
      <button type="button" @click="loadMap">Обновить</button>
    </header>

    <div v-if="loading" class="state">Загрузка карты мониторинга...</div>
    <div v-else-if="!groupedByRegion.length" class="state">Данные по устройствам отсутствуют.</div>

    <div v-else class="cards">
      <article v-for="item in groupedByRegion" :key="item.region" class="card" :class="{ alert: item.alerts > 0 }">
        <h3>{{ item.region }}</h3>
        <div class="metrics">
          <div><span>Устройств</span><strong>{{ item.total }}</strong></div>
          <div><span>Онлайн</span><strong>{{ item.online }}</strong></div>
          <div><span>Проблемы</span><strong>{{ item.alerts }}</strong></div>
          <div><span>ЦОДов</span><strong>{{ item.datacenters }}</strong></div>
        </div>
      </article>
    </div>
  </section>
</template>

<style scoped>
.map-page { padding: 1rem; }
.head { display: flex; justify-content: space-between; align-items: end; margin-bottom: 0.8rem; }
.eyebrow { margin: 0; font-family: var(--font-mono); text-transform: uppercase; letter-spacing: 0.1rem; font-size: 0.72rem; color: var(--accent-cyan-soft); }
h2 { margin: 0.2rem 0 0; }
button { border: 1px solid rgba(103, 232, 249, 0.26); border-radius: 0.66rem; background: linear-gradient(130deg, rgba(6, 182, 212, 0.2), rgba(250, 204, 21, 0.18)); color: var(--text-main); font: inherit; padding: 0.5rem 0.82rem; cursor: pointer; }
.state { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.8rem; background: rgba(255,255,255,0.03); padding: 0.75rem; color: var(--text-subtle); }
.cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: 0.7rem; }
.card { border: 1px solid rgba(255,255,255,0.1); border-radius: 0.9rem; background: linear-gradient(152deg, rgba(9,28,51,0.84), rgba(5,14,25,0.9)); padding: 0.72rem; }
.card.alert { border-color: rgba(248,113,113,0.35); box-shadow: inset 0 0 0 1px rgba(248,113,113,0.2); }
.card h3 { margin: 0 0 0.5rem; }
.metrics { display: grid; grid-template-columns: 1fr 1fr; gap: 0.35rem; }
.metrics div { border: 1px solid rgba(255,255,255,0.08); border-radius: 0.62rem; padding: 0.35rem 0.45rem; background: rgba(255,255,255,0.02); display: flex; justify-content: space-between; align-items: baseline; }
.metrics span { color: var(--text-subtle); font-size: 0.78rem; }
</style>
