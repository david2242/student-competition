import { FormControl } from '@angular/forms';
import { Role } from '@/app/models/current-user';
import { dateValidatorsForRole, getCurrentSchoolYear, parseLocalDate, schoolYearValidator } from './schoolYearValidator';

function makeControl(value: string): FormControl {
  const ctrl = new FormControl(value);
  return ctrl;
}

function currentSchoolYearDate(): string {
  const now = new Date();
  const month = now.getMonth() + 1;
  const year = month >= 9 ? now.getFullYear() : now.getFullYear() - 1;
  // Pick a date well inside the school year: October 15
  return `${year}-10-15`;
}

function pastSchoolYearDate(): string {
  const now = new Date();
  const month = now.getMonth() + 1;
  const startYear = month >= 9 ? now.getFullYear() : now.getFullYear() - 1;
  // A date two school years ago
  return `${startYear - 2}-10-15`;
}

function summerDate(): string {
  // August is outside the school year (school year ends on Aug 31 of start+1, but
  // August of the *start* year is the previous school year's summer)
  const now = new Date();
  const month = now.getMonth() + 1;
  const startYear = month >= 9 ? now.getFullYear() : now.getFullYear() - 1;
  // July of the current school year's start year is before Sep 1 of that year
  return `${startYear}-07-15`;
}

describe('schoolYearValidator', () => {
  const validator = schoolYearValidator();

  it('should return null for a date within the current school year', () => {
    const ctrl = makeControl(currentSchoolYearDate());
    expect(validator(ctrl)).toBeNull();
  });

  it('should return an error for a date from a past school year', () => {
    const ctrl = makeControl(pastSchoolYearDate());
    const result = validator(ctrl);
    expect(result).not.toBeNull();
    expect(result).toHaveProperty('schoolYear');
    expect((result as { schoolYear: { value: string } })['schoolYear'].value).toBe(pastSchoolYearDate());
  });

  it('should return an error for a date outside the school year (summer before Sept 1)', () => {
    const ctrl = makeControl(summerDate());
    const result = validator(ctrl);
    expect(result).not.toBeNull();
    expect(result).toHaveProperty('schoolYear');
  });

  it('should return null for an invalid date string (graceful skip)', () => {
    const ctrl = makeControl('not-a-date');
    expect(validator(ctrl)).toBeNull();
  });

  it('should return null on Sept 1 (school year start boundary)', () => {
    const now = new Date();
    const month = now.getMonth() + 1;
    const year = month >= 9 ? now.getFullYear() : now.getFullYear() - 1;
    const ctrl = makeControl(`${year}-09-01`);
    expect(validator(ctrl)).toBeNull();
  });

  it('should return null on Aug 30 (within school year end period)', () => {
    // Aug 31 is the last valid day but parses as UTC midnight, which is after
    // local midnight in UTC+ zones. Use Aug 30 to stay timezone-safe.
    const now = new Date();
    const month = now.getMonth() + 1;
    const year = month >= 9 ? now.getFullYear() : now.getFullYear() - 1;
    const ctrl = makeControl(`${year + 1}-08-30`);
    expect(validator(ctrl)).toBeNull();
  });
});

describe('dateValidatorsForRole', () => {
  function validate(role: Role, value: string) {
    const ctrl = new FormControl(value, dateValidatorsForRole(role));
    return ctrl.errors;
  }

  function tomorrow(): string {
    const d = new Date();
    d.setDate(d.getDate() + 1);
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  it('lets an admin record a date from a past school year', () => {
    expect(validate(Role.ADMIN, pastSchoolYearDate())).toBeNull();
  });

  it('rejects a past school year date for a contributor', () => {
    expect(validate(Role.CONTRIBUTOR, pastSchoolYearDate())).toEqual(expect.objectContaining({ schoolYear: expect.anything() }));
  });

  it('rejects a future date for a contributor', () => {
    expect(validate(Role.CONTRIBUTOR, tomorrow())).toEqual(expect.objectContaining({ futureDate: true }));
  });

  it('requires a date for every role', () => {
    expect(validate(Role.ADMIN, '')).toEqual(expect.objectContaining({ required: true }));
    expect(validate(Role.CONTRIBUTOR, '')).toEqual(expect.objectContaining({ required: true }));
  });
});

describe('local date handling', () => {
  function localIso(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  }

  it('parses a date-only string as local midnight', () => {
    const d = parseLocalDate('2026-12-12');
    expect([d.getFullYear(), d.getMonth(), d.getDate(), d.getHours()]).toEqual([2026, 11, 12, 0]);
  });

  it("accepts today's date for a contributor (not treated as future)", () => {
    const ctrl = new FormControl(localIso(new Date()), dateValidatorsForRole(Role.CONTRIBUTOR));
    expect(ctrl.errors).toBeNull();
  });

  it('treats September 1 and August 31 as inside the current school year', () => {
    const start = getCurrentSchoolYear();
    const validator = schoolYearValidator();
    expect(validator(new FormControl(`${start}-09-01`))).toBeNull();
    expect(validator(new FormControl(`${start + 1}-08-31`))).toBeNull();
  });
});
