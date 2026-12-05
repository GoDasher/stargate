import { Component, computed, output, signal } from '@angular/core';
import { FormField, FormRoot, form, validate } from '@angular/forms/signals';

@Component({
  imports: [FormField, FormRoot],
  selector: 'app-astronaut-search',
  styleUrl: './astronaut-search.scss',
  templateUrl: './astronaut-search.html',
})
export class AstronautSearch {
  readonly search = output<string>();

  private readonly model = signal({ name: '' });

  protected readonly searchForm = form(
    this.model,
    (path) => {
      validate(path.name, ({ value }) =>
        value().trim() === '' ? { kind: 'required', message: 'Enter a name' } : undefined,
      );
    },
    {
      submission: {
        action: async () => {
          this.search.emit(this.model().name.trim());
        },
      },
    },
  );

  protected readonly showNameError = computed(
    () => this.searchForm.name().touched() && this.searchForm.name().invalid(),
  );
}
