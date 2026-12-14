import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TicketPriority, TicketStatus } from '../core/models/ticket.models';
import { priorityLabel, statusLabel } from '../core/ui/labels';

@Component({
  selector: 'app-status-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="chip" [class]="'chip status-' + status().toLowerCase()">{{ label() }}</span>`,
})
export class StatusChip {
  readonly status = input.required<TicketStatus>();
  protected readonly label = computed(() => statusLabel(this.status()));
}

@Component({
  selector: 'app-priority-chip',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="chip" [class]="'chip priority-' + priority().toLowerCase()">{{ label() }}</span>`,
})
export class PriorityChip {
  readonly priority = input.required<TicketPriority>();
  protected readonly label = computed(() => priorityLabel(this.priority()));
}
