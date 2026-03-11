<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";

import SearchableSelect from "@/modules/ipam/components/SearchableSelect.vue";
import type { NetworkDevice } from "@/modules/ipam/api/ipamApi";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";

type SlotMode = "existing" | "new";

const route = useRoute();
const router = useRouter();
const workspaceStore = useIpamWorkspaceStore();

const cellHeight = 22;

const dialogOpen = ref(false);
const dialogMode = ref<SlotMode>("existing");
const selectedUnit = ref(1);
const selectedDeviceId = ref("");
const existingDeviceSize = ref(1);
const newDeviceName = ref("");
const newDeviceCategory = ref("Коммутатор");
const newDeviceSize = ref(1);
const noticeMessage = ref<string | null>(null);
const submitting = ref(false);

const rackId = computed(() => String(route.params.id ?? ""));

const rack = computed(() => workspaceStore.snapshot.racks.find((item) => item.id === rackId.value) ?? null);

const placedDevices = computed(() =>
  workspaceStore.snapshot.devices
    .filter((device) => device.rackId === rackId.value && device.rackUnitStart !== null)
    .sort((a, b) => (b.rackUnitStart ?? 0) - (a.rackUnitStart ?? 0))
);

const availableDevices = computed(() =>
  workspaceStore.snapshot.devices
    .filter((device) => device.rackUnitStart === null || device.rackId !== rackId.value)
    .sort((a, b) => a.name.localeCompare(b.name, "ru"))
);

const availableDeviceOptions = computed(() => {
  return availableDevices.value.map((device) => ({
    value: device.id,
    label: `${device.name} (${device.category} · ${device.datacenterName})`
  }));
});

const rackHeightPx = computed(() => (rack.value?.unitCount ?? 0) * cellHeight);
const newDeviceCategoryOptions = [
  { value: "Коммутатор", label: "Коммутатор" },
  { value: "FW", label: "FW" },
  { value: "Маршрутизатор", label: "Маршрутизатор" },
  { value: "VPN-шлюз", label: "VPN-шлюз" },
  { value: "Сервер", label: "Сервер" }
];

const rackUnits = computed(() => {
  const unitCount = rack.value?.unitCount ?? 0;
  const values: number[] = [];
  for (let unit = unitCount; unit >= 1; unit -= 1) {
    values.push(unit);
  }

  return values;
});

const occupiedUnits = computed(() => {
  const set = new Set<number>();

  for (const device of placedDevices.value) {
    const start = Math.max(1, device.rackUnitStart ?? 1);
    const size = Math.max(1, device.rackUnitSize ?? 1);
    const end = start + size - 1;

    for (let unit = start; unit <= end; unit += 1) {
      set.add(unit);
    }
  }

  return set;
});

const occupiedCount = computed(() => occupiedUnits.value.size);
const freeCount = computed(() => Math.max(0, (rack.value?.unitCount ?? 0) - occupiedCount.value));
const occupancyPercent = computed(() => {
  if (!rack.value?.unitCount) {
    return 0;
  }

  return Math.round((occupiedCount.value / rack.value.unitCount) * 100);
});

onMounted(async () => {
  await workspaceStore.ensureLoaded();
});

function toBottomPx(unitStart: number): number {
  return (unitStart - 1) * cellHeight;
}

function deviceBlockStyle(device: NetworkDevice) {
  const start = Math.max(1, device.rackUnitStart ?? 1);
  const size = Math.max(1, device.rackUnitSize ?? 1);
  const color = deviceColor(device.category);

  return {
    height: `${size * cellHeight - 2}px`,
    bottom: `${toBottomPx(start)}px`,
    borderColor: color.border,
    background: color.background,
    color: color.text
  };
}

function unitSlotStyle(unit: number) {
  return {
    bottom: `${toBottomPx(unit)}px`,
    height: `${cellHeight}px`
  };
}

function unitLineStyle(unit: number) {
  return {
    bottom: `${toBottomPx(unit)}px`,
    height: `${cellHeight}px`
  };
}

function isUnitFree(unit: number): boolean {
  return !occupiedUnits.value.has(unit);
}

