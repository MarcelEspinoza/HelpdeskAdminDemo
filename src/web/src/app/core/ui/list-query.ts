import { effect, inject, Signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { debounceTime, distinctUntilChanged, map } from 'rxjs';
import { SortDirection } from '../models/paging.models';

export const PAGE_SIZE_OPTIONS: readonly number[] = [10, 20, 50];
export const DEFAULT_PAGE_SIZE = 20;
const SEARCH_DEBOUNCE_MS = 350;

export function parsePage(value: string | undefined): number {
  const page = Number(value);
  return Number.isInteger(page) && page > 0 ? page : 1;
}

export function parsePageSize(value: string | undefined): number {
  const pageSize = Number(value);
  return PAGE_SIZE_OPTIONS.includes(pageSize) ? pageSize : DEFAULT_PAGE_SIZE;
}

export function parseSortDirection(value: string | undefined, fallback: SortDirection): SortDirection {
  return value === 'asc' || value === 'desc' ? value : fallback;
}

export function parseOption<T extends string>(value: string | undefined, options: readonly T[]): T | null {
  return options.find((option) => option === value) ?? null;
}

export function injectQueryParamsUpdater(): (changes: Params) => void {
  const router = inject(Router);
  const route = inject(ActivatedRoute);
  return (changes) =>
    void router.navigate([], {
      relativeTo: route,
      queryParams: changes,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
}

export function bindSearchControl(
  control: FormControl<string>,
  currentSearch: Signal<string | undefined>,
  onSearch: (search: string | null) => void,
): void {
  effect(() => {
    const search = currentSearch() ?? '';
    if (control.value.trim() !== search) {
      control.setValue(search, { emitEvent: false });
    }
  });

  control.valueChanges
    .pipe(
      map((value) => value.trim()),
      debounceTime(SEARCH_DEBOUNCE_MS),
      distinctUntilChanged(),
      takeUntilDestroyed(),
    )
    .subscribe((search) => onSearch(search === '' ? null : search));
}
