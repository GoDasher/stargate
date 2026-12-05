import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { apiErrorMessage } from '../../shared/api-error-message';
import { AstronautPerson } from '../../astronaut-duties/astronaut-duty.model';
import { PersonApi } from '../person-api';

/** '' shows everyone. */
type AstronautFilter = '' | 'astronauts' | 'non-astronauts';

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

  private readonly filterModel = signal({
    name: '',
    rank: '',
    dutyTitle: '',
    astronaut: '' as AstronautFilter,
  });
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
    const { name, rank, dutyTitle, astronaut } = this.filterModel();
    const nameText = name.trim().toLowerCase();
    return this.allPeople().filter(
      (person) =>
        person.name.toLowerCase().includes(nameText) &&
        (rank === '' || person.currentRank === rank) &&
        (dutyTitle === '' || person.currentDutyTitle === dutyTitle) &&
        matchesAstronautFilter(person, astronaut),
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

/** Anyone with a career start date is an astronaut, including retired astronauts. */
function matchesAstronautFilter(person: AstronautPerson, filter: AstronautFilter): boolean {
  const isAstronaut = person.careerStartDate !== null;
  switch (filter) {
    case 'astronauts':
      return isAstronaut;
    case 'non-astronauts':
      return !isAstronaut;
    default:
      return true;
  }
}
