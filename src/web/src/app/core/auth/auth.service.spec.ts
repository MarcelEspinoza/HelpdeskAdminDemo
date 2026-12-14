import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { CurrentUser, LoginResponse } from '../models/auth.models';
import { AuthService } from './auth.service';

const SESSION_STORAGE_KEY = 'helpdesk.session';
const ADMIN: CurrentUser = { id: 1, fullName: 'Alex Morgan', email: 'admin@demo.local', role: 'Admin' };

function loginResponse(expiresInMs: number): LoginResponse {
  return {
    accessToken: 'token-123',
    expiresAt: new Date(Date.now() + expiresInMs).toISOString(),
    user: ADMIN,
  };
}

function storeSession(expiresInMs: number): void {
  localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(loginResponse(expiresInMs)));
}

describe('AuthService', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  it('stores the session and exposes the user after a successful login', () => {
    const auth = TestBed.inject(AuthService);

    auth.login({ email: ADMIN.email, password: 'Demo123!' }).subscribe();
    const request = http.expectOne(`${environment.apiUrl}/auth/login`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: ADMIN.email, password: 'Demo123!' });
    request.flush(loginResponse(60_000));

    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.isAdmin()).toBe(true);
    expect(auth.accessToken()).toBe('token-123');
    expect(JSON.parse(localStorage.getItem(SESSION_STORAGE_KEY)!).user.email).toBe(ADMIN.email);
  });

  it('does not create a session when the login fails', () => {
    const auth = TestBed.inject(AuthService);

    auth.login({ email: ADMIN.email, password: 'wrong' }).subscribe({ error: () => undefined });
    http.expectOne(`${environment.apiUrl}/auth/login`).flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('restores a valid session saved by a previous visit', () => {
    storeSession(60_000);

    const auth = TestBed.inject(AuthService);

    expect(auth.currentUser()).toEqual(ADMIN);
    expect(auth.hasValidSession()).toBe(true);
  });

  it('ignores a stored session that has already expired', () => {
    storeSession(-1_000);

    const auth = TestBed.inject(AuthService);

    expect(auth.isAuthenticated()).toBe(false);
    expect(auth.accessToken()).toBeNull();
  });

  it('drops the session once the token expires while the app is open', () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    storeSession(5_000);
    const auth = TestBed.inject(AuthService);
    expect(auth.hasValidSession()).toBe(true);

    vi.advanceTimersByTime(10_000);

    expect(auth.hasValidSession()).toBe(false);
    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('clears the session on logout', () => {
    storeSession(60_000);
    const auth = TestBed.inject(AuthService);

    auth.logout();

    expect(auth.isAuthenticated()).toBe(false);
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });
});
