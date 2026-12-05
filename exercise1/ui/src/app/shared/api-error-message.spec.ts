import { HttpErrorResponse } from '@angular/common/http';
import { apiErrorMessage } from './api-error-message';

describe('apiErrorMessage', () => {
  it("uses the message from the API's response body", () => {
    const error = new HttpErrorResponse({
      status: 404,
      error: { success: false, message: 'Person not found', responseCode: 404 },
    });

    expect(apiErrorMessage(error)).toBe('Person not found');
  });

  it('says the API could not be reached when there was no response', () => {
    const error = new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') });

    expect(apiErrorMessage(error)).toBe("Couldn't reach the Stargate API.");
  });

  it.each([
    [502, 'Bad Gateway'],
    [503, 'Service Unavailable'],
    [504, 'Gateway Timeout'],
  ])('says the API could not be reached when a proxy answers %i for it', (status, statusText) => {
    // The dev server's proxy answers 502 with an empty text body when the API isn't running.
    const error = new HttpErrorResponse({ status, statusText, error: '' });

    expect(apiErrorMessage(error)).toBe("Couldn't reach the Stargate API.");
  });

  it('prefers the API message even for a gateway status', () => {
    const error = new HttpErrorResponse({
      status: 503,
      error: { success: false, message: 'Down for maintenance', responseCode: 503 },
    });

    expect(apiErrorMessage(error)).toBe('Down for maintenance');
  });

  it('falls back to a general message when the body has no message', () => {
    const error = new HttpErrorResponse({ status: 500, error: 'Internal Server Error' });

    expect(apiErrorMessage(error)).toBe('Something went wrong. Please try again.');
  });

  it('falls back to a general message for errors that are not HTTP errors', () => {
    expect(apiErrorMessage(new Error('boom'))).toBe('Something went wrong. Please try again.');
  });
});
