import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  catchError,
  finalize,
  firstValueFrom,
  map,
  Observable,
  of,
  shareReplay,
  switchMap,
  tap,
} from 'rxjs';
import { AuthTokens, CurrentUser, Role } from './models';

const TOKENS_KEY = 'archviz.tokens';
const USER_KEY = 'archviz.user';

/**
 * Keeps the signed-in user and their tokens. The access token lives 10 minutes;
 * when the API answers 401, the interceptor asks this service for a new pair
 * using the refresh token. Tokens are kept in localStorage so a page reload keeps the session.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly tokens = signal<AuthTokens | null>(read<AuthTokens>(TOKENS_KEY));
  readonly user = signal<CurrentUser | null>(read<CurrentUser>(USER_KEY));

  readonly isSignedIn = computed(() => this.user() !== null && this.tokens() !== null);
  readonly roles = computed(() => this.user()?.roles ?? []);

  /** One refresh request at a time: parallel 401 responses wait for the same result. */
  private refreshInFlight: Observable<string | null> | null = null;

  get accessToken(): string | null {
    return this.tokens()?.accessToken ?? null;
  }

  hasRole(...roles: Role[]): boolean {
    return roles.some((role) => this.roles().includes(role));
  }

  async login(email: string, password: string): Promise<void> {
    const tokens = await firstValueFrom(
      this.http.post<AuthTokens>('/api/auth/login', { email, password }),
    );
    this.setTokens(tokens);
    await this.loadUser();
  }

  register(email: string, password: string): Promise<{ userId: string }> {
    return firstValueFrom(
      this.http.post<{ userId: string }>('/api/auth/register', { email, password }),
    );
  }

  forgotPassword(email: string): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/auth/forgot-password', { email }));
  }

  resetPassword(email: string, token: string, newPassword: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>('/api/auth/reset-password', { email, token, newPassword }),
    );
  }

  confirmEmail(userId: string, token: string): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/auth/confirm-email', { userId, token }));
  }

  /** Reloads roles from the API, for example after an admin changed them. */
  async loadUser(): Promise<void> {
    const user = await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me'));
    this.user.set(user);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  }

  /** Returns a new access token, or null when the session cannot be renewed. */
  refresh(): Observable<string | null> {
    const refreshToken = this.tokens()?.refreshToken;
    if (!refreshToken) {
      return of(null);
    }

    this.refreshInFlight ??= this.http.post<AuthTokens>('/api/auth/refresh', { refreshToken }).pipe(
      tap((tokens) => this.setTokens(tokens)),
      map((tokens) => tokens.accessToken),
      catchError(() => of(null)),
      finalize(() => (this.refreshInFlight = null)),
      shareReplay(1),
    );

    return this.refreshInFlight;
  }

  /** Access token for SignalR: renews it first when it is about to expire. */
  freshAccessToken(): Promise<string> {
    const tokens = this.tokens();
    if (!tokens) {
      return Promise.resolve('');
    }

    const expiresSoon = new Date(tokens.accessTokenExpiresAt).getTime() - Date.now() < 30_000;
    return expiresSoon
      ? firstValueFrom(this.refresh().pipe(map((token) => token ?? '')))
      : Promise.resolve(tokens.accessToken);
  }

  logout(): void {
    const refreshToken = this.tokens()?.refreshToken;
    if (refreshToken) {
      this.http
        .post('/api/auth/logout', { refreshToken })
        .pipe(catchError(() => of(null)))
        .subscribe();
    }

    this.clear();
    void this.router.navigate(['/login']);
  }

  /** Ends the local session without calling the API, when the refresh token no longer works. */
  expire(): void {
    this.clear();
    void this.router.navigate(['/login'], { queryParams: { expired: 1 } });
  }

  /** The start page of the user's main role. */
  homePath(): string {
    if (this.hasRole('Manager')) return '/manager/orders';
    if (this.hasRole('Visualizer')) return '/visualizer/scenes';
    if (this.hasRole('Admin')) return '/admin/users';
    return '/client/orders';
  }

  private setTokens(tokens: AuthTokens): void {
    this.tokens.set(tokens);
    localStorage.setItem(TOKENS_KEY, JSON.stringify(tokens));
  }

  private clear(): void {
    this.tokens.set(null);
    this.user.set(null);
    localStorage.removeItem(TOKENS_KEY);
    localStorage.removeItem(USER_KEY);
  }
}

function read<T>(key: string): T | null {
  try {
    const value = localStorage.getItem(key);
    return value ? (JSON.parse(value) as T) : null;
  } catch {
    return null;
  }
}

/** Used by the interceptor: retries a request once with a renewed token. */
export function renewAndRetry<T>(
  auth: AuthService,
  retry: (token: string) => Observable<T>,
  fail: () => Observable<T>,
) {
  return auth.refresh().pipe(switchMap((token) => (token ? retry(token) : fail())));
}
