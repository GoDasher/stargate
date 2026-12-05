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

  it('falls back to a general message when the body has no message', () => {
    const error = new HttpErrorResponse({ status: 502, error: 'Bad Gateway' });

    expect(apiErrorMessage(error)).toBe('Something went wrong. Please try again.');
  });

  it('falls back to a general message for errors that are not HTTP errors', () => {
    expect(apiErrorMessage(new Error('boom'))).toBe('Something went wrong. Please try again.');
  });
});
