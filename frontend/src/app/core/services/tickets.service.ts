import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Comment,
  CreateComment,
  CreateTicket,
  PagedResult,
  TicketDetail,
  TicketQuery,
  TicketSummary,
  UpdateTicketStatus
} from '../models/ticket.models';

/** Cliente HTTP de la API de tickets. Única puerta de acceso al backend. */
@Injectable({ providedIn: 'root' })
export class TicketsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/tickets`;

  list(query: TicketQuery): Observable<PagedResult<TicketSummary>> {
    let params = new HttpParams();
    if (query.status) params = params.set('status', query.status);
    if (query.priority) params = params.set('priority', query.priority);
    if (query.q) params = params.set('q', query.q);
    if (query.page) params = params.set('page', query.page);
    if (query.pageSize) params = params.set('pageSize', query.pageSize);
    if (query.sortBy) params = params.set('sortBy', query.sortBy);
    if (query.desc !== undefined) params = params.set('desc', query.desc);
    return this.http.get<PagedResult<TicketSummary>>(this.baseUrl, { params });
  }

  getById(id: string): Observable<TicketDetail> {
    return this.http.get<TicketDetail>(`${this.baseUrl}/${id}`);
  }

  create(dto: CreateTicket): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(this.baseUrl, dto);
  }

  changeStatus(id: string, dto: UpdateTicketStatus): Observable<TicketDetail> {
    return this.http.patch<TicketDetail>(`${this.baseUrl}/${id}/status`, dto);
  }

  getComments(id: string): Observable<Comment[]> {
    return this.http.get<Comment[]>(`${this.baseUrl}/${id}/comments`);
  }

  addComment(id: string, dto: CreateComment): Observable<Comment> {
    return this.http.post<Comment>(`${this.baseUrl}/${id}/comments`, dto);
  }
}
