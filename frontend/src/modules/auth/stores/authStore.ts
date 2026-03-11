import { isAxiosError } from "axios";
import { defineStore } from "pinia";

import { getMe, login, logout, type AuthUser } from "@/modules/auth/api/authApi";
import {
  clearAuthStorage,
  getStoredAuthToken,
  getStoredAuthUser,
  setStoredAuthToken,
  setStoredAuthUser,
  type StoredAuthUser
} from "@/modules/auth/utils/tokenStorage";

interface AuthState {
  user: AuthUser | null;
  accessToken: string | null;
  expiresAtUtc: string | null;
  loading: boolean;
  restoring: boolean;
  errorMessage: string | null;
}

function normalizeError(error: unknown, fallback: string): string {
  if (isAxiosError(error)) {
    if (typeof error.response?.status === "number") {
      if (error.response.status === 401) {
        return "Неверный логин или пароль.";
      }

      const details = typeof error.response.data === "string"
        ? error.response.data
        : error.response.data?.message ?? error.message;

      return `Ошибка ${error.response.status}${details ? `: ${details}` : ""}`;
    }

    return error.message || fallback;
  }

  if (error instanceof Error) {
    return error.message;
  }

  return fallback;
}

function toStoredUser(user: AuthUser): StoredAuthUser {
  return {
    login: user.login,
    fullName: user.fullName,
    email: user.email,
    role: user.role,
    authSource: user.authSource
  };
}

export const useAuthStore = defineStore("auth", {
  state: (): AuthState => ({
    user: null,
    accessToken: null,
    expiresAtUtc: null,
    loading: false,
    restoring: false,
    errorMessage: null
  }),

  getters: {
    isAuthenticated: (state) => Boolean(state.accessToken && state.user),
    displayLogin: (state) => state.user?.login ?? "",
    displayRole: (state) => state.user?.role ?? "",
    displayFullName: (state) => state.user?.fullName ?? ""
  },

  actions: {
    restoreFromStorage() {
      const token = getStoredAuthToken();
      const user = getStoredAuthUser();

      if (!token || !user) {
        this.user = null;
        this.accessToken = null;
        this.expiresAtUtc = null;
        return;
      }

      this.accessToken = token;
      this.user = {
        login: user.login,
        fullName: user.fullName,
        email: user.email,
        role: user.role,
        authSource: user.authSource
      };
    },

    async refreshProfile() {
      if (!this.accessToken) {
        return false;
      }

      this.restoring = true;
      this.errorMessage = null;

      try {
        const me = await getMe();
        this.user = me;
        setStoredAuthUser(toStoredUser(me));
        return true;
      } catch (error: unknown) {
        this.errorMessage = normalizeError(error, "Не удалось проверить сессию.");
        this.clearSession();
        return false;
      } finally {
        this.restoring = false;
      }
    },

    async login(loginValue: string, passwordValue: string) {
      this.loading = true;
      this.errorMessage = null;

      try {
        const result = await login({
          login: loginValue,
          password: passwordValue
        });

        this.accessToken = result.accessToken;
        this.user = result.user;
        this.expiresAtUtc = result.expiresAtUtc;

        setStoredAuthToken(result.accessToken);
        setStoredAuthUser(toStoredUser(result.user));

        return true;
      } catch (error: unknown) {
        this.errorMessage = normalizeError(error, "Не удалось выполнить вход.");
        this.clearSession();
        return false;
      } finally {
        this.loading = false;
      }
    },

    async logout() {
      try {
        if (this.accessToken) {
          await logout();
        }
      } catch {
        // Ignore network errors while logging out.
      } finally {
        this.clearSession();
      }
    },

    clearSession() {
      this.user = null;
      this.accessToken = null;
      this.expiresAtUtc = null;
      clearAuthStorage();
    }
  }
});
