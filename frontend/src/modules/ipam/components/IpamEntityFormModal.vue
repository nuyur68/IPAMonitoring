<script setup lang="ts">
import { computed, reactive, watch } from "vue";

import SearchableSelect from "@/modules/ipam/components/SearchableSelect.vue";
import type { WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";

type FormMode = "create" | "edit";
type FieldType = "text" | "textarea" | "number" | "select" | "multiselect";

interface FormOption {
  value: string;
  label: string;
}

interface FormField {
  key: string;
  label: string;
  type: FieldType;
  required?: boolean;
  min?: number;
  max?: number;
  placeholder?: string;
  options?: () => FormOption[];
  nullable?: boolean;
  wide?: boolean;
}

const props = defineProps<{
  open: boolean;
  mode: FormMode;
  resource: WorkspaceResourceKey;
  row?: Record<string, any> | null;
  title: string;
}>();

const emit = defineEmits<{
  close: [];
  saved: [{ createdId: string | null; updated: boolean }];
}>();

const workspaceStore = useIpamWorkspaceStore();
const formValues = reactive<Record<string, any>>({});

const formError = computed(() => workspaceStore.errorMessage);
const modalTitle = computed(() => (props.mode === "create" ? `Добавить: ${props.title}` : `Редактировать: ${props.title}`));
const modalSubtitle = computed(() =>
  props.mode === "create"
    ? "Заполните нужные поля и сохраните новый элемент."
    : "Измените параметры элемента и сохраните обновления."
);

const schema = computed<FormField[]>(() => {
  const regionOptions = () => workspaceStore.snapshot.regions.map((region) => ({ value: region.id, label: region.name }));
  const datacenterOptions = () =>
    workspaceStore.snapshot.datacenters
      .filter((datacenter) => !formValues.regionId || datacenter.regionId === formValues.regionId)
      .map((datacenter) => ({ value: datacenter.id, label: `${datacenter.name} (${datacenter.regionName})` }));
  const rackOptions = () =>
    workspaceStore.snapshot.racks
      .filter((rack) => !formValues.datacenterId || rack.datacenterId === formValues.datacenterId)
      .map((rack) => ({ value: rack.id, label: `${rack.name} (${rack.identifier})` }));
  const deviceOptions = () =>
    workspaceStore.snapshot.devices
      .filter((device) => !formValues.datacenterId || device.datacenterId === formValues.datacenterId)
      .map((device) => ({ value: device.id, label: `${device.name} (${device.category})` }));
  const interfaceOptions = () =>
    workspaceStore.snapshot.deviceInterfaces
      .filter((item) => !formValues.deviceId || item.deviceId === formValues.deviceId)
      .map((item) => ({ value: item.id, label: `${item.name} (${item.deviceName})` }));
  const prefixOptions = () =>
    workspaceStore.snapshot.prefixes
      .filter((prefix) => !formValues.datacenterId || prefix.datacenterId === formValues.datacenterId)
      .map((prefix) => ({ value: prefix.id, label: `${prefix.prefix} (${prefix.datacenterName})` }));

  switch (props.resource) {
    case "regions":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "datacenters":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "address", label: "Адрес", type: "text", required: true },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "racks":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "identifier", label: "Идентификатор", type: "text", required: true },
        { key: "unitCount", label: "Количество юнитов", type: "number", required: true, min: 1, max: 100 },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "devices":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "category", label: "Категория", type: "select", required: true, options: () => [
          { value: "Коммутатор", label: "Коммутатор" },
          { value: "FW", label: "FW" },
          { value: "Маршрутизатор", label: "Маршрутизатор" },
          { value: "VPN-шлюз", label: "VPN-шлюз" },
          { value: "Сервер", label: "Сервер" }
        ] },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "rackId", label: "Стойка", type: "select", nullable: true, options: rackOptions },
        { key: "rackUnitStart", label: "Позиция U", type: "number", min: 1, max: 100 },
        { key: "rackUnitSize", label: "Размер U", type: "number", min: 1, max: 20 },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "cables":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "deviceId", label: "Устройство", type: "select", required: true, options: deviceOptions },
        { key: "interfaceId", label: "Интерфейс", type: "select", nullable: true, options: interfaceOptions },
        {
          key: "cableType",
          label: "Тип",
          type: "select",
          required: true,
          options: () => [
            { value: "Оптика", label: "Оптика" },
            { value: "Медь", label: "Медь" },
            { value: "Виртуальный", label: "Виртуальный" }
          ]
        },
        { key: "note", label: "Примечание", type: "textarea", wide: true }
      ];
    case "interfaces":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "deviceId", label: "Устройство", type: "select", required: true, options: deviceOptions },
        {
          key: "interfaceType",
          label: "Тип",
          type: "select",
          required: true,
          options: () => [
            { value: "uplink", label: "uplink" },
            { value: "lan", label: "lan" },
            { value: "wan", label: "wan" },
            { value: "trunk", label: "trunk" },
            { value: "vpn", label: "vpn" },
            { value: "server", label: "server" },
            { value: "access", label: "access" },
            { value: "site-to-site", label: "site-to-site" }
          ]
        },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "prefixes":
      return [
        { key: "prefix", label: "Префикс", type: "text", required: true, placeholder: "10.10.0.0/24" },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "ipAddresses":
      return [
        { key: "address", label: "Адрес", type: "text", required: true },
        { key: "prefixId", label: "Префикс", type: "select", required: true, options: prefixOptions },
        { key: "dnsName", label: "DNS-имя", type: "text" },
        { key: "vrf", label: "VRF", type: "text" },
        { key: "service", label: "Сервис", type: "text" },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "vlans":
      return [
        { key: "number", label: "VLAN ID", type: "number", required: true, min: 1, max: 4094 },
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "prefixId", label: "Префикс", type: "select", nullable: true, options: prefixOptions },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "vpnTunnels":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "deviceId", label: "Устройство", type: "select", required: true, options: deviceOptions },
        {
          key: "vpnType",
          label: "Тип",
          type: "select",
          required: true,
          options: () => [
            { value: "IPsec", label: "IPsec" },
            { value: "WireGuard", label: "WireGuard" },
            { value: "GRE", label: "GRE" },
            { value: "OpenVPN", label: "OpenVPN" },
            { value: "L2TP", label: "L2TP" },
            { value: "IKEv2", label: "IKEv2" }
          ]
        },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "corporateVpns":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        {
          key: "vpnType",
          label: "Тип",
          type: "select",
          required: true,
          options: () => [
            { value: "SSL VPN", label: "SSL VPN" },
            { value: "OpenVPN", label: "OpenVPN" },
            { value: "AnyConnect", label: "AnyConnect" },
            { value: "IKEv2", label: "IKEv2" },
            { value: "IPsec", label: "IPsec" },
            { value: "WireGuard", label: "WireGuard" }
          ]
        },
        { key: "deviceIds", label: "Устройства", type: "multiselect", options: deviceOptions, wide: true },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    case "virtualMachines":
      return [
        { key: "name", label: "Имя", type: "text", required: true },
        { key: "regionId", label: "Регион", type: "select", required: true, options: regionOptions },
        { key: "datacenterId", label: "ЦОД", type: "select", required: true, options: datacenterOptions },
        { key: "clusterName", label: "Кластер", type: "text", required: true },
        { key: "primaryIpAddress", label: "Основной IP", type: "text" },
        { key: "cpu", label: "CPU", type: "number", required: true, min: 1, max: 128 },
        { key: "memoryGb", label: "RAM, GB", type: "number", required: true, min: 1, max: 1024 },
        {
          key: "status",
          label: "Статус",
          type: "select",
          required: true,
          options: () => [
            { value: "running", label: "running" },
            { value: "stopped", label: "stopped" },
            { value: "suspended", label: "suspended" }
          ]
        },
        { key: "description", label: "Описание", type: "textarea", wide: true }
      ];
    default:
      return [];
  }
});

