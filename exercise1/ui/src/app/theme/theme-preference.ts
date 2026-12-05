import { DOCUMENT, Service, inject, signal } from '@angular/core';

export type Theme = 'light' | 'dark';

const storageKey = 'stargate-theme';

/**
 * The light or dark theme. It starts from the user's saved choice, or else the operating system
 * setting, and applies the theme through color-scheme, which the light-dark() colors follow.
 */
@Service()
export class ThemePreference {
  private readonly document = inject(DOCUMENT);
  private readonly storage = this.document.defaultView?.localStorage;

  readonly theme = signal<Theme>(this.savedTheme() ?? this.systemTheme());

  constructor() {
    this.apply();
  }

  toggle() {
    this.theme.update((theme) => (theme === 'dark' ? 'light' : 'dark'));
    this.storage?.setItem(storageKey, this.theme());
    this.apply();
  }

  private apply() {
    this.document.documentElement.style.colorScheme = this.theme();
  }

  private savedTheme(): Theme | undefined {
    const saved = this.storage?.getItem(storageKey);
    return saved === 'light' || saved === 'dark' ? saved : undefined;
  }

  private systemTheme(): Theme {
    const prefersDark = this.document.defaultView?.matchMedia?.('(prefers-color-scheme: dark)');
    return prefersDark?.matches ? 'dark' : 'light';
  }
}
