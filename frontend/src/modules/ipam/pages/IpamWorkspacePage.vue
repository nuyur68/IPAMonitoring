<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter, type RouteLocationRaw } from "vue-router";

import type {
  Cable,
  CorporateVpn,
  Datacenter,
  DeviceInterface,
  IpAddress,
  NetworkDevice,
  Prefix,
  Rack,
  Region,
  VirtualMachine,
  Vlan,
  VpnTunnel
} from "@/modules/ipam/api/ipamApi";
import DeleteConfirmModal from "@/modules/ipam/components/DeleteConfirmModal.vue";
import IpamEntityFormModal from "@/modules/ipam/components/IpamEntityFormModal.vue";
import { workspaceTitles, type WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";
import { buildDatedExcelFileName, exportTableToExcel } from "@/modules/ipam/utils/excelExport";
import { matchesSmartSearch } from "@/modules/ipam/utils/search";

interface TableColumn {
  key: string;
  label: string;
  className?: string;
  value: (row: any) => string | number;
  link?: (row: any) => RouteLocationRaw | null;
}

const route = useRoute();
const router = useRouter();
const workspaceStore = useIpamWorkspaceStore();

const tableQuery = ref("");
const selectedIds = ref<string[]>([]);
const noticeMessage = ref<string | null>(null);
const formOpen = ref(false);
const formMode = ref<"create" | "edit">("create");
const editingRow = ref<any | null>(null);
const deleteDialogOpen = ref(false);
const deleteDialogTitle = ref("");
const deleteDialogIds = ref<string[]>([]);

const resourceKey = computed(() => route.meta.resourceKey as WorkspaceResourceKey);
const title = computed(() => workspaceTitles[resourceKey.value]);

const queryFilters = computed(() => ({
  regionId: queryValue("regionId"),
  datacenterId: queryValue("datacenterId"),
  rackId: queryValue("rackId"),
  deviceId: queryValue("deviceId"),
  interfaceId: queryValue("interfaceId"),
  cableId: queryValue("cableId"),
  prefixId: queryValue("prefixId"),
  corporateVpnId: queryValue("corporateVpnId")
}));

const corporateVpnDeviceMap = computed<Record<string, string[]>>(() => {
  return Object.fromEntries(
    workspaceStore.snapshot.corporateVpns.map((vpn) => [
      vpn.id,
      vpn.deviceIdsCsv
        .split(",")
        .map((value) => value.trim())
        .filter(Boolean)
    ])
  );
});

const baseRows = computed<any[]>(() => {
  const snapshot = workspaceStore.snapshot;

  switch (resourceKey.value) {
    case "regions":
      return snapshot.regions;
    case "datacenters":
      return snapshot.datacenters;
    case "racks":
      return snapshot.racks;
    case "devices":
      return snapshot.devices;
    case "cables":
      return snapshot.cables;
    case "interfaces":
      return snapshot.deviceInterfaces;
    case "prefixes":
      return snapshot.prefixes;
    case "ipAddresses":
      return snapshot.ipAddresses;
    case "vlans":
      return snapshot.vlans;
    case "vpnTunnels":
      return snapshot.vpnTunnels;
    case "corporateVpns":
      return snapshot.corporateVpns;
    case "virtualMachines":
      return snapshot.virtualMachines;
    default:
      return [];
  }
});

const totalCount = computed(() => baseRows.value.length);

const filteredRows = computed<any[]>(() => {
  return baseRows.value.filter((row) => matchesResourceFilters(row)).filter((row) => matchesSmartSearch(tableQuery.value, searchValues(row)));
});

const visibleRows = computed<any[]>(() => filteredRows.value);

const selectedRowSet = computed(() => new Set(selectedIds.value));
const allVisibleSelected = computed(() => visibleRows.value.length > 0 && visibleRows.value.every((row) => selectedRowSet.value.has(row.id)));
const selectedCount = computed(() => selectedIds.value.length);
const exportTitle = computed(() => `IPAM ${title.value}`);

const activeFilterChips = computed(() => {
  const chips: Array<{ key: string; label: string }> = [];

  if (queryFilters.value.regionId) {
    chips.push({ key: "regionId", label: `Регион: ${lookupName("regionId", queryFilters.value.regionId)}` });
  }

  if (queryFilters.value.datacenterId) {
    chips.push({ key: "datacenterId", label: `ЦОД: ${lookupName("datacenterId", queryFilters.value.datacenterId)}` });
  }

  if (queryFilters.value.rackId) {
    chips.push({ key: "rackId", label: `Стойка: ${lookupName("rackId", queryFilters.value.rackId)}` });
  }

  if (queryFilters.value.deviceId) {
    chips.push({ key: "deviceId", label: `Устройство: ${lookupName("deviceId", queryFilters.value.deviceId)}` });
  }

  if (queryFilters.value.interfaceId) {
    chips.push({ key: "interfaceId", label: `Интерфейс: ${lookupName("interfaceId", queryFilters.value.interfaceId)}` });
  }

  if (queryFilters.value.cableId) {
    chips.push({ key: "cableId", label: `Кабель: ${lookupName("cableId", queryFilters.value.cableId)}` });
  }

  if (queryFilters.value.prefixId) {
    chips.push({ key: "prefixId", label: `Префикс: ${lookupName("prefixId", queryFilters.value.prefixId)}` });
  }

  if (queryFilters.value.corporateVpnId) {
    chips.push({ key: "corporateVpnId", label: `Корпоративный VPN: ${lookupName("corporateVpnId", queryFilters.value.corporateVpnId)}` });
  }

  return chips;
});

const columns = computed<TableColumn[]>(() => {
  switch (resourceKey.value) {
    case "regions":
      return [
        { key: "name", label: "Имя", value: (row: Region) => row.name, link: (row: Region) => detailRoute("regions", row.id) },
        { key: "datacenters", label: "ЦОДы", className: "cell-link", value: (row: Region) => row.datacenterCount, link: (row: Region) => filterRoute("datacenters", { regionId: row.id }) },
        { key: "description", label: "Описание", value: (row: Region) => row.description }
      ];
    case "datacenters":
      return [
        { key: "name", label: "Имя", value: (row: Datacenter) => row.name, link: (row: Datacenter) => detailRoute("datacenters", row.id) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: Datacenter) => row.regionName, link: (row: Datacenter) => detailRoute("regions", row.regionId) },
        { key: "address", label: "Адрес", value: (row: Datacenter) => row.address },
        { key: "description", label: "Описание", value: (row: Datacenter) => row.description }
      ];
    case "racks":
      return [
        { key: "name", label: "Имя", value: (row: Rack) => row.name, link: (row: Rack) => detailRoute("racks", row.id) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: Rack) => row.regionName, link: (row: Rack) => detailRoute("regions", row.regionId) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: Rack) => row.datacenterName, link: (row: Rack) => detailRoute("datacenters", row.datacenterId) },
        { key: "identifier", label: "Идентификатор", value: (row: Rack) => row.identifier },
        { key: "units", label: "Юниты", value: (row: Rack) => row.unitCount },
        { key: "devices", label: "Устройства", className: "cell-link", value: (row: Rack) => row.deviceCount, link: (row: Rack) => filterRoute("devices", { rackId: row.id }) }
      ];
    case "devices":
      return [
        { key: "name", label: "Имя", value: (row: NetworkDevice) => row.name, link: (row: NetworkDevice) => detailRoute("devices", row.id) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: NetworkDevice) => row.regionName, link: (row: NetworkDevice) => detailRoute("regions", row.regionId) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: NetworkDevice) => row.datacenterName, link: (row: NetworkDevice) => detailRoute("datacenters", row.datacenterId) },
        { key: "rackUnit", label: "Позиция U", value: (row: NetworkDevice) => (row.rackUnitStart ? `U${row.rackUnitStart} (${row.rackUnitSize}U)` : "—") },
        { key: "category", label: "Категория", value: (row: NetworkDevice) => row.category }
      ];
    case "cables":
      return [
        { key: "name", label: "Имя", value: (row: Cable) => row.name, link: (row: Cable) => detailRoute("cables", row.id) },
        { key: "device", label: "Устройство", className: "cell-link", value: (row: Cable) => row.deviceName, link: (row: Cable) => detailRoute("devices", row.deviceId) },
        { key: "interface", label: "Интерфейс", className: "cell-link", value: (row: Cable) => row.interfaceName ?? "—", link: (row: Cable) => (row.interfaceId ? detailRoute("interfaces", row.interfaceId) : null) },
        { key: "type", label: "Тип", value: (row: Cable) => row.cableType },
        { key: "note", label: "Примечание", value: (row: Cable) => row.note }
      ];
    case "interfaces":
      return [
        { key: "name", label: "Имя", value: (row: DeviceInterface) => row.name, link: (row: DeviceInterface) => detailRoute("interfaces", row.id) },
        { key: "device", label: "Устройство", className: "cell-link", value: (row: DeviceInterface) => row.deviceName, link: (row: DeviceInterface) => detailRoute("devices", row.deviceId) },
        { key: "type", label: "Тип", value: (row: DeviceInterface) => row.interfaceType },
        { key: "cable", label: "Кабель", className: "cell-link", value: (row: DeviceInterface) => row.cableName ?? "—", link: (row: DeviceInterface) => (row.cableId ? detailRoute("cables", row.cableId) : null) }
      ];
    case "prefixes":
      return [
        { key: "prefix", label: "Префикс", value: (row: Prefix) => row.prefix, link: (row: Prefix) => detailRoute("prefixes", row.id), className: "mono-cell" },
        { key: "children", label: "Потомки", className: "cell-link", value: (row: Prefix) => row.childCount, link: (row: Prefix) => filterRoute("ipAddresses", { prefixId: row.id }) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: Prefix) => row.regionName, link: (row: Prefix) => detailRoute("regions", row.regionId) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: Prefix) => row.datacenterName, link: (row: Prefix) => detailRoute("datacenters", row.datacenterId) },
        { key: "description", label: "Описание", value: (row: Prefix) => row.description }
      ];
    case "ipAddresses":
      return [
        { key: "address", label: "Адрес", value: (row: IpAddress) => row.address, link: (row: IpAddress) => detailRoute("ipAddresses", row.id), className: "mono-cell" },
        { key: "prefix", label: "Префикс", className: "cell-link", value: (row: IpAddress) => row.prefix, link: (row: IpAddress) => detailRoute("prefixes", row.prefixId) },
        { key: "dns", label: "DNS-имя", value: (row: IpAddress) => row.dnsName || "—" },
        { key: "vrf", label: "VRF", value: (row: IpAddress) => row.vrf || "—" },
        { key: "service", label: "Сервис", value: (row: IpAddress) => row.service || "—" },
        { key: "description", label: "Описание", value: (row: IpAddress) => row.description }
      ];
    case "vlans":
      return [
        { key: "number", label: "№ VLAN", value: (row: Vlan) => row.number },
        { key: "name", label: "Имя", value: (row: Vlan) => row.name, link: (row: Vlan) => detailRoute("vlans", row.id) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: Vlan) => row.regionName, link: (row: Vlan) => detailRoute("regions", row.regionId) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: Vlan) => row.datacenterName, link: (row: Vlan) => detailRoute("datacenters", row.datacenterId) },
        { key: "prefix", label: "Префикс", className: "cell-link", value: (row: Vlan) => row.prefix ?? "—", link: (row: Vlan) => (row.prefixId ? detailRoute("prefixes", row.prefixId) : null) },
        { key: "description", label: "Описание", value: (row: Vlan) => row.description }
      ];
    case "vpnTunnels":
      return [
        { key: "name", label: "Имя", value: (row: VpnTunnel) => row.name, link: (row: VpnTunnel) => detailRoute("vpnTunnels", row.id) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: VpnTunnel) => row.datacenterName, link: (row: VpnTunnel) => detailRoute("datacenters", row.datacenterId) },
        { key: "device", label: "Устройство", className: "cell-link", value: (row: VpnTunnel) => row.deviceName, link: (row: VpnTunnel) => detailRoute("devices", row.deviceId) },
        { key: "type", label: "Тип", value: (row: VpnTunnel) => row.vpnType }
      ];
    case "corporateVpns":
      return [
        { key: "name", label: "Имя", value: (row: CorporateVpn) => row.name, link: (row: CorporateVpn) => detailRoute("corporateVpns", row.id) },
        { key: "devices", label: "Устройств", className: "cell-link", value: (row: CorporateVpn) => row.deviceCount, link: (row: CorporateVpn) => filterRoute("devices", { corporateVpnId: row.id }) },
        { key: "type", label: "Тип", value: (row: CorporateVpn) => row.vpnType }
      ];
    case "virtualMachines":
      return [
        { key: "name", label: "Имя", value: (row: VirtualMachine) => row.name, link: (row: VirtualMachine) => detailRoute("virtualMachines", row.id) },
        { key: "region", label: "Регион", className: "cell-link", value: (row: VirtualMachine) => row.regionName, link: (row: VirtualMachine) => detailRoute("regions", row.regionId) },
        { key: "datacenter", label: "ЦОД", className: "cell-link", value: (row: VirtualMachine) => row.datacenterName, link: (row: VirtualMachine) => detailRoute("datacenters", row.datacenterId) },
        { key: "cluster", label: "Кластер", value: (row: VirtualMachine) => row.clusterName },
        { key: "primaryIp", label: "Основной IP", value: (row: VirtualMachine) => row.primaryIpAddress ?? "—", className: "mono-cell" },
        { key: "status", label: "Статус", value: (row: VirtualMachine) => row.status }
      ];
    default:
      return [];
  }
});