watch(
  () => [props.open, props.mode, props.resource, props.row?.id],
  () => {
    if (!props.open) {
      return;
    }

    workspaceStore.errorMessage = null;

    const values = props.mode === "create" ? getDefaultFormValues() : getRowFormValues(props.row ?? {});

    for (const key of Object.keys(formValues)) {
      delete formValues[key];
    }

    Object.assign(formValues, values);
  },
  { immediate: true }
);

watch(
  () => formValues.regionId,
  () => {
    if (!props.open) {
      return;
    }

    const datacenters = workspaceStore.snapshot.datacenters.filter(
      (datacenter) => !formValues.regionId || datacenter.regionId === formValues.regionId
    );

    if ("datacenterId" in formValues && datacenters.length > 0 && !datacenters.some((item) => item.id === formValues.datacenterId)) {
      formValues.datacenterId = datacenters[0].id;
    }
  }
);

watch(
  () => formValues.datacenterId,
  () => {
    if (!props.open) {
      return;
    }

    const racks = workspaceStore.snapshot.racks.filter((rack) => !formValues.datacenterId || rack.datacenterId === formValues.datacenterId);
    if ("rackId" in formValues && formValues.rackId && !racks.some((item) => item.id === formValues.rackId)) {
      formValues.rackId = "";
    }

    const prefixes = workspaceStore.snapshot.prefixes.filter(
      (prefix) => !formValues.datacenterId || prefix.datacenterId === formValues.datacenterId
    );
    if ("prefixId" in formValues && formValues.prefixId && !prefixes.some((item) => item.id === formValues.prefixId)) {
      formValues.prefixId = "";
    }
  }
);

