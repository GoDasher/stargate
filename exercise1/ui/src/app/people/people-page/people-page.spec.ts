import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { PeoplePage } from './people-page';
import { PeopleResponse } from '../person.model';

describe('PeoplePage', () => {
  let fixture: ComponentFixture<PeoplePage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  const people: PeopleResponse = {
    people: [
      {
        personId: 3,
        name: 'Sally Ride',
        currentRank: 'CPT',
        currentDutyTitle: 'Flight Engineer',
        careerStartDate: '1983-06-18T00:00:00',
        careerEndDate: null,
      },
      {
        personId: 4,
        name: 'Kenji Watanabe',
        currentRank: 'COL',
        currentDutyTitle: 'RETIRED',
        careerStartDate: '2005-03-01T00:00:00',
        careerEndDate: '2018-12-31T00:00:00',
      },
      {
        personId: 1,
        name: 'John Doe',
        currentRank: '',
        currentDutyTitle: '',
        careerStartDate: null,
        careerEndDate: null,
      },
    ],
    success: true,
    message: 'Successful',
    responseCode: 200,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PeoplePage],
      providers: [provideHttpClientTesting(), provideRouter(routes, withComponentInputBinding())],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  async function showPeople(response: PeopleResponse) {
    fixture = TestBed.createComponent(PeoplePage);
    page = fixture.nativeElement as HTMLElement;
    // Run change detection so the request is sent. whenStable() would wait for the
    // still-open request and time out.
    TestBed.tick();
    http.expectOne('/api/Person').flush(response);
    await fixture.whenStable();
  }

  function tableRows(): string[][] {
    return Array.from(page.querySelectorAll('table tr')).map((row) =>
      Array.from(row.querySelectorAll('th, td')).map((cell) => cell.textContent?.trim() ?? ''),
    );
  }

  function nameLink(name: string): HTMLAnchorElement | undefined {
    return Array.from(page.querySelectorAll<HTMLAnchorElement>('tbody a')).find(
      (link) => link.textContent?.trim() === name,
    );
  }

  it('is the landing page', async () => {
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/');

    // The page is lazy-loaded, so retry until its request has been sent.
    const request = await vi.waitFor(() => http.expectOne('/api/Person'));
    request.flush(people);
    await navigation;
    await harness.fixture.whenStable();

    const caption = (harness.routeNativeElement as HTMLElement).querySelector('table caption');
    expect(caption?.textContent?.trim()).toBe('People');
  });

  it('lists everyone with their current astronaut details', async () => {
    await showPeople(people);

    expect(tableRows()).toEqual([
      ['Name', 'Rank', 'Current duty', 'Career start', 'Career end'],
      ['Sally Ride', 'CPT', 'Flight Engineer', 'June 18, 1983', '—'],
      ['Kenji Watanabe', 'COL', 'RETIRED', 'March 1, 2005', 'December 31, 2018'],
      ['John Doe', '—', '—', '—', '—'],
    ]);
  });

  it("links each name to that person's astronaut duties page", async () => {
    await showPeople(people);

    expect(nameLink('Sally Ride')?.getAttribute('href')).toBe('/people/Sally%20Ride');
    expect(nameLink('John Doe')?.getAttribute('href')).toBe('/people/John%20Doe');
  });

  it('keeps a slash in a name inside the link', async () => {
    await showPeople({
      ...people,
      people: [{ ...people.people[0], name: 'Sally / Ride' }],
    });

    expect(nameLink('Sally / Ride')?.getAttribute('href')).toBe('/people/Sally%20%2F%20Ride');
  });

  it('uses column header cells so screen readers announce them', async () => {
    await showPeople(people);

    const headers = Array.from(page.querySelectorAll('thead th'));
    expect(headers).toHaveLength(5);
    expect(headers.every((header) => header.getAttribute('scope') === 'col')).toBe(true);
  });
});
