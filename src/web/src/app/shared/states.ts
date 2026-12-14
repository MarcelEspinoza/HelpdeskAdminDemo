import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatIconModule],
  template: `
    <div class="empty-state" role="status">
      <mat-icon aria-hidden="true">{{ icon() }}</mat-icon>
      <p class="empty-state-title">{{ title() }}</p>
      @if (message()) {
        <p class="empty-state-message">{{ message() }}</p>
      }
      <ng-content />
    </div>
  `,
})
export class EmptyState {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly message = input<string>();
}

@Component({
  selector: 'app-error-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatIconModule],
  template: `
    <div class="empty-state error-state" role="alert">
      <mat-icon aria-hidden="true">cloud_off</mat-icon>
      <p class="empty-state-title">{{ message() }}</p>
      <ng-content />
    </div>
  `,
})
export class ErrorState {
  readonly message = input.required<string>();
}
