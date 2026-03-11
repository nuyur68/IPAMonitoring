import { http } from "@/shared/api/http";

export interface LogEvent {
  id: string;
  timestamp: string;
  source: string;
  severity: string;
  vendor: string;
  parser: string;
  eventCode: string;
  hostname: string | null;
  deviceIp: string | null;
  message: string;
  correlation: {
    deviceId: string | null;
    deviceName: string | null;
    regionName: string | null;
    datacenterName: string | null;
    rackName: string | null;
    ipAddress: string | null;
    prefix: string | null;
    confidence: number;
    strategy: string;
  };
  aiInsight: {
    category: string;
    summary: string;
    recommendedAction: string;
    confidence: number;
    model: string;
  };
  tags: Record<string, string>;
}

export interface MonitoringDeviceSummary {
  deviceId: string;
  deviceName: string;
  regionName: string;
  datacenterName: string;
  rackName: string | null;
  sourceIp: string | null;
  managementIp: string | null;
  status: string;
  isConnected: boolean;
  lastLogAt: string | null;
  lastSeverity: string | null;
  logTypes: string[];
}

export interface MonitoringDeviceDetails extends MonitoringDeviceSummary {
  category: string;
  description: string;
  interfaceCount: number;
  aiCategoryStats: Array<{
    category: string;
    count: number;
  }>;
}

const fallbackEvents: LogEvent[] = [];
const fallbackDevices: MonitoringDeviceSummary[] = [];

export async function getRecentLogEvents(take = 80, query?: string, deviceId?: string): Promise<LogEvent[]> {
  try {
    const { data } = await http.get<LogEvent[]>("/api/v1/logs/events", {
      params: { take, query, deviceId }
    });

    if (Array.isArray(data) && data.length > 0) {
      return data;
    }

    return fallbackEvents;
  } catch {
    return fallbackEvents;
  }
}

export async function getMonitoringDevices(filters?: {
  query?: string;
  region?: string;
  datacenter?: string;
  rack?: string;
}): Promise<MonitoringDeviceSummary[]> {
  try {
    const { data } = await http.get<MonitoringDeviceSummary[]>("/api/v1/logs/devices", {
      params: filters
    });

    return Array.isArray(data) ? data : fallbackDevices;
  } catch {
    return fallbackDevices;
  }
}

export async function getMonitoringDeviceDetails(deviceId: string): Promise<MonitoringDeviceDetails | null> {
  try {
    const { data } = await http.get<MonitoringDeviceDetails>(`/api/v1/logs/devices/${deviceId}`);
    return data ?? null;
  } catch {
    return null;
  }
}

export interface SubmitLogFeedbackPayload {
  eventId?: string | null;
  message: string;
  vendor: string;
  parser: string;
  correctedCategory: string;
  correctedSummary?: string | null;
  correctedDeviceId?: string | null;
  correctedDeviceName?: string | null;
}

export async function submitLogFeedback(payload: SubmitLogFeedbackPayload): Promise<boolean> {
  try {
    await http.post("/api/v1/logs/feedback", payload);
    return true;
  } catch {
    return false;
  }
}
