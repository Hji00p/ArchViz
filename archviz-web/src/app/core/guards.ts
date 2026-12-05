import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { Role } from './models';

/** Matches only for guests: the landing page at "/" (a signed-in user gets the app instead). */
export const guestOnly: CanMatchFn = () => !inject(AuthService).isSignedIn();

/** Lets signed-in users through; a guest goes to sign in and comes back afterwards. */
export const signedInGuard: CanActivateFn = (_, state) => {
  const auth = inject(AuthService);
  if (auth.isSignedIn()) {
    return true;
  }

  return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** Lets through users with one of the roles; the API still checks every request. */
export const roleGuard =
  (...roles: Role[]): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    return auth.hasRole(...roles) || inject(Router).createUrlTree([auth.homePath()]);
  };

/** Sends signed-in users away from the login and register pages. */
export const signedOutGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return !auth.isSignedIn() || inject(Router).createUrlTree([auth.homePath()]);
};
