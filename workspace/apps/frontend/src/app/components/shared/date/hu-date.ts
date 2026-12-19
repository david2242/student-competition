import { Pipe, PipeTransform } from '@angular/core';
import { FlatpickrDefaultsInterface } from 'angularx-flatpickr';
import { Hungarian } from 'flatpickr/dist/l10n/hu.js';

/**
 * The one place that decides how dates look in the app.
 * Display: "2026. 10. 15." Input: the date picker settings and placeholder below.
 */

/** "2026-10-15" (or "2026-10-15T00:00:00") → "2026. 10. 15."; other values pass through. */
export function formatHuDate(value: unknown): string {
  if (value == null || value === '') return '';
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(value));
  return match ? `${match[1]}. ${match[2]}. ${match[3]}.` : String(value);
}

/** Template form of formatHuDate: `{{ exam.date | huDate }}`. */
@Pipe({ name: 'huDate', standalone: true })
export class HuDatePipe implements PipeTransform {
  transform(value: unknown): string {
    return formatHuDate(value);
  }
}

/** Placeholder for date inputs. */
export const HU_DATE_PLACEHOLDER = 'ÉÉÉÉ.HH.NN';

/** Date picker defaults for every date input: `providers: [provideFlatpickrDefaults(HU_FLATPICKR_DEFAULTS)]`. */
export const HU_FLATPICKR_DEFAULTS: FlatpickrDefaultsInterface = {
  allowInput: true,
  locale: Hungarian,
};
