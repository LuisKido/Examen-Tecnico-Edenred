import { TicketPriority, TicketStatus } from '../core/models/ticket.models';

/** Etiquetas legibles en español para estados y prioridades. */
export const STATUS_LABELS: Record<TicketStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En progreso',
  Resolved: 'Resuelto',
  Closed: 'Cerrado'
};

export const PRIORITY_LABELS: Record<TicketPriority, string> = {
  Low: 'Baja',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Crítica'
};
