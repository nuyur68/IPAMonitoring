import { isAxiosError } from "axios";
import { defineStore } from "pinia";

import {
  assignRackDevice,
  bulkDeleteIpam,
  createIpamEntity,
  createRackDevice,
  emptySnapshot,
  getChangeJournal,
  getIpamSnapshot,
  quickAddIpam,
  updateIpamEntity,
  type ChangeJournalEntry,
  type IpamSnapshot,
  type RackDeviceActionResponse
} from "@/modules/ipam/api/ipamApi";

function formatHttpError(prefix: string, error: unknown, fallback: string): string {
  if (isAxiosError(error)) {
    if (typeof error.response?.status === "number") {
      const detail = typeof error.response.data === "string"
        ? error.response.data
        : error.response?.data?.message ?? error.message;

      return `${prefix}: HTTP ${error.response.status}${detail ? ` (${detail})` : ""}`;
    }

    if (error.code) {
      return `${prefix}: ${error.code} (${error.message})`;
    }

    return `${prefix}: ${error.message}`;
  }

  if (error instanceof Error) {
    return `${prefix}: ${error.message}`;
  }

  return fallback;
}

export const useIpamWorkspaceStore = defineStore("ipamWorkspace", {
  state: () => ({
    snapshot: emptySnapshot as IpamSnapshot,
    changeJournal: [] as ChangeJournalEntry[],
    loading: false,
    journalLoading: false,
    initialized: false,
    deleting: false,
    creating: false,
    errorMessage: null as string | null
  }),

  actions: {
    async ensureLoaded(force = false) {
      if (this.loading) {
        return;
      }

      if (this.initialized && !force) {
        return;
      }

      this.loading = true;
      this.errorMessage = null;

      try {
        this.snapshot = await getIpamSnapshot();
        this.initialized = true;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось загрузить данные IPAM",
          error,
          "Не удалось загрузить данные IPAM."
        );
      } finally {
        this.loading = false;
      }
    },

    async loadChangeJournal(userLogin?: string) {
      this.journalLoading = true;
      this.errorMessage = null;

      try {
        this.changeJournal = await getChangeJournal(userLogin);
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось загрузить журнал изменений",
          error,
          "Не удалось загрузить журнал изменений."
        );
      } finally {
        this.journalLoading = false;
      }
    },

    async bulkDelete(resource: string, ids: string[]) {
      if (!ids.length) {
        return 0;
      }

      this.deleting = true;
      this.errorMessage = null;

      try {
        const deletedCount = await bulkDeleteIpam(resource, ids);
        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return deletedCount;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось удалить выбранные элементы",
          error,
          "Не удалось удалить выбранные элементы."
        );
        return 0;
      } finally {
        this.deleting = false;
      }
    },

    async quickAdd(resource: string) {
      this.creating = true;
      this.errorMessage = null;

      try {
        const createdId = await quickAddIpam(resource);
        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return createdId;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось добавить новый элемент",
          error,
          "Не удалось добавить новый элемент."
        );
        return null;
      } finally {
        this.creating = false;
      }
    },

    async createEntity(resource: string, values: Record<string, unknown>): Promise<string | null> {
      this.creating = true;
      this.errorMessage = null;

      try {
        const result = await createIpamEntity(resource, values);
        if (!result.success || !result.entityId) {
          this.errorMessage = result.message || "Не удалось добавить элемент.";
          return null;
        }

        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return result.entityId;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось добавить элемент",
          error,
          "Не удалось добавить элемент."
        );
        return null;
      } finally {
        this.creating = false;
      }
    },

    async updateEntity(resource: string, id: string, values: Record<string, unknown>): Promise<boolean> {
      this.creating = true;
      this.errorMessage = null;

      try {
        const result = await updateIpamEntity(resource, id, values);
        if (!result.success) {
          this.errorMessage = result.message || "Не удалось обновить элемент.";
          return false;
        }

        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return true;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось обновить элемент",
          error,
          "Не удалось обновить элемент."
        );
        return false;
      } finally {
        this.creating = false;
      }
    },

    async placeExistingDeviceInRack(rackId: string, deviceId: string, unitStart: number, unitSize = 1): Promise<RackDeviceActionResponse | null> {
      this.errorMessage = null;

      try {
        const result = await assignRackDevice(rackId, deviceId, unitStart, unitSize);
        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return result;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось разместить устройство в стойке",
          error,
          "Не удалось разместить устройство в стойке."
        );
        return null;
      }
    },

    async createDeviceInRack(rackId: string, name: string, category: string, unitStart: number, unitSize = 1): Promise<RackDeviceActionResponse | null> {
      this.errorMessage = null;

      try {
        const result = await createRackDevice(rackId, { name, category, unitStart, unitSize });
        await Promise.all([this.ensureLoaded(true), this.loadChangeJournal()]);
        return result;
      } catch (error: unknown) {
        this.errorMessage = formatHttpError(
          "Не удалось создать устройство в стойке",
          error,
          "Не удалось создать устройство в стойке."
        );
        return null;
      }
    }
  }
});
