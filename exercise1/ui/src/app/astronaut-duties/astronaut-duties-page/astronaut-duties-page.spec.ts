import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { AstronautDutiesPage } from './astronaut-duties-page';
import { AstronautDutiesResponse } from '../astronaut-duty.model';

describe('AstronautDutiesPage', () => {
  let fixture: ComponentFixture<AstronautDutiesPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  const sallyRide: AstronautDutiesResponse = {
    person: {
      personId: 3,
      name: 'Sally Ride',
      currentRank: 'CPT',
      currentDutyTitle: 'Flight Engineer',
      careerStartDate: '1983-06-18T00:00:00',
      careerEndDate: null,
    },
    astronautDuties: [],
    success: true,
    message: 'Successful',
    responseCode: 200,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AstronautDutiesPage],
      providers: [provideHttpClientTesting(), provideRouter(routes, withComponentInputBinding())],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  function showPerson(name: string) {
    fixture = TestBed.createComponent(AstronautDutiesPage);
    page = fixture.nativeElement as HTMLElement;
    fixture.componentRef.setInput('name', name);
    // Run change detection so the request is sent. whenStable() would wait for the
    // still-open request and time out.
    TestBed.tick();
  }

  async function respondWith(name: string, response: AstronautDutiesResponse) {
    http.expectOne(`/api/AstronautDuty/${encodeURIComponent(name)}`).flush(response);
    await fixture.whenStable();
  }

  function summaryText(): string {
    return Array.from(page.querySelectorAll('section dt, section dd, section p'))
      .map((element) => element.textContent?.trim())
      .join(' ');
  }

  it('shows the person named in the URL', async () => {
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/people/Sally%20Ride');

    // The page is lazy-loaded, so retry until its request has been sent.
    const request = await vi.waitFor(() => http.expectOne('/api/AstronautDuty/Sally%20Ride'));
    request.flush(sallyRide);
    await navigation;
    await harness.fixture.whenStable();

    const heading = (harness.routeNativeElement as HTMLElement).querySelector('h2');
    expect(heading?.textContent?.trim()).toBe('Sally Ride');
  });

  it('shows the person found by name', async () => {
    showPerson('Sally Ride');
    await respondWith('Sally Ride', sallyRide);

    expect(page.querySelector('section h2')?.textContent?.trim()).toBe('Sally Ride');
    expect(summaryText()).toContain('Rank CPT');
    expect(summaryText()).toContain('Current duty Flight Engineer');
    expect(summaryText()).toContain('Career start June 18, 1983');
    expect(summaryText()).not.toContain('Career end');
  });

  it('shows the career end date of a retired astronaut', async () => {
    const retired: AstronautDutiesResponse = {
      ...sallyRide,
      person: {
        ...sallyRide.person,
        currentDutyTitle: 'RETIRED',
        careerEndDate: '1987-08-14T00:00:00',
      },
    };

    showPerson('Sally Ride');
    await respondWith('Sally Ride', retired);

    expect(summaryText()).toContain('Career end August 14, 1987');
    expect(page.querySelector('section h2 + .badge')?.textContent?.trim()).toBe('Retired');
  });

  it('shows no Retired badge for an active astronaut', async () => {
    showPerson('Sally Ride');
    await respondWith('Sally Ride', sallyRide);

    expect(page.querySelector('.badge')).toBeNull();
  });

  it('says so when the person has never been an astronaut', async () => {
    const civilian: AstronautDutiesResponse = {
      ...sallyRide,
      person: {
        ...sallyRide.person,
        name: 'John Doe',
        currentRank: '',
        currentDutyTitle: '',
        careerStartDate: null,
      },
    };

    showPerson('John Doe');
    await respondWith('John Doe', civilian);

    expect(summaryText()).toContain('John Doe has never been an astronaut.');
    expect(summaryText()).not.toContain('Rank');
  });

  describe('loading and errors', () => {
    const url = '/api/AstronautDuty/Sally%20Ride';

    it('says it is loading while the request is running', async () => {
      showPerson('Sally Ride');

      expect(page.querySelector('[role="status"]')?.textContent?.trim()).toBe(
        'Loading Sally Ride…',
      );

      await respondWith('Sally Ride', sallyRide);
      expect(page.querySelector('[role="status"]')).toBeNull();
    });

    it("shows the API's message for a name that doesn't exist", async () => {
      showPerson('Sally Ride');

      http
        .expectOne(url)
        .flush(
          { success: false, message: 'Person not found', responseCode: 404 },
          { status: 404, statusText: 'Not Found' },
        );
      await fixture.whenStable();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain('Person not found');
      expect(page.querySelector('section')).toBeNull();
    });

    it('says the API could not be reached when there is no response', async () => {
      showPerson('Sally Ride');

      http.expectOne(url).error(new ProgressEvent('error'));
      await fixture.whenStable();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(
        "Couldn't reach the Stargate API.",
      );
    });

    it('loads again when Try again is pressed', async () => {
      showPerson('Sally Ride');
      http.expectOne(url).error(new ProgressEvent('error'));
      await fixture.whenStable();

      page.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
      TestBed.tick();
      await respondWith('Sally Ride', sallyRide);

      expect(page.querySelector('[role="alert"]')).toBeNull();
      expect(page.querySelector('section h2')?.textContent?.trim()).toBe('Sally Ride');
    });

    it('always has a link back to the people table', async () => {
      showPerson('Sally Ride');
      http.expectOne(url).error(new ProgressEvent('error'));
      await fixture.whenStable();

      const back = Array.from(page.querySelectorAll('a')).find(
        (link) => link.textContent?.trim() === 'Back to people',
      );
      expect(back?.getAttribute('href')).toBe('/');
    });
  });

  describe('duty history', () => {
    const withDuties: AstronautDutiesResponse = {
      ...sallyRide,
      astronautDuties: [
        {
          id: 7,
          personId: 3,
          rank: 'CPT',
          dutyTitle: 'Flight Engineer',
          dutyStartDate: '1984-10-05T00:00:00',
          dutyEndDate: null,
        },
        {
          id: 4,
          personId: 3,
          rank: '1LT',
          dutyTitle: 'Mission Specialist',
          dutyStartDate: '1983-06-18T00:00:00',
          dutyEndDate: '1984-10-04T00:00:00',
        },
      ],
    };

    function historyRows(): string[][] {
      return Array.from(page.querySelectorAll('table tr')).map((row) =>
        Array.from(row.querySelectorAll('th, td')).map((cell) => cell.textContent?.trim() ?? ''),
      );
    }

    it('lists every duty, newest first, under column headings', async () => {
      showPerson('Sally Ride');
      await respondWith('Sally Ride', withDuties);

      expect(page.querySelector('table caption')?.textContent?.trim()).toBe('Duty history');
      expect(historyRows()).toEqual([
        ['Rank', 'Duty title', 'Start date', 'End date'],
        ['CPT', 'Flight Engineer', 'October 5, 1984', 'Current'],
        ['1LT', 'Mission Specialist', 'June 18, 1983', 'October 4, 1984'],
      ]);
    });

    it('uses column header cells so screen readers announce them', async () => {
      showPerson('Sally Ride');
      await respondWith('Sally Ride', withDuties);

      const headers = Array.from(page.querySelectorAll('thead th'));
      expect(headers).toHaveLength(4);
      expect(headers.every((header) => header.getAttribute('scope') === 'col')).toBe(true);
    });

    it('shows no table when the person has no duties', async () => {
      showPerson('Sally Ride');
      await respondWith('Sally Ride', sallyRide);

      expect(page.querySelector('table')).toBeNull();
    });
  });

  it('loads the new person when the name changes', async () => {
    showPerson('Sally Ride');
    await respondWith('Sally Ride', sallyRide);

    fixture.componentRef.setInput('name', 'John Doe');
    TestBed.tick();
    await respondWith('John Doe', {
      ...sallyRide,
      person: { ...sallyRide.person, name: 'John Doe' },
    });

    expect(page.querySelector('section h2')?.textContent?.trim()).toBe('John Doe');
  });
});
