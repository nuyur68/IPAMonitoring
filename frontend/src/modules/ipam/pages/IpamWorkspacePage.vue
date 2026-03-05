<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";

import {
  getIpamSnapshot,
  type Cable,
  type DeviceInterface,
  type DevicePowerFeed,
  type IpAddress,
  type IpamSnapshot,
  type NetworkDevice,
  type Prefix,
  type Provider,
  type Rack,
  type Region,
  type RentalService,
  type VirtualMachine,
  type Vlan,
  type VpnConnection,
  type Vrf,
  type WifiNetwork
} from "@/modules/ipam/api/ipamApi";

type IpamSection =
  | "regions"
  | "cables"
  | "racks"
  | "rentals"
  | "devices"
  | "ipam"
  | "vpn"
  | "wifi"
  | "vlans"
  | "vrfs"
  | "providers"
  | "vms";

type DeviceSubSection = "devices" | "interfaces" | "power";
type DetailKind =
  | "region"
  | "cable"
  | "rack"
  | "rental"
  | "device"
  | "interface"
  | "power"
  | "prefix"
  | "ip"
  | "vpn"
  | "wifi"
  | "vlan"
  | "vrf"
  | "provider"
  | "vm";

interface DetailField {
  label: string;
  value: string;
}

interface DetailCard {
  kind: DetailKind;
  section: string;
  id: string;
  title: string;
  fields: DetailField[];
}

const sectionItems: Array<{ id: IpamSection; title: string; subtitle: string }> = [
  { id: "regions", title: "Регионы", subtitle: "Территориальное расположение" },
  { id: "cables", title: "Кабели", subtitle: "Физические соединения" },
  { id: "racks", title: "Стойки", subtitle: "Размещение оборудования" },
  { id: "rentals", title: "Аренда", subtitle: "Сервисы на аренде" },
  { id: "devices", title: "Устройства сети", subtitle: "Коммутаторы, FW, маршрутизаторы" },
  { id: "ipam", title: "IP-адреса / Префиксы", subtitle: "Префиксы как родитель для IP" },
  { id: "vpn", title: "VPN", subtitle: "Туннели и каналы" },
  { id: "wifi", title: "Wi-Fi", subtitle: "SSID и зоны покрытия" },
  { id: "vlans", title: "VLAN", subtitle: "L2 сегментация" },
  { id: "vrfs", title: "VRF", subtitle: "Маршрутизируемые домены" },
  { id: "providers", title: "Провайдеры", subtitle: "Внешние поставщики" },
  { id: "vms", title: "VM's", subtitle: "Виртуальные машины" }
];

const loading = ref(true);
const snapshot = ref<IpamSnapshot | null>(null);
const activeSection = ref<IpamSection>("regions");
const activeDeviceSection = ref<DeviceSubSection>("devices");
const selectedPrefixId = ref<string | null>(null);
const selectedDetail = ref<DetailCard | null>(null);

const emptySnapshot: IpamSnapshot = {
  regions: [],
  cables: [],
  racks: [],
  rentals: [],
  devices: [],
  deviceInterfaces: [],
  devicePowerFeeds: [],
  prefixes: [],
  ipAddresses: [],
  vpnConnections: [],
  wifiNetworks: [],
  vlans: [],
  vrfs: [],
  providers: [],
  virtualMachines: [],
  segments: []
};

const data = computed(() => snapshot.value ?? emptySnapshot);

const selectedPrefix = computed<Prefix | null>(() => {
  if (!selectedPrefixId.value) {
    return null;
  }

  return data.value.prefixes.find((prefix) => prefix.id === selectedPrefixId.value) ?? null;
});

const filteredIpAddresses = computed(() => {
  if (!selectedPrefixId.value) {
    return data.value.ipAddresses;
  }

  return data.value.ipAddresses.filter((ip) => ip.prefixId === selectedPrefixId.value);
});

watch(
  () => data.value.prefixes,
  (prefixes) => {
    if (!selectedPrefixId.value && prefixes.length > 0) {
      selectedPrefixId.value = prefixes[0].id;
    }
  },
  { immediate: true }
);

