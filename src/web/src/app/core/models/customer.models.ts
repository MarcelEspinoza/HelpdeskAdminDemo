export interface CustomerListItem {
  id: number;
  name: string;
  company: string;
  email: string;
  country: string | null;
  openTickets: number;
  totalTickets: number;
  lastTicketAt: string | null;
}

export interface CustomerDetails {
  id: number;
  name: string;
  company: string;
  email: string;
  phone: string | null;
  country: string | null;
  createdAt: string;
  openTickets: number;
  resolvedTickets: number;
  totalTickets: number;
}