watch(
  () => route.fullPath,
  () => {
    selectedIds.value = [];
    tableQuery.value = "";
    noticeMessage.value = null;
  }
);

onMounted(() => {
  workspaceStore.ensureLoaded();
  workspaceStore.loadChangeJournal();
});

function queryValue(key: string): string | null {
  const rawValue = route.query[key];
  if (Array.isArray(rawValue)) {
    return rawValue[0] ?? null;
  }

  return typeof rawValue === "string" && rawValue ? rawValue : null;
}

function matchesResourceFilters(row: any): boolean {
  const filters = queryFilters.value;

  switch (resourceKey.value) {
    case "datacenters":
      return !filters.regionId || row.regionId === filters.regionId;
    case "racks":
      return (!filters.regionId || row.regionId === filters.regionId) && (!filters.datacenterId || row.datacenterId === filters.datacenterId);
    case "devices": {
      const corporateVpnId = filters.corporateVpnId;
      const vpnDevices = corporateVpnId ? corporateVpnDeviceMap.value[corporateVpnId] ?? [] : [];

      return (
        (!filters.regionId || row.regionId === filters.regionId) &&
        (!filters.datacenterId || row.datacenterId === filters.datacenterId) &&
        (!filters.rackId || row.rackId === filters.rackId) &&
        (!corporateVpnId || vpnDevices.includes(row.id))
      );
    }
    case "cables":
      return (!filters.deviceId || row.deviceId === filters.deviceId) && (!filters.interfaceId || row.interfaceId === filters.interfaceId);
    case "interfaces":
      return (!filters.deviceId || row.deviceId === filters.deviceId) && (!filters.cableId || row.cableId === filters.cableId);
    case "prefixes":
      return (!filters.regionId || row.regionId === filters.regionId) && (!filters.datacenterId || row.datacenterId === filters.datacenterId);
    case "ipAddresses":
      return !filters.prefixId || row.prefixId === filters.prefixId;
    case "vlans":
      return (
        (!filters.regionId || row.regionId === filters.regionId) &&
        (!filters.datacenterId || row.datacenterId === filters.datacenterId) &&
        (!filters.prefixId || row.prefixId === filters.prefixId)
      );
    case "vpnTunnels":
      return (!filters.datacenterId || row.datacenterId === filters.datacenterId) && (!filters.deviceId || row.deviceId === filters.deviceId);
    case "virtualMachines":
      return (!filters.regionId || row.regionId === filters.regionId) && (!filters.datacenterId || row.datacenterId === filters.datacenterId);
    default:
      return true;
  }
}

