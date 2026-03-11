<script setup lang="ts">
import { computed, onMounted } from "vue";
import { RouterLink, type RouteLocationRaw } from "vue-router";

import { useAuthStore } from "@/modules/auth/stores/authStore";
import type { WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";

const authStore = useAuthStore();
const workspaceStore = useIpamWorkspaceStore();

const profile = computed(() => ({
  login: authStore.user?.login ?? "—",
  role: authStore.user?.role ?? "—",
  fullName: authStore.user?.fullName ?? "—",
  email: authStore.user?.email ?? "—",
  lastLogin: new Date().toISOString()
}));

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

const userActions = computed(() => {
  return workspaceStore.changeJournal.filter((entry) => entry.userLogin === profile.value.login);
});

onMounted(async () => {
  if (!authStore.user) {
    await authStore.refreshProfile();
  }

  await workspaceStore.loadChangeJournal(authStore.user?.login);
});

function actionLabel(action: string): string {
  return actionTitleMap[action] ?? action;
}

function toEntityRoute(resource: string, id: string): RouteLocationRaw | null {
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
</script>

<template>
  <section class="profile-page">
    <div class="layout">
      <article class="card profile-info-card">
        <h3>Профиль пользователя</h3>
        <dl>
          <div>
            <dt>Логин</dt>
            <dd>{{ profile.login }}</dd>
          </div>
          <div>
            <dt>Роль</dt>
            <dd>{{ profile.role }}</dd>
          </div>
          <div>
            <dt>Полное имя</dt>
            <dd>{{ profile.fullName }}</dd>
          </div>
          <div>
            <dt>Почта</dt>
            <dd>{{ profile.email }}</dd>
          </div>
          <div>
            <dt>Последний вход в систему</dt>
            <dd>{{ new Date(profile.lastLogin).toLocaleString("ru-RU") }}</dd>
          </div>
        </dl>
      </article>

      <article class="card profile-actions-card">
        <h3>Действия пользователя</h3>

        <div v-if="workspaceStore.journalLoading" class="state">Загрузка действий...</div>
        <div v-else-if="!userActions.length" class="state">Для пользователя пока нет записей.</div>

        <div v-else class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Дата и время</th>
                <th>Действие</th>
                <th>Объект</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="entry in userActions" :key="entry.id">
                <td>{{ new Date(entry.happenedAt).toLocaleString("ru-RU") }}</td>
                <td>{{ actionLabel(entry.action) }}</td>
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
      </article>
    </div>
  </section>
</template>

<style scoped>
.profile-page {
  min-width: 0;
}

.layout {
  display: grid;
  gap: 0.8rem;
  grid-template-columns: minmax(280px, 420px) minmax(0, 1fr);
}

.card {
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 0.9rem;
  padding: 0.85rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.86), rgba(5, 13, 24, 0.9));
}

h3 {
  margin-top: 0;
}

dl {
  margin: 0;
  display: grid;
  gap: 0.65rem;
}

dt {
  color: var(--text-subtle);
  font-size: 0.82rem;
}

dd {
  margin: 0.2rem 0 0;
}

.state {
  border-radius: 0.8rem;
  padding: 0.78rem 0.9rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-subtle);
}

.table-wrap {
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

@media (max-width: 1020px) {
  .layout {
    grid-template-columns: 1fr;
  }
}
</style>
