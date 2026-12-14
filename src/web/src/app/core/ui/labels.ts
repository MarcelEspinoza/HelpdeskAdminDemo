import { TicketPriority, TicketStatus } from '../models/ticket.models';

const STATUS_LABELS: Record<TicketStatus, string> = {
  Open: 'Open',
  InProgress: 'In progress',
  Resolved: 'Resolved',
  Closed: 'Closed',
};

export function statusLabel(status: TicketStatus): string {
  return STATUS_LABELS[status];
}

export function priorityLabel(priority: TicketPriority): string {
  return priority;
}

export const PRIORITY_COLORS: Record<TicketPriority, string> = {
  Low: '#78909c',
  Medium: '#42a5f5',
  High: '#ffa726',
  Urgent: '#ef5350',
};
