import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { retainedValue } from '../../core/api/api-utils';
import { CustomersApi } from '../../core/api/customers.api';
import { TicketsApi } from '../../core/api/tickets.api';
import { CustomerDetails } from '../../core/models/customer.models';
import { TicketDetails, TicketListItem } from '../../core/models/ticket.models';
import { injectIsCompactScreen } from '../../core/ui/breakpoints';
import { describeError } from '../../core/ui/error-messages';
import { NotificationService } from '../../core/ui/notification.service';
import { PriorityChip, StatusChip } from '../../shared/chips';
import { EmptyState, ErrorState } from '../../shared/states';
import { TicketFormDialog, TicketFormDialogData } from '../tickets/ticket-form.dialog';

const TICKETS_PAGE_SIZE = 10;
const ALL_COLUMNS = ['id', 'title', 'status', 'priority', 'assignee', 'createdAt'];
const COMPACT_COLUMNS = ['id', 'title', 'status'];

@Component({
  selector: 'app-customer-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    EmptyState,
    ErrorState,
    MatButtonModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatTableModule,
    PriorityChip,
    RouterLink,
    StatusChip,
  ],
  templateUrl: './customer-detail.page.html',
  styleUrl: './customer-detail.page.scss',
})
export class CustomerDetailPage {
  private readonly customersApi = inject(CustomersApi);
  private readonly ticketsApi = inject(TicketsApi);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);

  readonly id = input.required<string>();

  protected readonly isCompact = injectIsCompactScreen();
  protected readonly displayedColumns = computed(() => (this.isCompact() ? COMPACT_COLUMNS : ALL_COLUMNS));
  protected readonly ticketsPage = signal(1);
  protected readonly ticketsPageSize = TICKETS_PAGE_SIZE;

  private readonly customerId = computed(() => Number(this.id()));
  protected readonly customer = rxResource({
    params: () => this.customerId(),
    stream: ({ params }) => this.customersApi.get(params),
  });
  protected readonly details = computed(() => (this.customer.hasValue() ? this.customer.value() : undefined));
  protected readonly errorMessage = computed(() => describeError(this.customer.error()));

  protected readonly tickets = rxResource({
    params: () => ({
      customerId: this.customerId(),
      page: this.ticketsPage(),
      pageSize: TICKETS_PAGE_SIZE,
    }),
    stream: ({ params }) => this.ticketsApi.list(params),
  });
  protected readonly ticketsResult = retainedValue(this.tickets);
  protected readonly ticketsErrorMessage = computed(() => describeError(this.tickets.error()));

  protected changeTicketsPage(event: PageEvent): void {
    this.ticketsPage.set(event.pageIndex + 1);
  }

  protected openTicket(ticket: TicketListItem): void {
    void this.router.navigate(['/tickets', ticket.id]);
  }

  protected createTicket(customer: CustomerDetails): void {
    this.dialog
      .open<TicketFormDialog, TicketFormDialogData, TicketDetails>(TicketFormDialog, {
        data: { customer: { id: customer.id, name: customer.name, company: customer.company } },
        width: '640px',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe((ticket) => {
        if (ticket) {
          this.notifications.success(`Ticket #${ticket.id} created`);
          this.customer.reload();
          this.ticketsPage.set(1);
          this.tickets.reload();
        }
      });
  }

  protected reload(): void {
    this.customer.reload();
    this.tickets.reload();
  }
}
