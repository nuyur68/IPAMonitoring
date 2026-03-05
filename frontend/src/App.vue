<script setup lang="ts">
import { RouterLink, RouterView } from "vue-router";

const navigation = [
  { to: "/ipam", label: "IPAM Control" },
  { to: "/logs", label: "Logs Explorer" }
];
</script>

<template>
  <div class="app-shell">
    <header class="topbar">
      <div>
        <p class="brand-eyebrow">Платформа сетевой инфраструктуры</p>
        <h1>IPAMonitoring</h1>
      </div>

      <nav class="nav-links">
        <RouterLink v-for="item in navigation" :key="item.to" :to="item.to">
          {{ item.label }}
        </RouterLink>
      </nav>
    </header>

    <main class="workspace">
      <RouterView />
    </main>
  </div>
</template>

<style scoped>
.app-shell {
  min-height: 100vh;
  padding: 1rem;
  display: grid;
  grid-template-rows: auto 1fr;
  gap: 0.85rem;
}

.topbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.95rem;
  padding: 0.85rem 1rem;
  background: linear-gradient(140deg, rgba(11, 25, 47, 0.9), rgba(6, 17, 36, 0.86));
}

.brand-eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  font-size: 0.68rem;
  letter-spacing: 0.11rem;
  color: var(--text-subtle);
}

h1 {
  margin: 0.2rem 0 0;
  font-size: clamp(1.6rem, 3vw, 2rem);
}

.nav-links {
  display: flex;
  gap: 0.55rem;
  flex-wrap: wrap;
}

.nav-links a {
  color: var(--text-main);
  text-decoration: none;
  border: 1px solid transparent;
  border-radius: 0.65rem;
  padding: 0.55rem 0.8rem;
  transition: all 0.2s ease;
  background: rgba(255, 255, 255, 0.03);
}

.nav-links a:hover {
  border-color: rgba(255, 255, 255, 0.16);
}

.nav-links a.router-link-active {
  background: linear-gradient(135deg, rgba(6, 182, 212, 0.22), rgba(250, 204, 21, 0.2));
  border-color: rgba(6, 182, 212, 0.35);
}

.workspace {
  min-width: 0;
}

@media (max-width: 760px) {
  .app-shell {
    padding: 0.7rem;
  }

  .topbar {
    padding: 0.75rem;
  }
}
</style>
