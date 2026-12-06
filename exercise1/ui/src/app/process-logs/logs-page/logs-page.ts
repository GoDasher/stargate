import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { apiErrorMessage } from '../../shared/api-error-message';
import { ProcessLogApi } from '../process-log-api';

/** '' shows every level. */
type LevelFilter = '' | 'Information' | 'Warning' | 'Error';

@Component({
  imports: [DatePipe, FormField],
  selector: 'app-logs-page',
  styleUrl: './logs-page.scss',
  templateUrl: './logs-page.html',
})
export class LogsPage {
  private readonly api = inject(ProcessLogApi);

  private readonly filterModel = signal({ level: '' as LevelFilter });
  protected readonly filters = form(this.filterModel);
  protected readonly level = computed(() => this.filterModel().level);

  protected readonly logs = rxResource({
    params: () => this.level(),
    stream: ({ params: level }) => this.api.getProcessLogs(level),
  });

  protected readonly entries = computed(() =>
    (this.logs.hasValue() ? this.logs.value().processLogs : []).map((log) => ({
      ...log,
      source: className(log.sourceContext),
      properties: prettyJson(log.properties),
    })),
  );

  protected readonly errorMessage = computed(() => {
    const error = this.logs.error();
    return error ? apiErrorMessage(error) : '';
  });
}

/** The last part of a full class name: GlobalExceptionHandler for StargateAPI.ExceptionHandling.GlobalExceptionHandler. */
function className(sourceContext: string | null): string {
  return sourceContext?.split('.').pop() ?? '';
}

/** Indents a JSON object so it's readable; anything else is shown as it is. */
function prettyJson(json: string | null): string | null {
  if (json === null) {
    return null;
  }
  try {
    return JSON.stringify(JSON.parse(json), null, 2);
  } catch {
    return json;
  }
}
