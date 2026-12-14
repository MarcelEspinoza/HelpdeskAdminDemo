import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { UserRole } from '../models/auth.models';
import { authGuard, guestGuard, roleGuard } from './auth.guards';

@Component({ template: 'page' })
class StubPage {}

function signInAs(role: UserRole): void {
  localStorage.setItem(
    'helpdesk.session',
    JSON.stringify({
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      user: { id: 7, fullName: 'Test User', email: 'test@demo.local', role },
    }),
  );
}

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'login', component: StubPage, canActivate: [guestGuard] },
          { path: 'dashboard', component: StubPage, canActivate: [authGuard] },
          { path: 'tickets', component: StubPage, canActivate: [authGuard] },
          { path: 'users', component: StubPage, canActivate: [authGuard, roleGuard('Admin')] },
        ]),
      ],
    });
  });

  it('redirects anonymous users to the login page and remembers where they were going', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/tickets?status=Open');

    expect(TestBed.inject(Router).url).toBe('/login?returnUrl=%2Ftickets%3Fstatus%3DOpen');
  });

  it('lets signed-in users reach protected pages', async () => {
    signInAs('Agent');
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/tickets');

    expect(TestBed.inject(Router).url).toBe('/tickets');
  });

  it('keeps agents out of admin-only pages', async () => {
    signInAs('Agent');
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/users');

    expect(TestBed.inject(Router).url).toBe('/dashboard');
  });

  it('allows admins into admin-only pages', async () => {
    signInAs('Admin');
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/users');

    expect(TestBed.inject(Router).url).toBe('/users');
  });

  it('sends signed-in users away from the login page', async () => {
    signInAs('Agent');
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/login');

    expect(TestBed.inject(Router).url).toBe('/dashboard');
  });
});
