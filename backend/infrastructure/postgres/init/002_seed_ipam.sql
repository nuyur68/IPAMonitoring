INSERT INTO ipam.regions (id, name, description)
VALUES
    ('11111111-1111-1111-1111-111111111111', 'Москва', 'Ключевой регион центральной площадки и сервисов.'),
    ('22222222-2222-2222-2222-222222222222', 'Санкт-Петербург', 'Северо-западный регион с распределенной офисной площадкой.'),
    ('33333333-3333-3333-3333-333333333333', 'Екатеринбург', 'Резервная и VPN-площадка для удаленных подразделений.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.datacenters (id, region_id, name, address, description)
VALUES
    ('aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '11111111-1111-1111-1111-111111111111', 'MOW-DC1', 'Москва, ул. Бутлерова, 17', 'Основной ЦОД продакшн-сегмента.'),
    ('aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', '11111111-1111-1111-1111-111111111111', 'MOW-DC2', 'Москва, Варшавское шоссе, 9', 'Резервный ЦОД и точка межплощадочного обмена.'),
    ('bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', '22222222-2222-2222-2222-222222222222', 'SPB-DC1', 'Санкт-Петербург, Пискаревский пр., 2', 'Офисная и edge-площадка северо-запада.'),
    ('ccccccc1-cccc-cccc-cccc-ccccccccccc1', '33333333-3333-3333-3333-333333333333', 'EKB-DC1', 'Екатеринбург, ул. Шефская, 3', 'VPN и резервный контур Урала.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.racks (id, region_id, datacenter_id, name, identifier, unit_count, description)
VALUES
    ('44444444-4444-4444-4444-444444444441', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Стойка Core-01', 'MOW-DC1-R01', 42, 'Основное сетевое ядро и firewall.'),
    ('44444444-4444-4444-4444-444444444442', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Стойка Access-01', 'MOW-DC1-R02', 42, 'Коммутация серверного доступа.'),
    ('44444444-4444-4444-4444-444444444443', '11111111-1111-1111-1111-111111111111', 'aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', 'Стойка Edge-01', 'MOW-DC2-R01', 42, 'Пограничные устройства и VPN.'),
    ('44444444-4444-4444-4444-444444444444', '22222222-2222-2222-2222-222222222222', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', 'Стойка Office-01', 'SPB-DC1-R01', 24, 'Коммутация офисной площадки.'),
    ('44444444-4444-4444-4444-444444444445', '33333333-3333-3333-3333-333333333333', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', 'Стойка VPN-01', 'EKB-DC1-R01', 24, 'Резервный шлюз удаленного доступа.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.devices (id, region_id, datacenter_id, rack_id, rack_unit_start, rack_unit_size, name, category, description)
VALUES
    ('55555555-5555-5555-5555-555555555551', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '44444444-4444-4444-4444-444444444441', 38, 2, 'core-sw-mow-1', 'Коммутатор', 'Центральный L3-коммутатор ядра.'),
    ('55555555-5555-5555-5555-555555555552', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '44444444-4444-4444-4444-444444444441', 36, 1, 'fw-mow-1', 'FW', 'Периметровый firewall московской площадки.'),
    ('55555555-5555-5555-5555-555555555553', '11111111-1111-1111-1111-111111111111', 'aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', '44444444-4444-4444-4444-444444444443', 30, 2, 'edge-rtr-mow-1', 'Маршрутизатор', 'Межплощадочный маршрутизатор резервного ЦОД.'),
    ('55555555-5555-5555-5555-555555555554', '22222222-2222-2222-2222-222222222222', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', '44444444-4444-4444-4444-444444444444', 20, 1, 'access-sw-spb-1', 'Коммутатор', 'Коммутация офисной площадки СПБ.'),
    ('55555555-5555-5555-5555-555555555555', '33333333-3333-3333-3333-333333333333', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', '44444444-4444-4444-4444-444444444445', 22, 2, 'vpn-gw-ekb-1', 'VPN шлюз', 'Шлюз корпоративного и site-to-site VPN.'),
    ('55555555-5555-5555-5555-555555555556', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '44444444-4444-4444-4444-444444444442', 24, 1, 'srv-access-mow-1', 'Коммутатор', 'Коммутатор серверного доступа.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.interfaces (id, device_id, name, interface_type, description)
VALUES
    ('66666666-6666-6666-6666-666666666661', '55555555-5555-5555-5555-555555555551', 'Ethernet1/1', 'uplink', 'Uplink в сторону firewall.'),
    ('66666666-6666-6666-6666-666666666662', '55555555-5555-5555-5555-555555555551', 'Ethernet1/48', 'server', 'Подключение серверного access-коммутатора.'),
    ('66666666-6666-6666-6666-666666666663', '55555555-5555-5555-5555-555555555552', 'port1', 'wan', 'Подключение к внешнему провайдеру.'),
    ('66666666-6666-6666-6666-666666666664', '55555555-5555-5555-5555-555555555552', 'port2', 'lan', 'Подключение к core-sw-mow-1.'),
    ('66666666-6666-6666-6666-666666666665', '55555555-5555-5555-5555-555555555553', 'ge-0/0/0', 'site-to-site', 'Туннель в СПБ.'),
    ('66666666-6666-6666-6666-666666666666', '55555555-5555-5555-5555-555555555554', 'Gig0/1', 'access', 'Порт доступа офисного сегмента.'),
    ('66666666-6666-6666-6666-666666666667', '55555555-5555-5555-5555-555555555555', 'wg0', 'vpn', 'WireGuard для резервного тоннеля.'),
    ('66666666-6666-6666-6666-666666666668', '55555555-5555-5555-5555-555555555556', 'Ethernet1/1', 'uplink', 'Связь с core-sw-mow-1.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.cables (id, device_id, interface_id, name, cable_type, note)
VALUES
    ('77777777-7777-7777-7777-777777777771', '55555555-5555-5555-5555-555555555551', '66666666-6666-6666-6666-666666666661', 'CBL-MOW-CORE-FW-01', 'Оптика', 'Связь core-sw-mow-1 -> fw-mow-1.'),
    ('77777777-7777-7777-7777-777777777772', '55555555-5555-5555-5555-555555555552', '66666666-6666-6666-6666-666666666664', 'CBL-MOW-FW-CORE-02', 'Оптика', 'Обратный линк fw-mow-1 -> core-sw-mow-1.'),
    ('77777777-7777-7777-7777-777777777773', '55555555-5555-5555-5555-555555555556', '66666666-6666-6666-6666-666666666668', 'CBL-MOW-ACCESS-CORE-01', 'Медь', 'Подключение серверного access-коммутатора.'),
    ('77777777-7777-7777-7777-777777777774', '55555555-5555-5555-5555-555555555553', '66666666-6666-6666-6666-666666666665', 'CBL-MOW-SPB-TUNNEL', 'Виртуальный', 'Логический линк для межплощадочного туннеля.'),
    ('77777777-7777-7777-7777-777777777775', '55555555-5555-5555-5555-555555555555', '66666666-6666-6666-6666-666666666667', 'CBL-EKB-WG-01', 'Виртуальный', 'Резервный WireGuard-канал.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.prefixes (id, cidr, region_id, datacenter_id, description)
VALUES
    ('88888888-8888-8888-8888-888888888881', '10.10.0.0/24', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Серверная сеть основного ЦОД.'),
    ('88888888-8888-8888-8888-888888888882', '10.10.10.0/24', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Сеть управления и эксплуатационного доступа.'),
    ('88888888-8888-8888-8888-888888888883', '10.20.0.0/24', '11111111-1111-1111-1111-111111111111', 'aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', 'Межплощадочный транзит резервного ЦОД.'),
    ('88888888-8888-8888-8888-888888888884', '10.30.0.0/24', '22222222-2222-2222-2222-222222222222', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', 'Офисный пользовательский сегмент СПБ.'),
    ('88888888-8888-8888-8888-888888888885', '10.40.0.0/24', '33333333-3333-3333-3333-333333333333', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', 'Пул адресов удаленного VPN.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.ip_addresses (id, prefix_id, address, dns_name, vrf, service, description)
VALUES
    ('99999999-9999-9999-9999-999999999991', '88888888-8888-8888-8888-888888888881', '10.10.0.10', 'zbx-core-01', 'Global', 'Monitoring', 'Мониторинг ядра.'),
    ('99999999-9999-9999-9999-999999999992', '88888888-8888-8888-8888-888888888881', '10.10.0.20', 'fw-mow-1', 'Global', 'Security', 'Адрес management firewall.'),
    ('99999999-9999-9999-9999-999999999993', '88888888-8888-8888-8888-888888888882', '10.10.10.5', 'core-sw-mow-1', 'Mgmt', 'Network', 'Управление core switch.'),
    ('99999999-9999-9999-9999-999999999994', '88888888-8888-8888-8888-888888888883', '10.20.0.1', 'edge-rtr-mow-1', 'Transit', 'Routing', 'Основной адрес edge-router.'),
    ('99999999-9999-9999-9999-999999999995', '88888888-8888-8888-8888-888888888884', '10.30.0.11', 'access-sw-spb-1', 'Office', 'Access', 'Управление access-switch СПБ.'),
    ('99999999-9999-9999-9999-999999999996', '88888888-8888-8888-8888-888888888885', '10.40.0.100', 'vpn-user-pool-1', 'Remote', 'Corporate VPN', 'Пул удаленного доступа.'),
    ('99999999-9999-9999-9999-999999999997', '88888888-8888-8888-8888-888888888885', '10.40.0.101', 'vpn-user-pool-2', 'Remote', 'Corporate VPN', 'Пул удаленного доступа.'),
    ('99999999-9999-9999-9999-999999999998', '88888888-8888-8888-8888-888888888882', '10.10.10.25', 'srv-access-mow-1', 'Mgmt', 'Network', 'Управление серверным access.'),
    ('99999999-9999-9999-9999-999999999999', '88888888-8888-8888-8888-888888888885', '10.40.0.10', 'vpn-gw-ekb-1', 'Remote', 'VPN Gateway', 'Шлюз WireGuard.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.vlans (id, vlan_number, name, region_id, datacenter_id, prefix_id, description)
VALUES
    ('12121212-1212-1212-1212-121212121211', 100, 'SRV-MOW-DC1', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '88888888-8888-8888-8888-888888888881', 'Серверный сегмент основного ЦОД.'),
    ('12121212-1212-1212-1212-121212121212', 110, 'MGMT-MOW-DC1', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', '88888888-8888-8888-8888-888888888882', 'Управление сетевым оборудованием.'),
    ('12121212-1212-1212-1212-121212121213', 200, 'TRANSIT-MOW-DC2', '11111111-1111-1111-1111-111111111111', 'aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', '88888888-8888-8888-8888-888888888883', 'Транзит межплощадочного трафика.'),
    ('12121212-1212-1212-1212-121212121214', 300, 'OFFICE-SPB', '22222222-2222-2222-2222-222222222222', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', '88888888-8888-8888-8888-888888888884', 'Пользовательский VLAN СПБ.'),
    ('12121212-1212-1212-1212-121212121215', 400, 'VPN-EKB', '33333333-3333-3333-3333-333333333333', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', '88888888-8888-8888-8888-888888888885', 'Корпоративный VPN-пул.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.vpn_tunnels (id, name, datacenter_id, device_id, vpn_type, description)
VALUES
    ('13131313-1313-1313-1313-131313131311', 'MOW-DC2 to SPB-DC1', 'aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2', '55555555-5555-5555-5555-555555555553', 'IPsec', 'Основной site-to-site туннель между резервным ЦОД и СПБ.'),
    ('13131313-1313-1313-1313-131313131312', 'EKB-DC1 to MOW-DC1', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', '55555555-5555-5555-5555-555555555555', 'WireGuard', 'Резервный туннель удаленной площадки в основной ЦОД.'),
    ('13131313-1313-1313-1313-131313131313', 'SPB-DC1 backup overlay', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', '55555555-5555-5555-5555-555555555554', 'GRE', 'Overlay-канал для тестового резерва.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.corporate_vpns (id, name, vpn_type, description)
VALUES
    ('14141414-1414-1414-1414-141414141411', 'Сотрудники', 'SSL VPN', 'Удаленный доступ сотрудников к внутренним сервисам.'),
    ('14141414-1414-1414-1414-141414141412', 'Подрядчики', 'OpenVPN', 'Изолированный доступ подрядчиков к служебным зонам.')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.corporate_vpn_devices (corporate_vpn_id, device_id)
VALUES
    ('14141414-1414-1414-1414-141414141411', '55555555-5555-5555-5555-555555555552'),
    ('14141414-1414-1414-1414-141414141411', '55555555-5555-5555-5555-555555555555'),
    ('14141414-1414-1414-1414-141414141412', '55555555-5555-5555-5555-555555555555')
ON CONFLICT DO NOTHING;

INSERT INTO ipam.virtual_machines (id, name, region_id, datacenter_id, cluster_name, primary_ip_address, cpu, memory_gb, status, description)
VALUES
    ('15151515-1515-1515-1515-151515151511', 'zbx-proxy-mow', '11111111-1111-1111-1111-111111111111', 'aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'prod-cluster-mow', '10.10.0.10', 4, 8, 'running', 'Прокси мониторинга инфраструктуры.'),
    ('15151515-1515-1515-1515-151515151512', 'netbox-sync-spb', '22222222-2222-2222-2222-222222222222', 'bbbbbbb1-bbbb-bbbb-bbbb-bbbbbbbbbbb1', 'office-cluster-spb', '10.30.0.20', 2, 4, 'running', 'Сервис синхронизации инвентаря.'),
    ('15151515-1515-1515-1515-151515151513', 'vpn-collector-ekb', '33333333-3333-3333-3333-333333333333', 'ccccccc1-cccc-cccc-cccc-ccccccccccc1', 'edge-cluster-ekb', '10.40.0.30', 2, 4, 'stopped', 'Коллектор телеметрии VPN-сегмента.')
ON CONFLICT DO NOTHING;

DO $$
DECLARE
    region_ids UUID[];
    datacenter_ids UUID[];
    rack_ids UUID[];
    device_ids UUID[];
    prefix_ids UUID[];
    selected_region UUID;
    selected_datacenter UUID;
    selected_rack UUID;
    selected_device UUID;
    selected_interface UUID;
    selected_prefix UUID;
    selected_prefix_cidr TEXT;
    selected_category TEXT;
    selected_vpn_type TEXT;
    selected_vm_status TEXT;
    selected_dc_name TEXT;
    selected_region_name TEXT;
    selected_corp_vpn UUID;
    host_octet INTEGER;
    value_idx INTEGER;
    device_categories TEXT[] := ARRAY['Коммутатор', 'FW', 'Маршрутизатор', 'VPN-шлюз'];
    vpn_types TEXT[] := ARRAY['IPsec', 'WireGuard', 'GRE', 'OpenVPN', 'L2TP'];
    vm_statuses TEXT[] := ARRAY['running', 'stopped', 'suspended'];
BEGIN
    FOR value_idx IN 1..8 LOOP
        INSERT INTO ipam.regions (id, name, description)
        VALUES (
            ('70000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            FORMAT('AUTO-REGION-%s', LPAD(value_idx::TEXT, 2, '0')),
            FORMAT('Автогенерация демо-данных: регион %s', value_idx)
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;

    SELECT ARRAY_AGG(id ORDER BY name) INTO region_ids FROM ipam.regions;
    IF ARRAY_LENGTH(region_ids, 1) IS NULL THEN
        RETURN;
    END IF;

    FOR value_idx IN 1..24 LOOP
        selected_region := region_ids[1 + FLOOR(random() * ARRAY_LENGTH(region_ids, 1))::INT];

        INSERT INTO ipam.datacenters (id, region_id, name, address, description)
        VALUES (
            ('71000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_region,
            FORMAT('AUTO-DC-%s', LPAD(value_idx::TEXT, 3, '0')),
            FORMAT('AUTO Street %s, Building %s', (value_idx * 3) % 90 + 1, (value_idx * 7) % 40 + 1),
            'Автогенерация демо-ЦОД'
        )
        ON CONFLICT (region_id, name) DO NOTHING;
    END LOOP;

    SELECT ARRAY_AGG(id ORDER BY name) INTO datacenter_ids FROM ipam.datacenters;

    FOR value_idx IN 1..48 LOOP
        selected_datacenter := datacenter_ids[1 + FLOOR(random() * ARRAY_LENGTH(datacenter_ids, 1))::INT];
        SELECT region_id, name INTO selected_region, selected_dc_name
        FROM ipam.datacenters
        WHERE id = selected_datacenter;

        INSERT INTO ipam.racks (id, region_id, datacenter_id, name, identifier, unit_count, description)
        VALUES (
            ('72000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_region,
            selected_datacenter,
            FORMAT('AUTO-RACK-%s', LPAD(value_idx::TEXT, 3, '0')),
            FORMAT('%s-AUTO-R%s', selected_dc_name, LPAD(value_idx::TEXT, 3, '0')),
            24 + (value_idx % 20),
            'Автогенерация демо-стойки'
        )
        ON CONFLICT (datacenter_id, identifier) DO NOTHING;
    END LOOP;

    SELECT ARRAY_AGG(id ORDER BY name) INTO rack_ids FROM ipam.racks;

    FOR value_idx IN 1..96 LOOP
        selected_rack := rack_ids[1 + FLOOR(random() * ARRAY_LENGTH(rack_ids, 1))::INT];

        SELECT r.region_id, r.datacenter_id INTO selected_region, selected_datacenter
        FROM ipam.racks r
        WHERE r.id = selected_rack;

        selected_category := device_categories[1 + FLOOR(random() * ARRAY_LENGTH(device_categories, 1))::INT];

        INSERT INTO ipam.devices (id, region_id, datacenter_id, rack_id, rack_unit_start, rack_unit_size, name, category, description)
        VALUES (
            ('73000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_region,
            selected_datacenter,
            selected_rack,
            1 + FLOOR(random() * 30)::INT,
            1 + FLOOR(random() * 3)::INT,
            FORMAT('auto-device-%s', LPAD(value_idx::TEXT, 4, '0')),
            selected_category,
            'Автогенерация демо-устройства'
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;

    SELECT ARRAY_AGG(id ORDER BY name) INTO device_ids FROM ipam.devices;

    FOR value_idx IN 1..192 LOOP
        selected_device := device_ids[1 + FLOOR(random() * ARRAY_LENGTH(device_ids, 1))::INT];

        INSERT INTO ipam.interfaces (id, device_id, name, interface_type, description)
        VALUES (
            ('74000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_device,
            FORMAT('if-auto-%s', LPAD(value_idx::TEXT, 4, '0')),
            CASE (value_idx % 5)
                WHEN 0 THEN 'uplink'
                WHEN 1 THEN 'lan'
                WHEN 2 THEN 'wan'
                WHEN 3 THEN 'trunk'
                ELSE 'vpn'
            END,
            'Автогенерация демо-интерфейса'
        )
        ON CONFLICT (device_id, name) DO NOTHING;
    END LOOP;

    FOR value_idx IN 1..160 LOOP
        SELECT i.id, i.device_id
        INTO selected_interface, selected_device
        FROM ipam.interfaces i
        LEFT JOIN ipam.cables c ON c.interface_id = i.id
        WHERE c.interface_id IS NULL
        ORDER BY random()
        LIMIT 1;

        EXIT WHEN selected_interface IS NULL;

        INSERT INTO ipam.cables (id, device_id, interface_id, name, cable_type, note)
        VALUES (
            ('75000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_device,
            selected_interface,
            FORMAT('AUTO-CBL-%s', LPAD(value_idx::TEXT, 4, '0')),
            CASE (value_idx % 3)
                WHEN 0 THEN 'Оптика'
                WHEN 1 THEN 'Медь'
                ELSE 'Виртуальный'
            END,
            'Автогенерация демо-кабеля'
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;

    FOR value_idx IN 1..80 LOOP
        selected_datacenter := datacenter_ids[1 + FLOOR(random() * ARRAY_LENGTH(datacenter_ids, 1))::INT];
        SELECT region_id INTO selected_region
        FROM ipam.datacenters
        WHERE id = selected_datacenter;

        INSERT INTO ipam.prefixes (id, cidr, region_id, datacenter_id, description)
        VALUES (
            ('76000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            FORMAT('172.%s.%s.0/24', (16 + (value_idx % 100)), (value_idx * 7) % 254),
            selected_region,
            selected_datacenter,
            'Автогенерация демо-префикса'
        )
        ON CONFLICT (cidr, datacenter_id) DO NOTHING;
    END LOOP;

    SELECT ARRAY_AGG(id ORDER BY cidr) INTO prefix_ids FROM ipam.prefixes;

    FOR value_idx IN 1..240 LOOP
        selected_prefix := prefix_ids[1 + FLOOR(random() * ARRAY_LENGTH(prefix_ids, 1))::INT];
        SELECT p.cidr INTO selected_prefix_cidr
        FROM ipam.prefixes p
        WHERE p.id = selected_prefix;

        host_octet := 10 + (value_idx % 200);

        INSERT INTO ipam.ip_addresses (id, prefix_id, address, dns_name, vrf, service, description)
        VALUES (
            ('77000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            selected_prefix,
            FORMAT(
                '%s.%s.%s.%s',
                SPLIT_PART(SPLIT_PART(selected_prefix_cidr, '/', 1), '.', 1),
                SPLIT_PART(SPLIT_PART(selected_prefix_cidr, '/', 1), '.', 2),
                SPLIT_PART(SPLIT_PART(selected_prefix_cidr, '/', 1), '.', 3),
                host_octet
            ),
            FORMAT('auto-host-%s', LPAD(value_idx::TEXT, 4, '0')),
            CASE (value_idx % 3)
                WHEN 0 THEN 'Global'
                WHEN 1 THEN 'Mgmt'
                ELSE 'Transit'
            END,
            CASE (value_idx % 4)
                WHEN 0 THEN 'Network'
                WHEN 1 THEN 'Monitoring'
                WHEN 2 THEN 'Security'
                ELSE 'Infra'
            END,
            'Автогенерация демо-IP'
        )
        ON CONFLICT (address, prefix_id) DO NOTHING;
    END LOOP;

    FOR value_idx IN 1..120 LOOP
        selected_datacenter := datacenter_ids[1 + FLOOR(random() * ARRAY_LENGTH(datacenter_ids, 1))::INT];
        SELECT region_id INTO selected_region
        FROM ipam.datacenters
        WHERE id = selected_datacenter;

        SELECT p.id INTO selected_prefix
        FROM ipam.prefixes p
        WHERE p.datacenter_id = selected_datacenter
        ORDER BY random()
        LIMIT 1;

        INSERT INTO ipam.vlans (id, vlan_number, name, region_id, datacenter_id, prefix_id, description)
        VALUES (
            ('78000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            500 + value_idx,
            FORMAT('AUTO-VLAN-%s', 500 + value_idx),
            selected_region,
            selected_datacenter,
            selected_prefix,
            'Автогенерация демо-VLAN'
        )
        ON CONFLICT (vlan_number, datacenter_id) DO NOTHING;
    END LOOP;

    FOR value_idx IN 1..48 LOOP
        selected_device := device_ids[1 + FLOOR(random() * ARRAY_LENGTH(device_ids, 1))::INT];
        SELECT d.datacenter_id INTO selected_datacenter
        FROM ipam.devices d
        WHERE d.id = selected_device;

        selected_vpn_type := vpn_types[1 + FLOOR(random() * ARRAY_LENGTH(vpn_types, 1))::INT];

        INSERT INTO ipam.vpn_tunnels (id, name, datacenter_id, device_id, vpn_type, description)
        VALUES (
            ('79000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            FORMAT('AUTO-TUNNEL-%s', LPAD(value_idx::TEXT, 3, '0')),
            selected_datacenter,
            selected_device,
            selected_vpn_type,
            'Автогенерация демо-туннеля'
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;

    FOR value_idx IN 1..12 LOOP
        INSERT INTO ipam.corporate_vpns (id, name, vpn_type, description)
        VALUES (
            ('7a000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            FORMAT('AUTO-CORP-VPN-%s', LPAD(value_idx::TEXT, 3, '0')),
            vpn_types[1 + FLOOR(random() * ARRAY_LENGTH(vpn_types, 1))::INT],
            'Автогенерация демо-корпоративного VPN'
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;

    FOR selected_corp_vpn IN
        SELECT id FROM ipam.corporate_vpns WHERE name LIKE 'AUTO-CORP-VPN-%'
    LOOP
        FOR value_idx IN 1..3 LOOP
            selected_device := device_ids[1 + FLOOR(random() * ARRAY_LENGTH(device_ids, 1))::INT];
            INSERT INTO ipam.corporate_vpn_devices (corporate_vpn_id, device_id)
            VALUES (selected_corp_vpn, selected_device)
            ON CONFLICT DO NOTHING;
        END LOOP;
    END LOOP;

    FOR value_idx IN 1..96 LOOP
        selected_datacenter := datacenter_ids[1 + FLOOR(random() * ARRAY_LENGTH(datacenter_ids, 1))::INT];
        SELECT d.region_id, r.name
        INTO selected_region, selected_region_name
        FROM ipam.datacenters d
        JOIN ipam.regions r ON r.id = d.region_id
        WHERE d.id = selected_datacenter;

        SELECT ip.address
        INTO selected_prefix_cidr
        FROM ipam.ip_addresses ip
        JOIN ipam.prefixes p ON p.id = ip.prefix_id
        WHERE p.datacenter_id = selected_datacenter
        ORDER BY random()
        LIMIT 1;

        selected_vm_status := vm_statuses[1 + FLOOR(random() * ARRAY_LENGTH(vm_statuses, 1))::INT];

        INSERT INTO ipam.virtual_machines (id, name, region_id, datacenter_id, cluster_name, primary_ip_address, cpu, memory_gb, status, description)
        VALUES (
            ('7b000000-0000-0000-0000-' || LPAD(value_idx::TEXT, 12, '0'))::UUID,
            FORMAT('auto-vm-%s', LPAD(value_idx::TEXT, 4, '0')),
            selected_region,
            selected_datacenter,
            FORMAT('cluster-%s', (value_idx % 12) + 1),
            selected_prefix_cidr,
            2 + (value_idx % 12),
            4 + (value_idx % 60),
            selected_vm_status,
            FORMAT('Автогенерация VM (%s)', selected_region_name)
        )
        ON CONFLICT (name) DO NOTHING;
    END LOOP;
END $$;

INSERT INTO ipam.change_journal (id, happened_at, user_login, user_full_name, action, resource, entity_id, entity_name)
VALUES
    ('16161616-1616-1616-1616-161616161611', NOW() - INTERVAL '2 hours', 'netadmin', 'Иван Орлов', 'added', 'regions', '11111111-1111-1111-1111-111111111111', 'Москва'),
    ('16161616-1616-1616-1616-161616161612', NOW() - INTERVAL '95 minutes', 'netadmin', 'Иван Орлов', 'updated', 'racks', '44444444-4444-4444-4444-444444444441', 'Стойка Core-01'),
    ('16161616-1616-1616-1616-161616161613', NOW() - INTERVAL '70 minutes', 'noc', 'Анна Смирнова', 'updated', 'devices', '55555555-5555-5555-5555-555555555552', 'fw-mow-1'),
    ('16161616-1616-1616-1616-161616161614', NOW() - INTERVAL '40 minutes', 'netadmin', 'Иван Орлов', 'added', 'ipAddresses', '99999999-9999-9999-9999-999999999995', '10.30.0.11'),
    ('16161616-1616-1616-1616-161616161615', NOW() - INTERVAL '10 minutes', 'netadmin', 'Иван Орлов', 'deleted', 'cables', NULL, 'AUTO-CBL-0154')
ON CONFLICT DO NOTHING;

