import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { ProcessLogApi } from './process-log-api';
import { ProcessLogsResponse } from './process-log.model';

describe('ProcessLogApi', () => {
  let api: ProcessLogApi;
  let http: HttpTestingController;

  const response: ProcessLogsResponse = {
    processLogs: [
      {
        id: 17,
        timestamp: '2026-12-06T19:52:02.4912842Z',
        level: 'Warning',
        sourceContext: 'StargateAPI.ExceptionHandling.GlobalExceptionHandler',
        message: 'Rejected GET /Person/Nobody with 404: Person not found',
        exception: null,
        properties: '{"StatusCode":404}',
      },
    ],
    success: true,
    message: 'Successful',
    responseCode: 200,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClientTesting()],
    });
    api = TestBed.inject(ProcessLogApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets the newest log entries at every level', async () => {
    const result = firstValueFrom(api.getProcessLogs(''));

    const request = http.expectOne('/api/ProcessLog');
    expect(request.request.method).toBe('GET');
    request.flush(response);
    expect(await result).toEqual(response);
  });

  it('asks for only the chosen level', async () => {
    const result = firstValueFrom(api.getProcessLogs('Warning'));

    http.expectOne('/api/ProcessLog?level=Warning').flush(response);
    expect(await result).toEqual(response);
  });
});
