import { http } from "@/shared/api/http";

export interface Region {
  id: string;
  name: string;
  code: string;
  country: string;
  city: string;
  address: string;
  parentRegionId: string | null;
  parentRegionName: string | null;
}

export interface Cable {
  id: string;
  label: string;
  sourceDevice: string;
  sourcePort: string;
  targetDevice: string;
  targetPort: string;
  medium: string;
  lengthMeters: number;
  status: string;
}

export interface Rack {
  id: string;
  name: string;
  regionId: string;
  regionName: string;
  row: string;
  capacityUnits: number;
  occupiedUnits: number;
  freeUnits: number;
}

export interface RentalService {
  id: string;
  serviceName: string;
  providerId: string;
  providerName: string;
  regionId: string;
  regionName: string;
  contractNumber: string;
  monthlyCost: number;
  currency: string;
  contractDueDate: string;
}

export interface NetworkDevice {
  id: string;
  name: string;
  category: string;
  vendor: string;
  model: string;
  regionId: string;
  regionName: string;
  rackId: string | null;
  rackName: string | null;
  managementIp: string;
  status: string;
}

export interface DeviceInterface {
  id: string;
  deviceId: string;
  deviceName: string;
  name: string;
  interfaceType: string;
  speedMbps: number;
  isUp: boolean;
  connectedTo: string;
}

export interface DevicePowerFeed {
  id: string;
  deviceId: string;
  deviceName: string;
  feedName: string;
  source: string;
  voltage: number;
  powerWatts: number;
  isRedundant: boolean;
}

export interface Prefix {
  id: string;
  cidr: string;
  vrfId: string;
  vrfName: string;
  vlanId: string | null;
  vlanNumber: number | null;
  site: string;
  tenant: string;
  status: string;
  usedAddresses: number;
  freeAddresses: number;
  totalAddresses: number;
  utilizationPercent: number;
}

export interface IpAddress {
  id: string;
  address: string;
  prefixId: string;
  prefixCidr: string;
  vrfId: string;
  vrfName: string;
  role: string;
  status: string;
  dnsName: string;
  description: string;
}

export interface VpnConnection {
  id: string;
  name: string;
  vpnType: string;
  localEndpoint: string;
  remoteEndpoint: string;
  status: string;
  regionId: string;
  regionName: string;
}

export interface WifiNetwork {
  id: string;
  ssid: string;
  regionId: string;
  regionName: string;
  security: string;
  vlanId: string | null;
  vlanNumber: number | null;
  controller: string;
  coverageZone: string;
}

export interface Vlan {
  id: string;
  number: number;
  name: string;
  site: string;
  vrfId: string | null;
  vrfName: string | null;
  description: string;
}

export interface Vrf {
  id: string;
  name: string;
  routeDistinguisher: string;
  description: string;
}

export interface Provider {
  id: string;
  name: string;
  serviceType: string;
  contactEmail: string;
  phone: string;
}

export interface VirtualMachine {
  id: string;
  name: string;
  cluster: string;
  regionId: string;
  regionName: string;
  cpu: number;
  memoryGb: number;
  status: string;
  providerId: string | null;
  providerName: string | null;
  primaryIpId: string | null;
  primaryIpAddress: string | null;
}

export interface NetworkSegment {
  id: string;
  cidr: string;
  vrf: string;
  site: string;
  tenant: string;
  usedAddresses: number;
  freeAddresses: number;
  totalAddresses: number;
  utilizationPercent: number;
}

export interface IpamSnapshot {
  regions: Region[];
  cables: Cable[];
  racks: Rack[];
  rentals: RentalService[];
  devices: NetworkDevice[];
  deviceInterfaces: DeviceInterface[];
  devicePowerFeeds: DevicePowerFeed[];
  prefixes: Prefix[];
  ipAddresses: IpAddress[];
  vpnConnections: VpnConnection[];
  wifiNetworks: WifiNetwork[];
  vlans: Vlan[];
  vrfs: Vrf[];
  providers: Provider[];
  virtualMachines: VirtualMachine[];
  segments: NetworkSegment[];
}

const fallbackSnapshot: IpamSnapshot = {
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

export async function getIpamSnapshot(): Promise<IpamSnapshot> {
  try {
    const { data } = await http.get<IpamSnapshot>("/api/v1/ipam/snapshot");

    if (data && Array.isArray(data.regions)) {
      return data;
    }

    return fallbackSnapshot;
  } catch {
    return fallbackSnapshot;
  }
}
