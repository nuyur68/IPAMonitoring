<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";

import type { WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";
import { buildDatedExcelFileName, exportTableToExcel } from "@/modules/ipam/utils/excelExport";
import { matchesSmartSearch } from "@/modules/ipam/utils/search";

const workspaceStore = useIpamWorkspaceStore();
const query = ref("");

const resourceTitleMap: Record<string, string> = {
  regions: "Регионы",
  datacenters: "ЦОДы",
  racks: "Стойки",
  devices: "Устройства",
  cables: "Кабели",
  interfaces: "Интерфейсы",
  prefixes: "Префиксы",
  ipAddresses: "IP-адреса",
  vlans: "VLAN",
  vpnTunnels: "Туннели",
  corporateVpns: "Корпоративный VPN",
  virtualMachines: "VM"
};

const actionTitleMap: Record<string, string> = {
  added: "Добавлено",
  updated: "Обновлено",
  deleted: "Удалено"
};

const validResourceKeys = new Set<WorkspaceResourceKey>([
  "regions",
  "datacenters",
  "racks",
  "devices",
  "cables",
  "interfaces",
  "prefixes",
  "ipAddresses",
  "vlans",
  "vpnTunnels",
  "corporateVpns",
  "virtualMachines"
]);

const visibleRows = computed(() => {
  return workspaceStore.changeJournal.filter((entry) =>
    matchesSmartSearch(query.value, [
      entry.userLogin,
      entry.userFullName,
      entry.action,
      entry.resource,
      entry.entityName,
      entry.happenedAt
    ])
  );
});

onMounted(async () => {
  await workspaceStore.loadChangeJournal();
});

function actionLabel(action: string) {
  return actionTitleMap[action] ?? action;
}

function resourceLabel(resource: string) {
  return resourceTitleMap[resource] ?? resource;
}

function toEntityRoute(resource: string, id: string) {
  if (!validResourceKeys.has(resource as WorkspaceResourceKey)) {
    return null;
  }

  if (resource === "racks") {
    return {
      name: "rackDetails",
      params: {
        id
      }
    };
  }

  return {
    name: "entityDetails",
    params: {
      resource,
      id
    }
  };
}

function exportRows() {
  exportTableToExcel({
    fileName: buildDatedExcelFileName("IPAM_change_journal"),
    sheetName: "Журнал изменений",
    headers: ["Дата и время", "Логин", "Полное имя", "Действие", "Раздел", "Объект"],
    rows: visibleRows.value.map((entry) => [
      new Date(entry.happenedAt).toLocaleString("ru-RU"),
      entry.userLogin,
      entry.userFullName,
      actionLabel(entry.action),
      resourceLabel(entry.resource),
      entry.entityName
    ])
  });
}
</script>

<template>
  <section class="page">
    <header class="page-header">
      <h3>Журнал изменений</h3>
      <button type="button" class="action-button" @click="exportRows">Экспорт</button>
    </header>

    <div class="panel">
      <div class="toolbar">
        <span class="count-pill">Записей: {{ visibleRows.length }}</span>
        <input v-model="query" type="search" placeholder="Поиск по журналу" />
      </div>

      <div v-if="workspaceStore.journalLoading" class="state">Загрузка журнала...</div>
      <div v-else-if="!visibleRows.length" class="state">Записи журнала не найдены.</div>

      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Дата и время</th>
              <th>Логин</th>
              <th>Полное имя</th>
              <th>Действие</th>
              <th>Раздел</th>
              <th>Объект</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="entry in visibleRows" :key="entry.id">
              <td>{{ new Date(entry.happenedAt).toLocaleString("ru-RU") }}</td>
              <td>{{ entry.userLogin }}</td>
              <td>{{ entry.userFullName }}</td>
              <td>{{ actionLabel(entry.action) }}</td>
              <td>{{ resourceLabel(entry.resource) }}</td>
              <td>
                <RouterLink
                  v-if="entry.action !== 'deleted' && entry.entityId && toEntityRoute(entry.resource, entry.entityId)"
                  :to="toEntityRoute(entry.resource, entry.entityId)!"
                  class="table-link"
                >
                  {{ entry.entityName }}
                </RouterLink>
                <span v-else>{{ entry.entityName }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>

<style scoped>
.page {
  min-width: 0;
}

.page-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 0.8rem;
  margin-bottom: 0.8rem;
}

h3 {
  margin: 0;
  font-size: 1.55rem;
}

.action-button {
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.72rem;
  padding: 0.66rem 0.88rem;
  color: var(--text-main);
  background: rgba(6, 182, 212, 0.12);
  cursor: pointer;
  font: inherit;
}

.panel {
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 1rem;
  padding: 0.85rem;
  background: linear-gradient(180deg, rgba(5, 17, 31, 0.88), rgba(3, 11, 22, 0.92));
}

.toolbar {
  display: flex;
  justify-content: space-between;
  gap: 0.8rem;
  flex-wrap: wrap;
  align-items: center;
}

.count-pill {
  border-radius: 999px;
  padding: 0.32rem 0.7rem;
  font-size: 0.82rem;
  background: rgba(255, 255, 255, 0.04);
  color: var(--text-subtle);
}

.toolbar input {
  min-width: 280px;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 0.72rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-main);
  padding: 0.68rem 0.82rem;
  font: inherit;
}

.state {
  margin-top: 0.8rem;
  border-radius: 0.8rem;
  padding: 0.78rem 0.9rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-subtle);
}

.table-wrap {
  margin-top: 0.8rem;
  overflow-x: auto;
  border: 1px solid rgba(255, 255, 255, 0.06);
  border-radius: 0.9rem;
}

table {
  width: 100%;
  border-collapse: collapse;
}

th,
td {
  padding: 0.72rem 0.75rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.06);
  text-align: left;
  vertical-align: top;
  white-space: nowrap;
}

th {
  font-size: 0.72rem;
  text-transform: uppercase;
  letter-spacing: 0.08rem;
  color: var(--text-subtle);
}

tbody tr:hover {
  background: rgba(255, 255, 255, 0.03);
}

.table-link {
  color: var(--accent-cyan-soft);
  text-decoration: none;
}

.table-link:hover {
  text-decoration: underline;
}

@media (max-width: 900px) {
  .toolbar input {
    min-width: 0;
    width: 100%;
  }
}
</style>
