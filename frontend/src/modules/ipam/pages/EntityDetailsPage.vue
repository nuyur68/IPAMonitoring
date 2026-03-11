<script setup lang="ts">
import { computed, onMounted, watchEffect } from "vue";
import { RouterLink, useRoute, useRouter, type RouteLocationRaw } from "vue-router";

import type { WorkspaceResourceKey } from "@/modules/ipam/config/navigation";
import { workspaceTitles } from "@/modules/ipam/config/navigation";
import { useIpamWorkspaceStore } from "@/modules/ipam/stores/ipamWorkspaceStore";

interface DetailField {
  label: string;
  value: string;
  to?: RouteLocationRaw;
}

interface RelatedLink {
  label: string;
  count: number;
  to: RouteLocationRaw;
}

interface DetailView {
  section: string;
  title: string;
  fields: DetailField[];
  related: RelatedLink[];
}

const route = useRoute();
const router = useRouter();
const workspaceStore = useIpamWorkspaceStore();

const validResources = new Set<WorkspaceResourceKey>([
  "regions",
  "datacenters",
  "racks",
  "devices",
  "cables",
  "interfaces",
  "prefixes",
  "ipAddresses",
  "vlans",
  "vpnTunnels",
  "corporateVpns",
  "virtualMachines"
]);

const resource = computed<WorkspaceResourceKey | null>(() => {
  const value = String(route.params.resource ?? "");
  return validResources.has(value as WorkspaceResourceKey) ? (value as WorkspaceResourceKey) : null;
});

const entityId = computed(() => String(route.params.id ?? ""));