function searchValues(row: any): unknown[] {
  switch (resourceKey.value) {
    case "regions":
      return [row.name, row.description, row.datacenterCount];
    case "datacenters":
      return [row.name, row.regionName, row.address, row.description];
    case "racks":
      return [row.name, row.regionName, row.datacenterName, row.identifier, row.description];
    case "devices":
      return [row.name, row.regionName, row.datacenterName, row.rackName, row.category, row.description];
    case "cables":
      return [row.name, row.deviceName, row.interfaceName, row.cableType, row.note];
    case "interfaces":
      return [row.name, row.deviceName, row.interfaceType, row.cableName, row.description];
    case "prefixes":
      return [row.prefix, row.regionName, row.datacenterName, row.description];
    case "ipAddresses":
      return [row.address, row.prefix, row.dnsName, row.vrf, row.service, row.description];
    case "vlans":
      return [row.number, row.name, row.regionName, row.datacenterName, row.prefix, row.description];
    case "vpnTunnels":
      return [row.name, row.datacenterName, row.deviceName, row.vpnType, row.description];
    case "corporateVpns":
      return [row.name, row.vpnType, row.deviceNames];
    case "virtualMachines":
      return [row.name, row.regionName, row.datacenterName, row.clusterName, row.primaryIpAddress, row.status, row.description];
    default:
      return [];
  }
}

