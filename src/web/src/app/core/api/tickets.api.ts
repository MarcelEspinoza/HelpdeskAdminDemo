import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/paging.models';
import {
  SaveTicketRequest,
  TicketComment,
  TicketDetails,
  TicketListItem,
  TicketListQuery,
  TicketStatus,
} from '../models/ticket.models';
import { toHttpParams } from './api-utils';

@Injectable({ providedIn: 'root' })
export class TicketsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/tickets`;

  list(query: TicketListQuery): Observable<PagedResult<TicketListItem>> {
    return this.http.get<PagedResult<TicketListItem>>(this.baseUrl, { params: toHttpParams(query) });
  }

  get(id: number): Observable<TicketDetails> {
    return this.http.get<TicketDetails>(`${this.baseUrl}/${id}`);
  }

  create(request: SaveTicketRequest): Observable<TicketDetails> {
    return this.http.post<TicketDetails>(this.baseUrl, request);
  }

  update(id: number, request: SaveTicketRequest): Observable<TicketDetails> {
    return this.http.put<TicketDetails>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, status: TicketStatus): Observable<TicketDetails> {
    return this.http.patch<TicketDetails>(`${this.baseUrl}/${id}/status`, { status });
  }

  assign(id: number, assigneeId: number | null): Observable<TicketDetails> {
    return this.http.patch<TicketDetails>(`${this.baseUrl}/${id}/assignee`, { assigneeId });
  }

  addComment(id: number, body: string): Observable<TicketComment> {
    return this.http.post<TicketComment>(`${this.baseUrl}/${id}/comments`, { body });
  }
}
