import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem(
      'helpdesk.session',
      JSON.stringify({
        accessToken: 'token-abc',
        expiresAt: new Date(Date.now() + 60_000).toISOString(),
        user: { id: 2, fullName: 'Jordan Lee', email: 'agent@demo.local', role: 'Agent' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('adds the bearer token to API requests', () => {
    http.get(`${environment.apiUrl}/tickets`).subscribe();

    const request = httpTesting.expectOne(`${environment.apiUrl}/tickets`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer token-abc');
    request.flush({});
  });

  it('never sends the token to other hosts', () => {
    http.get('https://example.com/data.json').subscribe();

    const request = httpTesting.expectOne('https://example.com/data.json');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('signs the user out and redirects to login when the API rejects the token', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get(`${environment.apiUrl}/dashboard`).subscribe({ error: () => undefined });
    httpTesting.expectOne(`${environment.apiUrl}/dashboard`).flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.objectContaining({ queryParams: expect.objectContaining({ expired: true }) }));
  });
});
