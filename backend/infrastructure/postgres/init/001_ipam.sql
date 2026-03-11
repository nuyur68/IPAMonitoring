CREATE SCHEMA IF NOT EXISTS ipam;

CREATE TABLE IF NOT EXISTS ipam.regions (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ipam.datacenters (
    id UUID PRIMARY KEY,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    address TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (region_id, name)
);

CREATE TABLE IF NOT EXISTS ipam.racks (
    id UUID PRIMARY KEY,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    identifier TEXT NOT NULL,
    unit_count INTEGER NOT NULL CHECK (unit_count > 0),
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (datacenter_id, identifier)
);

CREATE TABLE IF NOT EXISTS ipam.devices (
    id UUID PRIMARY KEY,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    rack_id UUID NULL REFERENCES ipam.racks(id) ON DELETE SET NULL,
    rack_unit_start INTEGER NULL CHECK (rack_unit_start > 0),
    rack_unit_size INTEGER NOT NULL DEFAULT 1 CHECK (rack_unit_size > 0),
    name TEXT NOT NULL UNIQUE,
    category TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ipam.interfaces (
    id UUID PRIMARY KEY,
    device_id UUID NOT NULL REFERENCES ipam.devices(id) ON DELETE CASCADE,
    name TEXT NOT NULL,
    interface_type TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (device_id, name)
);

CREATE TABLE IF NOT EXISTS ipam.cables (
    id UUID PRIMARY KEY,
    device_id UUID NOT NULL REFERENCES ipam.devices(id) ON DELETE CASCADE,
    interface_id UUID NULL REFERENCES ipam.interfaces(id) ON DELETE CASCADE,
    name TEXT NOT NULL UNIQUE,
    cable_type TEXT NOT NULL,
    note TEXT NOT NULL DEFAULT '',
    UNIQUE (interface_id)
);

CREATE TABLE IF NOT EXISTS ipam.prefixes (
    id UUID PRIMARY KEY,
    cidr TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (cidr, datacenter_id)
);

CREATE TABLE IF NOT EXISTS ipam.ip_addresses (
    id UUID PRIMARY KEY,
    prefix_id UUID NOT NULL REFERENCES ipam.prefixes(id) ON DELETE CASCADE,
    address TEXT NOT NULL,
    dns_name TEXT NOT NULL DEFAULT '',
    vrf TEXT NOT NULL DEFAULT '',
    service TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (address, prefix_id)
);

CREATE TABLE IF NOT EXISTS ipam.vlans (
    id UUID PRIMARY KEY,
    vlan_number INTEGER NOT NULL CHECK (vlan_number BETWEEN 1 AND 4094),
    name TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    prefix_id UUID NULL REFERENCES ipam.prefixes(id) ON DELETE SET NULL,
    description TEXT NOT NULL DEFAULT '',
    UNIQUE (vlan_number, datacenter_id)
);

CREATE TABLE IF NOT EXISTS ipam.vpn_tunnels (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    device_id UUID NOT NULL REFERENCES ipam.devices(id) ON DELETE CASCADE,
    vpn_type TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ipam.corporate_vpns (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    vpn_type TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ipam.corporate_vpn_devices (
    corporate_vpn_id UUID NOT NULL REFERENCES ipam.corporate_vpns(id) ON DELETE CASCADE,
    device_id UUID NOT NULL REFERENCES ipam.devices(id) ON DELETE CASCADE,
    PRIMARY KEY (corporate_vpn_id, device_id)
);

CREATE TABLE IF NOT EXISTS ipam.virtual_machines (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    region_id UUID NOT NULL REFERENCES ipam.regions(id) ON DELETE CASCADE,
    datacenter_id UUID NOT NULL REFERENCES ipam.datacenters(id) ON DELETE CASCADE,
    cluster_name TEXT NOT NULL,
    primary_ip_address TEXT NULL,
    cpu INTEGER NOT NULL CHECK (cpu > 0),
    memory_gb INTEGER NOT NULL CHECK (memory_gb > 0),
    status TEXT NOT NULL,
    description TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS ipam.change_journal (
    id UUID PRIMARY KEY,
    happened_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    user_login TEXT NOT NULL,
    user_full_name TEXT NOT NULL,
    action TEXT NOT NULL CHECK (action IN ('added', 'updated', 'deleted')),
    resource TEXT NOT NULL,
    entity_id UUID NULL,
    entity_name TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_datacenters_region ON ipam.datacenters(region_id);
CREATE INDEX IF NOT EXISTS idx_racks_region ON ipam.racks(region_id);
CREATE INDEX IF NOT EXISTS idx_racks_datacenter ON ipam.racks(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_devices_region ON ipam.devices(region_id);
CREATE INDEX IF NOT EXISTS idx_devices_datacenter ON ipam.devices(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_devices_rack ON ipam.devices(rack_id);
CREATE INDEX IF NOT EXISTS idx_devices_rack_unit_start ON ipam.devices(rack_unit_start);
CREATE INDEX IF NOT EXISTS idx_interfaces_device ON ipam.interfaces(device_id);
CREATE INDEX IF NOT EXISTS idx_cables_device ON ipam.cables(device_id);
CREATE INDEX IF NOT EXISTS idx_prefixes_region ON ipam.prefixes(region_id);
CREATE INDEX IF NOT EXISTS idx_prefixes_datacenter ON ipam.prefixes(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_ip_addresses_prefix ON ipam.ip_addresses(prefix_id);
CREATE INDEX IF NOT EXISTS idx_vlans_region ON ipam.vlans(region_id);
CREATE INDEX IF NOT EXISTS idx_vlans_datacenter ON ipam.vlans(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_vpn_tunnels_datacenter ON ipam.vpn_tunnels(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_vpn_tunnels_device ON ipam.vpn_tunnels(device_id);
CREATE INDEX IF NOT EXISTS idx_virtual_machines_region ON ipam.virtual_machines(region_id);
CREATE INDEX IF NOT EXISTS idx_virtual_machines_datacenter ON ipam.virtual_machines(datacenter_id);
CREATE INDEX IF NOT EXISTS idx_change_journal_happened_at ON ipam.change_journal(happened_at DESC);
CREATE INDEX IF NOT EXISTS idx_change_journal_user_login ON ipam.change_journal(user_login);
