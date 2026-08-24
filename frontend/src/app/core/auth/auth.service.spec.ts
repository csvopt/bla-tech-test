import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('stores a valid session after login and removes it on logout', () => {
    service.login({ email: 'user@example.com', password: 'Password1!' }).subscribe();
    http
      .expectOne('/api/auth/login')
      .flush({ token: 'jwt', expiresAtUtc: new Date(Date.now() + 60_000).toISOString() });
    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('jwt');
    service.logout();
    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('task-manager-session')).toBeNull();
  });
});