watch(
  () => formValues.deviceId,
  () => {
    if (!props.open) {
      return;
    }

    const interfaces = workspaceStore.snapshot.deviceInterfaces.filter(
      (item) => !formValues.deviceId || item.deviceId === formValues.deviceId
    );

    if ("interfaceId" in formValues && formValues.interfaceId && !interfaces.some((item) => item.id === formValues.interfaceId)) {
      formValues.interfaceId = "";
    }
  }
);

watch(
  () => formValues.address,
  () => {
    if (!props.open || props.resource !== "ipAddresses") {
      return;
    }

    const address = typeof formValues.address === "string" ? formValues.address.trim() : "";
    if (!address) {
      return;
    }

    const matchedPrefixId = resolveBestPrefixForAddress(address);
    if (matchedPrefixId) {
      formValues.prefixId = matchedPrefixId;
    }
  }
);

function getDefaultFormValues(): Record<string, any> {
  const firstRegion = workspaceStore.snapshot.regions[0];
  const firstDatacenter = workspaceStore.snapshot.datacenters[0];
  const firstDevice = workspaceStore.snapshot.devices[0];
  const firstPrefix = workspaceStore.snapshot.prefixes[0];

  switch (props.resource) {
    case "regions":
      return { name: "", description: "" };
    case "datacenters":
      return { name: "", regionId: firstRegion?.id ?? "", address: "", description: "" };
    case "racks":
      return { name: "", regionId: firstRegion?.id ?? "", datacenterId: firstDatacenter?.id ?? "", identifier: "", unitCount: 42, description: "" };
    case "devices":
      return {
        name: "",
        regionId: firstRegion?.id ?? "",
        datacenterId: firstDatacenter?.id ?? "",
        rackId: "",
        rackUnitStart: null,
        rackUnitSize: 1,
        category: "Коммутатор",
        description: ""
      };
    case "cables":
      return { name: "", deviceId: firstDevice?.id ?? "", interfaceId: "", cableType: "Оптика", note: "" };
    case "interfaces":
      return { name: "", deviceId: firstDevice?.id ?? "", interfaceType: "uplink", description: "" };
    case "prefixes":
      return { prefix: "", regionId: firstRegion?.id ?? "", datacenterId: firstDatacenter?.id ?? "", description: "" };
    case "ipAddresses":
      return { address: "", prefixId: firstPrefix?.id ?? "", dnsName: "", vrf: "", service: "", description: "" };
    case "vlans":
      return { number: 100, name: "", regionId: firstRegion?.id ?? "", datacenterId: firstDatacenter?.id ?? "", prefixId: "", description: "" };
    case "vpnTunnels":
      return { name: "", datacenterId: firstDatacenter?.id ?? "", deviceId: firstDevice?.id ?? "", vpnType: "IPsec", description: "" };
    case "corporateVpns":
      return { name: "", vpnType: "SSL VPN", deviceIds: [], description: "" };
    case "virtualMachines":
      return {
        name: "",
        regionId: firstRegion?.id ?? "",
        datacenterId: firstDatacenter?.id ?? "",
        clusterName: "",
        primaryIpAddress: "",
        cpu: 2,
        memoryGb: 4,
        status: "running",
        description: ""
      };
    default:
      return {};
  }
}

