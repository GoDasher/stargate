import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PeopleResponse } from './person.model';

@Service()
export class PersonApi {
  private readonly http = inject(HttpClient);

  getPeople(): Observable<PeopleResponse> {
    return this.http.get<PeopleResponse>('/api/Person');
  }
}
