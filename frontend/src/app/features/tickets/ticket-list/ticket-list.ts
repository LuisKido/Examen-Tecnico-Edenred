import { Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DatePipe } from '@angular/common';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { TicketsService } from '../../../core/services/tickets.service';
import {
  PRIORITIES,
  STATUSES,
  TicketPriority,
  TicketStatus,
  TicketSummary
} from '../../../core/models/ticket.models';
import { Badge } from '../../../shared/components/badge/badge';
import { Spinner } from '../../../shared/components/spinner/spinner';
import { PRIORITY_LABELS, STATUS_LABELS } from '../../../shared/labels';

@Component({
  selector: 'app-ticket-list',
  imports: [ReactiveFormsModule, RouterLink, DatePipe, Badge, Spinner],
  templateUrl: './ticket-list.html',
  styleUrl: './ticket-list.scss'
})
export class TicketList implements OnInit {
  private readonly ticketsService = inject(TicketsService);

  readonly statuses = STATUSES;
  readonly priorities = PRIORITIES;
  readonly statusLabels = STATUS_LABELS;
  readonly priorityLabels = PRIORITY_LABELS;

  readonly search = new FormControl('', { nonNullable: true });
  readonly statusFilter = signal<TicketStatus | ''>('');
  readonly priorityFilter = signal<TicketPriority | ''>('');

  readonly tickets = signal<TicketSummary[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly page = signal(1);
  readonly pageSize = signal(10);
  readonly totalItems = signal(0);
  readonly totalPages = signal(0);

  // Orden: campo activo y dirección (true = descendente).
  readonly sortBy = signal('createdAt');
  readonly desc = signal(true);

  /** Alterna el orden por una columna: misma columna invierte dirección; otra resetea a desc. */
  sort(column: string): void {
    if (this.sortBy() === column) {
      this.desc.update(d => !d);
    } else {
      this.sortBy.set(column);
      this.desc.set(true);
    }
    this.load();
  }

  /** Indicador visual (▲/▼) para el encabezado de la columna activa. */
  sortIcon(column: string): string {
    if (this.sortBy() !== column) return '';
    return this.desc() ? '▼' : '▲';
  }

  /** Valor de aria-sort para accesibilidad. */
  ariaSort(column: string): 'ascending' | 'descending' | 'none' {
    if (this.sortBy() !== column) return 'none';
    return this.desc() ? 'descending' : 'ascending';
  }

  ngOnInit(): void {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged())
      .subscribe(() => { this.page.set(1); this.load(); });
    this.load();
  }

  onStatusChange(value: string): void {
    this.statusFilter.set(value as TicketStatus | '');
    this.page.set(1);
    this.load();
  }

  onPriorityChange(value: string): void {
    this.priorityFilter.set(value as TicketPriority | '');
    this.page.set(1);
    this.load();
  }

  clearFilters(): void {
    this.search.setValue('');
    this.statusFilter.set('');
    this.priorityFilter.set('');
    this.page.set(1);
    this.load();
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.ticketsService.list({
      status: this.statusFilter() || null,
      priority: this.priorityFilter() || null,
      q: this.search.value || null,
      page: this.page(),
      pageSize: this.pageSize(),
      sortBy: this.sortBy(),
      desc: this.desc()
    }).subscribe({
      next: result => {
        this.tickets.set(result.items);
        this.totalItems.set(result.totalItems);
        this.totalPages.set(result.totalPages);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('No se pudieron cargar los tickets.');
        this.loading.set(false);
      }
    });
  }
}
