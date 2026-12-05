import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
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

  function row(name: string): HTMLTableRowElement {
    return Array.from(page.querySelectorAll<HTMLTableRowElement>('tbody tr')).find(
      (tableRow) => tableRow.cells[0].textContent?.trim() === name,
    )!;
  }

  async function expectUrl(url: string) {
    const router = TestBed.inject(Router);
    await vi.waitFor(() => expect(router.url).toBe(url));
  }

  function nameSearch(): HTMLInputElement {
    const label = Array.from(page.querySelectorAll('label')).find(
      (element) => element.textContent?.trim() === 'Search by name',
    );
    return page.querySelector<HTMLInputElement>(`#${label?.htmlFor}`)!;
  }

  async function searchByName(text: string) {
    nameSearch().value = text;
    nameSearch().dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  function shownNames(): string[] {
    return Array.from(page.querySelectorAll<HTMLTableRowElement>('tbody tr')).map(
      (tableRow) => tableRow.cells[0].textContent?.trim() ?? '',
    );
  }

  function dropdown(labelText: string): HTMLSelectElement {
    const label = Array.from(page.querySelectorAll('label')).find(
      (element) => element.textContent?.trim() === labelText,
    );
    return page.querySelector<HTMLSelectElement>(`#${label?.htmlFor}`)!;
  }

  function optionsOf(select: HTMLSelectElement): string[] {
    return Array.from(select.options).map((option) => option.textContent?.trim() ?? '');
  }

  async function choose(select: HTMLSelectElement, text: string) {
    const option = Array.from(select.options).find((o) => o.textContent?.trim() === text)!;
    select.value = option.value;
    select.dispatchEvent(new Event('input'));
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  describe('rank and duty title filters', () => {
    const crew: PeopleResponse = {
      ...people,
      people: [
        ...people.people,
        {
          personId: 5,
          name: 'Maria Alvarez',
          currentRank: 'CPT',
          currentDutyTitle: 'Commander',
          careerStartDate: '2010-01-04T00:00:00',
          careerEndDate: null,
        },
      ],
    };

    it('has labelled rank and duty title dropdowns', async () => {
      await showPeople(crew);

      expect(dropdown('Rank')).not.toBeNull();
      expect(dropdown('Duty title')).not.toBeNull();
    });

    it('offers each rank and duty title in the data once, sorted, after an All option', async () => {
      await showPeople(crew);

      expect(optionsOf(dropdown('Rank'))).toEqual(['All ranks', 'COL', 'CPT']);
      expect(optionsOf(dropdown('Duty title'))).toEqual([
        'All duty titles',
        'Commander',
        'Flight Engineer',
        'RETIRED',
      ]);
    });

    it('shows only the people with the chosen rank', async () => {
      await showPeople(crew);

      await choose(dropdown('Rank'), 'CPT');

      expect(shownNames()).toEqual(['Sally Ride', 'Maria Alvarez']);
    });

    it('shows only the people with the chosen duty title', async () => {
      await showPeople(crew);

      await choose(dropdown('Duty title'), 'RETIRED');

      expect(shownNames()).toEqual(['Kenji Watanabe']);
    });

    it('applies the name, rank and duty title filters together', async () => {
      await showPeople(crew);

      await choose(dropdown('Rank'), 'CPT');
      await searchByName('maria');

      expect(shownNames()).toEqual(['Maria Alvarez']);

      await choose(dropdown('Duty title'), 'Flight Engineer');

      expect(shownNames()).toEqual([]);
      expect(page.textContent).toContain('No people match your filters.');
    });

    it('shows everyone again when All is chosen', async () => {
      await showPeople(crew);
      await choose(dropdown('Rank'), 'COL');

      await choose(dropdown('Rank'), 'All ranks');

      expect(shownNames()).toEqual(['Sally Ride', 'Kenji Watanabe', 'John Doe', 'Maria Alvarez']);
    });
  });

  describe('loading and errors', () => {
    function startLoading() {
      fixture = TestBed.createComponent(PeoplePage);
      page = fixture.nativeElement as HTMLElement;
      TestBed.tick();
    }

    async function settle() {
      await fixture.whenStable();
    }

    it('says it is loading while the request is running', async () => {
      startLoading();

      expect(page.querySelector('[role="status"]')?.textContent?.trim()).toBe('Loading people…');

      http.expectOne('/api/Person').flush(people);
      await settle();
      expect(page.querySelector('[role="status"]')).toBeNull();
    });

    it("shows the API's error message", async () => {
      startLoading();

      http
        .expectOne('/api/Person')
        .flush(
          { success: false, message: 'An unexpected error occurred', responseCode: 500 },
          { status: 500, statusText: 'Internal Server Error' },
        );
      await settle();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(
        'An unexpected error occurred',
      );
      expect(page.querySelector('table')).toBeNull();
    });

    it('says the API could not be reached when there is no response', async () => {
      startLoading();

      http.expectOne('/api/Person').error(new ProgressEvent('error'));
      await settle();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(
        "Couldn't reach the Stargate API.",
      );
    });

    it('says the API could not be reached when the dev proxy answers 502', async () => {
      startLoading();

      // What ng serve's proxy sends when the API isn't running.
      http.expectOne('/api/Person').flush('', { status: 502, statusText: 'Bad Gateway' });
      await settle();

      expect(page.querySelector('[role="alert"]')?.textContent).toContain(
        "Couldn't reach the Stargate API.",
      );
    });

    it('loads again when Try again is pressed', async () => {
      startLoading();
      http.expectOne('/api/Person').error(new ProgressEvent('error'));
      await settle();

      page.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
      TestBed.tick();
      http.expectOne('/api/Person').flush(people);
      await settle();

      expect(page.querySelector('[role="alert"]')).toBeNull();
      expect(shownNames()).toEqual(['Sally Ride', 'Kenji Watanabe', 'John Doe']);
    });

    it('says there are no people yet when the list is empty', async () => {
      await showPeople({ ...people, people: [] });

      expect(page.textContent).toContain('No people yet.');
      expect(page.textContent).not.toContain('No people match your filters.');
      expect(page.querySelector('table')).toBeNull();
    });
  });

  describe('astronaut filter', () => {
    it('has a labelled Show dropdown with all, astronaut and non-astronaut options', async () => {
      await showPeople(people);

      expect(optionsOf(dropdown('Show'))).toEqual(['All people', 'Astronauts', 'Non-astronauts']);
    });

    it('shows everyone by default', async () => {
      await showPeople(people);

      expect(shownNames()).toEqual(['Sally Ride', 'Kenji Watanabe', 'John Doe']);
    });

    it('shows only astronauts, including retired ones', async () => {
      await showPeople(people);

      await choose(dropdown('Show'), 'Astronauts');

      expect(shownNames()).toEqual(['Sally Ride', 'Kenji Watanabe']);
    });

    it('shows only people who have never been astronauts', async () => {
      await showPeople(people);

      await choose(dropdown('Show'), 'Non-astronauts');

      expect(shownNames()).toEqual(['John Doe']);
    });

    it('combines with the other filters', async () => {
      await showPeople(people);

      await choose(dropdown('Show'), 'Astronauts');
      await searchByName('doe');

      expect(shownNames()).toEqual([]);
      expect(page.textContent).toContain('No people match your filters.');
    });
  });

  describe('name search', () => {
    const doePeople: PeopleResponse = {
      ...people,
      people: [...people.people, { ...people.people[2], personId: 2, name: 'Jane Doe' }],
    };

    it('has a labelled search field', async () => {
      await showPeople(people);

      expect(nameSearch()).not.toBeNull();
    });

    it('shows only the people whose name contains the search text', async () => {
      await showPeople(doePeople);

      await searchByName('Doe');

      expect(shownNames()).toEqual(['John Doe', 'Jane Doe']);
    });

    it('ignores case and spaces around the search text', async () => {
      await showPeople(doePeople);

      await searchByName('  sally RIDE ');

      expect(shownNames()).toEqual(['Sally Ride']);
    });

    it('shows everyone again when the search is cleared', async () => {
      await showPeople(people);
      await searchByName('Sally');

      await searchByName('');

      expect(shownNames()).toEqual(['Sally Ride', 'Kenji Watanabe', 'John Doe']);
    });

    it('says so when nobody matches', async () => {
      await showPeople(people);

      await searchByName('Neil');

      expect(page.querySelector('table')).toBeNull();
      expect(page.textContent).toContain('No people match your filters.');
    });
  });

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

  it("opens a person's astronaut duties page when their row is clicked", async () => {
    await showPeople(people);

    row('Sally Ride').cells[2].click();

    await expectUrl('/people/Sally%20Ride');
  });

  it('keeps a slash in a name inside one URL segment', async () => {
    await showPeople({
      ...people,
      people: [{ ...people.people[0], name: 'Sally / Ride' }],
    });

    row('Sally / Ride').click();

    await expectUrl('/people/Sally%20%2F%20Ride');
  });

  it('lets keyboard users focus a row and open it with Enter', async () => {
    await showPeople(people);

    expect(row('John Doe').tabIndex).toBe(0);
    row('John Doe').dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    await expectUrl('/people/John%20Doe');
  });

  it('opens a row with Space without scrolling the page', async () => {
    await showPeople(people);

    const space = new KeyboardEvent('keydown', { key: ' ', cancelable: true });
    row('Kenji Watanabe').dispatchEvent(space);

    expect(space.defaultPrevented).toBe(true);
    await expectUrl('/people/Kenji%20Watanabe');
  });

  it('has no links in the table, because the rows open the person', async () => {
    await showPeople(people);

    expect(page.querySelectorAll('table a')).toHaveLength(0);
  });

  it('uses column header cells so screen readers announce them', async () => {
    await showPeople(people);

    const headers = Array.from(page.querySelectorAll('thead th'));
    expect(headers).toHaveLength(5);
    expect(headers.every((header) => header.getAttribute('scope') === 'col')).toBe(true);
  });
});
