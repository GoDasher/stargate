import { AstronautPerson } from '../astronaut-duties/astronaut-duty.model';

/** Response of GET /Person: every person with their current astronaut details. */
export interface PeopleResponse {
  people: AstronautPerson[];
  success: boolean;
  message: string;
  responseCode: number;
}
