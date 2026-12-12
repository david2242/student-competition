import { formatSchoolYear } from '@/app/components/pages/competition/competition-editor/schoolYearValidator';

/** Class years offered when recording a student's class (5–12; the backend accepts 1–12). */
export const CLASS_YEARS: number[] = [5, 6, 7, 8, 9, 10, 11, 12];

/** Class letters offered when recording a student's class. */
export const CLASS_LETTERS: string[] = ['a', 'b', 'c', 'd'];

/**
 * "9. c", or "9. c (2026/27)" when the school year is known.
 * Students are identified by name plus their class in a given school year, so show the year wherever it is available.
 */
export function formatClass(classYear?: number | null, classLetter?: string | null, schoolYear?: number | null): string {
  if (!classYear || !classLetter) {
    return '';
  }
  const schoolClass = `${classYear}. ${classLetter}`;
  return schoolYear ? `${schoolClass} (${formatSchoolYear(schoolYear)})` : schoolClass;
}
