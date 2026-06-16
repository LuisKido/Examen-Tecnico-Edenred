import { Injectable, signal } from '@angular/core';

export type NotificationKind = 'success' | 'error' | 'info';

export interface Notification {
  id: number;
  kind: NotificationKind;
  message: string;
}

/**
 * Notificaciones tipo toast basadas en signals. Evita usar alert() como
 * mecanismo principal de feedback (criterio UI/UX del examen).
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private seq = 0;
  readonly notifications = signal<Notification[]>([]);

  success(message: string) { this.push('success', message); }
  error(message: string) { this.push('error', message); }
  info(message: string) { this.push('info', message); }

  dismiss(id: number) {
    this.notifications.update(list => list.filter(n => n.id !== id));
  }

  private push(kind: NotificationKind, message: string) {
    const id = ++this.seq;
    this.notifications.update(list => [...list, { id, kind, message }]);
    setTimeout(() => this.dismiss(id), 5000);
  }
}
