import { HttpErrorResponse } from '@angular/common/http';

/** Turns a failed API call into a message to show the user. */
export function apiErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return "Couldn't reach the Stargate API.";
    }
    const body: unknown = error.error;
    if (typeof body === 'object' && body !== null && 'message' in body) {
      const message = body.message;
      if (typeof message === 'string' && message.trim() !== '') {
        return message;
      }
    }
  }
  return 'Something went wrong. Please try again.';
}
