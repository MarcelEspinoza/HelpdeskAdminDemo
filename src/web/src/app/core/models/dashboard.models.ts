import { TicketPriority } from './ticket.models';

export interface DashboardKpis {
  openTickets: number;
  inProgressTickets: number;
  resolvedLast7Days: number;
  averageResolutionHours: number | null;
  slaBreaches: number;
}

export interface DailyTicketCount {
  date: string;
  count: number;
}

export interface PriorityTicketCount {
  priority: TicketPriority;
  count: number;
}

export interface AgentTicketCount {
  agentId: number | null;
  agentName: string;
  open: number;
  resolved: number;
}

export interface DashboardResponse {
  generatedAt: string;
  periodDays: number;
  kpis: DashboardKpis;
  ticketsCreatedPerDay: DailyTicketCount[];
  ticketsByPriority: PriorityTicketCount[];
  ticketsByAgent: AgentTicketCount[];
}
