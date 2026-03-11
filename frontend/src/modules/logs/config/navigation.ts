export type MonitoringMenuKey = "devices" | "map" | "settings";

export interface MonitoringMenuItem {
  key: MonitoringMenuKey;
  label: string;
  routeName: "logsDevices" | "logsMap" | "logsSettings";
}

export interface MonitoringMenuGroup {
  key: string;
  label: string;
  items: MonitoringMenuItem[];
}

export const monitoringMenuGroups: MonitoringMenuGroup[] = [
  {
    key: "monitoring",
    label: "Мониторинг",
    items: [
      { key: "devices", label: "Устройства", routeName: "logsDevices" },
      { key: "map", label: "Карта", routeName: "logsMap" },
      { key: "settings", label: "Настройка мониторинга", routeName: "logsSettings" }
    ]
  }
];