function openSlotDialog(unit: number) {
  selectedUnit.value = unit;
  selectedDeviceId.value = availableDevices.value[0]?.id ?? "";
  existingDeviceSize.value = 1;
  newDeviceName.value = "";
  newDeviceCategory.value = "Коммутатор";
  newDeviceSize.value = 1;
  dialogMode.value = "existing";
  noticeMessage.value = null;
  dialogOpen.value = true;
}

function closeSlotDialog() {
  dialogOpen.value = false;
}

function openDevice(deviceId: string) {
  router.push({
    name: "entityDetails",
    params: {
      resource: "devices",
      id: deviceId
    }
  });
}

async function submitDialog() {
  if (!rack.value) {
    return;
  }

  submitting.value = true;
  noticeMessage.value = null;

  try {
    if (dialogMode.value === "existing") {
      if (!selectedDeviceId.value) {
        noticeMessage.value = "Выберите устройство для размещения.";
        return;
      }

      const result = await workspaceStore.placeExistingDeviceInRack(
        rack.value.id,
        selectedDeviceId.value,
        selectedUnit.value,
        existingDeviceSize.value
      );

      if (!result?.success) {
        noticeMessage.value = result?.message ?? "Не удалось разместить устройство.";
        return;
      }

      noticeMessage.value = result.message;
      dialogOpen.value = false;
      return;
    }

    if (!newDeviceName.value.trim()) {
      noticeMessage.value = "Введите имя нового устройства.";
      return;
    }

    const result = await workspaceStore.createDeviceInRack(
      rack.value.id,
      newDeviceName.value.trim(),
      newDeviceCategory.value,
      selectedUnit.value,
      newDeviceSize.value
    );

    if (!result?.success) {
      noticeMessage.value = result?.message ?? "Не удалось создать устройство.";
      return;
    }

    noticeMessage.value = result.message;
    dialogOpen.value = false;
  } finally {
    submitting.value = false;
  }
}

function deviceColor(category: string) {
  const normalized = category.toLowerCase();

  if (normalized.includes("fw")) {
    return {
      background: "linear-gradient(90deg, rgba(220, 38, 38, 0.88), rgba(248, 113, 113, 0.82))",
      border: "rgba(254, 202, 202, 0.8)",
      text: "#fff1f2"
    };
  }

  if (normalized.includes("марш") || normalized.includes("router")) {
    return {
      background: "linear-gradient(90deg, rgba(14, 116, 144, 0.9), rgba(56, 189, 248, 0.82))",
      border: "rgba(186, 230, 253, 0.8)",
      text: "#ecfeff"
    };
  }

  if (normalized.includes("vpn")) {
    return {
      background: "linear-gradient(90deg, rgba(126, 34, 206, 0.9), rgba(192, 132, 252, 0.82))",
      border: "rgba(233, 213, 255, 0.8)",
      text: "#faf5ff"
    };
  }

  return {
    background: "linear-gradient(90deg, rgba(22, 163, 74, 0.9), rgba(74, 222, 128, 0.82))",
    border: "rgba(187, 247, 208, 0.8)",
    text: "#f0fdf4"
  };
}
</script>

