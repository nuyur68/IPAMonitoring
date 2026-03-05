import { createRouter, createWebHistory } from "vue-router";

import IpamWorkspacePage from "@/modules/ipam/pages/IpamWorkspacePage.vue";
import LogsWorkspacePage from "@/modules/logs/pages/LogsWorkspacePage.vue";

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: "/",
      redirect: "/ipam"
    },
    {
      path: "/ipam",
      name: "ipam",
      component: IpamWorkspacePage,
      meta: { title: "IPAM Control" }
    },
    {
      path: "/logs",
      name: "logs",
      component: LogsWorkspacePage,
      meta: { title: "Logs Explorer" }
    }
  ]
});

router.afterEach((to) => {
  document.title = `IPAMonitoring | ${to.meta.title ?? "Панель"}`;
});

export default router;