watch(activeSection, () => {
  selectedDetail.value = null;
});

watch(activeDeviceSection, () => {
  if (activeSection.value === "devices") {
    selectedDetail.value = null;
  }
});

function sectionCount(section: IpamSection): number {
  switch (section) {
    case "regions":
      return data.value.regions.length;
    case "cables":
      return data.value.cables.length;
    case "racks":
      return data.value.racks.length;
    case "rentals":
      return data.value.rentals.length;
    case "devices":
      return data.value.devices.length;
    case "ipam":
      return data.value.ipAddresses.length;
    case "vpn":
      return data.value.vpnConnections.length;
    case "wifi":
      return data.value.wifiNetworks.length;
    case "vlans":
      return data.value.vlans.length;
    case "vrfs":
      return data.value.vrfs.length;
    case "providers":
      return data.value.providers.length;
    case "vms":
      return data.value.virtualMachines.length;
    default:
      return 0;
  }
}

function formatValue(value: unknown): string {
  if (value === null || value === undefined || value === "") {
    return "—";
  }

  if (typeof value === "boolean") {
    return value ? "Да" : "Нет";
  }

  if (typeof value === "number") {
    return value.toLocaleString("ru-RU");
  }

  if (typeof value === "string") {
    const trimmed = value.trim();
    if (!trimmed) {
      return "—";
    }

    if (trimmed.includes("T")) {
      const dateValue = Date.parse(trimmed);
      if (!Number.isNaN(dateValue)) {
        return new Date(dateValue).toLocaleString("ru-RU");
      }
    }

    return trimmed;
  }

  return String(value);
}

function setDetail(kind: DetailKind, section: string, id: string, title: string, fields: Array<[string, unknown]>): void {
  selectedDetail.value = {
    kind,
    section,
    id,
    title,
    fields: fields.map(([label, value]) => ({
      label,
      value: formatValue(value)
    }))
  };
}

function isRowSelected(id: string): boolean {
  return selectedDetail.value?.id === id;
}

function openRegion(region: Region): void {
  setDetail("region", "Регионы", region.id, region.name, [
    ["Код", region.code],
    ["Страна", region.country],
    ["Город", region.city],
    ["Адрес", region.address],
    ["Родительский регион", region.parentRegionName]
  ]);
}

function openCable(cable: Cable): void {
  setDetail("cable", "Кабели", cable.id, cable.label, [
    ["Источник", `${cable.sourceDevice}:${cable.sourcePort}`],
    ["Назначение", `${cable.targetDevice}:${cable.targetPort}`],
    ["Среда", cable.medium],
    ["Длина, м", cable.lengthMeters],
    ["Статус", cable.status]
  ]);
}

function openRack(rack: Rack): void {
  setDetail("rack", "Стойки", rack.id, rack.name, [
    ["Регион", rack.regionName],
    ["Ряд", rack.row],
    ["Вместимость, U", rack.capacityUnits],
    ["Занято, U", rack.occupiedUnits],
    ["Свободно, U", rack.freeUnits]
  ]);
}

function openRental(rental: RentalService): void {
  setDetail("rental", "Аренда", rental.id, rental.serviceName, [
    ["Провайдер", rental.providerName],
    ["Регион", rental.regionName],
    ["Номер договора", rental.contractNumber],
    ["Ежемесячная стоимость", `${rental.monthlyCost.toLocaleString("ru-RU")} ${rental.currency}`],
    ["Окончание договора", rental.contractDueDate]
  ]);
}

function openDevice(device: NetworkDevice): void {
  setDetail("device", "Устройства", device.id, device.name, [
    ["Категория", device.category],
    ["Вендор", device.vendor],
    ["Модель", device.model],
    ["Регион", device.regionName],
    ["Стойка", device.rackName],
    ["Управляющий IP", device.managementIp],
    ["Статус", device.status]
  ]);
}

