import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ProcessLogsResponse } from './process-log.model';

@Service()
export class ProcessLogApi {
  private readonly http = inject(HttpClient);

  /** The newest log entries, at the given level or at every level when it's ''. */
  getProcessLogs(level: string): Observable<ProcessLogsResponse> {
    const params: Record<string, string> = level === '' ? {} : { level };
    return this.http.get<ProcessLogsResponse>('/api/ProcessLog', { params });
  }
}