function getRowFormValues(row: Record<string, any>): Record<string, any> {
  switch (props.resource) {
    case "regions":
      return { name: row.name, description: row.description };
    case "datacenters":
      return { name: row.name, regionId: row.regionId, address: row.address, description: row.description };
    case "racks":
      return {
        name: row.name,
        regionId: row.regionId,
        datacenterId: row.datacenterId,
        identifier: row.identifier,
        unitCount: row.unitCount,
        description: row.description
      };
    case "devices":
      return {
        name: row.name,
        regionId: row.regionId,
        datacenterId: row.datacenterId,
        rackId: row.rackId ?? "",
        rackUnitStart: row.rackUnitStart,
        rackUnitSize: row.rackUnitSize,
        category: row.category,
        description: row.description
      };
    case "cables":
      return { name: row.name, deviceId: row.deviceId, interfaceId: row.interfaceId ?? "", cableType: row.cableType, note: row.note };
    case "interfaces":
      return { name: row.name, deviceId: row.deviceId, interfaceType: row.interfaceType, description: row.description };
    case "prefixes":
      return { prefix: row.prefix, regionId: row.regionId, datacenterId: row.datacenterId, description: row.description };
    case "ipAddresses":
      return {
        address: row.address,
        prefixId: row.prefixId,
        dnsName: row.dnsName,
        vrf: row.vrf,
        service: row.service,
        description: row.description
      };
    case "vlans":
      return {
        number: row.number,
        name: row.name,
        regionId: row.regionId,
        datacenterId: row.datacenterId,
        prefixId: row.prefixId ?? "",
        description: row.description
      };
    case "vpnTunnels":
      return {
        name: row.name,
        datacenterId: row.datacenterId,
        deviceId: row.deviceId,
        vpnType: row.vpnType,
        description: row.description
      };
    case "corporateVpns":
      return {
        name: row.name,
        vpnType: row.vpnType,
        deviceIds: String(row.deviceIdsCsv ?? "")
          .split(",")
          .map((item) => item.trim())
          .filter(Boolean),
        description: ""
      };
    case "virtualMachines":
      return {
        name: row.name,
        regionId: row.regionId,
        datacenterId: row.datacenterId,
        clusterName: row.clusterName,
        primaryIpAddress: row.primaryIpAddress ?? "",
        cpu: row.cpu,
        memoryGb: row.memoryGb,
        status: row.status,
        description: row.description
      };
    default:
      return {};
  }
}

function getFieldOptions(field: FormField): FormOption[] {
  return field.options?.() ?? [];
}

function parseIpv4ToLong(value: string): number | null {
  const segments = value.trim().split(".");
  if (segments.length !== 4) {
    return null;
  }

  let result = 0;
  for (const segment of segments) {
    if (!/^\d+$/.test(segment)) {
      return null;
    }

    const number = Number(segment);
    if (number < 0 || number > 255) {
      return null;
    }

    result = result * 256 + number;
  }

  return result;
}

function parsePrefixCidr(prefix: string): { network: number; maskBits: number; mask: number } | null {
  const [networkPart, maskPart] = prefix.trim().split("/");
  if (!networkPart || !maskPart) {
    return null;
  }

  const network = parseIpv4ToLong(networkPart);
  if (network === null) {
    return null;
  }

  const maskBits = Number(maskPart);
  if (!Number.isInteger(maskBits) || maskBits < 0 || maskBits > 32) {
    return null;
  }

  const mask = maskBits === 0 ? 0 : (0xffffffff << (32 - maskBits)) >>> 0;
  const normalizedNetwork = network & mask;
  if (normalizedNetwork !== network) {
    return null;
  }

  return {
    network: normalizedNetwork >>> 0,
    maskBits,
    mask
  };
}

function isIpv4InPrefix(address: string, prefix: string): boolean {
  const ip = parseIpv4ToLong(address);
  const parsedPrefix = parsePrefixCidr(prefix);
  if (ip === null || !parsedPrefix) {
    return false;
  }

  return ((ip >>> 0) & parsedPrefix.mask) === parsedPrefix.network;
}

