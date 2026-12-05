import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { PersonApi } from './person-api';
import { PeopleResponse } from './person.model';

describe('PersonApi', () => {
  let api: PersonApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClientTesting()],
    });
    api = TestBed.inject(PersonApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets everyone with their current astronaut details', async () => {
    const response: PeopleResponse = {
      people: [
        {
          personId: 3,
          name: 'Sally Ride',
          currentRank: 'CPT',
          currentDutyTitle: 'Flight Engineer',
          careerStartDate: '1983-06-18T00:00:00',
          careerEndDate: null,
        },
        {
          personId: 1,
          name: 'John Doe',
          currentRank: '',
          currentDutyTitle: '',
          careerStartDate: null,
          careerEndDate: null,
        },
      ],
      success: true,
      message: 'Successful',
      responseCode: 200,
    };

    const result = firstValueFrom(api.getPeople());

    const request = http.expectOne('/api/Person');
    expect(request.request.method).toBe('GET');
    request.flush(response);
    expect(await result).toEqual(response);
  });
});