const detailView = computed<DetailView | null>(() => {
  if (!resource.value) {
    return null;
  }

  const snapshot = workspaceStore.snapshot;

  switch (resource.value) {
    case "regions": {
      const entity = snapshot.regions.find((item) => item.id === entityId.value);
      if (!entity) return null;

      const datacenterCount = snapshot.datacenters.filter((item) => item.regionId === entity.id).length;
      const rackCount = snapshot.racks.filter((item) => item.regionId === entity.id).length;

      return {
        section: workspaceTitles.regions,
        title: entity.name,
        fields: [
          { label: "Название", value: entity.name },
          { label: "Описание", value: entity.description || "—" },
          { label: "ЦОДов", value: String(datacenterCount) },
          { label: "Стоек", value: String(rackCount) }
        ],
        related: [
          { label: "Открыть ЦОДы региона", count: datacenterCount, to: { name: "datacenters", query: { regionId: entity.id } } },
          { label: "Открыть стойки региона", count: rackCount, to: { name: "racks", query: { regionId: entity.id } } }
        ]
      };
    }
    case "datacenters": {
      const entity = snapshot.datacenters.find((item) => item.id === entityId.value);
      if (!entity) return null;

      const rackCount = snapshot.racks.filter((item) => item.datacenterId === entity.id).length;
      const deviceCount = snapshot.devices.filter((item) => item.datacenterId === entity.id).length;

      return {
        section: workspaceTitles.datacenters,
        title: entity.name,
        fields: [
          { label: "Название", value: entity.name },
          { label: "Регион", value: entity.regionName, to: toDetail("regions", entity.regionId) },
          { label: "Адрес", value: entity.address },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: [
          { label: "Открыть стойки ЦОДа", count: rackCount, to: { name: "racks", query: { datacenterId: entity.id } } },
          { label: "Открыть устройства ЦОДа", count: deviceCount, to: { name: "devices", query: { datacenterId: entity.id } } }
        ]
      };
    }
    case "devices": {
      const entity = snapshot.devices.find((item) => item.id === entityId.value);
      if (!entity) return null;

      const interfaceCount = snapshot.deviceInterfaces.filter((item) => item.deviceId === entity.id).length;
      const cableCount = snapshot.cables.filter((item) => item.deviceId === entity.id).length;
      const mgmtIp = findDeviceMgmtIp(snapshot, entity);

      return {
        section: workspaceTitles.devices,
        title: entity.name,
        fields: [
          { label: "Категория", value: entity.category },
          { label: "Регион", value: entity.regionName, to: toDetail("regions", entity.regionId) },
          { label: "ЦОД", value: entity.datacenterName, to: toDetail("datacenters", entity.datacenterId) },
          { label: "Стойка", value: entity.rackName ?? "—", to: entity.rackId ? toDetail("racks", entity.rackId) : undefined },
          { label: "Mgmt IP", value: mgmtIp?.address ?? "—", to: mgmtIp ? toDetail("ipAddresses", mgmtIp.id) : undefined },
          { label: "Позиция в стойке", value: entity.rackUnitStart ? `U${entity.rackUnitStart} (${entity.rackUnitSize}U)` : "не размещено" },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: [
          { label: "Открыть интерфейсы устройства", count: interfaceCount, to: { name: "interfaces", query: { deviceId: entity.id } } },
          { label: "Открыть кабели устройства", count: cableCount, to: { name: "cables", query: { deviceId: entity.id } } }
        ]
      };
    }
    case "cables": {
      const entity = snapshot.cables.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.cables,
        title: entity.name,
        fields: [
          { label: "Устройство", value: entity.deviceName, to: toDetail("devices", entity.deviceId) },
          { label: "Интерфейс", value: entity.interfaceName ?? "—", to: entity.interfaceId ? toDetail("interfaces", entity.interfaceId) : undefined },
          { label: "Тип", value: entity.cableType },
          { label: "Примечание", value: entity.note || "—" }
        ],
        related: []
      };
    }
    case "interfaces": {
      const entity = snapshot.deviceInterfaces.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.interfaces,
        title: entity.name,
        fields: [
          { label: "Устройство", value: entity.deviceName, to: toDetail("devices", entity.deviceId) },
          { label: "Тип", value: entity.interfaceType },
          { label: "Кабель", value: entity.cableName ?? "—", to: entity.cableId ? toDetail("cables", entity.cableId) : undefined },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: []
      };
    }
    case "prefixes": {
      const entity = snapshot.prefixes.find((item) => item.id === entityId.value);
      if (!entity) return null;

      const ipCount = snapshot.ipAddresses.filter((item) => item.prefixId === entity.id).length;
      const vlanCount = snapshot.vlans.filter((item) => item.prefixId === entity.id).length;

      return {
        section: workspaceTitles.prefixes,
        title: entity.prefix,
        fields: [
          { label: "Префикс", value: entity.prefix },
          { label: "Регион", value: entity.regionName, to: toDetail("regions", entity.regionId) },
          { label: "ЦОД", value: entity.datacenterName, to: toDetail("datacenters", entity.datacenterId) },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: [
          { label: "Открыть IP-адреса префикса", count: ipCount, to: { name: "ipAddresses", query: { prefixId: entity.id } } },
          { label: "Открыть VLAN префикса", count: vlanCount, to: { name: "vlans", query: { prefixId: entity.id } } }
        ]
      };
    }
    case "ipAddresses": {
      const entity = snapshot.ipAddresses.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.ipAddresses,
        title: entity.address,
        fields: [
          { label: "IP-адрес", value: entity.address },
          { label: "Префикс", value: entity.prefix, to: toDetail("prefixes", entity.prefixId) },
          { label: "DNS", value: entity.dnsName || "—" },
          { label: "VRF", value: entity.vrf || "—" },
          { label: "Сервис", value: entity.service || "—" },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: []
      };
    }
    case "vlans": {
      const entity = snapshot.vlans.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.vlans,
        title: `${entity.number} ${entity.name}`,
        fields: [
          { label: "VLAN ID", value: String(entity.number) },
          { label: "Имя", value: entity.name },
          { label: "Регион", value: entity.regionName, to: toDetail("regions", entity.regionId) },
          { label: "ЦОД", value: entity.datacenterName, to: toDetail("datacenters", entity.datacenterId) },
          { label: "Префикс", value: entity.prefix ?? "—", to: entity.prefixId ? toDetail("prefixes", entity.prefixId) : undefined },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: []
      };
    }
    case "vpnTunnels": {
      const entity = snapshot.vpnTunnels.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.vpnTunnels,
        title: entity.name,
        fields: [
          { label: "Тип", value: entity.vpnType },
          { label: "Устройство", value: entity.deviceName, to: toDetail("devices", entity.deviceId) },
          { label: "ЦОД", value: entity.datacenterName, to: toDetail("datacenters", entity.datacenterId) },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: []
      };
    }
    case "corporateVpns": {
      const entity = snapshot.corporateVpns.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.corporateVpns,
        title: entity.name,
        fields: [
          { label: "Тип", value: entity.vpnType },
          { label: "Устройств в контуре", value: String(entity.deviceCount) },
          { label: "Список устройств", value: entity.deviceNames || "—" }
        ],
        related: [
          { label: "Открыть связанные устройства", count: entity.deviceCount, to: { name: "devices", query: { corporateVpnId: entity.id } } }
        ]
      };
    }
    case "virtualMachines": {
      const entity = snapshot.virtualMachines.find((item) => item.id === entityId.value);
      if (!entity) return null;

      return {
        section: workspaceTitles.virtualMachines,
        title: entity.name,
        fields: [
          { label: "Регион", value: entity.regionName, to: toDetail("regions", entity.regionId) },
          { label: "ЦОД", value: entity.datacenterName, to: toDetail("datacenters", entity.datacenterId) },
          { label: "Кластер", value: entity.clusterName },
          { label: "Основной IP", value: entity.primaryIpAddress ?? "—" },
          { label: "CPU", value: String(entity.cpu) },
          { label: "RAM, GB", value: String(entity.memoryGb) },
          { label: "Статус", value: entity.status },
          { label: "Описание", value: entity.description || "—" }
        ],
        related: []
      };
    }
    default:
      return null;
  }
});

function toDetail(resourceKey: WorkspaceResourceKey, id: string): RouteLocationRaw {
  if (resourceKey === "racks") {
    return { name: "rackDetails", params: { id } };
  }

  return {
    name: "entityDetails",
    params: {
      resource: resourceKey,
      id
    }
  };
}

function findDeviceMgmtIp(snapshot: any, device: any): any | null {
  const prefixDatacenterMap = new Map<string, string>(
    snapshot.prefixes.map((prefix: any) => [prefix.id, prefix.datacenterId])
  );
  const deviceName = String(device.name ?? "").trim().toLowerCase();

  const ranked = snapshot.ipAddresses
    .map((ip: any) => {
      const dns = String(ip.dnsName ?? "").toLowerCase();
      const meta = `${ip.service ?? ""} ${ip.vrf ?? ""} ${ip.description ?? ""}`.toLowerCase();
      const prefixDatacenterId = prefixDatacenterMap.get(ip.prefixId);

      let score = 0;
      if (dns === deviceName) {
        score += 100;
      } else if (dns.includes(deviceName) && deviceName.length > 1) {
        score += 40;
      }

      if (meta.includes("mgmt") || meta.includes("management") || meta.includes("управ")) {
        score += 30;
      }

      if (prefixDatacenterId === device.datacenterId) {
        score += 20;
      }

      return { ip, score };
    })
    .filter((item: { score: number }) => item.score > 0)
    .sort((left: { score: number }, right: { score: number }) => right.score - left.score);

  return ranked[0]?.ip ?? null;
}

onMounted(() => {
  workspaceStore.ensureLoaded();
});

watchEffect(() => {
  if (resource.value === "racks" && entityId.value) {
    router.replace({ name: "rackDetails", params: { id: entityId.value } });
  }
});
</script>

<template>
  <section v-if="detailView" class="detail-page">
    <header class="hero">
      <p class="eyebrow">{{ detailView.section }}</p>
      <h2>{{ detailView.title }}</h2>
    </header>

    <div class="content">
      <article class="card">
        <h3>Основная информация</h3>
        <dl>
          <div v-for="field in detailView.fields" :key="field.label" class="field-row">
            <dt>{{ field.label }}</dt>
            <dd>
              <RouterLink v-if="field.to" :to="field.to" class="field-link">{{ field.value }}</RouterLink>
              <span v-else>{{ field.value }}</span>
            </dd>
          </div>
        </dl>
      </article>

      <article class="card" v-if="detailView.related.length">
        <h3>Связанные данные</h3>
        <div class="related-grid">
          <RouterLink v-for="item in detailView.related" :key="item.label" :to="item.to" class="related-link">
            <strong>{{ item.label }}</strong>
            <span>Элементов: {{ item.count }}</span>
          </RouterLink>
        </div>
      </article>
    </div>
  </section>

  <section v-else class="empty-state">
    <h2>Элемент не найден</h2>
    <p>Возможно, запись была удалена или ссылка устарела.</p>
  </section>
</template>

<style scoped>
.detail-page {
  min-width: 0;
}

.hero {
  border: 1px solid rgba(103, 232, 249, 0.14);
  border-radius: 0.95rem;
  padding: 0.85rem 0.95rem;
  background: linear-gradient(140deg, rgba(9, 24, 43, 0.84), rgba(6, 14, 26, 0.9));
}

.eyebrow {
  margin: 0;
  font-family: var(--font-mono);
  text-transform: uppercase;
  letter-spacing: 0.12rem;
  font-size: 0.7rem;
  color: var(--accent-cyan-soft);
}

h2 {
  margin: 0.32rem 0 0;
}

.content {
  margin-top: 0.85rem;
  display: grid;
  gap: 0.8rem;
}

.card {
  border: 1px solid rgba(103, 232, 249, 0.1);
  border-radius: 0.9rem;
  padding: 0.85rem;
  background: linear-gradient(150deg, rgba(7, 22, 40, 0.86), rgba(5, 13, 24, 0.9));
}

h3 {
  margin-top: 0;
}

dl {
  margin: 0;
  display: grid;
  gap: 0.6rem;
}

.field-row {
  display: grid;
  gap: 0.18rem;
}

dt {
  color: var(--text-subtle);
  font-size: 0.82rem;
}

dd {
  margin: 0;
}

.field-link {
  color: var(--accent-cyan-soft);
  text-decoration: none;
}

.field-link:hover {
  text-decoration: underline;
}

.related-grid {
  display: grid;
  gap: 0.55rem;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
}

.related-link {
  border: 1px solid rgba(103, 232, 249, 0.2);
  border-radius: 0.75rem;
  padding: 0.65rem 0.72rem;
  text-decoration: none;
  color: var(--text-main);
  background: rgba(255, 255, 255, 0.02);
  display: grid;
  gap: 0.2rem;
}

.related-link span {
  color: var(--text-subtle);
  font-size: 0.84rem;
}

.related-link:hover {
  border-color: rgba(6, 182, 212, 0.45);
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
</style>