function openInterface(iface: DeviceInterface): void {
  setDetail("interface", "Интерфейсы", iface.id, `${iface.deviceName} ${iface.name}`, [
    ["Устройство", iface.deviceName],
    ["Интерфейс", iface.name],
    ["Тип", iface.interfaceType],
    ["Скорость, Mbps", iface.speedMbps],
    ["Состояние", iface.isUp ? "UP" : "DOWN"],
    ["Подключение", iface.connectedTo]
  ]);
}

function openPower(feed: DevicePowerFeed): void {
  setDetail("power", "Питание", feed.id, `${feed.deviceName} ${feed.feedName}`, [
    ["Устройство", feed.deviceName],
    ["Линия", feed.feedName],
    ["Источник", feed.source],
    ["Напряжение, В", feed.voltage],
    ["Мощность, Вт", feed.powerWatts],
    ["Резервирование", feed.isRedundant]
  ]);
}

function selectPrefix(prefix: Prefix): void {
  selectedPrefixId.value = prefix.id;
  setDetail("prefix", "Префиксы", prefix.id, prefix.cidr, [
    ["VRF", prefix.vrfName],
    ["VLAN", prefix.vlanNumber],
    ["Площадка", prefix.site],
    ["Арендатор", prefix.tenant],
    ["Статус", prefix.status],
    ["Использовано", `${prefix.usedAddresses}/${prefix.totalAddresses}`],
    ["Утилизация, %", prefix.utilizationPercent]
  ]);
}

function openIpAddress(ip: IpAddress): void {
  setDetail("ip", "IP-адреса", ip.id, ip.address, [
    ["Префикс", ip.prefixCidr],
    ["VRF", ip.vrfName],
    ["Роль", ip.role],
    ["Статус", ip.status],
    ["DNS", ip.dnsName],
    ["Описание", ip.description]
  ]);
}

function openVpn(vpn: VpnConnection): void {
  setDetail("vpn", "VPN", vpn.id, vpn.name, [
    ["Тип", vpn.vpnType],
    ["Локальный endpoint", vpn.localEndpoint],
    ["Удаленный endpoint", vpn.remoteEndpoint],
    ["Регион", vpn.regionName],
    ["Статус", vpn.status]
  ]);
}

function openWifi(wifi: WifiNetwork): void {
  setDetail("wifi", "Wi-Fi", wifi.id, wifi.ssid, [
    ["Регион", wifi.regionName],
    ["Безопасность", wifi.security],
    ["VLAN", wifi.vlanNumber],
    ["Контроллер", wifi.controller],
    ["Зона покрытия", wifi.coverageZone]
  ]);
}

function openVlan(vlan: Vlan): void {
  setDetail("vlan", "VLAN", vlan.id, `${vlan.number} ${vlan.name}`, [
    ["ID", vlan.number],
    ["Название", vlan.name],
    ["Площадка", vlan.site],
    ["VRF", vlan.vrfName],
    ["Описание", vlan.description]
  ]);
}

function openVrf(vrf: Vrf): void {
  setDetail("vrf", "VRF", vrf.id, vrf.name, [
    ["RD", vrf.routeDistinguisher],
    ["Описание", vrf.description]
  ]);
}

function openProvider(provider: Provider): void {
  setDetail("provider", "Провайдеры", provider.id, provider.name, [
    ["Тип сервиса", provider.serviceType],
    ["Эл. почта", provider.contactEmail],
    ["Телефон", provider.phone]
  ]);
}

function openVm(vm: VirtualMachine): void {
  setDetail("vm", "Виртуальные машины", vm.id, vm.name, [
    ["Кластер", vm.cluster],
    ["Регион", vm.regionName],
    ["Процессор", `${vm.cpu} vCPU`],
    ["Память", `${vm.memoryGb} GB`],
    ["Провайдер", vm.providerName],
    ["Основной IP", vm.primaryIpAddress],
    ["Статус", vm.status]
  ]);
}

function openDeviceInterfacesTab(): void {
  activeSection.value = "devices";
  activeDeviceSection.value = "interfaces";
}

