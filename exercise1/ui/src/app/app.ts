import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ThemePreference } from './theme/theme-preference';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly themePreference = inject(ThemePreference);

  protected readonly darkMode = computed(() => this.themePreference.theme() === 'dark');

  protected toggleTheme() {
    this.themePreference.toggle();
  }
}
