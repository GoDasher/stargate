import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormField, form } from '@angular/forms/signals';
import { Router } from '@angular/router';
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

  private readonly filterModel = signal({ name: '' });
  protected readonly filters = form(this.filterModel);

  protected readonly filteredPeople = computed(() => {
    const people = this.people.hasValue() ? this.people.value().people : [];
    const name = this.filterModel().name.trim().toLowerCase();
    return people.filter((person) => person.name.toLowerCase().includes(name));
  });

  protected openPerson(name: string) {
    this.router.navigate(['/people', name]);
  }
}
