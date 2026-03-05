INSERT INTO ipam.regions (id, name, code, country, city, address, parent_region_id)
VALUES
    ('bf28194e-b71d-4434-9ccf-f6af2caec6cd', 'Россия', 'RU', 'Россия', 'Москва', 'Центральный регион', NULL),
    ('0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'Москва DC1', 'MSK-DC1', 'Россия', 'Москва', 'ул. Промышленная, 10', 'bf28194e-b71d-4434-9ccf-f6af2caec6cd'),
    ('4f44f589-85f6-43cf-bb40-4fd3087f6ea0', 'Москва DC2', 'MSK-DC2', 'Россия', 'Москва', 'ул. Технопарковая, 5', 'bf28194e-b71d-4434-9ccf-f6af2caec6cd'),
    ('f75d9f85-145d-4926-919f-6fd88c2c636f', 'Санкт-Петербург Edge', 'SPB-EDGE', 'Россия', 'Санкт-Петербург', 'пр. Энергетиков, 12', 'bf28194e-b71d-4434-9ccf-f6af2caec6cd')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.providers (id, name, service_type, contact_email, phone)
VALUES
    ('7484a7e0-7fd2-4f0f-9628-21c90130e00f', 'Ростелеком', 'uplink', 'noc@rt.ru', '+7-800-100-08-00'),
    ('18d28621-27f2-4841-bf2c-6a68e8c2a44b', 'МегаФон', 'lte-backup', 'b2b@megafon.ru', '+7-800-550-05-00'),
    ('40f1e3f4-2579-4038-a392-1f9183129f2b', 'Yandex Cloud', 'iaas', 'support@yandexcloud.net', '+7-495-739-70-00')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.vrfs (id, name, route_distinguisher, description)
VALUES
    ('56bb7875-8118-4d45-9810-7faee4e0cb8c', 'corp-core', '65000:1', 'Корпоративный маршрутизируемый домен'),
    ('d5c7f1f0-e08c-4a03-bf74-c80db5a267bf', 'dmz', '65000:20', 'Периметр и внешние сервисы'),
    ('da8d0db4-08b7-4fe8-ac8f-8c16203cf078', 'branch-west', '65000:110', 'Региональные площадки')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.vlans (id, number, name, site, vrf_id, description)
VALUES
    ('fb30ed4d-305f-467d-ad3c-95d0f6ec3b21', 10, 'users-dc1', 'MSK-DC1', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Пользовательский сегмент'),
    ('e030f3d5-8dba-4f11-a6dc-85f00fd5af17', 20, 'servers-dc1', 'MSK-DC1', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Серверный сегмент'),
    ('f863d2cd-c42e-4f10-b2cb-103ff6cf977d', 300, 'dmz-transit', 'MSK-DC2', 'd5c7f1f0-e08c-4a03-bf74-c80db5a267bf', 'Транзит DMZ'),
    ('8c8d71d2-ea9f-4f22-b6d4-e4e865fe4afc', 120, 'retail-wan', 'SPB-EDGE', 'da8d0db4-08b7-4fe8-ac8f-8c16203cf078', 'WAN агрегация'),
    ('6711773d-f981-4e10-9d48-0c9655d5734b', 55, 'wifi-staff', 'MSK-DC1', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Wi-Fi сотрудники')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.prefixes (id, cidr, vrf_id, vlan_id, site, tenant, status, total_addresses, used_addresses)
VALUES
    ('f1c1e588-829f-472f-ad12-8b57abda72a2', '10.0.10.0/24', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'fb30ed4d-305f-467d-ad3c-95d0f6ec3b21', 'MSK-DC1', 'Engineering', 'Active', 254, 92),
    ('dfdc8c1a-20cf-4f66-83a7-e7cb8b2e6c8a', '10.0.20.0/24', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'e030f3d5-8dba-4f11-a6dc-85f00fd5af17', 'MSK-DC1', 'Core', 'Active', 254, 174),
    ('f7f16cc7-70ee-4a19-8530-77c188f7f95b', '172.20.44.0/22', 'd5c7f1f0-e08c-4a03-bf74-c80db5a267bf', 'f863d2cd-c42e-4f10-b2cb-103ff6cf977d', 'MSK-DC2', 'External', 'Active', 1022, 760),
    ('d2afb535-c834-4f44-bfd7-433fd3132a68', '10.10.32.0/20', 'da8d0db4-08b7-4fe8-ac8f-8c16203cf078', '8c8d71d2-ea9f-4f22-b6d4-e4e865fe4afc', 'SPB-EDGE', 'Retail', 'Active', 4094, 2110),
    ('6d7e8ab6-0fc8-4a7d-b18f-32ba8ea4f39b', '10.0.55.0/24', '56bb7875-8118-4d45-9810-7faee4e0cb8c', '6711773d-f981-4e10-9d48-0c9655d5734b', 'MSK-DC1', 'Wi-Fi', 'Active', 254, 87)
ON CONFLICT DO NOTHING;

INSERT INTO ipam.ip_addresses (id, address, prefix_id, vrf_id, role, status, dns_name, description)
VALUES
    ('fd87f1d0-8918-44f8-b8ad-523a56f90b80', '10.0.10.1', 'f1c1e588-829f-472f-ad12-8b57abda72a2', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Gateway', 'Active', 'gw-users-dc1', ''),
    ('2adce2f9-a5e0-4d98-bd51-3a6569c9ccf6', '10.0.10.25', 'f1c1e588-829f-472f-ad12-8b57abda72a2', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Host', 'Active', 'ws-ops-25', ''),
    ('43efe590-b530-42af-8fa3-d28633874972', '10.0.20.1', 'dfdc8c1a-20cf-4f66-83a7-e7cb8b2e6c8a', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Gateway', 'Active', 'gw-servers-dc1', ''),
    ('26312a6c-ad17-4d2a-af4c-cd45faf22d7f', '10.0.20.44', 'dfdc8c1a-20cf-4f66-83a7-e7cb8b2e6c8a', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Virtual', 'Active', 'k8s-vip-api', ''),
    ('39be6e87-9ec2-4da6-a7e9-7836dbf98cb8', '172.20.44.1', 'f7f16cc7-70ee-4a19-8530-77c188f7f95b', 'd5c7f1f0-e08c-4a03-bf74-c80db5a267bf', 'Gateway', 'Active', 'gw-dmz', ''),
    ('0fd09f6d-06e0-40ef-8e37-627f9e12951b', '172.20.44.33', 'f7f16cc7-70ee-4a19-8530-77c188f7f95b', 'd5c7f1f0-e08c-4a03-bf74-c80db5a267bf', 'Host', 'Active', 'waf-node-1', ''),
    ('2f3f330b-8f9f-43cc-a07b-a56e150136f2', '10.10.32.1', 'd2afb535-c834-4f44-bfd7-433fd3132a68', 'da8d0db4-08b7-4fe8-ac8f-8c16203cf078', 'Gateway', 'Active', 'gw-retail-spb', ''),
    ('0f7f86c4-e2df-4f8d-9144-67a13767f574', '10.10.33.12', 'd2afb535-c834-4f44-bfd7-433fd3132a68', 'da8d0db4-08b7-4fe8-ac8f-8c16203cf078', 'Host', 'Active', 'edge-branch-12', ''),
    ('e0f5a2b7-c9a5-485e-8cbf-e3c5efd02c01', '10.0.55.1', '6d7e8ab6-0fc8-4a7d-b18f-32ba8ea4f39b', '56bb7875-8118-4d45-9810-7faee4e0cb8c', 'Gateway', 'Active', 'gw-wifi-staff', '')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.racks (id, name, region_id, row_code, capacity_units, occupied_units)
VALUES
    ('1af47f5b-6f2b-4e95-b753-c4c3ca4ab6e1', 'RACK-A01', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'A', 42, 32),
    ('b24226bc-6f8d-44e0-b1c5-36684a5903a8', 'RACK-A02', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'A', 42, 28),
    ('5d9b2fb1-60a2-46a3-aec1-4f4f9cc2c331', 'RACK-DMZ-01', '4f44f589-85f6-43cf-bb40-4fd3087f6ea0', 'D', 42, 36)
ON CONFLICT DO NOTHING;

INSERT INTO ipam.network_devices (id, name, category, vendor, model, region_id, rack_id, management_ip, status)
VALUES
    ('906fcc9f-7f80-4c84-a86b-0498d39f33ad', 'core-sw-1', 'Switch', 'Cisco', 'Nexus 93180YC', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', '1af47f5b-6f2b-4e95-b753-c4c3ca4ab6e1', '10.0.20.10', 'active'),
    ('a51a8f23-27be-4ccf-bafd-8f20cab03ca9', 'edge-fw-1', 'Firewall', 'Fortinet', 'FG-200F', '4f44f589-85f6-43cf-bb40-4fd3087f6ea0', '5d9b2fb1-60a2-46a3-aec1-4f4f9cc2c331', '172.20.44.10', 'active'),
    ('d56b0a69-8719-46f4-a9a0-807ce316a112', 'branch-rtr-1', 'Router', 'Juniper', 'MX204', 'f75d9f85-145d-4926-919f-6fd88c2c636f', NULL, '10.10.32.10', 'active'),
    ('ccf1fd4c-306c-43ab-b442-ef7a349ff69a', 'wlc-1', 'WirelessController', 'Cisco', '9800-L', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'b24226bc-6f8d-44e0-b1c5-36684a5903a8', '10.0.55.10', 'active')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.device_interfaces (id, device_id, name, interface_type, speed_mbps, is_up, connected_to)
VALUES
    ('f658da23-1e3b-4213-bf38-bf14cd9db806', '906fcc9f-7f80-4c84-a86b-0498d39f33ad', 'Ethernet1/1', 'uplink', 100000, true, 'edge-fw-1:port1'),
    ('df583594-5600-4889-a357-7623de09b7ec', '906fcc9f-7f80-4c84-a86b-0498d39f33ad', 'Ethernet1/48', 'server', 10000, true, 'k8s-node-3:eth0'),
    ('484ea6ed-59f6-4ec3-bc6b-d5ed975ebf08', 'a51a8f23-27be-4ccf-bafd-8f20cab03ca9', 'port1', 'wan', 10000, true, 'isp-rtk:xe-0/0/0'),
    ('e4d42f0b-3637-4bbd-95b0-017cde99cc84', 'a51a8f23-27be-4ccf-bafd-8f20cab03ca9', 'port2', 'lan', 10000, true, 'core-sw-1:Ethernet1/1'),
    ('88ba4d2b-aa74-47f7-8043-0ef7fa3a3b65', 'd56b0a69-8719-46f4-a9a0-807ce316a112', 'xe-0/0/0', 'wan', 10000, true, 'provider-cpe-1:xe0'),
    ('2a5f76c5-3e5b-460c-8f8a-bf06d9d447db', 'ccf1fd4c-306c-43ab-b442-ef7a349ff69a', 'Gig0', 'mgmt', 1000, true, 'core-sw-1:Ethernet1/48')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.device_power_feeds (id, device_id, feed_name, source, voltage, power_watts, is_redundant)
VALUES
    ('564e33e6-9d95-4ecf-b10b-7f053923f2de', '906fcc9f-7f80-4c84-a86b-0498d39f33ad', 'PSU-A', 'PDU-A1', 220, 450, true),
    ('6f991295-ed56-45dd-887f-b8f2648bb2df', '906fcc9f-7f80-4c84-a86b-0498d39f33ad', 'PSU-B', 'PDU-B1', 220, 430, true),
    ('111017de-c1ef-475e-b922-8f1db9f3d372', 'a51a8f23-27be-4ccf-bafd-8f20cab03ca9', 'PSU-A', 'PDU-D1', 220, 290, true),
    ('eb78cde9-a841-484d-9f2d-0da06598e7dc', 'd56b0a69-8719-46f4-a9a0-807ce316a112', 'PSU-A', 'UPS-SPB-1', 220, 310, false),
    ('00ce77eb-38f4-4cbf-b640-e4458d8ce2fc', 'ccf1fd4c-306c-43ab-b442-ef7a349ff69a', 'PSU-A', 'PDU-A2', 220, 180, false)
ON CONFLICT DO NOTHING;

INSERT INTO ipam.cables (id, label, source_device, source_port, target_device, target_port, medium, length_meters, status)
VALUES
    ('4b37f2c8-5c7b-4e68-b1fc-7212e83e6c58', 'CBL-CORE-FW-01', 'core-sw-1', 'Ethernet1/1', 'edge-fw-1', 'port2', 'fiber', 48.50, 'active'),
    ('2a58a653-2be7-44cf-b2af-9d7ca2181dd8', 'CBL-WLC-CORE-01', 'wlc-1', 'Gig0', 'core-sw-1', 'Ethernet1/48', 'copper', 12.00, 'active'),
    ('9037a8e8-c37f-42a6-9a16-e00d3ef2a486', 'CBL-BRANCH-ISP-01', 'branch-rtr-1', 'xe-0/0/0', 'provider-cpe-1', 'xe0', 'fiber', 320.00, 'active')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.rental_services (id, service_name, provider_id, region_id, contract_number, monthly_cost, currency, contract_due_date)
VALUES
    ('0fdd3a75-3ea4-4f4d-ae0a-3f3363c6eced', 'L2 канал до филиала СПБ', '7484a7e0-7fd2-4f0f-9628-21c90130e00f', 'f75d9f85-145d-4926-919f-6fd88c2c636f', 'RTK-2025-0091', 185000.00, 'RUB', NOW() + INTERVAL '11 months'),
    ('661651fc-9d6e-4f66-9ed6-66fbe3bc4a7a', 'Резервный LTE канал', '18d28621-27f2-4841-bf2c-6a68e8c2a44b', '4f44f589-85f6-43cf-bb40-4fd3087f6ea0', 'MFN-2024-7782', 42000.00, 'RUB', NOW() + INTERVAL '5 months'),
    ('a0f30453-3a7c-400d-b70e-2ea4e05f2cab', 'Облачный Kubernetes кластер', '40f1e3f4-2579-4038-a392-1f9183129f2b', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'YC-2026-1007', 96000.00, 'RUB', NOW() + INTERVAL '14 months')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.vpn_connections (id, name, vpn_type, local_endpoint, remote_endpoint, status, region_id)
VALUES
    ('951cb2d2-2f49-4068-a531-d5b2f2d4dcb1', 'MSK-DC1 to SPB-EDGE', 'ipsec', '198.51.100.10', '203.0.113.44', 'active', 'f75d9f85-145d-4926-919f-6fd88c2c636f'),
    ('6cc00e9b-c24e-4715-95e4-b19e9e7e785b', 'DMZ partner tunnel', 'ipsec', '198.51.100.20', '203.0.113.90', 'active', '4f44f589-85f6-43cf-bb40-4fd3087f6ea0')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.wifi_networks (id, ssid, region_id, security, vlan_id, controller, coverage_zone)
VALUES
    ('008c9af4-89f1-4e02-a6b0-f151e8ed8f57', 'Corp-Staff', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'WPA2-Enterprise', '6711773d-f981-4e10-9d48-0c9655d5734b', 'wlc-1', 'Этажи 3-8'),
    ('9f13310c-f9be-4d12-bb66-5d17861f1528', 'Corp-Guest', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 'WPA2-PSK', 'fb30ed4d-305f-467d-ad3c-95d0f6ec3b21', 'wlc-1', 'Лобби и переговорные')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.virtual_machines (id, name, cluster_name, region_id, cpu, memory_gb, status, provider_id, primary_ip_id)
VALUES
    ('69f4979d-b29f-4154-97be-1dfb93f96679', 'vm-monitoring-01', 'k8s-prod', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 8, 16, 'running', '40f1e3f4-2579-4038-a392-1f9183129f2b', '26312a6c-ad17-4d2a-af4c-cd45faf22d7f'),
    ('8f52d41c-a84c-4681-a26c-0ab4c376ccb5', 'vm-netbox-sync', 'k8s-prod', '0ff438b7-f06a-4720-a44c-4fd3e8108b3a', 4, 8, 'running', '40f1e3f4-2579-4038-a392-1f9183129f2b', '2adce2f9-a5e0-4d98-bd51-3a6569c9ccf6'),
    ('2cd33379-1392-43e7-a67a-159f8656719e', 'vm-branch-cache', 'edge-spb', 'f75d9f85-145d-4926-919f-6fd88c2c636f', 2, 4, 'stopped', NULL, '0f7f86c4-e2df-4f8d-9144-67a13767f574')
ON CONFLICT DO NOTHING;
