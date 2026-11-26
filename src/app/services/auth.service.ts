import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { BehaviorSubject, tap } from 'rxjs';

export interface AuthUser { email: string; }
interface Session { token: string; email: string; }

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly key = 'urbanmart-dotnet-session';
  private readonly userSubject = new BehaviorSubject<AuthUser | null>(this.readSession());
  readonly user$ = this.userSubject.asObservable();

  constructor(private readonly http: HttpClient) {}

  sendOtp(email: string) {
    return this.http.post<{ resendAfterSeconds: number }>('/api/auth/otp/send', { email });
  }

  verifyOtp(email: string, otp: string) {
    return this.http.post<Session>('/api/auth/otp/verify', { email, otp }).pipe(tap(session => {
      sessionStorage.setItem(this.key, JSON.stringify(session));
      this.userSubject.next({ email: session.email });
    }));
  }

  token(): string | null { return this.readSession()?.token ?? null; }
  isAuthenticated(): boolean { return this.token() !== null; }
  getCurrentUser(): AuthUser | null { return this.readSession(); }

  hasRole(role: string): boolean {
    const token = this.token();
    if (!token) return false;
    try {
      const claims = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      return Array.isArray(claims.role) ? claims.role.includes(role) : claims.role === role;
    } catch { return false; }
  }

  logout(): void {
    if (typeof sessionStorage !== 'undefined') sessionStorage.removeItem(this.key);
    this.userSubject.next(null);
  }

  private readSession(): Session | null {
    if (typeof sessionStorage === 'undefined') return null;
    try {
      const session: Session = JSON.parse(sessionStorage.getItem(this.key) ?? 'null');
      const payload = session.token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const { exp } = JSON.parse(atob(payload));
      return typeof exp === 'number' && exp * 1000 > Date.now() ? session : null;
    } catch { return null; }
  }
}
