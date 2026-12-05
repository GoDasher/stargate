import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { apiErrorMessage } from '../../shared/api-error-message';
import { PersonApi } from '../person-api';

@Component({
  imports: [DatePipe, FormField],
  selector: 'app-people-page',
  styleUrl: './people-page.scss',
  templateUrl: './people-page.html',
})
export class PeoplePage {
  private readonly api = inject(PersonApi);
  private readonly router = inject(Router);

  protected readonly people = rxResource({
    stream: () => this.api.getPeople(),
  });

  private readonly filterModel = signal({ name: '', rank: '', dutyTitle: '' });
  protected readonly filters = form(this.filterModel);

  protected readonly allPeople = computed(() =>
    this.people.hasValue() ? this.people.value().people : [],
  );

  /** Each rank in the data once, sorted. People who were never astronauts have none. */
  protected readonly ranks = computed(() =>
    distinctSorted(this.allPeople().map((person) => person.currentRank)),
  );

  protected readonly dutyTitles = computed(() =>
    distinctSorted(this.allPeople().map((person) => person.currentDutyTitle)),
  );

  protected readonly filteredPeople = computed(() => {
    const { name, rank, dutyTitle } = this.filterModel();
    const nameText = name.trim().toLowerCase();
    return this.allPeople().filter(
      (person) =>
        person.name.toLowerCase().includes(nameText) &&
        (rank === '' || person.currentRank === rank) &&
        (dutyTitle === '' || person.currentDutyTitle === dutyTitle),
    );
  });

  protected readonly errorMessage = computed(() => {
    const error = this.people.error();
    return error ? apiErrorMessage(error) : '';
  });

  protected openPerson(name: string) {
    this.router.navigate(['/people', name]);
  }
}

function distinctSorted(values: string[]): string[] {
  return [...new Set(values.filter((value) => value !== ''))].sort();
}