<template>
  <section v-if="rack" class="rack-page">
    <div class="layout">
      <article class="card details-card">
        <h3>Основная информация</h3>
        <dl>
          <div>
            <dt>Название</dt>
            <dd>{{ rack.name }}</dd>
          </div>
          <div>
            <dt>Регион</dt>
            <dd>
              <RouterLink
                :to="{ name: 'entityDetails', params: { resource: 'regions', id: rack.regionId } }"
                class="link"
              >
                {{ rack.regionName }}
              </RouterLink>
            </dd>
          </div>
          <div>
            <dt>ЦОД</dt>
            <dd>
              <RouterLink
                :to="{ name: 'entityDetails', params: { resource: 'datacenters', id: rack.datacenterId } }"
                class="link"
              >
                {{ rack.datacenterName }}
              </RouterLink>
            </dd>
          </div>
          <div>
            <dt>Идентификатор</dt>
            <dd>{{ rack.identifier }}</dd>
          </div>
          <div>
            <dt>Высота</dt>
            <dd>{{ rack.unitCount }} U</dd>
          </div>
          <div>
            <dt>Устройств</dt>
            <dd>
              <RouterLink :to="{ name: 'devices', query: { rackId: rack.id } }" class="link">
                {{ placedDevices.length }}
              </RouterLink>
            </dd>
          </div>
        </dl>
      </article>

      <article class="card rack-card">
        <h3>Шасси стойки</h3>

        <div class="rack-workspace">
          <div class="rack-visual">
            <div class="unit-labels" :style="{ height: `${rackHeightPx}px` }">
              <div v-for="unit in rackUnits" :key="`label-${unit}`" class="unit-label" :style="unitLineStyle(unit)">
                {{ unit }}
              </div>
            </div>

            <div class="rack-body" :style="{ height: `${rackHeightPx}px` }">
              <div v-for="unit in rackUnits" :key="`line-${unit}`" class="rack-line" :style="unitLineStyle(unit)"></div>

              <button
                v-for="unit in rackUnits"
                :key="`slot-${unit}`"
                class="slot-button"
                :style="unitSlotStyle(unit)"
                :disabled="!isUnitFree(unit)"
                :title="isUnitFree(unit) ? `Добавить устройство в U${unit}` : 'Юнит занят'"
                @click="openSlotDialog(unit)"
              >
                <span v-if="isUnitFree(unit)">+</span>
              </button>

              <button
                v-for="device in placedDevices"
                :key="device.id"
                class="device-block"
                :class="{ compact: (device.rackUnitSize ?? 1) <= 1 }"
                :style="deviceBlockStyle(device)"
                @click="openDevice(device.id)"
              >
                <span class="device-name">{{ device.name }}</span>
                <small v-if="(device.rackUnitSize ?? 1) > 1">U{{ device.rackUnitStart }} · {{ device.rackUnitSize }}U</small>
              </button>
            </div>
          </div>

          <aside class="rack-side">
            <div class="stats-grid">
              <div class="stat-card">
                <span>Заполнено</span>
                <strong>{{ occupiedCount }} U</strong>
              </div>
              <div class="stat-card">
                <span>Свободно</span>
                <strong>{{ freeCount }} U</strong>
              </div>
              <div class="stat-card">
                <span>Заполнение</span>
                <strong>{{ occupancyPercent }}%</strong>
              </div>
            </div>

            <div class="device-list">
              <h4>Устройства в стойке</h4>
              <div v-if="!placedDevices.length" class="empty-list">Устройства пока не размещены.</div>
              <ul v-else>
                <li v-for="device in placedDevices" :key="`list-${device.id}`">
                  <button type="button" class="device-link" @click="openDevice(device.id)">
                    <span>{{ device.name }}</span>
                    <small>U{{ device.rackUnitStart }} · {{ device.rackUnitSize }}U · {{ device.category }}</small>
                  </button>
                </li>
              </ul>
            </div>
          </aside>
        </div>

        <div v-if="noticeMessage" class="notice">{{ noticeMessage }}</div>
      </article>
    </div>

    <div v-if="dialogOpen" class="dialog-backdrop" @click.self="closeSlotDialog">
      <div class="dialog">
        <h4>Добавление в юнит U{{ selectedUnit }}</h4>

        <div class="dialog-tabs">
          <button :class="{ active: dialogMode === 'existing' }" type="button" @click="dialogMode = 'existing'">Из существующих</button>
          <button :class="{ active: dialogMode === 'new' }" type="button" @click="dialogMode = 'new'">Создать новое</button>
        </div>

        <div v-if="dialogMode === 'existing'" class="dialog-form">
          <label>
            Устройство
            <SearchableSelect
              v-model="selectedDeviceId"
              :options="availableDeviceOptions"
              placeholder="Выберите устройство"
              search-placeholder="Поиск устройства"
            />
          </label>

          <label>
            Размер, U
            <input v-model.number="existingDeviceSize" type="number" min="1" max="10" />
          </label>

          <p v-if="!availableDeviceOptions.length" class="device-empty">
            Свободных устройств для размещения нет.
          </p>
        </div>

        <div v-else class="dialog-form">
          <label>
            Имя устройства
            <input v-model="newDeviceName" type="text" placeholder="например, edge-sw-rack-1" />
          </label>

          <label>
            Категория
            <SearchableSelect
              v-model="newDeviceCategory"
              :options="newDeviceCategoryOptions"
              placeholder="Выберите категорию"
              search-placeholder="Поиск категории"
            />
          </label>

          <label>
            Размер, U
            <input v-model.number="newDeviceSize" type="number" min="1" max="10" />
          </label>
        </div>

        <div class="dialog-actions">
          <button type="button" class="ghost" @click="closeSlotDialog">Отмена</button>
          <button type="button" :disabled="submitting" @click="submitDialog">
            {{ submitting ? "Сохранение..." : "Сохранить" }}
          </button>
        </div>
      </div>
    </div>
  </section>

  <section v-else class="empty-state">
    <h2>Стойка не найдена</h2>
    <p>Запись могла быть удалена или ссылка устарела.</p>
  </section>
