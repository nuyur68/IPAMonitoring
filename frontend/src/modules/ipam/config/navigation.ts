export type WorkspaceResourceKey =
  | "regions"
  | "datacenters"
  | "racks"
  | "devices"
  | "cables"
  | "interfaces"
  | "prefixes"
  | "ipAddresses"
  | "vlans"
  | "vpnTunnels"
  | "corporateVpns"
  | "virtualMachines"
  | "changeJournal";

export interface WorkspaceMenuItem {
  key: WorkspaceResourceKey;
  label: string;
  routeName: string;
}

export interface WorkspaceMenuGroup {
  key: string;
  label: string;
  items: WorkspaceMenuItem[];
}

export const workspaceMenuGroups: WorkspaceMenuGroup[] = [
  {
    key: "organization",
    label: "Организация",
    items: [
      { key: "regions", label: "Регионы", routeName: "regions" },
      { key: "datacenters", label: "ЦОДы", routeName: "datacenters" },
      { key: "racks", label: "Стойки", routeName: "racks" }
    ]
  },
  {
    key: "devices",
    label: "Устройства",
    items: [
      { key: "devices", label: "Устройства", routeName: "devices" },
      { key: "cables", label: "Кабели", routeName: "cables" },
      { key: "interfaces", label: "Интерфейсы", routeName: "interfaces" },
      { key: "virtualMachines", label: "VM", routeName: "virtualMachines" }
    ]
  },
  {
    key: "ipam",
    label: "IPAM",
    items: [
      { key: "prefixes", label: "Префиксы", routeName: "prefixes" },
      { key: "ipAddresses", label: "IP-адреса", routeName: "ipAddresses" },
      { key: "vlans", label: "VLAN", routeName: "vlans" }
    ]
  },
  {
    key: "vpn",
    label: "VPN",
    items: [
      { key: "vpnTunnels", label: "Туннели", routeName: "vpnTunnels" },
      { key: "corporateVpns", label: "Корпоративный VPN", routeName: "corporateVpns" }
    ]
  }
];

export const workspaceStandaloneItems: WorkspaceMenuItem[] = [
  { key: "changeJournal", label: "Журнал изменений", routeName: "changeJournal" }
];

export const workspaceTitles: Record<WorkspaceResourceKey, string> = {
  regions: "Регионы",
  datacenters: "ЦОДы",
  racks: "Стойки",
  devices: "Устройства",
  cables: "Кабели",
  interfaces: "Интерфейсы",
  prefixes: "Префиксы",
  ipAddresses: "IP-адреса",
  vlans: "VLAN",
  vpnTunnels: "Туннели",
  corporateVpns: "Корпоративный VPN",
  virtualMachines: "VM",
  changeJournal: "Журнал изменений"
};
