export interface MonitoringMenuItem {
  key: "devices";
  label: string;
  routeName: "logsDevices";
}

export interface MonitoringMenuGroup {
  key: string;
  label: string;
  items: MonitoringMenuItem[];
}

export const monitoringMenuGroups: MonitoringMenuGroup[] = [
  {
    key: "monitoringDevices",
    label: "Мониторинг",
    items: [{ key: "devices", label: "Устройства", routeName: "logsDevices" }]
  }
];

export const monitoringStandaloneItems: MonitoringMenuItem[] = [];
