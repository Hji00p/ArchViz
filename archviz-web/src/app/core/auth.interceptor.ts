import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService, renewAndRetry } from './auth.service';

/** Auth endpoints that must not carry a token or trigger a refresh. */
const PUBLIC_AUTH = [
  '/api/auth/login',
  '/api/auth/register',
  '/api/auth/refresh',
  '/api/auth/logout',
  '/api/auth/forgot-password',
  '/api/auth/reset-password',
  '/api/auth/confirm-email',
];

/**
 * Adds the access token to API calls. On 401 it renews the token once and repeats the request;
 * if the renewal fails, the session has ended and the user goes back to the login page.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);

  if (
    !request.url.startsWith('/api/') ||
    PUBLIC_AUTH.some((path) => request.url.startsWith(path))
  ) {
    return next(request);
  }

  const withToken = (req: HttpRequest<unknown>, token: string | null) =>
    token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(withToken(request, auth.accessToken)).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || !auth.accessToken) {
        return throwError(() => error);
      }

      return renewAndRetry(
        auth,
        (token) => next(withToken(request, token)),
        () => {
          auth.expire();
          return throwError(() => error);
        },
      );
    }),
  );
};
