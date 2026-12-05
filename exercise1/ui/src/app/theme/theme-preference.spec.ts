import { TestBed } from '@angular/core/testing';
import { ThemePreference } from './theme-preference';

describe('ThemePreference', () => {
  const storageKey = 'stargate-theme';

  function osPrefersDark(dark: boolean) {
    Object.defineProperty(window, 'matchMedia', {
      configurable: true,
      writable: true,
      value: (query: string) => ({
        matches: query === '(prefers-color-scheme: dark)' && dark,
        media: query,
      }),
    });
  }

  function create(): ThemePreference {
    return TestBed.inject(ThemePreference);
  }

  function rootColorScheme(): string {
    return document.documentElement.style.colorScheme;
  }

  beforeEach(() => {
    localStorage.clear();
    document.documentElement.style.colorScheme = '';
    osPrefersDark(false);
  });

  afterEach(() => {
    localStorage.clear();
    document.documentElement.style.colorScheme = '';
  });

  it('follows the operating system when nothing has been chosen', () => {
    osPrefersDark(true);

    const preference = create();

    expect(preference.theme()).toBe('dark');
    expect(rootColorScheme()).toBe('dark');
  });

  it('uses light when the operating system does not prefer dark', () => {
    const preference = create();

    expect(preference.theme()).toBe('light');
    expect(rootColorScheme()).toBe('light');
  });

  it('prefers a saved choice over the operating system', () => {
    osPrefersDark(true);
    localStorage.setItem(storageKey, 'light');

    expect(create().theme()).toBe('light');
  });

  it('ignores a saved value that is not a theme', () => {
    osPrefersDark(true);
    localStorage.setItem(storageKey, 'purple');

    expect(create().theme()).toBe('dark');
  });

  it('does not save anything until the user chooses', () => {
    create();

    expect(localStorage.getItem(storageKey)).toBeNull();
  });

  it('switches the theme, applies it and remembers it when toggled', () => {
    const preference = create();

    preference.toggle();

    expect(preference.theme()).toBe('dark');
    expect(rootColorScheme()).toBe('dark');
    expect(localStorage.getItem(storageKey)).toBe('dark');

    preference.toggle();

    expect(preference.theme()).toBe('light');
    expect(rootColorScheme()).toBe('light');
    expect(localStorage.getItem(storageKey)).toBe('light');
  });
});
