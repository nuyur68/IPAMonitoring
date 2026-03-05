CREATE SCHEMA IF NOT EXISTS ipam;

CREATE TABLE IF NOT EXISTS ipam.regions (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL,
    code TEXT NOT NULL UNIQUE,
    country TEXT NOT NULL,
    city TEXT NOT NULL,
    address TEXT NOT NULL,
    parent_region_id UUID NULL REFERENCES ipam.regions(id),
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.providers (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    service_type TEXT NOT NULL,
    contact_email TEXT NOT NULL,
    phone TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.vrfs (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    route_distinguisher TEXT NOT NULL,
    description TEXT,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.vlans (
    id UUID PRIMARY KEY,
    number INTEGER NOT NULL CHECK (number BETWEEN 1 AND 4094),
    name TEXT NOT NULL,
    site TEXT NOT NULL,
    vrf_id UUID NULL REFERENCES ipam.vrfs(id),
    description TEXT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(number, site)
);

CREATE TABLE IF NOT EXISTS ipam.prefixes (
    id UUID PRIMARY KEY,
    cidr TEXT NOT NULL,
    vrf_id UUID NOT NULL REFERENCES ipam.vrfs(id),
    vlan_id UUID NULL REFERENCES ipam.vlans(id),
    site TEXT NOT NULL,
    tenant TEXT NOT NULL,
    status TEXT NOT NULL,
    total_addresses INTEGER NOT NULL,
    used_addresses INTEGER NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(cidr, vrf_id)
);

CREATE TABLE IF NOT EXISTS ipam.ip_addresses (
    id UUID PRIMARY KEY,
    address TEXT NOT NULL,
    prefix_id UUID NOT NULL REFERENCES ipam.prefixes(id),
    vrf_id UUID NOT NULL REFERENCES ipam.vrfs(id),
    role TEXT NOT NULL,
    status TEXT NOT NULL,
    dns_name TEXT NULL,
    description TEXT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(address, vrf_id)
);

CREATE TABLE IF NOT EXISTS ipam.racks (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    row_code TEXT NOT NULL,
    capacity_units INTEGER NOT NULL,
    occupied_units INTEGER NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(name, region_id)
);

CREATE TABLE IF NOT EXISTS ipam.network_devices (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL UNIQUE,
    category TEXT NOT NULL,
    vendor TEXT NOT NULL,
    model TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    rack_id UUID NULL REFERENCES ipam.racks(id),
    management_ip TEXT NOT NULL,
    status TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.device_interfaces (
    id UUID PRIMARY KEY,
    device_id UUID NOT NULL REFERENCES ipam.network_devices(id),
    name TEXT NOT NULL,
    interface_type TEXT NOT NULL,
    speed_mbps INTEGER NOT NULL,
    is_up BOOLEAN NOT NULL,
    connected_to TEXT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(device_id, name)
);

CREATE TABLE IF NOT EXISTS ipam.device_power_feeds (
    id UUID PRIMARY KEY,
    device_id UUID NOT NULL REFERENCES ipam.network_devices(id),
    feed_name TEXT NOT NULL,
    source TEXT NOT NULL,
    voltage INTEGER NOT NULL,
    power_watts INTEGER NOT NULL,
    is_redundant BOOLEAN NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(device_id, feed_name)
);

CREATE TABLE IF NOT EXISTS ipam.cables (
    id UUID PRIMARY KEY,
    label TEXT NOT NULL UNIQUE,
    source_device TEXT NOT NULL,
    source_port TEXT NOT NULL,
    target_device TEXT NOT NULL,
    target_port TEXT NOT NULL,
    medium TEXT NOT NULL,
    length_meters NUMERIC(10,2) NOT NULL,
    status TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.rental_services (
    id UUID PRIMARY KEY,
    service_name TEXT NOT NULL,
    provider_id UUID NOT NULL REFERENCES ipam.providers(id),
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    contract_number TEXT NOT NULL,
    monthly_cost NUMERIC(14,2) NOT NULL,
    currency TEXT NOT NULL,
    contract_due_date TIMESTAMPTZ NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.vpn_connections (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL,
    vpn_type TEXT NOT NULL,
    local_endpoint TEXT NOT NULL,
    remote_endpoint TEXT NOT NULL,
    status TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.wifi_networks (
    id UUID PRIMARY KEY,
    ssid TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    security TEXT NOT NULL,
    vlan_id UUID NULL REFERENCES ipam.vlans(id),
    controller TEXT NOT NULL,
    coverage_zone TEXT NOT NULL,
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ipam.virtual_machines (
    id UUID PRIMARY KEY,
    name TEXT NOT NULL,
    cluster_name TEXT NOT NULL,
    region_id UUID NOT NULL REFERENCES ipam.regions(id),
    cpu INTEGER NOT NULL,
    memory_gb INTEGER NOT NULL,
    status TEXT NOT NULL,
    provider_id UUID NULL REFERENCES ipam.providers(id),
    primary_ip_id UUID NULL REFERENCES ipam.ip_addresses(id),
    created_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE(name, cluster_name)
);

CREATE INDEX IF NOT EXISTS idx_regions_parent ON ipam.regions(parent_region_id);
CREATE INDEX IF NOT EXISTS idx_vlans_vrf ON ipam.vlans(vrf_id);
CREATE INDEX IF NOT EXISTS idx_prefixes_vrf ON ipam.prefixes(vrf_id);
CREATE INDEX IF NOT EXISTS idx_prefixes_vlan ON ipam.prefixes(vlan_id);
CREATE INDEX IF NOT EXISTS idx_ips_prefix ON ipam.ip_addresses(prefix_id);
CREATE INDEX IF NOT EXISTS idx_racks_region ON ipam.racks(region_id);
CREATE INDEX IF NOT EXISTS idx_devices_region ON ipam.network_devices(region_id);
CREATE INDEX IF NOT EXISTS idx_devices_rack ON ipam.network_devices(rack_id);
CREATE INDEX IF NOT EXISTS idx_if_device ON ipam.device_interfaces(device_id);
CREATE INDEX IF NOT EXISTS idx_power_device ON ipam.device_power_feeds(device_id);
CREATE INDEX IF NOT EXISTS idx_rentals_provider ON ipam.rental_services(provider_id);
CREATE INDEX IF NOT EXISTS idx_rentals_region ON ipam.rental_services(region_id);
CREATE INDEX IF NOT EXISTS idx_vpn_region ON ipam.vpn_connections(region_id);
CREATE INDEX IF NOT EXISTS idx_wifi_region ON ipam.wifi_networks(region_id);
CREATE INDEX IF NOT EXISTS idx_vm_region ON ipam.virtual_machines(region_id);
