import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CustomerDetails, CustomerListItem } from '../models/customer.models';
import { PagedResult, PageRequest } from '../models/paging.models';
import { toHttpParams } from './api-utils';

@Injectable({ providedIn: 'root' })
export class CustomersApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/customers`;

  list(query: PageRequest): Observable<PagedResult<CustomerListItem>> {
    return this.http.get<PagedResult<CustomerListItem>>(this.baseUrl, { params: toHttpParams(query) });
  }

  get(id: number): Observable<CustomerDetails> {
    return this.http.get<CustomerDetails>(`${this.baseUrl}/${id}`);
  }
}