function resolveBestPrefixForAddress(address: string): string | null {
  const ip = parseIpv4ToLong(address);
  if (ip === null) {
    return null;
  }

  const candidates = workspaceStore.snapshot.prefixes
    .map((prefix) => {
      const parsed = parsePrefixCidr(prefix.prefix);
      return {
        id: prefix.id,
        parsed
      };
    })
    .filter((item): item is { id: string; parsed: { network: number; maskBits: number; mask: number } } => Boolean(item.parsed))
    .filter((item) => ((ip >>> 0) & item.parsed.mask) === item.parsed.network)
    .sort((left, right) => right.parsed.maskBits - left.parsed.maskBits);

  return candidates[0]?.id ?? null;
}

function validateForm(): string | null {
  for (const field of schema.value) {
    if (!field.required) {
      continue;
    }

    const value = formValues[field.key];
    if (field.type === "multiselect") {
      if (!Array.isArray(value) || !value.length) {
        return `Заполните поле \"${field.label}\".`;
      }
      continue;
    }

    if (value === null || value === undefined || value === "") {
      return `Заполните поле \"${field.label}\".`;
    }
  }

  if (props.resource === "prefixes") {
    const prefixValue = String(formValues.prefix ?? "").trim();
    if (!parsePrefixCidr(prefixValue)) {
      return "Префикс должен быть в формате IPv4 CIDR, например 10.10.0.0/24.";
    }
  }

  if (props.resource === "ipAddresses") {
    const addressValue = String(formValues.address ?? "").trim();
    if (parseIpv4ToLong(addressValue) === null) {
      return "IP-адрес должен быть корректным IPv4-адресом, например 10.10.0.1.";
    }

    const prefixId = String(formValues.prefixId ?? "").trim();
    if (!prefixId) {
      return "Для IP-адреса нужно выбрать префикс.";
    }

    const prefix = workspaceStore.snapshot.prefixes.find((item) => item.id === prefixId);
    if (!prefix) {
      return "Выбранный префикс не найден.";
    }

    if (!isIpv4InPrefix(addressValue, prefix.prefix)) {
      return `IP-адрес ${addressValue} не входит в выбранный префикс ${prefix.prefix}.`;
    }
  }

  return null;
}

function buildPayload(): Record<string, unknown> {
  const payload: Record<string, unknown> = {};

  for (const field of schema.value) {
    const rawValue = formValues[field.key];

    if (field.type === "number") {
      payload[field.key] = rawValue === "" || rawValue === undefined || rawValue === null ? null : Number(rawValue);
      continue;
    }

    if (field.type === "multiselect") {
      payload[field.key] = Array.isArray(rawValue) ? rawValue.filter(Boolean) : [];
      continue;
    }

    if (field.type === "select") {
      payload[field.key] = rawValue === "" || rawValue === undefined || rawValue === null ? null : rawValue;
      continue;
    }

    payload[field.key] = typeof rawValue === "string" ? rawValue.trim() : rawValue;
  }

  return payload;
}

async function submit() {
  const validationError = validateForm();
  if (validationError) {
    workspaceStore.errorMessage = validationError;
    return;
  }

  const payload = buildPayload();

  if (props.mode === "create") {
    const createdId = await workspaceStore.createEntity(props.resource, payload);
    if (!createdId) {
      return;
    }

    emit("saved", { createdId, updated: false });
    return;
  }

  const id = props.row?.id as string | undefined;
  if (!id) {
    workspaceStore.errorMessage = "Не указан идентификатор элемента.";
    return;
  }

  const updated = await workspaceStore.updateEntity(props.resource, id, payload);
  if (!updated) {
    return;
  }

  emit("saved", { createdId: id, updated: true });
}
</script>

