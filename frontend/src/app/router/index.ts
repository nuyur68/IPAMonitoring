import { createRouter, createWebHistory } from "vue-router";

import LoginPage from "@/modules/auth/pages/LoginPage.vue";
import { getStoredAuthToken } from "@/modules/auth/utils/tokenStorage";
import { workspaceTitles, type WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import EntityDetailsPage from "@/modules/ipam/pages/EntityDetailsPage.vue";
import IpamWorkspacePage from "@/modules/ipam/pages/IpamWorkspacePage.vue";
import RackDetailsPage from "@/modules/ipam/pages/RackDetailsPage.vue";
import SystemChangeJournalPage from "@/modules/ipam/pages/SystemChangeJournalPage.vue";
import LogsDeviceDetailsPage from "@/modules/logs/pages/LogsDeviceDetailsPage.vue";
import LogsMapPage from "@/modules/logs/pages/LogsMapPage.vue";
import LogsSettingsPage from "@/modules/logs/pages/LogsSettingsPage.vue";
import LogsWorkspacePage from "@/modules/logs/pages/LogsWorkspacePage.vue";
import UserProfilePage from "@/modules/profile/pages/UserProfilePage.vue";

function workspaceRoute(path: string, routeName: string, resourceKey: WorkspaceResourceKey) {
  return {
    path,
    name: routeName,
    component: IpamWorkspacePage,
    meta: {
      title: workspaceTitles[resourceKey],
      resourceKey,
      requiresAuth: true
    }
  };
}

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: "/login",
      name: "login",
      component: LoginPage,
      meta: { title: "Вход", requiresAuth: false }
    },
    {
      path: "/",
      redirect: "/ipam/prefixes"
    },
    workspaceRoute("/ipam/regions", "regions", "regions"),
    workspaceRoute("/ipam/datacenters", "datacenters", "datacenters"),
    workspaceRoute("/ipam/racks", "racks", "racks"),
    workspaceRoute("/ipam/devices", "devices", "devices"),
    workspaceRoute("/ipam/cables", "cables", "cables"),
    workspaceRoute("/ipam/interfaces", "interfaces", "interfaces"),
    workspaceRoute("/ipam/prefixes", "prefixes", "prefixes"),
    workspaceRoute("/ipam/ip-addresses", "ipAddresses", "ipAddresses"),
    workspaceRoute("/ipam/vlans", "vlans", "vlans"),
    workspaceRoute("/ipam/vpn-tunnels", "vpnTunnels", "vpnTunnels"),
    workspaceRoute("/ipam/corporate-vpn", "corporateVpns", "corporateVpns"),
    workspaceRoute("/ipam/vms", "virtualMachines", "virtualMachines"),
    {
      path: "/ipam/change-journal",
      name: "changeJournal",
      component: SystemChangeJournalPage,
      meta: { title: "Журнал изменений", requiresAuth: true }
    },
    {
      path: "/ipam/racks/:id",
      name: "rackDetails",
      component: RackDetailsPage,
      meta: { title: "Стойка", requiresAuth: true }
    },
    {
      path: "/ipam/details/:resource/:id",
      name: "entityDetails",
      component: EntityDetailsPage,
      meta: { title: "Карточка элемента", requiresAuth: true }
    },
    {
      path: "/profile",
      name: "profile",
      component: UserProfilePage,
      meta: { title: "Профиль", requiresAuth: true }
    },
    {
      path: "/logs",
      redirect: "/logs/devices"
    },
    {
      path: "/logs/devices",
      name: "logsDevices",
      component: LogsWorkspacePage,
      meta: { title: "Monitoring / Устройства", requiresAuth: true }
    },
    {
      path: "/logs/devices/:id",
      name: "logsDeviceDetails",
      component: LogsDeviceDetailsPage,
      meta: { title: "Monitoring / Карточка устройства", requiresAuth: true }
    },
    {
      path: "/logs/map",
      name: "logsMap",
      component: LogsMapPage,
      meta: { title: "Monitoring / Карта", requiresAuth: true }
    },
    {
      path: "/logs/settings",
      name: "logsSettings",
      component: LogsSettingsPage,
      meta: { title: "Monitoring / Настройка", requiresAuth: true }
    }
  ]
});

router.beforeEach((to) => {
  const token = getStoredAuthToken();
  const requiresAuth = to.meta.requiresAuth !== false;

  if (requiresAuth && !token) {
    return {
      name: "login",
      query: {
        redirect: to.fullPath
      }
    };
  }

  if (to.name === "login" && token) {
    const redirect = typeof to.query.redirect === "string" ? to.query.redirect : "/ipam/prefixes";
    return redirect;
  }

  return true;
});

router.afterEach((to) => {
  document.title = `IPAMonitoring | ${to.meta.title ?? "Панель"}`;
});

export default router;
