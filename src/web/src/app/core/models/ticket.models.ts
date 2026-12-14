import { PageRequest } from './paging.models';

export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Urgent';
export type TicketCommentKind = 'Comment' | 'StatusChange' | 'Assignment';

export const TICKET_STATUSES: readonly TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];
export const TICKET_PRIORITIES: readonly TicketPriority[] = ['Low', 'Medium', 'High', 'Urgent'];

export interface TicketListQuery extends PageRequest {
  status?: TicketStatus | null;
  priority?: TicketPriority | null;
  assigneeId?: number | null;
  unassigned?: boolean;
  customerId?: number | null;
}

export interface TicketListItem {
  id: number;
  title: string;
  status: TicketStatus;
  priority: TicketPriority;
  customerId: number;
  customerName: string;
  customerCompany: string;
  assigneeId: number | null;
  assigneeName: string | null;
  createdAt: string;
  updatedAt: string;
  dueAt: string;
  resolvedAt: string | null;
  slaBreached: boolean;
}

export interface TicketCustomer {
  id: number;
  name: string;
  company: string;
  email: string;
}

export interface TicketAssignee {
  id: number;
  fullName: string;
}

export interface TicketComment {
  id: number;
  kind: TicketCommentKind;
  body: string;
  authorId: number;
  authorName: string;
  createdAt: string;
}

export interface TicketDetails {
  id: number;
  title: string;
  description: string;
  status: TicketStatus;
  priority: TicketPriority;
  customer: TicketCustomer;
  assignee: TicketAssignee | null;
  createdAt: string;
  updatedAt: string;
  dueAt: string;
  resolvedAt: string | null;
  slaBreached: boolean;
  comments: TicketComment[];
}

export interface SaveTicketRequest {
  title: string;
  description: string;
  priority: TicketPriority;
  customerId: number;
  assigneeId: number | null;
}
