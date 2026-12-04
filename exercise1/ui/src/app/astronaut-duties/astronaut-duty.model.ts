/** A person and their current astronaut details. The details are empty for someone who has never been an astronaut. */
export interface AstronautPerson {
  personId: number;
  name: string;
  currentRank: string;
  currentDutyTitle: string;
  /** ISO date, or null if the person has never been an astronaut. */
  careerStartDate: string | null;
  /** ISO date, or null while the career is ongoing. */
  careerEndDate: string | null;
}

/** One duty in a person's history. */
export interface AstronautDuty {
  id: number;
  personId: number;
  rank: string;
  dutyTitle: string;
  /** ISO date. */
  dutyStartDate: string;
  /** ISO date, or null for the current duty. */
  dutyEndDate: string | null;
}

/** Response of GET /AstronautDuty/{name}: the person and their duties, newest first. */
export interface AstronautDutiesResponse {
  person: AstronautPerson;
  astronautDuties: AstronautDuty[];
  success: boolean;
  message: string;
  responseCode: number;
}
