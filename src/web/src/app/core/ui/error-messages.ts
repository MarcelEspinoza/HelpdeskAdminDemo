import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormGroup } from '@angular/forms';

interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}

const FALLBACK_MESSAGE = 'Something went wrong. Please try again.';

export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return FALLBACK_MESSAGE;
  }

  if (error.status === 0) {
    return 'Cannot reach the server. Check that the API is running and try again.';
  }

  const problem = asProblemDetails(error.error);
  const firstValidationMessage = Object.values(problem?.errors ?? {}).flat()[0];
  return firstValidationMessage ?? problem?.detail ?? describeStatus(error.status) ?? problem?.title ?? FALLBACK_MESSAGE;
}

export function applyServerValidationErrors(form: FormGroup, error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse) || error.status !== 400) {
    return false;
  }

  const errors = asProblemDetails(error.error)?.errors ?? {};
  let applied = false;
  for (const [field, messages] of Object.entries(errors)) {
    const control = findControl(form, field);
    if (control && messages.length > 0) {
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
      applied = true;
    }
  }

  return applied;
}

function findControl(form: FormGroup, field: string): AbstractControl | null {
  const camelCaseField = field.charAt(0).toLowerCase() + field.slice(1);
  return form.get(camelCaseField) ?? form.get(field);
}

function describeStatus(status: number): string | undefined {
  if (status === 401) {
    return 'Your session has expired. Please sign in again.';
  }
  if (status === 403) {
    return 'You do not have permission to perform this action.';
  }
  if (status === 404) {
    return 'The requested item could not be found.';
  }
  if (status >= 500) {
    return 'The server ran into a problem. Please try again in a moment.';
  }
  return undefined;
}

function asProblemDetails(body: unknown): ProblemDetails | null {
  return body !== null && typeof body === 'object' ? (body as ProblemDetails) : null;
}
