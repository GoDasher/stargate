import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { PersonApi } from '../person-api';

@Component({
  imports: [DatePipe],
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

  protected openPerson(name: string) {
    this.router.navigate(['/people', name]);
  }
}
