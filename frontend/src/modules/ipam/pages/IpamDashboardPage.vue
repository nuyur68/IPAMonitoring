<script setup lang="ts">
import { computed, onMounted, ref } from "vue";

import { getNetworkSegments, type NetworkSegment } from "@/modules/ipam/api/ipamApi";

const loading = ref(true);
const segments = ref<NetworkSegment[]>([]);

const totalAddresses = computed(() => segments.value.reduce((acc, item) => acc + item.totalAddresses, 0));
const usedAddresses = computed(() => segments.value.reduce((acc, item) => acc + item.usedAddresses, 0));
const utilization = computed(() => {
  if (!totalAddresses.value) {
    return 0;
  }

  return Number(((usedAddresses.value / totalAddresses.value) * 100).toFixed(2));
});

onMounted(async () => {
  segments.value = await getNetworkSegments();
  loading.value = false;
});
</script>

<template>
  <section class="page">
    <header class="page-header">
      <div>
        <p class="eyebrow">IP Space Control</p>
        <h2>IPAM Segments</h2>
      </div>

      <div class="stats">
        <div>
          <p>Total</p>
          <strong>{{ totalAddresses }}</strong>
        </div>
        <div>
          <p>Used</p>
          <strong>{{ usedAddresses }}</strong>
        </div>
        <div>
          <p>Utilization</p>
          <strong>{{ utilization }}%</strong>
        </div>
      </div>
    </header>

    <div v-if="loading" class="loading">Loading IPAM snapshot...</div>

    <div v-else class="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Subnet</th>
            <th>Site</th>
            <th>Tenant</th>
            <th>VRF</th>
            <th>Usage</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="segment in segments" :key="segment.id">
            <td class="mono">{{ segment.cidr }}</td>
            <td>{{ segment.site }}</td>
            <td>{{ segment.tenant }}</td>
            <td>{{ segment.vrf }}</td>
            <td>
              <div class="usage-row">
                <div class="progress">
                  <span :style="{ width: `${segment.utilizationPercent}%` }"></span>
                </div>
                <small>{{ segment.usedAddresses }}/{{ segment.totalAddresses }} ({{ segment.utilizationPercent }}%)</small>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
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
  align-items: flex-end;
  gap: 1rem;
  flex-wrap: wrap;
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

.stats {
  display: grid;
  grid-template-columns: repeat(3, minmax(90px, 1fr));
  gap: 0.7rem;
}

.stats div {
  border-radius: 0.75rem;
  border: 1px solid rgba(255, 255, 255, 0.11);
  padding: 0.55rem 0.7rem;
  background: rgba(255, 255, 255, 0.03);
}

.stats p {
  margin: 0;
  color: var(--text-subtle);
  font-size: 0.75rem;
}

.stats strong {
  display: block;
  margin-top: 0.25rem;
  font-size: 1.1rem;
}

.loading {
  margin-top: 1rem;
  padding: 0.9rem;
  border-radius: 0.75rem;
  background: rgba(255, 255, 255, 0.03);
}

.table-wrap {
  margin-top: 1rem;
  overflow-x: auto;
  border-radius: 0.9rem;
  border: 1px solid rgba(255, 255, 255, 0.08);
  background: rgba(3, 12, 24, 0.75);
}

table {
  width: 100%;
  border-collapse: collapse;
}

th,
td {
  text-align: left;
  padding: 0.8rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.06);
}

th {
  font-size: 0.78rem;
  text-transform: uppercase;
  letter-spacing: 0.08rem;
  color: var(--text-subtle);
}

.mono {
  font-family: var(--font-mono);
}

.usage-row {
  display: grid;
  gap: 0.35rem;
}

.progress {
  height: 0.45rem;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.08);
  overflow: hidden;
}

.progress span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: linear-gradient(90deg, #06b6d4, #facc15);
}

small {
  color: var(--text-subtle);
}
</style>
