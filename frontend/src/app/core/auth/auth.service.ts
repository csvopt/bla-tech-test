import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import {
  AccessToken,
  AuthSession,
  LoginRequest,
  RegisterRequest,
  UserResponse,
} from './auth.models';

const SESSION_KEY = 'task-manager-session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessionState = signal<AuthSession | null>(this.readSession());
  readonly session = this.sessionState.asReadonly();
  readonly isAuthenticated = computed(() => {
    const session = this.sessionState();
    return session !== null && new Date(session.expiresAtUtc).getTime() > Date.now();
  });

  register(request: RegisterRequest): Observable<UserResponse> {
    return this.http.post<UserResponse>('/api/auth/register', request);
  }
  login(request: LoginRequest): Observable<AccessToken> {
    return this.http
      .post<AccessToken>('/api/auth/login', request)
      .pipe(tap((session) => this.storeSession(session)));
  }
  logout(): void {
    localStorage.removeItem(SESSION_KEY);
    this.sessionState.set(null);
  }
  token(): string | null {
    if (!this.isAuthenticated()) {
      this.logout();
      return null;
    }
    return this.sessionState()?.token ?? null;
  }
  private storeSession(session: AuthSession): void {
    localStorage.setItem(SESSION_KEY, JSON.stringify(session));
    this.sessionState.set(session);
  }
  private readSession(): AuthSession | null {
    const value = localStorage.getItem(SESSION_KEY);
    if (!value) return null;
    try {
      return JSON.parse(value) as AuthSession;
    } catch {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
  }
}
