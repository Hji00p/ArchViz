import { HttpErrorResponse } from '@angular/common/http';

/**
 * Turns an API error into one readable sentence. The API answers with Problem Details:
 * "detail" for business errors and "errors" for validation of the request body.
 */
export function errorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }

  if (error.status === 0) {
    return 'The server is not reachable. Check that the API is running.';
  }

  const body = error.error as {
    detail?: string;
    title?: string;
    errors?: Record<string, string[]>;
  } | null;
  if (body?.errors) {
    return Object.values(body.errors).flat().join(' ');
  }

  if (body?.detail) {
    return body.detail;
  }

  switch (error.status) {
    case 401:
      return 'Please sign in again.';
    case 403:
      return 'You do not have access to this action.';
    case 404:
      return 'Not found, or you do not have access to it.';
    case 409:
      return 'This action is not possible in the current state.';
    default:
      return body?.title ?? `Request failed (${error.status}).`;
  }
}

/** Some reads answer 404 when there is simply nothing yet (no assessment, no plan); that becomes null. */
export function notFoundAsNull(error: unknown): null {
  if (error instanceof HttpErrorResponse && error.status === 404) return null;
  throw error;
}
