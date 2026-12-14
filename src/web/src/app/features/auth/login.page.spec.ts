import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { LoginPage } from './login.page';

describe('LoginPage', () => {
  let fixture: ComponentFixture<LoginPage>;
  let httpTesting: HttpTestingController;
  let navigateByUrl: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    navigateByUrl = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
  });

  afterEach(() => httpTesting.verify());

  function element(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function type(selector: string, value: string): void {
    const input = element().querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    element().querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();
  }

  async function signIn(email: string, password: string): Promise<void> {
    type('input[formcontrolname="email"]', email);
    type('input[formcontrolname="password"]', password);
    await submit();
  }

  it('shows validation messages and does not call the API when the form is empty', async () => {
    await submit();

    expect(element().textContent).toContain('Email is required.');
    expect(element().textContent).toContain('Password is required.');
    httpTesting.expectNone(`${environment.apiUrl}/auth/login`);
  });

  it('rejects an invalid email address before calling the API', async () => {
    await signIn('not-an-email', 'Demo123!');

    expect(element().textContent).toContain('Enter a valid email address.');
    httpTesting.expectNone(`${environment.apiUrl}/auth/login`);
  });

  it('signs in and returns to the page the user originally requested', async () => {
    fixture.componentRef.setInput('returnUrl', '/tickets?status=Open');

    await signIn('agent@demo.local', 'Demo123!');
    httpTesting.expectOne(`${environment.apiUrl}/auth/login`).flush({
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      user: { id: 2, fullName: 'Jordan Lee', email: 'agent@demo.local', role: 'Agent' },
    });

    expect(navigateByUrl).toHaveBeenCalledWith('/tickets?status=Open');
  });

  it('ignores return URLs that point outside the application', async () => {
    fixture.componentRef.setInput('returnUrl', '//evil.example.com');

    await signIn('agent@demo.local', 'Demo123!');
    httpTesting.expectOne(`${environment.apiUrl}/auth/login`).flush({
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      user: { id: 2, fullName: 'Jordan Lee', email: 'agent@demo.local', role: 'Agent' },
    });

    expect(navigateByUrl).toHaveBeenCalledWith('/dashboard');
  });

  it('shows the error returned by the API when the credentials are wrong', async () => {
    await signIn('agent@demo.local', 'wrong-password');
    httpTesting
      .expectOne(`${environment.apiUrl}/auth/login`)
      .flush({ title: 'Unauthorized', detail: 'Invalid email or password.', status: 401 }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(element().querySelector('[role="alert"]')?.textContent).toContain('Invalid email or password.');
    expect(navigateByUrl).not.toHaveBeenCalled();
  });
});
