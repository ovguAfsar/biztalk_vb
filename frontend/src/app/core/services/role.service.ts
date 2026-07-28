import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export type AppRole = 'admin' | 'user';

export interface AppSession {
  username: string;
  displayName: string;
  role: AppRole;
}

const ROLE_STORAGE_KEY = 'mapping-studio-role';
const SESSION_STORAGE_KEY = 'mapping-studio-session';

@Injectable({
  providedIn: 'root'
})
export class RoleService {
  private readonly http = inject(HttpClient);
  private readonly selectedSession = signal<AppSession | null>(this.readStoredSession());

  readonly currentUser = this.selectedSession.asReadonly();
  readonly role = computed(() => this.selectedSession()?.role ?? null);
  readonly hasRole = computed(() => this.selectedSession() !== null);
  readonly isAdmin = computed(() => this.selectedSession()?.role === 'admin');
  readonly isUser = computed(() => this.selectedSession()?.role === 'user');

  login(username: string, password: string): Observable<AppSession> {
    return this.http.post<AppSession>('/api/auth/login', {
      username: username.trim(),
      password
    }).pipe(
      tap(session => {
        this.storeSession(session);
      })
    );
  }

  selectRole(role: AppRole): void {
    this.storeSession({
      username: role === 'admin' ? 'admin' : 'kullanici',
      displayName: role === 'admin' ? 'Admin Kullanıcı' : 'Normal Kullanıcı',
      role
    });
  }

  clearRole(): void {
    localStorage.removeItem(ROLE_STORAGE_KEY);
    localStorage.removeItem(SESSION_STORAGE_KEY);
    this.selectedSession.set(null);
  }

  private storeSession(session: AppSession): void {
    localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    localStorage.setItem(ROLE_STORAGE_KEY, session.role);
    this.selectedSession.set(session);
  }

  private readStoredSession(): AppSession | null {
    const storedSession = localStorage.getItem(SESSION_STORAGE_KEY);
    if (storedSession) {
      try {
        const parsedSession = JSON.parse(storedSession) as Partial<AppSession> | null;
        if (this.isValidSession(parsedSession)) {
          return parsedSession;
        }
      } catch {
        localStorage.removeItem(SESSION_STORAGE_KEY);
      }
    }

    const storedRole = localStorage.getItem(ROLE_STORAGE_KEY);
    if (storedRole === 'admin' || storedRole === 'user') {
      return {
        username: storedRole === 'admin' ? 'admin' : 'kullanici',
        displayName: storedRole === 'admin' ? 'Admin Kullanıcı' : 'Normal Kullanıcı',
        role: storedRole
      };
    }

    return null;
  }

  private isValidSession(session: Partial<AppSession> | null): session is AppSession {
    return session !== null
      && typeof session.username === 'string'
      && typeof session.displayName === 'string'
      && (session.role === 'admin' || session.role === 'user');
  }
}
