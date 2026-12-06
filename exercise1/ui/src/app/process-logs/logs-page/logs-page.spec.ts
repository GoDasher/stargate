import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { LogsPage } from './logs-page';
import { ProcessLogsResponse } from '../process-log.model';

describe('LogsPage', () => {
  let fixture: ComponentFixture<LogsPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  const logs: ProcessLogsResponse = {
    processLogs: [
      {
        id: 3,
        timestamp: '2026-12-06T12:00:03Z',
        level: 'Error',
        sourceContext: 'StargateAPI.ExceptionHandling.GlobalExceptionHandler',
        message: 'Unhandled exception while processing GET /Person',
        exception: 'System.InvalidOperationException: Database is locked',
        properties: '{"Method":"GET","Path":"/Person"}',
      },
      {
        id: 2,
        timestamp: '2026-12-06T12:00:02Z',
        level: 'Warning',
        sourceContext: 'StargateAPI.ExceptionHandling.GlobalExceptionHandler',
        message: 'Rejected GET /Person/Nobody with 404: Person not found',
        exception: null,
        properties: null,
      },
      {
        id: 1,
        timestamp: '2026-12-06T12:00:01Z',
        level: 'Information',
        sourceContext: null,
        message: 'Application started.',
        exception: null,
        properties: null,
      },
    ],
    success: true,
    message: 'Successful',
    responseCode: 200,
  };

  const warnings: ProcessLogsResponse = { ...logs, processLogs: [logs.processLogs[1]] };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LogsPage],
      providers: [provideHttpClientTesting(), provideRouter(routes)],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  /** Creates the page and sends its first request, without answering it. */
  function startLoading() {
    fixture = TestBed.createComponent(LogsPage);
    page = fixture.nativeElement as HTMLElement;
    // Run change detection so the request is sent. whenStable() would wait for the
    // still-open request and time out.
    TestBed.tick();
  }

  async function showLogs(response: ProcessLogsResponse) {
    startLoading();
    http.expectOne('/api/ProcessLog').flush(response);
    await fixture.whenStable();
  }

  function cellsOf(row: HTMLTableRowElement): HTMLElement[] {
    return Array.from(row.querySelectorAll<HTMLElement>('th, td'));
  }

  /** Each row's level, source and message: the columns that don't depend on the time zone. */
  function shownEntries(): string[][] {
    return Array.from(page.querySelectorAll<HTMLTableRowElement>('tbody tr')).map((row) =>
      cellsOf(row)
        .slice(1, 4)
        .map((cell) => cell.textContent?.trim() ?? ''),
    );
  }

  function rowWithMessage(message: string): HTMLTableRowElement {
    return Array.from(page.querySelectorAll<HTMLTableRowElement>('tbody tr')).find(
      (row) => row.cells[3].textContent?.trim() === message,
    )!;
  }

  function levelDropdown(): HTMLSelectElement {
    const label = Array.from(page.querySelectorAll('label')).find(
      (element) => element.textContent?.trim() === 'Level',
    );
    return page.querySelector<HTMLSelectElement>(`#${label?.htmlFor}`)!;
  }

  /** Chooses a level, which sends a new request; the caller answers it. */
  function chooseLevel(text: string) {
    const select = levelDropdown();
    const option = Array.from(select.options).find((o) => o.textContent?.trim() === text)!;
    select.value = option.value;
    select.dispatchEvent(new Event('input'));
    select.dispatchEvent(new Event('change'));
    TestBed.tick();
  }

  function button(text: string): HTMLButtonElement {
    return Array.from(page.querySelectorAll('button')).find(
      (element) => element.textContent?.trim() === text,
    )!;
  }

  it('is shown at /logs', async () => {
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/logs');

    // The page is lazy-loaded, so retry until its request has been sent.
    const request = await vi.waitFor(() => http.expectOne('/api/ProcessLog'));
    request.flush(logs);
    await navigation;
    await harness.fixture.whenStable();

    const caption = (harness.routeNativeElement as HTMLElement).querySelector('table caption');
    expect(caption?.textContent?.trim()).toBe('Logs, newest first');
  });

  it('lists the entries newest first with their level, source and message', async () => {
    await showLogs(logs);

    const headers = Array.from(page.querySelectorAll('thead th')).map((th) =>
      th.textContent?.trim(),
    );
    expect(headers).toEqual(['Time', 'Level', 'Source', 'Message', 'Details']);
    expect(shownEntries()).toEqual([
      ['Error', 'GlobalExceptionHandler', 'Unhandled exception while processing GET /Person'],
      [
        'Warning',
        'GlobalExceptionHandler',
        'Rejected GET /Person/Nobody with 404: Person not found',
      ],
      ['Information', '—', 'Application started.'],
    ]);
  });

  it('shows when each entry was logged', async () => {
    await showLogs(logs);

    const time = rowWithMessage('Application started.').cells[0];
    expect(time.textContent).toContain('Dec 6, 2026');
  });

  it("shows an entry's exception and structured values under Details", async () => {
    await showLogs(logs);

    const details = rowWithMessage(
      'Unhandled exception while processing GET /Person',
    ).querySelector('details')!;
    expect(details.querySelector('summary')?.textContent?.trim()).toBe('Details');
    expect(details.textContent).toContain('System.InvalidOperationException: Database is locked');
    expect(details.textContent).toContain('"Path": "/Person"');
  });

  it('shows no Details for an entry with nothing more to show', async () => {
    await showLogs(logs);

    const row = rowWithMessage('Application started.');
    expect(row.querySelector('details')).toBeNull();
    expect(row.cells[4].textContent?.trim()).toBe('—');
  });

  describe('level filter', () => {
    it('has a labelled Level dropdown with every level after an All option', async () => {
      await showLogs(logs);

      const options = Array.from(levelDropdown().options).map((o) => o.textContent?.trim());
      expect(options).toEqual(['All levels', 'Information', 'Warning', 'Error']);
    });

    it('asks the API for only the chosen level', async () => {
      await showLogs(logs);

      chooseLevel('Warning');
      http.expectOne('/api/ProcessLog?level=Warning').flush(warnings);
      await fixture.whenStable();

      expect(shownEntries()).toEqual([
        [
          'Warning',
          'GlobalExceptionHandler',
          'Rejected GET /Person/Nobody with 404: Person not found',
        ],
      ]);
    });

    it('says when there are no entries at the chosen level', async () => {
      await showLogs(logs);

      chooseLevel('Error');
      http.expectOne('/api/ProcessLog?level=Error').flush({ ...logs, processLogs: [] });
      await fixture.whenStable();

      expect(page.textContent).toContain('No Error entries.');
      expect(page.querySelector('table')).toBeNull();
    });
  });

  it('loads the newest entries again when Refresh is pressed', async () => {
    await showLogs(warnings);

    button('Refresh').click();
    TestBed.tick();
    http.expectOne('/api/ProcessLog').flush(logs);
    await fixture.whenStable();

    expect(shownEntries().length).toBe(3);
  });

  describe('loading and errors', () => {
    it('says it is loading while the request is running', async () => {
      startLoading();

      expect(page.querySelector('[role="status"]')?.textContent?.trim()).toBe('Loading logs…');

      http.expectOne('/api/ProcessLog').flush(logs);
      await fixture.whenStable();
      expect(page.querySelector('[role="status"]')).toBeNull();
    });

    it("shows the API's error message and loads again when Try again is pressed", async () => {
      startLoading();
      http
        .expectOne('/api/ProcessLog')
        .flush(
          { success: false, message: 'An unexpected error occurred', responseCode: 500 },
          { status: 500, statusText: 'Internal Server Error' },
        );
      await fixture.whenStable();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(
        'An unexpected error occurred',
      );

      button('Try again').click();
      TestBed.tick();
      http.expectOne('/api/ProcessLog').flush(logs);
      await fixture.whenStable();

      expect(page.querySelector('[role="alert"]')).toBeNull();
      expect(shownEntries().length).toBe(3);
    });

    it('says there are no entries yet when the log is empty', async () => {
      await showLogs({ ...logs, processLogs: [] });

      expect(page.textContent).toContain('No log entries yet.');
      expect(page.querySelector('table')).toBeNull();
    });
  });
});
