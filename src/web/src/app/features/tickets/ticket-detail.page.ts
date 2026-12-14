import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelect, MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { TicketsApi } from '../../core/api/tickets.api';
import { UsersApi } from '../../core/api/users.api';
import {
  TICKET_STATUSES,
  TicketCommentKind,
  TicketDetails,
  TicketStatus,
} from '../../core/models/ticket.models';
import { describeError } from '../../core/ui/error-messages';
import { statusLabel } from '../../core/ui/labels';
import { NotificationService } from '../../core/ui/notification.service';
import { PriorityChip, StatusChip } from '../../shared/chips';
import { EmptyState, ErrorState } from '../../shared/states';
import { TicketFormDialog, TicketFormDialogData } from './ticket-form.dialog';

export const COMMENT_MIN_LENGTH = 2;
export const COMMENT_MAX_LENGTH = 2000;

const COMMENT_ICONS: Record<TicketCommentKind, string> = {
  Comment: 'chat_bubble_outline',
  StatusChange: 'swap_horiz',
  Assignment: 'person_add_alt',
};

@Component({
  selector: 'app-ticket-detail-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    EmptyState,
    ErrorState,
    MatButtonModule,
    MatDividerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatTooltipModule,
    PriorityChip,
    ReactiveFormsModule,
    RouterLink,
    StatusChip,
  ],
  templateUrl: './ticket-detail.page.html',
  styleUrl: './ticket-detail.page.scss',
})
export class TicketDetailPage {
  private readonly ticketsApi = inject(TicketsApi);
  private readonly usersApi = inject(UsersApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);

  readonly id = input.required<string>();

  protected readonly statuses = TICKET_STATUSES;
  protected readonly statusLabel = statusLabel;
  protected readonly commentIcons = COMMENT_ICONS;
  protected readonly commentMaxLength = COMMENT_MAX_LENGTH;
  protected readonly updating = signal(false);
  protected readonly postingComment = signal(false);

  protected readonly commentControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.minLength(COMMENT_MIN_LENGTH), Validators.maxLength(COMMENT_MAX_LENGTH)],
  });

  private readonly ticketId = computed(() => Number(this.id()));
  protected readonly ticket = rxResource({
    params: () => this.ticketId(),
    stream: ({ params }) => this.ticketsApi.get(params),
  });
  protected readonly details = computed(() => (this.ticket.hasValue() ? this.ticket.value() : undefined));
  protected readonly errorMessage = computed(() => describeError(this.ticket.error()));

  private readonly agentsResource = rxResource({ stream: () => this.usersApi.assignableAgents() });
  protected readonly assigneeOptions = computed(() => {
    const agents = this.agentsResource.hasValue() ? this.agentsResource.value() : [];
    const current = this.details()?.assignee;
    const currentIsListed = !current || agents.some((agent) => agent.id === current.id);
    return currentIsListed ? agents : [{ id: current.id, fullName: current.fullName }, ...agents];
  });

  protected changeStatus(ticket: TicketDetails, status: TicketStatus, select: MatSelect): void {
    this.applyUpdate(this.ticketsApi.changeStatus(ticket.id, status), `Status changed to ${statusLabel(status)}`, () => {
      select.value = ticket.status;
    });
  }

  protected changeAssignee(ticket: TicketDetails, assigneeId: number | null, select: MatSelect): void {
    const message = assigneeId === null ? 'Ticket unassigned' : 'Ticket assigned';
    this.applyUpdate(this.ticketsApi.assign(ticket.id, assigneeId), message, () => {
      select.value = ticket.assignee?.id ?? null;
    });
  }

  protected edit(ticket: TicketDetails): void {
    this.dialog
      .open<TicketFormDialog, TicketFormDialogData, TicketDetails>(TicketFormDialog, {
        data: { ticket },
        width: '640px',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe((updated) => {
        if (updated) {
          this.ticket.set(updated);
          this.notifications.success('Ticket updated');
        }
      });
  }

  protected addComment(ticket: TicketDetails): void {
    if (this.commentControl.invalid || this.postingComment()) {
      this.commentControl.markAsTouched();
      return;
    }

    this.postingComment.set(true);
    this.ticketsApi.addComment(ticket.id, this.commentControl.value.trim()).subscribe({
      next: (comment) => {
        this.postingComment.set(false);
        this.commentControl.reset();
        this.ticket.update((current) => current && { ...current, comments: [...current.comments, comment] });
      },
      error: (error: unknown) => {
        this.postingComment.set(false);
        this.notifications.error(error);
      },
    });
  }

  protected reload(): void {
    this.ticket.reload();
  }

  private applyUpdate(request: Observable<TicketDetails>, successMessage: string, revert: () => void): void {
    this.updating.set(true);
    request.subscribe({
      next: (updated) => {
        this.updating.set(false);
        this.ticket.set(updated);
        this.notifications.success(successMessage);
      },
      error: (error: unknown) => {
        this.updating.set(false);
        revert();
        this.notifications.error(error);
      },
    });
  }
}