</template>

<style scoped>
.rack-page {
  min-width: 0;
}

.layout {
  display: grid;
  grid-template-columns: minmax(280px, 420px) minmax(0, 1fr);
  gap: 0.8rem;
}

.card {
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 0.9rem;
  padding: 0.85rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.86), rgba(5, 13, 24, 0.9));
}

.details-card dl {
  margin: 0;
  display: grid;
  gap: 0.6rem;
}

dt {
  color: var(--text-subtle);
  font-size: 0.82rem;
}

dd {
  margin: 0.14rem 0 0;
}

.link {
  color: var(--accent-cyan-soft);
  text-decoration: none;
}

.link:hover {
  text-decoration: underline;
}

.rack-card {
  min-width: 0;
}

.rack-card h3 {
  margin-top: 0;
}

.rack-workspace {
  display: grid;
  grid-template-columns: minmax(320px, 380px) minmax(260px, 1fr);
  gap: 0.8rem;
  align-items: start;
}

.rack-visual {
  display: grid;
  grid-template-columns: 48px minmax(0, 320px);
  gap: 0.55rem;
  justify-content: start;
}

.unit-labels {
  position: relative;
}

.unit-label {
  position: absolute;
  left: 0;
  right: 0;
  display: flex;
  align-items: center;
  justify-content: flex-end;
  padding-right: 0.28rem;
  font-family: var(--font-mono);
  color: #a8bdd6;
  font-size: 0.74rem;
}

.rack-body {
  position: relative;
  border: 2px solid rgba(255, 255, 255, 0.28);
  border-radius: 0.28rem;
  background: linear-gradient(180deg, rgba(34, 46, 58, 0.9), rgba(20, 28, 38, 0.92));
  overflow: hidden;
}

.rack-line {
  position: absolute;
  left: 0;
  right: 0;
  border-top: 1px solid rgba(255, 255, 255, 0.13);
}

.slot-button {
  position: absolute;
  left: 0;
  right: 0;
  border: 0;
  background: transparent;
  color: rgba(103, 232, 249, 0.7);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  z-index: 1;
  font-weight: 700;
  opacity: 0;
}

.slot-button:disabled {
  cursor: default;
}

.slot-button:not(:disabled):hover {
  background: rgba(6, 182, 212, 0.15);
  opacity: 1;
}

.device-block {
  position: absolute;
  left: 0.2rem;
  right: 0.2rem;
  border: 1px solid transparent;
  border-radius: 0.24rem;
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 0.08rem;
  text-align: center;
  padding: 0.12rem 0.22rem;
  z-index: 2;
  cursor: pointer;
  font: inherit;
  overflow: hidden;
}

.device-block.compact {
  gap: 0;
}

.device-name {
  font-size: 0.8rem;
  line-height: 1.05;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  width: 100%;
}

.device-block small {
  font-family: var(--font-mono);
  font-size: 0.64rem;
  opacity: 0.9;
}

