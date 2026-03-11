<script setup lang="ts">
import { computed, ref } from "vue";
import { useRoute, useRouter } from "vue-router";

import { useAuthStore } from "@/modules/auth/stores/authStore";

const router = useRouter();
const route = useRoute();
const authStore = useAuthStore();

const login = ref("");
const password = ref("");

const submitDisabled = computed(() =>
  authStore.loading || !login.value.trim() || !password.value.trim()
);

async function submit() {
  const ok = await authStore.login(login.value.trim(), password.value);
  if (!ok) {
    return;
  }

  const redirect = typeof route.query.redirect === "string" ? route.query.redirect : "/ipam/prefixes";
  router.replace(redirect);
}
</script>

<template>
  <section class="login-page">
    <article class="login-card">
      <header>
        <p class="eyebrow">IPAMonitoring</p>
        <h1>Вход в систему</h1>
        <p>Доменная аутентификация AD/LDAP. Для теста: <strong>admin / Admin123!</strong></p>
      </header>

      <form class="login-form" @submit.prevent="submit">
        <label>
          Логин
          <input v-model="login" type="text" autocomplete="username" placeholder="например, ivanov" />
        </label>

        <label>
          Пароль
          <input v-model="password" type="password" autocomplete="current-password" placeholder="Введите пароль" />
        </label>
        <p v-if="authStore.errorMessage" class="error">{{ authStore.errorMessage }}</p>

        <button type="submit" :disabled="submitDisabled">
          {{ authStore.loading ? "Вход..." : "Войти" }}
        </button>
      </form>
    </article>
  </section>
</template>

<style scoped>
.login-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 1rem;
}

.login-card {
  width: min(520px, 100%);
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 1rem;
  background: linear-gradient(160deg, rgba(7, 22, 40, 0.96), rgba(5, 13, 24, 0.98));
  padding: 1rem;
}

.eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  letter-spacing: 0.12rem;
  text-transform: uppercase;
  color: var(--accent-cyan-soft);
  font-size: 0.72rem;
}

h1 {
  margin: 0.25rem 0 0;
}

header p {
  color: var(--text-subtle);
}

.login-form {
  display: grid;
  gap: 0.7rem;
}

label {
  display: grid;
  gap: 0.3rem;
}

input {
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.65rem;
  background: rgba(8, 24, 42, 0.96);
  color: var(--text-main);
  padding: 0.6rem 0.72rem;
  font: inherit;
}

button {
  margin-top: 0.3rem;
  border: 1px solid rgba(6, 182, 212, 0.34);
  border-radius: 0.65rem;
  background: rgba(6, 182, 212, 0.16);
  color: var(--text-main);
  padding: 0.6rem 0.82rem;
  font: inherit;
  cursor: pointer;
}

button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.error {
  margin: 0;
  border: 1px solid rgba(248, 113, 113, 0.25);
  border-radius: 0.72rem;
  padding: 0.58rem 0.7rem;
  background: rgba(127, 29, 29, 0.2);
  color: #fecaca;
}
</style>
