import { http } from "@/shared/api/http";

export interface LogEvent {
  id: string;
  timestamp: string;
  source: string;
  severity: string;
  message: string;
  tags: Record<string, string>;
}

const fallbackEvents: LogEvent[] = [];

export async function getRecentLogEvents(take = 80): Promise<LogEvent[]> {
  try {
    const { data } = await http.get<LogEvent[]>("/api/v1/logs/events", {
      params: { take }
    });

    if (Array.isArray(data) && data.length > 0) {
      return data;
    }

    return fallbackEvents;
  } catch {
    return fallbackEvents;
  }
}
