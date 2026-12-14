import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { retainedValue } from '../../core/api/api-utils';
import { TicketsApi } from '../../core/api/tickets.api';
import { UsersApi } from '../../core/api/users.api';
import {
  TICKET_PRIORITIES,
  TICKET_STATUSES,
  TicketDetails,
  TicketListItem,
  TicketListQuery,
} from '../../core/models/ticket.models';
import { injectIsCompactScreen } from '../../core/ui/breakpoints';
import { describeError } from '../../core/ui/error-messages';
import { statusLabel } from '../../core/ui/labels';
import {
  bindSearchControl,
  injectQueryParamsUpdater,
  PAGE_SIZE_OPTIONS,
  parseOption,
  parsePage,
  parsePageSize,
  parseSortDirection,
} from '../../core/ui/list-query';
import { NotificationService } from '../../core/ui/notification.service';
import { PriorityChip, StatusChip } from '../../shared/chips';
import { EmptyState, ErrorState } from '../../shared/states';
import { TicketFormDialog, TicketFormDialogData } from './ticket-form.dialog';

const UNASSIGNED = 'unassigned';
const SORTABLE_COLUMNS = ['id', 'title', 'customer', 'status', 'priority', 'assignee', 'createdAt', 'dueAt'] as const;
const DEFAULT_SORT = 'createdAt';
const ALL_COLUMNS = ['id', 'title', 'customer', 'status', 'priority', 'assignee', 'createdAt', 'dueAt'];
const COMPACT_COLUMNS = ['title', 'status'];

@Component({
  selector: 'app-tickets-page',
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
    MatSelectModule,
    MatSortModule,
    MatTableModule,
    MatTooltipModule,
    PriorityChip,
    ReactiveFormsModule,
    StatusChip,
  ],
  templateUrl: './tickets.page.html',
})
export class TicketsPage {
  private readonly ticketsApi = inject(TicketsApi);
  private readonly usersApi = inject(UsersApi);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private readonly updateQueryParams = injectQueryParamsUpdater();

  readonly search = input<string>();
  readonly status = input<string>();
  readonly priority = input<string>();
  readonly assignee = input<string>();
  readonly page = input<string>();
  readonly pageSize = input<string>();
  readonly sortBy = input<string>();
  readonly sortDirection = input<string>();

  protected readonly statuses = TICKET_STATUSES;
  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly pageSizeOptions = [...PAGE_SIZE_OPTIONS];
  protected readonly unassigned = UNASSIGNED;
  protected readonly statusLabel = statusLabel;
  protected readonly searchControl = new FormControl('', { nonNullable: true });

  protected readonly isCompact = injectIsCompactScreen();
  protected readonly displayedColumns = computed(() => (this.isCompact() ? COMPACT_COLUMNS : ALL_COLUMNS));

  protected readonly statusFilter = computed(() => parseOption(this.status(), TICKET_STATUSES));
  protected readonly priorityFilter = computed(() => parseOption(this.priority(), TICKET_PRIORITIES));
  protected readonly assigneeFilter = computed(() => this.assignee() ?? '');
  protected readonly activeSort = computed(() => parseOption(this.sortBy(), SORTABLE_COLUMNS) ?? DEFAULT_SORT);
  protected readonly activeDirection = computed(() => parseSortDirection(this.sortDirection(), 'desc'));
  protected readonly hasFilters = computed(
    () => !!(this.search() || this.statusFilter() || this.priorityFilter() || this.assigneeFilter()),
  );

  private readonly query = computed<TicketListQuery>(() => {
    const assignee = this.assigneeFilter();
    const assigneeId = Number(assignee);
    return {
      page: parsePage(this.page()),
      pageSize: parsePageSize(this.pageSize()),
      search: this.search() ?? null,
      sortBy: this.activeSort(),
      sortDirection: this.activeDirection(),
      status: this.statusFilter(),
      priority: this.priorityFilter(),
      assigneeId: Number.isInteger(assigneeId) && assigneeId > 0 ? assigneeId : null,
      unassigned: assignee === UNASSIGNED,
    };
  });

  protected readonly tickets = rxResource({
    params: () => this.query(),
    stream: ({ params }) => this.ticketsApi.list(params),
  });
  protected readonly result = retainedValue(this.tickets);
  protected readonly errorMessage = computed(() => describeError(this.tickets.error()));

  private readonly agentsResource = rxResource({ stream: () => this.usersApi.assignableAgents() });
  protected readonly agents = computed(() => (this.agentsResource.hasValue() ? this.agentsResource.value() : []));

  constructor() {
    bindSearchControl(this.searchControl, this.search, (search) => this.updateQueryParams({ search, page: null }));
  }

  protected filterBy(name: 'status' | 'priority' | 'assignee', value: string | null): void {
    this.updateQueryParams({ [name]: value || null, page: null });
  }

  protected clearFilters(): void {
    this.searchControl.setValue('', { emitEvent: false });
    this.updateQueryParams({ search: null, status: null, priority: null, assignee: null, page: null });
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

  protected openTicket(ticket: TicketListItem): void {
    void this.router.navigate(['/tickets', ticket.id]);
  }

  protected createTicket(): void {
    this.dialog
      .open<TicketFormDialog, TicketFormDialogData, TicketDetails>(TicketFormDialog, {
        data: {},
        width: '640px',
        maxWidth: '95vw',
        autoFocus: 'first-tabbable',
      })
      .afterClosed()
      .subscribe((ticket) => {
        if (ticket) {
          this.notifications.success(`Ticket #${ticket.id} created`);
          this.tickets.reload();
        }
      });
  }

  protected reload(): void {
    this.tickets.reload();
  }
}
