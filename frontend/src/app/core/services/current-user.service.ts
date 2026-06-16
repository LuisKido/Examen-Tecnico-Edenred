import { Injectable, signal } from '@angular/core';

/**
 * Mantiene el identificador del usuario actual (email) que se envía en el
 * header X-User. Stub de autenticación alineado con el backend.
 */
@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private readonly storageKey = 'helpdesk.user';
  readonly userId = signal<string>(localStorage.getItem(this.storageKey) ?? 'ana@corp.com');

  setUser(email: string) {
    this.userId.set(email);
    localStorage.setItem(this.storageKey, email);
  }
}
