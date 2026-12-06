/** One entry of the API's ProcessLog table. */
export interface ProcessLog {
  id: number;
  /** ISO 8601 in UTC, e.g. 2026-12-06T19:52:02.4912842Z. */
  timestamp: string;
  level: string;
  /** The full name of the class that logged it, e.g. StargateAPI.Logging.RequestLoggingBehavior. */
  sourceContext: string | null;
  message: string;
  exception: string | null;
  /** The entry's structured values as a JSON object. */
  properties: string | null;
}

/** Response of GET /ProcessLog: the newest entries first. */
export interface ProcessLogsResponse {
  processLogs: ProcessLog[];
  success: boolean;
  message: string;
  responseCode: number;
}