<template>
  <div v-if="open" class="modal-backdrop" @click.self="emit('close')">
    <div class="modal">
      <header class="modal-header">
        <h4>{{ modalTitle }}</h4>
        <p>{{ modalSubtitle }}</p>
      </header>

      <div class="form-scroll">
        <div class="form-grid">
          <label
            v-for="field in schema"
            :key="field.key"
            class="form-field"
            :class="{ wide: field.wide || field.type === 'textarea' || field.type === 'multiselect' }"
          >
            <span class="field-caption">
              <span>{{ field.label }}</span>
              <span v-if="field.required" class="required-pill">обязательно</span>
            </span>

            <textarea
              v-if="field.type === 'textarea'"
              v-model="formValues[field.key]"
              rows="3"
              :placeholder="field.placeholder"
            ></textarea>

            <input
              v-else-if="field.type === 'text'"
              v-model="formValues[field.key]"
              type="text"
              :placeholder="field.placeholder"
            />

            <input
              v-else-if="field.type === 'number'"
              v-model.number="formValues[field.key]"
              type="number"
              :min="field.min"
              :max="field.max"
            />

            <SearchableSelect
              v-else-if="field.type === 'select'"
              v-model="formValues[field.key]"
              :options="getFieldOptions(field)"
              :placeholder="field.placeholder ?? 'Выберите значение'"
              :nullable="field.nullable || !field.required"
            />

            <SearchableSelect
              v-else-if="field.type === 'multiselect'"
              v-model="formValues[field.key]"
              :options="getFieldOptions(field)"
              :placeholder="field.placeholder ?? 'Выберите значения'"
              multiple
            />
          </label>
        </div>
      </div>

      <p v-if="formError" class="modal-error">{{ formError }}</p>

      <div class="modal-actions">
        <button type="button" class="ghost" @click="emit('close')">Отмена</button>
        <button type="button" :disabled="workspaceStore.creating" @click="submit">
          {{ workspaceStore.creating ? "Сохранение..." : "Сохранить" }}
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 110;
  background: rgba(2, 8, 16, 0.76);
  display: flex;
  justify-content: center;
  align-items: flex-start;
  padding: 2rem 1rem;
  overflow-y: auto;
}

.modal {
  width: min(980px, 100%);
  max-height: calc(100vh - 4rem);
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.95rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.96), rgba(5, 13, 24, 0.98));
  padding: 0.95rem;
  display: flex;
  flex-direction: column;
  gap: 0.8rem;
}

.modal-header h4 {
  margin: 0;
}

.modal-header p {
  margin: 0.35rem 0 0;
  color: var(--text-subtle);
  font-size: 0.9rem;
}

.form-scroll {
  overflow: auto;
  padding-right: 0.15rem;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0.72rem;
}

.form-field {
  display: grid;
  gap: 0.35rem;
  min-width: 0;
}

.form-field.wide {
  grid-column: 1 / -1;
}

.field-caption {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.45rem;
  min-width: 0;
}

.required-pill {
  flex: 0 0 auto;
  border: 1px solid rgba(250, 204, 21, 0.35);
  border-radius: 999px;
  padding: 0.1rem 0.45rem;
  font-size: 0.72rem;
  color: #fde68a;
  background: rgba(250, 204, 21, 0.12);
}

.form-grid input,
.form-grid textarea {
  width: 100%;
  min-width: 0;
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 0.65rem;
  background: rgba(8, 24, 42, 0.96);
  color: var(--text-main);
  padding: 0.56rem 0.66rem;
  font: inherit;
}

.form-grid textarea {
  min-height: 96px;
  resize: vertical;
}

.form-grid input:focus,
.form-grid textarea:focus {
  outline: none;
  border-color: rgba(6, 182, 212, 0.55);
  box-shadow: 0 0 0 2px rgba(6, 182, 212, 0.18);
}

.modal-error {
  margin: 0;
  border: 1px solid rgba(248, 113, 113, 0.25);
  border-radius: 0.72rem;
  padding: 0.6rem 0.72rem;
  background: rgba(127, 29, 29, 0.2);
  color: #fecaca;
}

.modal-actions {
  display: flex;
  justify-content: flex-end;
  gap: 0.45rem;
}

.modal-actions button {
  border: 1px solid rgba(6, 182, 212, 0.34);
  border-radius: 0.65rem;
  background: rgba(6, 182, 212, 0.16);
  color: var(--text-main);
  padding: 0.52rem 0.8rem;
  cursor: pointer;
}

.modal-actions button.ghost {
  border-color: rgba(255, 255, 255, 0.18);
  background: rgba(255, 255, 255, 0.03);
}

.modal-actions button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

@media (max-width: 920px) {
  .modal {
    max-height: calc(100vh - 2.4rem);
  }

  .form-grid {
    grid-template-columns: 1fr;
  }

  .form-field.wide {
    grid-column: auto;
  }
}
</style>
