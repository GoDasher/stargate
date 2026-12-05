import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../shared/api-error-message';
import { AstronautDutyApi } from '../astronaut-duty-api';

@Component({
  imports: [DatePipe, RouterLink],
  selector: 'app-astronaut-duties-page',
  styleUrl: './astronaut-duties-page.scss',
  templateUrl: './astronaut-duties-page.html',
})
export class AstronautDutiesPage {
  private readonly api = inject(AstronautDutyApi);

  /** The person's name, bound from the :name segment of the URL. */
  readonly name = input.required<string>();

  protected readonly duties = rxResource({
    params: () => this.name(),
    stream: ({ params: name }) => this.api.getDutiesByName(name),
  });

  protected readonly errorMessage = computed(() => {
    const error = this.duties.error();
    return error ? apiErrorMessage(error) : '';
  });
}
