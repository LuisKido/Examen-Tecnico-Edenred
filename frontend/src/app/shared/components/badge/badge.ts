import { Component, computed, input } from '@angular/core';
import { TicketPriority, TicketStatus } from '../../../core/models/ticket.models';
import { PRIORITY_LABELS, STATUS_LABELS } from '../../labels';

/** Badge de color para estado o prioridad de un ticket. */
@Component({
  selector: 'app-badge',
  template: `<span class="badge" [class]="cssClass()">{{ label() }}</span>`,
  styleUrl: './badge.scss'
})
export class Badge {
  readonly kind = input.required<'status' | 'priority'>();
  readonly value = input.required<TicketStatus | TicketPriority>();

  readonly label = computed(() =>
    this.kind() === 'status'
      ? STATUS_LABELS[this.value() as TicketStatus]
      : PRIORITY_LABELS[this.value() as TicketPriority]);

  readonly cssClass = computed(() => `badge--${this.kind()}-${this.value().toLowerCase()}`);
}
