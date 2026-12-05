import { HttpErrorResponse } from '@angular/common/http';

const unreachable = "Couldn't reach the Stargate API.";

/** Statuses a proxy or gateway in front of the API sends when the API itself didn't answer. */
const gatewayStatuses = [502, 503, 504];

/** Turns a failed API call into a message to show the user. */
export function apiErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return unreachable;
    }
    const body: unknown = error.error;
    if (typeof body === 'object' && body !== null && 'message' in body) {
      const message = body.message;
      if (typeof message === 'string' && message.trim() !== '') {
        return message;
      }
    }
    if (gatewayStatuses.includes(error.status)) {
      return unreachable;
    }
  }
  return 'Something went wrong. Please try again.';
}
