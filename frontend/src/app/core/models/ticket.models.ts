// Modelos compartidos por la feature de tickets. Espejan los DTOs del backend.

export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';

export const PRIORITIES: TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
export const STATUSES: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];

/** Transiciones permitidas (espejo de la máquina de estados del dominio). */
export const ALLOWED_TRANSITIONS: Record<TicketStatus, TicketStatus[]> = {
  Open: ['InProgress'],
  InProgress: ['Resolved', 'Open'],
  Resolved: ['Closed', 'InProgress'],
  Closed: ['Open']
};

export interface TicketSummary {
  id: string;
  title: string;
  priority: TicketPriority;
  status: TicketStatus;
  createdAt: string;
  updatedAt: string;
  createdBy: string;
  commentCount: number;
}

export interface Comment {
  id: string;
  ticketId: string;
  text: string;
  createdAt: string;
  createdBy: string;
}

export interface TicketDetail {
  id: string;
  title: string;
  description: string;
  priority: TicketPriority;
  status: TicketStatus;
  createdAt: string;
  updatedAt: string;
  createdBy: string;
  comments: Comment[];
}

export interface CreateTicket {
  title: string;
  description: string;
  priority: TicketPriority;
}

export interface UpdateTicketStatus {
  status: TicketStatus;
}

export interface CreateComment {
  text: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

/** Parámetros del listado (filtros + búsqueda + paginación + orden). */
export interface TicketQuery {
  status?: TicketStatus | null;
  priority?: TicketPriority | null;
  q?: string | null;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  desc?: boolean;
}
