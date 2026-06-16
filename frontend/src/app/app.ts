import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { NotificationService } from './core/services/notification.service';
import { CurrentUserService } from './core/services/current-user.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App {
  protected readonly notifications = inject(NotificationService);
  protected readonly currentUser = inject(CurrentUserService);

  /** Usuarios de ejemplo para simular el header X-User (stub de auth). */
  protected readonly users = ['ana@corp.com', 'luis@corp.com', 'soporte@corp.com'];

  onUserChange(email: string): void {
    this.currentUser.setUser(email);
  }
}
