import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { retainedValue } from '../../core/api/api-utils';
import { CustomersApi } from '../../core/api/customers.api';
import { CustomerListItem } from '../../core/models/customer.models';
import { PageRequest } from '../../core/models/paging.models';
import { injectIsCompactScreen } from '../../core/ui/breakpoints';
import { describeError } from '../../core/ui/error-messages';
import {
  bindSearchControl,
  injectQueryParamsUpdater,
  PAGE_SIZE_OPTIONS,
  parseOption,
  parsePage,
  parsePageSize,
  parseSortDirection,
} from '../../core/ui/list-query';
import { EmptyState, ErrorState } from '../../shared/states';

const SORTABLE_COLUMNS = ['name', 'company', 'country', 'openTickets', 'totalTickets', 'lastTicketAt'] as const;
const DEFAULT_SORT = 'name';
const ALL_COLUMNS = ['name', 'company', 'country', 'openTickets', 'totalTickets', 'lastTicketAt'];
const COMPACT_COLUMNS = ['name', 'openTickets'];

@Component({
  selector: 'app-customers-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    EmptyState,
    ErrorState,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSortModule,
    MatTableModule,
    ReactiveFormsModule,
  ],
  templateUrl: './customers.page.html',
})
export class CustomersPage {
  private readonly customersApi = inject(CustomersApi);
  private readonly router = inject(Router);
  private readonly updateQueryParams = injectQueryParamsUpdater();

  readonly search = input<string>();
  readonly page = input<string>();
  readonly pageSize = input<string>();
  readonly sortBy = input<string>();
  readonly sortDirection = input<string>();

  protected readonly pageSizeOptions = [...PAGE_SIZE_OPTIONS];
  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly isCompact = injectIsCompactScreen();
  protected readonly displayedColumns = computed(() => (this.isCompact() ? COMPACT_COLUMNS : ALL_COLUMNS));
  protected readonly activeSort = computed(() => parseOption(this.sortBy(), SORTABLE_COLUMNS) ?? DEFAULT_SORT);
  protected readonly activeDirection = computed(() => parseSortDirection(this.sortDirection(), 'asc'));

  private readonly query = computed<PageRequest>(() => ({
    page: parsePage(this.page()),
    pageSize: parsePageSize(this.pageSize()),
    search: this.search() ?? null,
    sortBy: this.activeSort(),
    sortDirection: this.activeDirection(),
  }));

  protected readonly customers = rxResource({
    params: () => this.query(),
    stream: ({ params }) => this.customersApi.list(params),
  });
  protected readonly result = retainedValue(this.customers);
  protected readonly errorMessage = computed(() => describeError(this.customers.error()));

  constructor() {
    bindSearchControl(this.searchControl, this.search, (search) => this.updateQueryParams({ search, page: null }));
  }

  protected changeSort(sort: Sort): void {
    this.updateQueryParams({
      sortBy: sort.direction ? sort.active : null,
      sortDirection: sort.direction || null,
      page: null,
    });
  }

  protected changePage(event: PageEvent): void {
    this.updateQueryParams({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  protected openCustomer(customer: CustomerListItem): void {
    void this.router.navigate(['/customers', customer.id]);
  }

  protected reload(): void {
    this.customers.reload();
  }
}