function lookupName(filterKey: string, id: string): string {
  const snapshot = workspaceStore.snapshot;

  switch (filterKey) {
    case "regionId":
      return snapshot.regions.find((item) => item.id === id)?.name ?? id;
    case "datacenterId":
      return snapshot.datacenters.find((item) => item.id === id)?.name ?? id;
    case "rackId":
      return snapshot.racks.find((item) => item.id === id)?.name ?? id;
    case "deviceId":
      return snapshot.devices.find((item) => item.id === id)?.name ?? id;
    case "interfaceId":
      return snapshot.deviceInterfaces.find((item) => item.id === id)?.name ?? id;
    case "cableId":
      return snapshot.cables.find((item) => item.id === id)?.name ?? id;
    case "prefixId":
      return snapshot.prefixes.find((item) => item.id === id)?.prefix ?? id;
    case "corporateVpnId":
      return snapshot.corporateVpns.find((item) => item.id === id)?.name ?? id;
    default:
      return id;
  }
}

function detailRoute(resource: WorkspaceResourceKey, id: string): RouteLocationRaw {
  if (resource === "racks") {
    return {
      name: "rackDetails",
      params: { id }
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

function filterRoute(routeName: string, filters: Record<string, string>): RouteLocationRaw {
  return {
    name: routeName,
    query: filters
  };
}

function toggleAllSelection() {
  if (allVisibleSelected.value) {
    selectedIds.value = [];
    return;
  }

  selectedIds.value = visibleRows.value.map((row) => row.id);
}

function toggleRowSelection(id: string) {
  if (selectedRowSet.value.has(id)) {
    selectedIds.value = selectedIds.value.filter((value) => value !== id);
    return;
  }

  selectedIds.value = [...selectedIds.value, id];
}

function openCreateForm() {
  formMode.value = "create";
  editingRow.value = null;
  workspaceStore.errorMessage = null;
  formOpen.value = true;
}

function openEditForm(row: any) {
  formMode.value = "edit";
  editingRow.value = row;
  workspaceStore.errorMessage = null;
  formOpen.value = true;
}

async function onFormSaved(payload: { createdId: string | null; updated: boolean }) {
  formOpen.value = false;

  if (!payload.updated && payload.createdId) {
    noticeMessage.value = "Элемент добавлен.";
    await router.push(detailRoute(resourceKey.value, payload.createdId));
    return;
  }

  noticeMessage.value = payload.updated ? "Элемент обновлен." : noticeMessage.value;
}

function askDelete(ids: string[], titleValue: string) {
  deleteDialogIds.value = ids;
  deleteDialogTitle.value = titleValue;
  deleteDialogOpen.value = true;
}

function deleteSelected() {
  if (!selectedIds.value.length) {
    return;
  }

  askDelete([...selectedIds.value], `Удалить выбранные элементы из раздела \"${title.value}\"?`);
}

function deleteSingle(row: any) {
  const rowName = columns.value[0]?.value(row) ?? row.id;
  askDelete([row.id], `Удалить \"${rowName}\"?`);
}

function closeDeleteDialog() {
  deleteDialogOpen.value = false;
}

async function confirmDelete() {
  if (!deleteDialogIds.value.length) {
    deleteDialogOpen.value = false;
    return;
  }

  const deletedCount = await workspaceStore.bulkDelete(resourceKey.value, deleteDialogIds.value);
  selectedIds.value = selectedIds.value.filter((value) => !deleteDialogIds.value.includes(value));
  noticeMessage.value = deletedCount > 0 ? `Удалено элементов: ${deletedCount}.` : "Удаление не выполнено.";
  deleteDialogOpen.value = false;
}

function clearSingleFilter(filterKey: string) {
  const nextQuery = { ...route.query };
  delete nextQuery[filterKey];
  router.push({ name: route.name ?? "prefixes", query: nextQuery });
}

function clearAllFilters() {
  router.push({ name: route.name ?? "prefixes" });
}

function exportRows() {
  const exportSource = selectedIds.value.length
    ? visibleRows.value.filter((row) => selectedRowSet.value.has(row.id))
    : visibleRows.value;

  exportTableToExcel({
    fileName: buildDatedExcelFileName(
      selectedIds.value.length
        ? `IPAM_${resourceKey.value}_selected`
        : `IPAM_${resourceKey.value}_all`
    ),
    sheetName: exportTitle.value,
    headers: columns.value.map((column) => column.label),
    rows: exportSource.map((row) => columns.value.map((column) => column.value(row)))
  });
}
</script>

<template>
  <section class="page">
    <header class="page-header">
      <h3>{{ title }}</h3>

      <div class="toolbar-actions">
        <button type="button" class="action-button ghost" @click="exportRows">Экспорт</button>
        <button type="button" class="action-button danger" :disabled="!selectedCount || workspaceStore.deleting" @click="deleteSelected">
          Удалить выбранные
        </button>
        <button type="button" class="action-button" :disabled="workspaceStore.creating" @click="openCreateForm">
          {{ workspaceStore.creating ? "Сохранение..." : "Добавить" }}
        </button>
      </div>
    </header>

    <div class="panel">
      <div class="table-toolbar">
        <div class="meta">
          <span class="count-pill">Всего объектов: {{ totalCount }}</span>
          <span class="count-pill">Показано: {{ visibleRows.length }}</span>
          <span v-if="selectedCount" class="count-pill selected-pill">Выбрано: {{ selectedCount }}</span>
        </div>

        <div class="search-row">
          <input v-model="tableQuery" type="search" placeholder="Быстрый поиск по таблице" />
          <button v-if="activeFilterChips.length" type="button" class="clear-button" @click="clearAllFilters">Сбросить фильтры</button>
        </div>
      </div>

      <div v-if="activeFilterChips.length" class="chips">
        <button v-for="chip in activeFilterChips" :key="chip.key" type="button" class="chip" @click="clearSingleFilter(chip.key)">
          {{ chip.label }}
        </button>
      </div>

      <div v-if="noticeMessage" class="notice">
        {{ noticeMessage }}
      </div>

      <div v-if="workspaceStore.loading" class="loading">
        Загрузка таблицы...
      </div>

      <div v-else-if="!visibleRows.length" class="empty">
        По текущим фильтрам и поиску данные не найдены.
      </div>

      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th class="checkbox-cell">
                <input :checked="allVisibleSelected" type="checkbox" @change="toggleAllSelection" />
              </th>
              <th
                v-for="column in columns"
                :key="column.key"
                :class="column.className"
              >
                {{ column.label }}
              </th>
              <th class="actions-cell">Действия</th>
            </tr>
          </thead>

          <tbody>
            <tr
              v-for="row in visibleRows"
              :key="row.id"
            >
              <td class="checkbox-cell">
                <input
                  :checked="selectedRowSet.has(row.id)"
                  type="checkbox"
                  @change="toggleRowSelection(row.id)"
                />
              </td>

              <td
                v-for="column in columns"
                :key="column.key"
                :class="column.className"
              >
                <RouterLink
                  v-if="column.link && column.link(row)"
                  :to="column.link(row)!"
                  class="table-link"
                >
                  {{ column.value(row) }}
                </RouterLink>
                <span v-else>{{ column.value(row) }}</span>
              </td>

              <td class="actions-cell">
                <button type="button" class="icon-button" title="Редактировать" @click="openEditForm(row)">
                  <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M4 16.5V20h3.5L18 9.5 14.5 6 4 16.5Z" />
                    <path d="M13.5 7 17 10.5" />
                  </svg>
                </button>

                <button type="button" class="icon-button danger-icon" title="Удалить" @click="deleteSingle(row)">
                  <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M5 7h14" />
                    <path d="M10 11v6" />
                    <path d="M14 11v6" />
                    <path d="M8 7l1-2h6l1 2" />
                    <path d="M7 7l1 12h8l1-12" />
                  </svg>
                </button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <IpamEntityFormModal
      :open="formOpen"
      :mode="formMode"
      :resource="resourceKey"
      :row="editingRow"
      :title="title"
      @close="formOpen = false"
      @saved="onFormSaved"
    />

    <DeleteConfirmModal
      :open="deleteDialogOpen"
      :title="deleteDialogTitle"
      :loading="workspaceStore.deleting"
      @close="closeDeleteDialog"
      @confirm="confirmDelete"
    />
  </section>
</template>

<style scoped>
.page {
  min-width: 0;
}

.page-header {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  align-items: center;
  margin-bottom: 0.75rem;
  flex-wrap: wrap;
}

h3 {
  margin: 0;
  font-size: 1.55rem;
}

.toolbar-actions {
  display: flex;
  gap: 0.5rem;
  flex-wrap: wrap;
}

.action-button,
.clear-button {
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.72rem;
  padding: 0.66rem 0.88rem;
  color: var(--text-main);
  background: rgba(255, 255, 255, 0.04);
  cursor: pointer;
  font: inherit;
}

.action-button:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.action-button.ghost {
  background: rgba(6, 182, 212, 0.12);
}

.action-button.danger {
  background: rgba(239, 68, 68, 0.14);
  border-color: rgba(239, 68, 68, 0.2);
}

.panel {
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 1rem;
  padding: 0.85rem;
  background: linear-gradient(180deg, rgba(5, 17, 31, 0.88), rgba(3, 11, 22, 0.92));
}

.table-toolbar {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  align-items: center;
  flex-wrap: wrap;
}

.meta,
.search-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  flex-wrap: wrap;
}

.count-pill {
  border-radius: 999px;
  padding: 0.32rem 0.7rem;
  font-size: 0.82rem;
  background: rgba(255, 255, 255, 0.04);
  color: var(--text-subtle);
}

.selected-pill {
  background: rgba(6, 182, 212, 0.16);
  color: var(--accent-cyan-soft);
}

.search-row input {
  min-width: 260px;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 0.72rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-main);
  padding: 0.68rem 0.82rem;
  font: inherit;
}

.chips {
  display: flex;
  gap: 0.45rem;
  flex-wrap: wrap;
  margin-top: 0.75rem;
}

.chip {
  border: 1px solid rgba(6, 182, 212, 0.24);
  border-radius: 999px;
  background: rgba(6, 182, 212, 0.12);
  color: var(--text-main);
  padding: 0.34rem 0.72rem;
  cursor: pointer;
  font: inherit;
}

.notice,
.loading,
.empty {
  margin-top: 0.75rem;
  border-radius: 0.8rem;
  padding: 0.78rem 0.9rem;
}

.notice {
  border: 1px solid rgba(6, 182, 212, 0.16);
  background: rgba(6, 182, 212, 0.08);
}

.loading,
.empty {
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-subtle);
}

.table-wrap {
  margin-top: 0.75rem;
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

.checkbox-cell,
.actions-cell {
  width: 1%;
}

.mono-cell {
  font-family: var(--font-mono);
}

.table-link {
  color: var(--accent-cyan-soft);
  text-decoration: none;
}

.table-link:hover {
  text-decoration: underline;
}

.actions-cell {
  display: table-cell;
}

.icon-button {
  width: 32px;
  height: 32px;
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 0.55rem;
  background: rgba(255, 255, 255, 0.03);
  color: var(--text-main);
  cursor: pointer;
  margin-right: 0.28rem;
}

.icon-button svg {
  width: 16px;
  height: 16px;
  stroke: currentColor;
  fill: none;
  stroke-linecap: round;
  stroke-linejoin: round;
  stroke-width: 1.8;
}

.danger-icon {
  color: #fda4af;
  border-color: rgba(239, 68, 68, 0.2);
}

@media (max-width: 900px) {
  .search-row input {
    min-width: 0;
    width: 100%;
  }

  .toolbar-actions,
  .search-row {
    width: 100%;
  }
}
</style>
