import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TicketsService } from '../../../core/services/tickets.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ALLOWED_TRANSITIONS, TicketDetail, TicketStatus } from '../../../core/models/ticket.models';
import { Badge } from '../../../shared/components/badge/badge';
import { Spinner } from '../../../shared/components/spinner/spinner';
import { STATUS_LABELS } from '../../../shared/labels';

@Component({
  selector: 'app-ticket-detail',
  imports: [ReactiveFormsModule, RouterLink, DatePipe, Badge, Spinner],
  templateUrl: './ticket-detail.html',
  styleUrl: './ticket-detail.scss'
})
export class TicketDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ticketsService = inject(TicketsService);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(FormBuilder);

  readonly statusLabels = STATUS_LABELS;

  readonly ticket = signal<TicketDetail | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly changingStatus = signal(false);
  readonly addingComment = signal(false);

  private ticketId = '';

  /** Próximos estados válidos según la máquina de estados del dominio. */
  readonly nextStatuses = computed<TicketStatus[]>(() => {
    const current = this.ticket()?.status;
    return current ? ALLOWED_TRANSITIONS[current] : [];
  });

  readonly commentForm = this.fb.nonNullable.group({
    text: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(1000)]]
  });

  get text() { return this.commentForm.controls.text; }

  ngOnInit(): void {
    this.ticketId = this.route.snapshot.paramMap.get('id') ?? '';
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.ticketsService.getById(this.ticketId).subscribe({
      next: ticket => { this.ticket.set(ticket); this.loading.set(false); },
      error: err => {
        this.error.set(err.status === 404 ? 'El ticket no existe o fue eliminado.' : 'No se pudo cargar el ticket.');
        this.loading.set(false);
      }
    });
  }

  changeStatus(status: TicketStatus): void {
    this.changingStatus.set(true);
    this.ticketsService.changeStatus(this.ticketId, { status }).subscribe({
      next: ticket => {
        this.ticket.set(ticket);
        this.changingStatus.set(false);
        this.notifications.success(`Estado cambiado a "${this.statusLabels[status]}".`);
      },
      error: () => this.changingStatus.set(false)
    });
  }

  addComment(): void {
    if (this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }
    this.addingComment.set(true);
    this.ticketsService.addComment(this.ticketId, this.commentForm.getRawValue()).subscribe({
      next: comment => {
        // Optimista local: agregamos el comentario sin recargar todo.
        const current = this.ticket();
        if (current) this.ticket.set({ ...current, comments: [...current.comments, comment] });
        this.commentForm.reset({ text: '' });
        this.addingComment.set(false);
        this.notifications.success('Comentario agregado.');
      },
      error: () => this.addingComment.set(false)
    });
  }
}
