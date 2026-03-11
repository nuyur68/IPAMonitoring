<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, RouterView, useRoute, useRouter } from "vue-router";

import { useAuthStore } from "@/modules/auth/stores/authStore";
import { workspaceMenuGroups, workspaceStandaloneItems, type WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";
import { monitoringMenuGroups, monitoringStandaloneItems } from "@/modules/logs/config/navigation";
import { matchesSmartSearch } from "@/modules/ipam/utils/search";

interface SearchResult {
  id: string;
  resource: WorkspaceResourceKey;
  title: string;
  section: string;
  description: string;
}

type AppMode = "ipam" | "monitoring";

const monitoringRouteNames = new Set(["logs", "logsDevices", "logsDeviceDetails"]);

const route = useRoute();
const router = useRouter();
const authStore = useAuthStore();
const workspaceStore = useIpamWorkspaceStore();

const globalQuery = ref("");
const profileMenuOpen = ref(false);

const expandedGroups = ref<Record<string, boolean>>({
  organization: false,
  devices: false,
  ipam: false,
  vpn: false
});
const monitoringExpandedGroups = ref<Record<string, boolean>>({
  monitoringDevices: false
});

const isLoginRoute = computed(() => route.name === "login");
const currentUser = computed(() => ({
  login: authStore.user?.login ?? "",
  role: authStore.user?.role ?? ""
}));

const appMode = computed<AppMode>(() => {
  return monitoringRouteNames.has(String(route.name ?? "")) ? "monitoring" : "ipam";
});

const isIpamMode = computed(() => appMode.value === "ipam");

const activeMenuGroups = computed(() => (isIpamMode.value ? workspaceMenuGroups : monitoringMenuGroups));
const activeStandaloneItems = computed(() => (isIpamMode.value ? workspaceStandaloneItems : monitoringStandaloneItems));

const brandTitle = computed(() => (isIpamMode.value ? "IPAMonitoring" : "Monitoring"));
const brandEyebrow = computed(() => (isIpamMode.value ? "IPAMONITORING" : "MONITORING CENTER"));

const searchResults = computed<SearchResult[]>(() => {
  if (!isIpamMode.value || !globalQuery.value.trim() || !authStore.isAuthenticated) {
    return [];
  }

  const snapshot = workspaceStore.snapshot;
  const candidates: SearchResult[] = [
    ...snapshot.regions.map((item) => ({
      id: item.id,
      resource: "regions" as WorkspaceResourceKey,
      title: item.name,
      section: "Регионы",
      description: item.description
    })),
    ...snapshot.datacenters.map((item) => ({
      id: item.id,
      resource: "datacenters" as WorkspaceResourceKey,
      title: item.name,
      section: "ЦОДы",
      description: `${item.regionName} · ${item.address}`
    })),
    ...snapshot.racks.map((item) => ({
      id: item.id,
      resource: "racks" as WorkspaceResourceKey,
      title: item.name,
      section: "Стойки",
      description: `${item.datacenterName} · ${item.identifier}`
    })),
    ...snapshot.devices.map((item) => ({
      id: item.id,
      resource: "devices" as WorkspaceResourceKey,
      title: item.name,
      section: "Устройства",
      description: `${item.category} · ${item.datacenterName}`
    })),
    ...snapshot.cables.map((item) => ({
      id: item.id,
      resource: "cables" as WorkspaceResourceKey,
      title: item.name,
      section: "Кабели",
      description: `${item.deviceName} · ${item.interfaceName ?? "Без интерфейса"}`
    })),
    ...snapshot.deviceInterfaces.map((item) => ({
      id: item.id,
      resource: "interfaces" as WorkspaceResourceKey,
      title: item.name,
      section: "Интерфейсы",
      description: `${item.deviceName} · ${item.interfaceType}`
    })),
    ...snapshot.prefixes.map((item) => ({
      id: item.id,
      resource: "prefixes" as WorkspaceResourceKey,
      title: item.prefix,
      section: "Префиксы",
      description: `${item.datacenterName} · потомков: ${item.childCount}`
    })),
    ...snapshot.ipAddresses.map((item) => ({
      id: item.id,
      resource: "ipAddresses" as WorkspaceResourceKey,
      title: item.address,
      section: "IP-адреса",
      description: `${item.prefix} · ${item.service || "без сервиса"}`
    })),
    ...snapshot.vlans.map((item) => ({
      id: item.id,
      resource: "vlans" as WorkspaceResourceKey,
      title: `${item.number} ${item.name}`,
      section: "VLAN",
      description: `${item.datacenterName} · ${item.prefix ?? "без префикса"}`
    })),
    ...snapshot.vpnTunnels.map((item) => ({
      id: item.id,
      resource: "vpnTunnels" as WorkspaceResourceKey,
      title: item.name,
      section: "Туннели",
      description: `${item.vpnType} · ${item.deviceName}`
    })),
    ...snapshot.corporateVpns.map((item) => ({
      id: item.id,
      resource: "corporateVpns" as WorkspaceResourceKey,
      title: item.name,
      section: "Корпоративный VPN",
      description: `${item.vpnType} · устройств: ${item.deviceCount}`
    })),
    ...snapshot.virtualMachines.map((item) => ({
      id: item.id,
      resource: "virtualMachines" as WorkspaceResourceKey,
      title: item.name,
      section: "VM",
      description: `${item.clusterName} · ${item.datacenterName}`
    }))
  ];

  return candidates
    .filter((item) => matchesSmartSearch(globalQuery.value, [item.title, item.section, item.description]))
    .slice(0, 12);
});

function toggleGroup(groupKey: string) {
  if (isIpamMode.value) {
    expandedGroups.value[groupKey] = !expandedGroups.value[groupKey];
    return;
  }

  monitoringExpandedGroups.value[groupKey] = !monitoringExpandedGroups.value[groupKey];
}

function isGroupExpanded(groupKey: string): boolean {
  return isIpamMode.value
    ? Boolean(expandedGroups.value[groupKey])
    : Boolean(monitoringExpandedGroups.value[groupKey]);
}

function clearGlobalSearch() {
  globalQuery.value = "";
}

function openEntity(resource: WorkspaceResourceKey, id: string) {
  if (resource === "racks") {
    router.push({ name: "rackDetails", params: { id } });
    return;
  }

  router.push({
    name: "entityDetails",
    params: {
      resource,
      id
    }
  });
}

function openSearchResult(item: SearchResult) {
  clearGlobalSearch();
  openEntity(item.resource, item.id);
}

function switchMode(nextMode: AppMode) {
  if (nextMode === appMode.value) {
    return;
  }

  if (nextMode === "monitoring") {
    router.push({ name: "logsDevices" });
    return;
  }

  router.push({ name: "prefixes" });
}

function toggleProfileMenu() {
  profileMenuOpen.value = !profileMenuOpen.value;
}

function openProfile() {
  profileMenuOpen.value = false;
  router.push({ name: "profile" });
}

async function logoutCurrentUser() {
  profileMenuOpen.value = false;
  await authStore.logout();
  workspaceStore.$reset();
  clearGlobalSearch();
  router.push({ name: "login" });
}

onMounted(async () => {
  authStore.restoreFromStorage();

  if (authStore.accessToken) {
    const validSession = await authStore.refreshProfile();
    if (!validSession) {
      return;
    }

    workspaceStore.ensureLoaded();
  }
});

watch(
  () => route.fullPath,
  () => {
    profileMenuOpen.value = false;

    if (!isIpamMode.value) {
      clearGlobalSearch();
    }
  }
);
</script>

<template>
  <RouterView v-if="isLoginRoute" />

  <div v-else class="app-shell" :class="`mode-${appMode}`">
    <aside class="sidebar">
      <div class="brand-card">
        <div class="brand-mark" aria-hidden="true">
          <svg v-if="isIpamMode" viewBox="0 0 64 64" role="img">
            <defs>
              <linearGradient id="brand-gradient-ipam" x1="0%" x2="100%" y1="0%" y2="100%">
                <stop offset="0%" stop-color="#67e8f9" />
                <stop offset="100%" stop-color="#facc15" />
              </linearGradient>
            </defs>
            <path d="M12 14h12v12H12zM40 10h12v12H40zM38 38h14v14H38zM14 40h10v10H14z" fill="none" stroke="url(#brand-gradient-ipam)" stroke-width="3" />
            <path d="M24 20h16M46 22v16M22 40V26M24 44h14" fill="none" stroke="url(#brand-gradient-ipam)" stroke-linecap="round" stroke-width="3" />
            <circle cx="24" cy="20" r="3" fill="#67e8f9" />
            <circle cx="46" cy="22" r="3" fill="#67e8f9" />
            <circle cx="22" cy="40" r="3" fill="#67e8f9" />
            <circle cx="38" cy="44" r="3" fill="#facc15" />
          </svg>

          <svg v-else viewBox="0 0 64 64" role="img">
            <defs>
              <linearGradient id="brand-gradient-monitoring" x1="0%" x2="100%" y1="0%" y2="100%">
                <stop offset="0%" stop-color="#67e8f9" />
                <stop offset="100%" stop-color="#10b981" />
              </linearGradient>
            </defs>
            <path d="M10 46h44M14 42V30l8-8 10 6 10-12 8 8v18" fill="none" stroke="url(#brand-gradient-monitoring)" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" />
            <circle cx="22" cy="22" r="3" fill="#67e8f9" />
            <circle cx="32" cy="28" r="3" fill="#67e8f9" />
            <circle cx="42" cy="16" r="3" fill="#10b981" />
            <rect x="12" y="10" width="40" height="40" rx="8" ry="8" fill="none" stroke="url(#brand-gradient-monitoring)" stroke-width="2" opacity="0.55" />
          </svg>
        </div>

        <div class="brand-text">
          <p class="brand-eyebrow">{{ brandEyebrow }}</p>
          <h1>{{ brandTitle }}</h1>
        </div>
      </div>

      <nav class="menu">
        <section v-for="group in activeMenuGroups" :key="group.key" class="menu-group">
          <button class="group-toggle" type="button" @click="toggleGroup(group.key)">
            <span class="group-label">{{ group.label }}</span>
            <span class="group-chevron">{{ isGroupExpanded(group.key) ? "▴" : "▾" }}</span>
          </button>

          <div v-show="isGroupExpanded(group.key)" class="group-items">
            <RouterLink
              v-for="item in group.items"
              :key="item.routeName"
              :to="{ name: item.routeName }"
              class="menu-link"
              :title="item.label"
            >
              {{ item.label }}
            </RouterLink>
          </div>
        </section>

        <section v-if="activeStandaloneItems.length" class="menu-group standalone">
          <RouterLink
            v-for="item in activeStandaloneItems"
            :key="item.routeName"
            :to="{ name: item.routeName }"
            class="menu-link"
            :title="item.label"
          >
            {{ item.label }}
          </RouterLink>
        </section>
      </nav>
    </aside>

    <div class="content-shell">
      <div class="topline">
        <header class="topbar-main">
          <div class="mode-switch" :class="{ monitoring: appMode === 'monitoring' }" role="tablist" aria-label="Режим платформы">
            <button
              type="button"
              role="tab"
              :aria-selected="appMode === 'ipam'"
              :class="{ active: appMode === 'ipam' }"
              @click="switchMode('ipam')"
            >
              IPAM
            </button>
            <button
              type="button"
              role="tab"
              :aria-selected="appMode === 'monitoring'"
              :class="{ active: appMode === 'monitoring' }"
              @click="switchMode('monitoring')"
            >
              Monitoring
            </button>
          </div>

          <div v-if="isIpamMode" class="search-box">
            <input
              v-model="globalQuery"
              type="search"
              placeholder="Глобальный поиск"
            />

            <div v-if="searchResults.length" class="search-results">
              <button
                v-for="item in searchResults"
                :key="`${item.resource}-${item.id}`"
                type="button"
                @click="openSearchResult(item)"
              >
                <strong>{{ item.title }}</strong>
                <span>{{ item.section }}</span>
                <small>{{ item.description }}</small>
              </button>
            </div>
          </div>
          <div v-else class="topbar-spacer" aria-hidden="true"></div>
        </header>

        <aside class="profile-panel">
          <button type="button" class="profile-trigger" @click="toggleProfileMenu">
            <span class="profile-meta">
              <strong>{{ currentUser.login }}</strong>
              <small>{{ currentUser.role }}</small>
            </span>
            <span class="profile-chevron">{{ profileMenuOpen ? "▴" : "▾" }}</span>
          </button>

          <div v-if="profileMenuOpen" class="profile-menu">
            <button type="button" @click="openProfile">Профиль</button>
            <button type="button" @click="logoutCurrentUser">Выйти</button>
          </div>
        </aside>
      </div>

      <div v-if="isIpamMode && workspaceStore.errorMessage" class="banner error-banner">
        {{ workspaceStore.errorMessage }}
      </div>

      <main class="workspace">
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.app-shell {
  min-height: 100vh;
  display: grid;
  gap: 0.9rem;
  padding: 0.9rem;
}

.app-shell.mode-ipam {
  grid-template-columns: 280px minmax(0, 1fr);
}

.app-shell.mode-monitoring {
  grid-template-columns: 280px minmax(0, 1fr);
}

.sidebar {
  min-width: 0;
  display: grid;
  grid-template-rows: auto 1fr;
  gap: 0.85rem;
  border: 1px solid rgba(103, 232, 249, 0.12);
  border-radius: 1.1rem;
  padding: 0.95rem;
  background:
    linear-gradient(180deg, rgba(10, 26, 48, 0.96), rgba(4, 12, 24, 0.96)),
    radial-gradient(circle at top left, rgba(6, 182, 212, 0.18), transparent 40%);
}

.brand-card {
  min-width: 0;
  display: grid;
  grid-template-columns: 64px minmax(0, 1fr);
  gap: 0.75rem;
  align-items: center;
}

.brand-mark {
  width: 64px;
  height: 64px;
  padding: 0.42rem;
  border-radius: 0.95rem;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.06);
}

