import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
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
