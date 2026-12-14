import { UserRole } from './auth.models';

export interface UserListItem {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  createdAt: string;
  openTickets: number;
}

export interface AgentSummary {
  id: number;
  fullName: string;
  role: UserRole;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
}
