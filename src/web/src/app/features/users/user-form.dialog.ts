import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { UsersApi } from '../../core/api/users.api';
import { UserRole } from '../../core/models/auth.models';
import { UserListItem } from '../../core/models/user.models';
import { applyServerValidationErrors, describeError } from '../../core/ui/error-messages';

export const USER_ROLES: readonly UserRole[] = ['Agent', 'Admin'];
export const PASSWORD_MIN_LENGTH = 8;
const PASSWORD_PATTERN = /^(?=.*[A-Za-z])(?=.*\d).+$/;

@Component({
  selector: 'app-user-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    ReactiveFormsModule,
  ],
  templateUrl: './user-form.dialog.html',
})
export class UserFormDialog {
  private readonly usersApi = inject(UsersApi);
  private readonly dialogRef = inject<MatDialogRef<UserFormDialog, UserListItem>>(MatDialogRef);

  protected readonly roles = USER_ROLES;
  protected readonly passwordMinLength = PASSWORD_MIN_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(PASSWORD_MIN_LENGTH),
        Validators.maxLength(100),
        Validators.pattern(PASSWORD_PATTERN),
      ],
    ],
    role: ['Agent' as UserRole, Validators.required],
  });

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    const value = this.form.getRawValue();
    this.usersApi
      .create({ ...value, fullName: value.fullName.trim(), email: value.email.trim() })
      .subscribe({
        next: (user) => this.dialogRef.close(user),
        error: (error: unknown) => {
          this.saving.set(false);
          const appliedToFields = applyServerValidationErrors(this.form, error);
          this.errorMessage.set(appliedToFields ? null : describeError(error));
        },
      });
  }
}
