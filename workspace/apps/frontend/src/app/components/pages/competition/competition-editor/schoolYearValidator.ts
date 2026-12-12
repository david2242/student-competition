import { AbstractControl, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Role } from '@/app/models/current-user';

/**
 * Parses a date value as a local calendar date. `new Date('2026-12-12')` would be UTC midnight,
 * which is already 01:00 on that day in Hungary, so date-only strings are built from their parts instead.
 */
export function parseLocalDate(value: string | Date | null | undefined): Date {
  if (value instanceof Date) {
    return value;
  }
  const dateOnly = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value ?? '');
  return dateOnly
    ? new Date(Number(dateOnly[1]), Number(dateOnly[2]) - 1, Number(dateOnly[3]))
    : new Date(value ?? '');
}

export function getCurrentSchoolYear(): number {
  const now = new Date();
  return now.getMonth() >= 8 ? now.getFullYear() : now.getFullYear() - 1;
}

export function getSchoolYearBounds(startYear: number): { dateFrom: string; dateTo: string } {
  const year = Number(startYear);
  return {
    dateFrom: `${year}-09-01`,
    dateTo:   `${year + 1}-08-31`,
  };
}

export function formatSchoolYear(startYear: number): string {
  return `${startYear}/${String(startYear + 1).slice(-2)}`;
}

export function isInCurrentSchoolYear(date: Date): boolean {
  const currentYear = new Date().getFullYear();
  const month = new Date().getMonth() + 1;
  const startYear = month >= 9 ? currentYear : currentYear - 1;
  const start = new Date(startYear, 8, 1);
  const end = new Date(startYear + 1, 7, 31);
  return date >= start && date <= end;
}

export function getAvailableSchoolYears(): number[] {
  const current = getCurrentSchoolYear();
  const years: number[] = [];
  for (let y = 2018; y <= current; y++) years.push(y);
  return years.reverse();
}

export function schoolYearValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const date = parseLocalDate(control.value);
    if (isNaN(date.getTime())) {
      return null;
    }

    if (isInCurrentSchoolYear(date)) {
      return null;
    }
    return { schoolYear: { value: control.value } };
  };
}

export function futureDateValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const selected = parseLocalDate(control.value);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return selected > today ? { futureDate: true } : null;
  };
}

/** Date rules per role: admins may record any date, others only within the current school year and not in the future. */
export function dateValidatorsForRole(role: Role): ValidatorFn[] {
  return role === Role.ADMIN
    ? [Validators.required]
    : [Validators.required, futureDateValidator(), schoolYearValidator()];
}
