import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TicketsService } from '../../../core/services/tickets.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PRIORITIES, TicketPriority } from '../../../core/models/ticket.models';
import { PRIORITY_LABELS } from '../../../shared/labels';

@Component({
  selector: 'app-ticket-create',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './ticket-create.html',
  styleUrl: './ticket-create.scss'
})
export class TicketCreate {
  private readonly fb = inject(FormBuilder);
  private readonly ticketsService = inject(TicketsService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly priorities = PRIORITIES;
  readonly priorityLabels = PRIORITY_LABELS;
  readonly submitting = signal(false);

  readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(120)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(2000)]],
    priority: ['Medium' as TicketPriority, [Validators.required]]
  });

  get title() { return this.form.controls.title; }
  get description() { return this.form.controls.description; }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.ticketsService.create(this.form.getRawValue()).subscribe({
      next: ticket => {
        this.notifications.success('Ticket creado correctamente.');
        this.router.navigate(['/tickets', ticket.id]);
      },
      error: () => this.submitting.set(false)
    });
  }
}
