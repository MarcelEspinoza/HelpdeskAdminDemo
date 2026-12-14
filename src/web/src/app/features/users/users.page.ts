import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelect, MatSelectModule } from '@angular/material/select';
import { MatSlideToggle, MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Observable } from 'rxjs';
import { UsersApi } from '../../core/api/users.api';
import { AuthService } from '../../core/auth/auth.service';
import { UserRole } from '../../core/models/auth.models';
import { UserListItem } from '../../core/models/user.models';
import { injectIsCompactScreen } from '../../core/ui/breakpoints';
import { describeError } from '../../core/ui/error-messages';
import { NotificationService } from '../../core/ui/notification.service';
import { EmptyState, ErrorState } from '../../shared/states';
import { USER_ROLES, UserFormDialog } from './user-form.dialog';

const ALL_COLUMNS = ['fullName', 'role', 'isActive', 'openTickets', 'createdAt'];
const COMPACT_COLUMNS = ['fullName', 'role', 'isActive'];

@Component({
  selector: 'app-users-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    EmptyState,
    ErrorState,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatProgressBarModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatTableModule,
    MatTooltipModule,
  ],
  templateUrl: './users.page.html',
  styleUrl: './users.page.scss',
})
export class UsersPage {
  private readonly usersApi = inject(UsersApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly currentUserId = computed(() => this.auth.currentUser()?.id);

  protected readonly roles = USER_ROLES;
  protected readonly isCompact = injectIsCompactScreen();
  protected readonly displayedColumns = computed(() => (this.isCompact() ? COMPACT_COLUMNS : ALL_COLUMNS));
  protected readonly pendingUserId = signal<number | null>(null);

  protected readonly users = rxResource({ stream: () => this.usersApi.list() });
  protected readonly list = computed(() => (this.users.hasValue() ? this.users.value() : undefined));
  protected readonly errorMessage = computed(() => describeError(this.users.error()));
  protected readonly activeCount = computed(() => this.list()?.filter((user) => user.isActive).length ?? 0);

  protected isCurrentUser(user: UserListItem): boolean {
    return user.id === this.currentUserId();
  }

  protected changeRole(user: UserListItem, role: UserRole, select: MatSelect): void {
    this.applyChange(user, this.usersApi.changeRole(user.id, role), `${user.fullName} is now ${role}`, () => {
      select.value = user.role;
    });
  }

  protected changeActive(user: UserListItem, isActive: boolean, toggle: MatSlideToggle): void {
    const message = `${user.fullName} ${isActive ? 'activated' : 'deactivated'}`;
    this.applyChange(user, this.usersApi.setActive(user.id, isActive), message, () => {
      toggle.checked = user.isActive;
    });
  }

  protected createUser(): void {
    this.dialog
      .open<UserFormDialog, void, UserListItem>(UserFormDialog, { width: '520px', maxWidth: '95vw' })
      .afterClosed()
      .subscribe((created) => {
        if (created) {
          this.notifications.success(`${created.fullName} was added`);
          this.users.update((users) => users && [...users, created]);
        }
      });
  }

  protected reload(): void {
    this.users.reload();
  }

  private applyChange(user: UserListItem, request: Observable<UserListItem>, successMessage: string, revert: () => void): void {
    this.pendingUserId.set(user.id);
    request.subscribe({
      next: (updated) => {
        this.pendingUserId.set(null);
        this.users.update((users) => users?.map((item) => (item.id === updated.id ? updated : item)));
        this.notifications.success(successMessage);
      },
      error: (error: unknown) => {
        this.pendingUserId.set(null);
        revert();
        this.notifications.error(error);
      },
    });
  }
}
