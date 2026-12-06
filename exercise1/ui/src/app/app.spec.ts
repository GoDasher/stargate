import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';

/** Stands in for the real pages, which would call the API. */
@Component({ template: '' })
class StubPage {}

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([
          { path: '', pathMatch: 'full', component: StubPage },
          { path: 'people/:name', component: StubPage },
          { path: 'logs', component: StubPage },
        ]),
      ],
    }).compileComponents();
  });

  it('shows the Stargate heading in the page header', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;

    expect(page.querySelector('header h1')?.textContent?.trim()).toBe('Stargate');
  });

  it('has a main landmark for the page content', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;

    expect(page.querySelector('main')).not.toBeNull();
  });

  describe('navigation', () => {
    async function showAppAt(url: string): Promise<HTMLElement> {
      const fixture = TestBed.createComponent(App);
      await TestBed.inject(Router).navigateByUrl(url);
      await fixture.whenStable();
      return fixture.nativeElement as HTMLElement;
    }

    function navLinks(page: HTMLElement): HTMLAnchorElement[] {
      return Array.from(page.querySelectorAll<HTMLAnchorElement>('header nav a'));
    }

    function currentLinks(page: HTMLElement): string[] {
      return navLinks(page)
        .filter((link) => link.getAttribute('aria-current') === 'page')
        .map((link) => link.textContent?.trim() ?? '');
    }

    it('has a labelled navigation with People and Logs links', async () => {
      const page = await showAppAt('/');

      expect(page.querySelector('header nav')?.getAttribute('aria-label')).toBe('Main');
      expect(navLinks(page).map((link) => link.textContent?.trim())).toEqual(['People', 'Logs']);
      expect(navLinks(page).map((link) => link.getAttribute('href'))).toEqual(['/', '/logs']);
    });

    it('marks People as the current page on the people page', async () => {
      const page = await showAppAt('/');

      expect(currentLinks(page)).toEqual(['People']);
    });

    it('marks Logs as the current page on the logs page', async () => {
      const page = await showAppAt('/logs');

      expect(currentLinks(page)).toEqual(['Logs']);
    });

    it("marks no link as the current page on a person's duties page", async () => {
      const page = await showAppAt('/people/Sally%20Ride');

      expect(currentLinks(page)).toEqual([]);
    });

    it('goes to the logs page when Logs is clicked', async () => {
      const page = await showAppAt('/');

      navLinks(page)[1].click();

      const router = TestBed.inject(Router);
      await vi.waitFor(() => expect(router.url).toBe('/logs'));
    });
  });

  describe('theme toggle', () => {
    beforeEach(() => {
      localStorage.clear();
      Object.defineProperty(window, 'matchMedia', {
        configurable: true,
        writable: true,
        value: (query: string) => ({ matches: false, media: query }),
      });
    });

    afterEach(() => {
      localStorage.clear();
      document.documentElement.style.colorScheme = '';
    });

    function themeButton(page: HTMLElement): HTMLButtonElement {
      return page.querySelector<HTMLButtonElement>('header button')!;
    }

    it('has a Dark mode toggle that is off while the light theme is on', async () => {
      const fixture = TestBed.createComponent(App);
      await fixture.whenStable();
      const button = themeButton(fixture.nativeElement);

      expect(button.textContent?.trim()).toBe('Dark mode');
      expect(button.getAttribute('aria-pressed')).toBe('false');
    });

    it('switches to dark mode when pressed', async () => {
      const fixture = TestBed.createComponent(App);
      await fixture.whenStable();

      themeButton(fixture.nativeElement).click();
      await fixture.whenStable();

      const button = themeButton(fixture.nativeElement);
      expect(document.documentElement.style.colorScheme).toBe('dark');
      // A toggle button keeps its label; aria-pressed says whether dark mode is on.
      expect(button.textContent?.trim()).toBe('Dark mode');
      expect(button.getAttribute('aria-pressed')).toBe('true');
    });
  });
});