function openDevicePowerTab(): void {
  activeSection.value = "devices";
  activeDeviceSection.value = "power";
}

function openIpamTab(): void {
  activeSection.value = "ipam";
}

onMounted(async () => {
  loading.value = true;
  snapshot.value = await getIpamSnapshot();
  loading.value = false;
});
</script>

<template>
  <section class="page">
    <header class="header">
    </header>

    <nav class="section-tabs">
      <button
        v-for="section in sectionItems"
        :key="section.id"
        :class="{ active: activeSection === section.id }"
        @click="activeSection = section.id"
        type="button"
      >
        <span>{{ section.title }}</span>
        <small>{{ section.subtitle }}</small>
        <em>{{ sectionCount(section.id) }}</em>
      </button>
    </nav>

    <div v-if="loading" class="loading">Загрузка данных IPAM...</div>

    <div v-else class="layout">
      <article class="panel">
        <section v-if="activeSection === 'regions'">
          <h3>Регионы</h3>
          <p v-if="!data.regions.length" class="empty">Нет данных по регионам.</p>
          <table v-else>
            <thead>
              <tr><th>Название</th><th>Код</th><th>Город</th><th>Адрес</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="region in data.regions"
                :key="region.id"
                :class="{ active: isRowSelected(region.id) }"
                @click="openRegion(region)"
              >
                <td>{{ region.name }}</td>
                <td class="mono">{{ region.code }}</td>
                <td>{{ region.city }}</td>
                <td>{{ region.address }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'cables'">
          <h3>Кабели</h3>
          <p v-if="!data.cables.length" class="empty">Нет данных по кабелям.</p>
          <table v-else>
            <thead>
              <tr><th>Метка</th><th>Откуда</th><th>Куда</th><th>Среда</th><th>Длина</th><th>Статус</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="cable in data.cables"
                :key="cable.id"
                :class="{ active: isRowSelected(cable.id) }"
                @click="openCable(cable)"
              >
                <td class="mono">{{ cable.label }}</td>
                <td>{{ cable.sourceDevice }}:{{ cable.sourcePort }}</td>
                <td>{{ cable.targetDevice }}:{{ cable.targetPort }}</td>
                <td>{{ cable.medium }}</td>
                <td>{{ cable.lengthMeters }} м</td>
                <td>{{ cable.status }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'racks'">
          <h3>Стойки</h3>
          <p v-if="!data.racks.length" class="empty">Нет данных по стойкам.</p>
          <table v-else>
            <thead>
              <tr><th>Имя</th><th>Регион</th><th>Ряд</th><th>Занято</th><th>Свободно</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="rack in data.racks"
                :key="rack.id"
                :class="{ active: isRowSelected(rack.id) }"
                @click="openRack(rack)"
              >
                <td>{{ rack.name }}</td>
                <td>{{ rack.regionName }}</td>
                <td>{{ rack.row }}</td>
                <td>{{ rack.occupiedUnits }}/{{ rack.capacityUnits }} U</td>
                <td>{{ rack.freeUnits }} U</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'rentals'">
          <h3>Аренда</h3>
          <p v-if="!data.rentals.length" class="empty">Нет данных по аренде.</p>
          <table v-else>
            <thead>
              <tr><th>Сервис</th><th>Провайдер</th><th>Регион</th><th>Договор</th><th>Стоимость</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="rental in data.rentals"
                :key="rental.id"
                :class="{ active: isRowSelected(rental.id) }"
                @click="openRental(rental)"
              >
                <td>{{ rental.serviceName }}</td>
                <td>{{ rental.providerName }}</td>
                <td>{{ rental.regionName }}</td>
                <td class="mono">{{ rental.contractNumber }}</td>
                <td>{{ rental.monthlyCost.toLocaleString("ru-RU") }} {{ rental.currency }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'devices'">
          <h3>Устройства сети</h3>
          <div class="subtabs">
            <button :class="{ active: activeDeviceSection === 'devices' }" @click="activeDeviceSection = 'devices'" type="button">Устройства</button>
            <button :class="{ active: activeDeviceSection === 'interfaces' }" @click="activeDeviceSection = 'interfaces'" type="button">Интерфейсы</button>
            <button :class="{ active: activeDeviceSection === 'power' }" @click="activeDeviceSection = 'power'" type="button">Питание</button>
          </div>

          <table v-if="activeDeviceSection === 'devices' && data.devices.length">
            <thead>
              <tr><th>Устройство</th><th>Категория</th><th>Модель</th><th>Регион</th><th>Управляющий IP</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="device in data.devices"
                :key="device.id"
                :class="{ active: isRowSelected(device.id) }"
                @click="openDevice(device)"
              >
                <td>{{ device.name }}</td>
                <td>{{ device.category }}</td>
                <td>{{ device.vendor }} {{ device.model }}</td>
                <td>{{ device.regionName }}</td>
                <td class="mono">{{ device.managementIp }}</td>
              </tr>
            </tbody>
          </table>
          <p v-if="activeDeviceSection === 'devices' && !data.devices.length" class="empty">Нет данных по устройствам.</p>

          <table v-if="activeDeviceSection === 'interfaces' && data.deviceInterfaces.length">
            <thead>
              <tr><th>Устройство</th><th>Интерфейс</th><th>Тип</th><th>Скорость</th><th>Состояние</th><th>Подключение</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="iface in data.deviceInterfaces"
                :key="iface.id"
                :class="{ active: isRowSelected(iface.id) }"
                @click="openInterface(iface)"
              >
                <td>{{ iface.deviceName }}</td>
                <td class="mono">{{ iface.name }}</td>
                <td>{{ iface.interfaceType }}</td>
                <td>{{ iface.speedMbps }} Mbps</td>
                <td>{{ iface.isUp ? "UP" : "DOWN" }}</td>
                <td>{{ iface.connectedTo || "—" }}</td>
              </tr>
            </tbody>
          </table>
          <p v-if="activeDeviceSection === 'interfaces' && !data.deviceInterfaces.length" class="empty">Нет данных по интерфейсам.</p>

          <table v-if="activeDeviceSection === 'power' && data.devicePowerFeeds.length">
            <thead>
              <tr><th>Устройство</th><th>Линия</th><th>Источник</th><th>Напряжение</th><th>Мощность</th><th>Резерв</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="feed in data.devicePowerFeeds"
                :key="feed.id"
                :class="{ active: isRowSelected(feed.id) }"
                @click="openPower(feed)"
              >
                <td>{{ feed.deviceName }}</td>
                <td>{{ feed.feedName }}</td>
                <td>{{ feed.source }}</td>
                <td>{{ feed.voltage }} В</td>
                <td>{{ feed.powerWatts }} Вт</td>
                <td>{{ feed.isRedundant ? "Да" : "Нет" }}</td>
              </tr>
            </tbody>
          </table>
          <p v-if="activeDeviceSection === 'power' && !data.devicePowerFeeds.length" class="empty">Нет данных по питанию.</p>
        </section>

        <section v-if="activeSection === 'ipam'">
          <h3>IP-адреса / Префиксы</h3>
          <p class="note">Префикс выступает родительской сущностью для IP-адресов.</p>
          <div class="ip-layout">
            <div>
              <h4>Префиксы</h4>
              <p v-if="!data.prefixes.length" class="empty">Нет данных по префиксам.</p>
              <table v-else>
                <thead>
                  <tr><th>Префикс</th><th>VRF</th><th>Площадка</th><th>Использование</th></tr>
                </thead>
                <tbody>
                  <tr
                    v-for="prefix in data.prefixes"
                    :key="prefix.id"
                    :class="{ active: selectedPrefixId === prefix.id || isRowSelected(prefix.id) }"
                    @click="selectPrefix(prefix)"
                  >
                    <td class="mono">{{ prefix.cidr }}</td>
                    <td>{{ prefix.vrfName }}</td>
                    <td>{{ prefix.site }}</td>
                    <td>{{ prefix.usedAddresses }}/{{ prefix.totalAddresses }}</td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div>
              <h4>IP-адреса <span v-if="selectedPrefix" class="mono">{{ selectedPrefix.cidr }}</span></h4>
              <p v-if="!filteredIpAddresses.length" class="empty">Нет IP-адресов для выбранного префикса.</p>
              <table v-else>
                <thead>
                  <tr><th>Адрес</th><th>Роль</th><th>Статус</th><th>DNS</th></tr>
                </thead>
                <tbody>
                  <tr
                    v-for="ip in filteredIpAddresses"
                    :key="ip.id"
                    :class="{ active: isRowSelected(ip.id) }"
                    @click="openIpAddress(ip)"
                  >
                    <td class="mono">{{ ip.address }}</td>
                    <td>{{ ip.role }}</td>
                    <td>{{ ip.status }}</td>
                    <td>{{ ip.dnsName || "—" }}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </section>

        <section v-if="activeSection === 'vpn'">
          <h3>VPN</h3>
          <p v-if="!data.vpnConnections.length" class="empty">Нет данных по VPN.</p>
          <table v-else>
            <thead>
              <tr><th>Название</th><th>Тип</th><th>Локальный endpoint</th><th>Удаленный endpoint</th><th>Статус</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="vpn in data.vpnConnections"
                :key="vpn.id"
                :class="{ active: isRowSelected(vpn.id) }"
                @click="openVpn(vpn)"
              >
                <td>{{ vpn.name }}</td>
                <td>{{ vpn.vpnType }}</td>
                <td class="mono">{{ vpn.localEndpoint }}</td>
                <td class="mono">{{ vpn.remoteEndpoint }}</td>
                <td>{{ vpn.status }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'wifi'">
          <h3>Wi-Fi</h3>
          <p v-if="!data.wifiNetworks.length" class="empty">Нет данных по Wi-Fi.</p>
          <table v-else>
            <thead>
              <tr><th>SSID</th><th>Регион</th><th>Безопасность</th><th>VLAN</th><th>Контроллер</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="wifi in data.wifiNetworks"
                :key="wifi.id"
                :class="{ active: isRowSelected(wifi.id) }"
                @click="openWifi(wifi)"
              >
                <td>{{ wifi.ssid }}</td>
                <td>{{ wifi.regionName }}</td>
                <td>{{ wifi.security }}</td>
                <td>{{ wifi.vlanNumber ?? "—" }}</td>
                <td>{{ wifi.controller }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'vlans'">
          <h3>VLAN</h3>
          <p v-if="!data.vlans.length" class="empty">Нет данных по VLAN.</p>
          <table v-else>
            <thead>
              <tr><th>ID</th><th>Название</th><th>Площадка</th><th>VRF</th><th>Описание</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="vlan in data.vlans"
                :key="vlan.id"
                :class="{ active: isRowSelected(vlan.id) }"
                @click="openVlan(vlan)"
              >
                <td>{{ vlan.number }}</td>
                <td>{{ vlan.name }}</td>
                <td>{{ vlan.site }}</td>
                <td>{{ vlan.vrfName ?? "—" }}</td>
                <td>{{ vlan.description }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'vrfs'">
          <h3>VRF</h3>
          <p v-if="!data.vrfs.length" class="empty">Нет данных по VRF.</p>
          <table v-else>
            <thead>
              <tr><th>Название</th><th>RD</th><th>Описание</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="vrf in data.vrfs"
                :key="vrf.id"
                :class="{ active: isRowSelected(vrf.id) }"
                @click="openVrf(vrf)"
              >
                <td>{{ vrf.name }}</td>
                <td class="mono">{{ vrf.routeDistinguisher }}</td>
                <td>{{ vrf.description }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'providers'">
          <h3>Провайдеры</h3>
          <p v-if="!data.providers.length" class="empty">Нет данных по провайдерам.</p>
          <table v-else>
            <thead>
              <tr><th>Название</th><th>Тип</th><th>Email</th><th>Телефон</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="provider in data.providers"
                :key="provider.id"
                :class="{ active: isRowSelected(provider.id) }"
                @click="openProvider(provider)"
              >
                <td>{{ provider.name }}</td>
                <td>{{ provider.serviceType }}</td>
                <td>{{ provider.contactEmail }}</td>
                <td>{{ provider.phone }}</td>
              </tr>
            </tbody>
          </table>
        </section>

        <section v-if="activeSection === 'vms'">
          <h3>VM's</h3>
          <p v-if="!data.virtualMachines.length" class="empty">Нет данных по виртуальным машинам.</p>
          <table v-else>
            <thead>
              <tr><th>Имя</th><th>Кластер</th><th>Регион</th><th>Ресурсы</th><th>Основной IP</th><th>Статус</th></tr>
            </thead>
            <tbody>
              <tr
                v-for="vm in data.virtualMachines"
                :key="vm.id"
                :class="{ active: isRowSelected(vm.id) }"
                @click="openVm(vm)"
              >
                <td>{{ vm.name }}</td>
                <td>{{ vm.cluster }}</td>
                <td>{{ vm.regionName }}</td>
                <td>{{ vm.cpu }} vCPU / {{ vm.memoryGb }} GB</td>
                <td class="mono">{{ vm.primaryIpAddress ?? "—" }}</td>
                <td>{{ vm.status }}</td>
              </tr>
            </tbody>
          </table>
        </section>
      </article>

      <aside class="details">
        <h3>Характеристики элемента</h3>
        <p class="note">Нажмите на строку в таблице, чтобы увидеть карточку.</p>

        <div v-if="selectedDetail" class="card">
          <p class="card-section">{{ selectedDetail.section }}</p>
          <h4>{{ selectedDetail.title }}</h4>
          <dl>
            <template v-for="field in selectedDetail.fields" :key="field.label">
              <dt>{{ field.label }}</dt>
              <dd>{{ field.value }}</dd>
            </template>
          </dl>

          <div class="actions">
            <button v-if="selectedDetail.kind === 'device'" type="button" @click="openDeviceInterfacesTab">К интерфейсам</button>
            <button v-if="selectedDetail.kind === 'device'" type="button" @click="openDevicePowerTab">К питанию</button>
            <button v-if="selectedDetail.kind === 'ip' || selectedDetail.kind === 'prefix' || selectedDetail.kind === 'vlan' || selectedDetail.kind === 'vrf'" type="button" @click="openIpamTab">К разделу IPAM</button>
          </div>
        </div>

        <div v-else class="empty-card">Карточка пока не выбрана.</div>
      </aside>
    </div>
  </section>
</template>

<style scoped>
.page {
  padding: 0.4rem 0.2rem;
}

.header {
  margin-bottom: 0.85rem;
}

.eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.12rem;
  font-size: 0.72rem;
  color: var(--accent-cyan-soft);
}

h2 {
  margin: 0.35rem 0 0.2rem;
}

.subtitle {
  margin: 0;
  color: var(--text-subtle);
  max-width: 880px;
}

.section-tabs {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 0.5rem;
}

.section-tabs button {
  text-align: left;
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.7rem;
  background: rgba(5, 17, 31, 0.75);
  color: var(--text-main);
  padding: 0.5rem 0.65rem;
  display: grid;
  gap: 0.12rem;
  cursor: pointer;
}

.section-tabs button span {
  font-weight: 600;
}

.section-tabs button small {
  color: var(--text-subtle);
  font-size: 0.72rem;
}

.section-tabs button em {
  font-style: normal;
  font-family: var(--font-mono);
  color: var(--accent-cyan-soft);
  font-size: 0.72rem;
}

.section-tabs button.active {
  border-color: rgba(6, 182, 212, 0.45);
  background: linear-gradient(130deg, rgba(6, 182, 212, 0.18), rgba(250, 204, 21, 0.14));
}

.loading {
  margin-top: 1rem;
  padding: 0.9rem;
  border-radius: 0.75rem;
  background: rgba(255, 255, 255, 0.03);
}

.layout {
  margin-top: 0.85rem;
  display: grid;
  grid-template-columns: minmax(0, 1fr) 320px;
  gap: 0.75rem;
  align-items: start;
}

.panel {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.9rem;
  padding: 0.85rem;
  background: linear-gradient(160deg, rgba(8, 28, 52, 0.85), rgba(6, 17, 31, 0.8));
  min-width: 0;
}

.panel h3 {
  margin: 0;
}

.note {
  margin: 0.45rem 0 0.7rem;
  color: var(--text-subtle);
}

.empty {
  margin: 0.8rem 0 0.4rem;
  color: var(--text-subtle);
}

.subtabs {
  display: flex;
  gap: 0.45rem;
  margin: 0.65rem 0;
  flex-wrap: wrap;
}

.subtabs button {
  border: 1px solid rgba(255, 255, 255, 0.18);
  border-radius: 0.55rem;
  background: rgba(255, 255, 255, 0.04);
  color: var(--text-main);
  padding: 0.35rem 0.65rem;
  cursor: pointer;
}

.subtabs button.active {
  border-color: rgba(6, 182, 212, 0.45);
  background: rgba(6, 182, 212, 0.2);
}

.ip-layout {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.9rem;
}

.ip-layout h4 {
  margin: 0 0 0.55rem;
}

table {
  width: 100%;
  border-collapse: collapse;
}

th,
td {
  text-align: left;
  padding: 0.54rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.08);
  vertical-align: top;
}

th {
  font-size: 0.75rem;
  text-transform: uppercase;
  letter-spacing: 0.06rem;
  color: var(--text-subtle);
}

tbody tr {
  cursor: pointer;
}

tbody tr:hover {
  background: rgba(255, 255, 255, 0.04);
}

tbody tr.active {
  background: rgba(6, 182, 212, 0.2);
}

.mono {
  font-family: var(--font-mono);
}

.details {
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 0.9rem;
  padding: 0.85rem;
  background: linear-gradient(160deg, rgba(10, 30, 54, 0.86), rgba(5, 15, 28, 0.85));
  position: sticky;
  top: 0.8rem;
}

.details h3 {
  margin: 0;
}

.card {
  margin-top: 0.7rem;
}

.card-section {
  margin: 0;
  color: var(--accent-cyan-soft);
  font-family: var(--font-mono);
  text-transform: uppercase;
  font-size: 0.7rem;
  letter-spacing: 0.08rem;
}

.card h4 {
  margin: 0.3rem 0 0.65rem;
  word-break: break-word;
}

dl {
  display: grid;
  gap: 0.42rem;
  margin: 0;
}

dt {
  color: var(--text-subtle);
  font-size: 0.75rem;
}

dd {
  margin: 0;
  font-size: 0.95rem;
  line-height: 1.35;
}

.actions {
  display: flex;
  gap: 0.45rem;
  flex-wrap: wrap;
  margin-top: 0.8rem;
}

.actions button {
  border: 1px solid rgba(255, 255, 255, 0.16);
  border-radius: 0.55rem;
  background: rgba(255, 255, 255, 0.05);
  color: var(--text-main);
  padding: 0.35rem 0.6rem;
  cursor: pointer;
}

.actions button:hover {
  border-color: rgba(6, 182, 212, 0.45);
}

.empty-card {
  margin-top: 0.7rem;
  border: 1px dashed rgba(255, 255, 255, 0.16);
  border-radius: 0.7rem;
  padding: 0.75rem;
  color: var(--text-subtle);
}

@media (max-width: 1380px) {
  .layout {
    grid-template-columns: 1fr;
  }

  .details {
    position: static;
  }
}

@media (max-width: 900px) {
  .section-tabs {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .ip-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .section-tabs {
    grid-template-columns: 1fr;
  }
}
</style>