.rack-side {
  min-width: 0;
  display: grid;
  gap: 0.65rem;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 0.5rem;
}

.stat-card {
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.7rem;
  padding: 0.58rem 0.66rem;
  background: rgba(255, 255, 255, 0.03);
  display: grid;
  gap: 0.2rem;
}

.stat-card span {
  color: var(--text-subtle);
  font-size: 0.76rem;
}

.stat-card strong {
  font-size: 1rem;
}

.device-list {
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 0.75rem;
  padding: 0.65rem;
  background: rgba(255, 255, 255, 0.02);
}

.device-list h4 {
  margin: 0 0 0.55rem;
}

.empty-list {
  color: var(--text-subtle);
}

.device-list ul {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 0.35rem;
}

.device-link {
  width: 100%;
  text-align: left;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 0.6rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-main);
  padding: 0.5rem 0.62rem;
  cursor: pointer;
  display: grid;
  gap: 0.16rem;
}

.device-link small {
  color: var(--text-subtle);
  font-size: 0.77rem;
}

.notice {
  margin-top: 0.72rem;
  border: 1px solid rgba(6, 182, 212, 0.2);
  border-radius: 0.7rem;
  padding: 0.65rem 0.72rem;
  background: rgba(6, 182, 212, 0.12);
}

.dialog-backdrop {
  position: fixed;
  inset: 0;
  background: rgba(2, 8, 16, 0.75);
  display: grid;
  place-items: center;
  z-index: 100;
  padding: 0.8rem;
}

.dialog {
  width: min(560px, 100%);
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.9rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.96), rgba(5, 13, 24, 0.98));
  padding: 0.85rem;
}

.dialog h4 {
  margin-top: 0;
}

.dialog-tabs {
  display: flex;
  gap: 0.45rem;
  margin-bottom: 0.7rem;
}

.dialog-tabs button {
  border: 1px solid rgba(255, 255, 255, 0.18);
  border-radius: 0.6rem;
  padding: 0.48rem 0.68rem;
  background: rgba(255, 255, 255, 0.04);
  color: var(--text-main);
  cursor: pointer;
}

.dialog-tabs button.active {
  border-color: rgba(6, 182, 212, 0.44);
  background: rgba(6, 182, 212, 0.16);
}

.dialog-form {
  display: grid;
  gap: 0.65rem;
}

.dialog-form label {
  display: grid;
  gap: 0.32rem;
}

.dialog-form input,
.dialog-form select {
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.65rem;
  background: rgba(8, 24, 42, 0.96);
  color: var(--text-main);
  padding: 0.56rem 0.66rem;
  font: inherit;
}

.device-empty {
  margin: 0;
  color: var(--text-subtle);
  padding: 0.45rem 0.4rem;
}

.dialog-actions {
  margin-top: 0.8rem;
  display: flex;
  justify-content: flex-end;
  gap: 0.45rem;
}

.dialog-actions button {
  border: 1px solid rgba(6, 182, 212, 0.34);
  border-radius: 0.65rem;
  background: rgba(6, 182, 212, 0.16);
  color: var(--text-main);
  padding: 0.52rem 0.8rem;
  cursor: pointer;
}

.dialog-actions button.ghost {
  border-color: rgba(255, 255, 255, 0.18);
  background: rgba(255, 255, 255, 0.03);
}

.dialog-actions button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.empty-state {
  border: 1px solid rgba(248, 113, 113, 0.25);
  border-radius: 0.9rem;
  padding: 1rem;
  background: rgba(127, 29, 29, 0.18);
}

.empty-state h2 {
  margin-top: 0;
}

.empty-state p {
  margin-bottom: 0;
  color: #fecaca;
}

@media (max-width: 1160px) {
  .layout {
    grid-template-columns: 1fr;
  }

  .rack-workspace {
    grid-template-columns: 1fr;
  }

  .rack-visual {
    justify-content: center;
  }
}

@media (max-width: 760px) {
  .stats-grid {
    grid-template-columns: 1fr;
  }
}
</style>
