import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { AstronautDutyApi } from './astronaut-duty-api';
import { AstronautDutiesResponse } from './astronaut-duty.model';

describe('AstronautDutyApi', () => {
  let api: AstronautDutyApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClientTesting()],
    });
    api = TestBed.inject(AstronautDutyApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('gets the duty history of a person by name', async () => {
    const response: AstronautDutiesResponse = {
      person: {
        personId: 3,
        name: 'Sally Ride',
        currentRank: 'CPT',
        currentDutyTitle: 'Flight Engineer',
        careerStartDate: '1983-06-18T00:00:00',
        careerEndDate: null,
      },
      astronautDuties: [
        {
          id: 2,
          personId: 3,
          rank: 'CPT',
          dutyTitle: 'Flight Engineer',
          dutyStartDate: '1984-10-05T00:00:00',
          dutyEndDate: null,
        },
      ],
      success: true,
      message: 'Successful',
      responseCode: 200,
    };

    const result = firstValueFrom(api.getDutiesByName('Sally Ride'));

    const request = http.expectOne('/api/AstronautDuty/Sally%20Ride');
    expect(request.request.method).toBe('GET');
    request.flush(response);
    expect(await result).toEqual(response);
  });

  it('encodes characters in the name that are not safe in a URL', () => {
    api.getDutiesByName("Miles O'Brien / Jr.").subscribe();

    http.expectOne("/api/AstronautDuty/Miles%20O'Brien%20%2F%20Jr.");
  });
});