.brand-mark svg {
  width: 100%;
  height: 100%;
}

.brand-text {
  min-width: 0;
}

.brand-eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.12rem;
  font-size: 0.66rem;
  color: var(--accent-cyan-soft);
}

h1 {
  margin: 0.18rem 0 0;
  font-size: 2rem;
  line-height: 1.1;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.menu {
  overflow: auto;
  padding-right: 0.2rem;
}

.menu-group {
  margin-bottom: 0.8rem;
}

.group-toggle {
  width: 100%;
  display: flex;
  justify-content: space-between;
  align-items: center;
  border: 1px solid rgba(103, 232, 249, 0.28);
  border-radius: 0.75rem;
  padding: 0.58rem 0.7rem;
  background: linear-gradient(110deg, rgba(8, 26, 48, 0.82), rgba(5, 16, 32, 0.9));
  color: var(--text-main);
  cursor: pointer;
  font: inherit;
  gap: 0.5rem;
}

.group-label {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.04rem;
  font-size: 0.78rem;
}

.group-chevron {
  flex: 0 0 auto;
  font-size: 0.9rem;
  line-height: 1;
  color: var(--accent-cyan-soft);
}

.group-items,
.standalone {
  display: grid;
  gap: 0.25rem;
  margin-top: 0.42rem;
}

.menu-link {
  min-width: 0;
  text-decoration: none;
  color: var(--text-main);
  padding: 0.56rem 0.7rem;
  border-radius: 0.65rem;
  border: 1px solid transparent;
  background: rgba(255, 255, 255, 0.02);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.menu-link.router-link-active {
  border-color: rgba(6, 182, 212, 0.35);
  background: linear-gradient(135deg, rgba(6, 182, 212, 0.18), rgba(250, 204, 21, 0.12));
}

.content-shell {
  min-width: 0;
  display: grid;
  grid-template-rows: auto auto 1fr;
  gap: 0.8rem;
}

.topline {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 280px;
  gap: 0.85rem;
  align-items: start;
}

.topbar-main {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(220px, 300px) minmax(260px, 520px);
  gap: 0.9rem;
  align-items: center;
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 1.05rem;
  padding: 0.8rem 1rem;
  background: linear-gradient(140deg, rgba(11, 25, 47, 0.9), rgba(6, 17, 36, 0.88));
}

.mode-switch {
  position: relative;
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0;
  border: 1px solid rgba(103, 232, 249, 0.22);
  border-radius: 999px;
  padding: 0.26rem;
  background: rgba(4, 13, 25, 0.9);
}

.mode-switch::before {
  content: "";
  position: absolute;
  top: 0.26rem;
  bottom: 0.26rem;
  left: 0.26rem;
  width: calc(50% - 0.26rem);
  border-radius: 999px;
  background: linear-gradient(120deg, rgba(6, 182, 212, 0.34), rgba(250, 204, 21, 0.3));
  box-shadow: 0 6px 16px rgba(6, 182, 212, 0.25);
  transition: transform 0.24s ease;
}

.mode-switch.monitoring::before {
  transform: translateX(100%);
}

.mode-switch button {
  position: relative;
  z-index: 1;
  border: 0;
  background: transparent;
  color: var(--text-subtle);
  font: inherit;
  font-weight: 600;
  padding: 0.55rem 0.75rem;
  border-radius: 999px;
  cursor: pointer;
}

.mode-switch button.active {
  color: var(--text-main);
}

.search-box {
  min-width: 0;
  position: relative;
}

.search-box input {
  width: 100%;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 0.8rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-main);
  padding: 0.72rem 0.88rem;
  font: inherit;
}

.search-box input::placeholder {
  color: var(--text-subtle);
}

.search-results {
  position: absolute;
  inset: calc(100% + 0.4rem) 0 auto 0;
  display: grid;
  gap: 0.35rem;
  padding: 0.55rem;
  border: 1px solid rgba(103, 232, 249, 0.14);
  border-radius: 0.9rem;
  background: rgba(6, 15, 27, 0.98);
  z-index: 10;
  box-shadow: 0 20px 50px rgba(0, 0, 0, 0.32);
}

.search-results button {
  text-align: left;
  padding: 0.65rem 0.75rem;
  border-radius: 0.7rem;
  border: 1px solid transparent;
  background: rgba(255, 255, 255, 0.02);
  color: var(--text-main);
  cursor: pointer;
}

.search-results button:hover {
  border-color: rgba(6, 182, 212, 0.35);
}

.search-results strong,
.search-results span,
.search-results small {
  display: block;
}

.search-results span,
.search-results small {
  margin-top: 0.14rem;
  color: var(--text-subtle);
}

.topbar-spacer {
  width: 100%;
}

.profile-panel {
  position: relative;
  min-width: 0;
  border: 1px solid rgba(103, 232, 249, 0.18);
  border-radius: 0.95rem;
  background: linear-gradient(145deg, rgba(9, 24, 43, 0.82), rgba(5, 13, 24, 0.92));
  padding: 0.45rem;
}

.profile-trigger {
  width: 100%;
  border: 0;
  background: transparent;
  color: var(--text-main);
  font: inherit;
  cursor: pointer;
  padding: 0.58rem 0.72rem;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.6rem;
  border-radius: 0.7rem;
}

.profile-trigger:hover {
  background: rgba(255, 255, 255, 0.03);
}

.profile-meta {
  display: grid;
  text-align: left;
  min-width: 0;
}

.profile-meta strong,
.profile-meta small {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.profile-meta small {
  color: var(--text-subtle);
  font-size: 0.78rem;
}

.profile-chevron {
  flex: 0 0 auto;
}

.profile-menu {
  position: absolute;
  left: 0.45rem;
  right: 0.45rem;
  top: calc(100% + 0.3rem);
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.8rem;
  background: rgba(4, 12, 22, 0.98);
  display: grid;
  gap: 0.2rem;
  padding: 0.3rem;
  z-index: 20;
}

.profile-menu button {
  border: 1px solid transparent;
  border-radius: 0.56rem;
  background: rgba(255, 255, 255, 0.02);
  color: var(--text-main);
  font: inherit;
  padding: 0.56rem 0.65rem;
  text-align: left;
  cursor: pointer;
}

.profile-menu button:hover {
  border-color: rgba(6, 182, 212, 0.35);
}

.banner {
  border-radius: 0.8rem;
  padding: 0.72rem 0.85rem;
}

.error-banner {
  border: 1px solid rgba(248, 113, 113, 0.24);
  background: rgba(127, 29, 29, 0.22);
  color: #fecaca;
}

.workspace {
  min-width: 0;
}

@media (max-width: 1260px) {
  .app-shell.mode-ipam,
  .app-shell.mode-monitoring {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 1020px) {
  .topline {
    grid-template-columns: 1fr;
  }

  .topbar-main {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 720px) {
  .app-shell {
    padding: 0.6rem;
  }

  h1 {
    font-size: 1.55rem;
  }
}
</style>


