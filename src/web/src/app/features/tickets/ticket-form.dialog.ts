import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { catchError, debounceTime, distinctUntilChanged, filter, map, of, startWith, switchMap } from 'rxjs';
import { CustomersApi } from '../../core/api/customers.api';
import { TicketsApi } from '../../core/api/tickets.api';
import { UsersApi } from '../../core/api/users.api';
import { CustomerListItem } from '../../core/models/customer.models';
import { SaveTicketRequest, TICKET_PRIORITIES, TicketDetails, TicketPriority } from '../../core/models/ticket.models';
import { applyServerValidationErrors, describeError } from '../../core/ui/error-messages';

export type CustomerOption = Pick<CustomerListItem, 'id' | 'name' | 'company'>;

export interface TicketFormDialogData {
  ticket?: TicketDetails;
  customer?: CustomerOption;
}

export const TITLE_MIN_LENGTH = 5;
export const TITLE_MAX_LENGTH = 150;
export const DESCRIPTION_MIN_LENGTH = 10;
export const DESCRIPTION_MAX_LENGTH = 4000;
const CUSTOMER_SUGGESTIONS = 8;

function customerSelected(control: AbstractControl<CustomerOption | string | null>): ValidationErrors | null {
  const value = control.value;
  return value !== null && typeof value === 'object' ? null : { customerRequired: true };
}

@Component({
  selector: 'app-ticket-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatAutocompleteModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    ReactiveFormsModule,
  ],
  templateUrl: './ticket-form.dialog.html',
})
export class TicketFormDialog {
  private readonly ticketsApi = inject(TicketsApi);
  private readonly customersApi = inject(CustomersApi);
  private readonly usersApi = inject(UsersApi);
  private readonly dialogRef = inject<MatDialogRef<TicketFormDialog, TicketDetails>>(MatDialogRef);
  private readonly data = inject<TicketFormDialogData>(MAT_DIALOG_DATA);
  private readonly existingTicket = this.data.ticket;

  protected readonly isEdit = !!this.existingTicket;
  protected readonly priorities = TICKET_PRIORITIES;
  protected readonly limits = {
    titleMin: TITLE_MIN_LENGTH,
    titleMax: TITLE_MAX_LENGTH,
    descriptionMin: DESCRIPTION_MIN_LENGTH,
    descriptionMax: DESCRIPTION_MAX_LENGTH,
  };
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    title: [
      this.existingTicket?.title ?? '',
      [Validators.required, Validators.minLength(TITLE_MIN_LENGTH), Validators.maxLength(TITLE_MAX_LENGTH)],
    ],
    description: [
      this.existingTicket?.description ?? '',
      [Validators.required, Validators.minLength(DESCRIPTION_MIN_LENGTH), Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    ],
    priority: [this.existingTicket?.priority ?? ('Medium' as TicketPriority), Validators.required],
    customer: [
      (this.existingTicket?.customer ?? this.data.customer ?? null) as CustomerOption | string | null,
      customerSelected,
    ],
    assigneeId: [this.existingTicket?.assignee?.id ?? (null as number | null)],
  });

  protected readonly customerOptions = toSignal(
    this.form.controls.customer.valueChanges.pipe(
      startWith(''),
      filter((value): value is string => typeof value === 'string'),
      map((value) => value.trim()),
      debounceTime(250),
      distinctUntilChanged(),
      switchMap((search) =>
        this.customersApi.list({ page: 1, pageSize: CUSTOMER_SUGGESTIONS, search, sortBy: 'name' }).pipe(
          map((result) => result.items as CustomerOption[]),
          catchError(() => of([] as CustomerOption[])),
        ),
      ),
    ),
    { initialValue: [] as CustomerOption[] },
  );

  private readonly agentsResource = rxResource({ stream: () => this.usersApi.assignableAgents() });
  protected readonly assigneeOptions = computed(() => {
    const agents = this.agentsResource.hasValue() ? this.agentsResource.value() : [];
    const current = this.existingTicket?.assignee;
    const currentIsListed = !current || agents.some((agent) => agent.id === current.id);
    return currentIsListed ? agents : [{ id: current.id, fullName: current.fullName }, ...agents];
  });

  protected displayCustomer(customer: CustomerOption | string | null): string {
    if (!customer) {
      return '';
    }
    return typeof customer === 'string' ? customer : `${customer.name} · ${customer.company}`;
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    const request = this.toRequest();
    const save$ = this.existingTicket
      ? this.ticketsApi.update(this.existingTicket.id, request)
      : this.ticketsApi.create(request);

    save$.subscribe({
      next: (ticket) => this.dialogRef.close(ticket),
      error: (error: unknown) => {
        this.saving.set(false);
        const appliedToFields = applyServerValidationErrors(this.form, error);
        this.errorMessage.set(appliedToFields ? null : describeError(error));
      },
    });
  }

  private toRequest(): SaveTicketRequest {
    const value = this.form.getRawValue();
    const customer = value.customer as CustomerOption;
    return {
      title: value.title.trim(),
      description: value.description.trim(),
      priority: value.priority,
      customerId: customer.id,
      assigneeId: value.assigneeId,
    };
  }
}
