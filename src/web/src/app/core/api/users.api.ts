import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { UserRole } from '../models/auth.models';
import { AgentSummary, CreateUserRequest, UserListItem } from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class UsersApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/users`;

  list(): Observable<UserListItem[]> {
    return this.http.get<UserListItem[]>(this.baseUrl);
  }

  create(request: CreateUserRequest): Observable<UserListItem> {
    return this.http.post<UserListItem>(this.baseUrl, request);
  }

  setActive(id: number, isActive: boolean): Observable<UserListItem> {
    return this.http.patch<UserListItem>(`${this.baseUrl}/${id}/status`, { isActive });
  }

  changeRole(id: number, role: UserRole): Observable<UserListItem> {
    return this.http.patch<UserListItem>(`${this.baseUrl}/${id}/role`, { role });
  }

  assignableAgents(): Observable<AgentSummary[]> {
    return this.http.get<AgentSummary[]>(`${environment.apiUrl}/agents`);
  }
}
