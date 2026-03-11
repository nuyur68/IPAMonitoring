import { http } from "@/shared/api/http";

export interface Region {
  id: string;
  name: string;
  description: string;
  datacenterCount: number;
}

export interface Datacenter {
  id: string;
  name: string;
  regionId: string;
  regionName: string;
  address: string;
  description: string;
  rackCount: number;
}

export interface Rack {
  id: string;
  name: string;
  regionId: string;
  regionName: string;
  datacenterId: string;
  datacenterName: string;
  identifier: string;
  unitCount: number;
  deviceCount: number;
  description: string;
}

export interface NetworkDevice {
  id: string;
  name: string;
  regionId: string;
  regionName: string;
  datacenterId: string;
  datacenterName: string;
  rackId: string | null;
  rackName: string | null;
  rackUnitStart: number | null;
  rackUnitSize: number;
  category: string;
  description: string;
  interfaceCount: number;
}

export interface Cable {
  id: string;
  name: string;
  deviceId: string;
  deviceName: string;
  interfaceId: string | null;
  interfaceName: string | null;
  cableType: string;
  note: string;
}

export interface DeviceInterface {
  id: string;
  name: string;
  deviceId: string;
  deviceName: string;
  interfaceType: string;
  cableId: string | null;
  cableName: string | null;
  description: string;
}

export interface Prefix {
  id: string;
  prefix: string;
  childCount: number;
  regionId: string;
  regionName: string;
  datacenterId: string;
  datacenterName: string;
  description: string;
}

export interface IpAddress {
  id: string;
  address: string;
  prefixId: string;
  prefix: string;
  dnsName: string;
  vrf: string;
  service: string;
  description: string;
}

export interface Vlan {
  id: string;
  number: number;
  name: string;
  regionId: string;
  regionName: string;
  datacenterId: string;
  datacenterName: string;
  prefixId: string | null;
  prefix: string | null;
  description: string;
}

export interface VpnTunnel {
  id: string;
  name: string;
  datacenterId: string;
  datacenterName: string;
  deviceId: string;
  deviceName: string;
  vpnType: string;
  description: string;
}

export interface CorporateVpn {
  id: string;
  name: string;
  vpnType: string;
  deviceCount: number;
  deviceIdsCsv: string;
  deviceNames: string;
}

export interface VirtualMachine {
  id: string;
  name: string;
  regionId: string;
  regionName: string;
  datacenterId: string;
  datacenterName: string;
  clusterName: string;
  primaryIpAddress: string | null;
  cpu: number;
  memoryGb: number;
  status: string;
  description: string;
}

export interface ChangeJournalEntry {
  id: string;
  happenedAt: string;
  userLogin: string;
  userFullName: string;
  action: "added" | "updated" | "deleted";
  resource: string;
  entityId: string | null;
  entityName: string;
}

export interface IpamSnapshot {
  regions: Region[];
  datacenters: Datacenter[];
  racks: Rack[];
  devices: NetworkDevice[];
  cables: Cable[];
  deviceInterfaces: DeviceInterface[];
  prefixes: Prefix[];
  ipAddresses: IpAddress[];
  vlans: Vlan[];
  vpnTunnels: VpnTunnel[];
  corporateVpns: CorporateVpn[];
  virtualMachines: VirtualMachine[];
}

export interface RackDeviceActionResponse {
  success: boolean;
  deviceId: string | null;
  message: string;
}

export interface UpsertIpamEntityResponse {
  resource: string;
  entityId: string | null;
  success: boolean;
  message: string;
}

export const emptySnapshot: IpamSnapshot = {
  regions: [],
  datacenters: [],
  racks: [],
  devices: [],
  cables: [],
  deviceInterfaces: [],
  prefixes: [],
  ipAddresses: [],
  vlans: [],
  vpnTunnels: [],
  corporateVpns: [],
  virtualMachines: []
};

export async function getIpamSnapshot(): Promise<IpamSnapshot> {
  const { data } = await http.get<IpamSnapshot>("/api/v1/ipam/snapshot");
  return data ?? emptySnapshot;
}

export async function getChangeJournal(userLogin?: string, take = 300): Promise<ChangeJournalEntry[]> {
  const { data } = await http.get<ChangeJournalEntry[]>("/api/v1/ipam/change-journal", {
    params: {
      userLogin,
      take
    }
  });

  return data ?? [];
}

export async function bulkDeleteIpam(resource: string, ids: string[]): Promise<number> {
  const { data } = await http.post<{ resource: string; deletedCount: number }>("/api/v1/ipam/bulk-delete", {
    resource,
    ids
  });

  return data.deletedCount ?? 0;
}

export async function quickAddIpam(resource: string): Promise<string | null> {
  const { data } = await http.post<{ resource: string; createdId: string | null }>("/api/v1/ipam/quick-add", {
    resource
  });

  return data.createdId ?? null;
}

export async function createIpamEntity(resource: string, values: Record<string, unknown>): Promise<UpsertIpamEntityResponse> {
  const { data } = await http.post<UpsertIpamEntityResponse>("/api/v1/ipam/entity", {
    resource,
    data: values
  });

  return data;
}

export async function updateIpamEntity(resource: string, id: string, values: Record<string, unknown>): Promise<UpsertIpamEntityResponse> {
  const { data } = await http.put<UpsertIpamEntityResponse>(`/api/v1/ipam/entity/${id}`, {
    resource,
    data: values
  });

  return data;
}

export async function assignRackDevice(rackId: string, deviceId: string, unitStart: number, unitSize = 1): Promise<RackDeviceActionResponse> {
  const { data } = await http.post<RackDeviceActionResponse>(`/api/v1/ipam/racks/${rackId}/assign-device`, {
    deviceId,
    unitStart,
    unitSize
  });

  return data;
}

export async function createRackDevice(
  rackId: string,
  payload: { name: string; category: string; unitStart: number; unitSize?: number }
): Promise<RackDeviceActionResponse> {
  const { data } = await http.post<RackDeviceActionResponse>(`/api/v1/ipam/racks/${rackId}/create-device`, payload);

  return data;
}
