import { HttpClient } from '@angular/common/http';
import { Service, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AstronautDutiesResponse } from './astronaut-duty.model';

@Service()
export class AstronautDutyApi {
  private readonly http = inject(HttpClient);

  getDutiesByName(name: string): Observable<AstronautDutiesResponse> {
    return this.http.get<AstronautDutiesResponse>(`/api/AstronautDuty/${encodeURIComponent(name)}`);
  }
}
