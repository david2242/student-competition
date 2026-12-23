import { buildLanguageExamPayload, LanguageExamFormValue } from './language-exam.service';
import { StudentSearchResult } from '@/app/models/student.model';

describe('buildLanguageExamPayload', () => {
  const base: Omit<LanguageExamFormValue, 'student'> = {
    classYear: 9,
    classLetter: 'c',
    language: 'Francia',
    level: 'B2',
    type: 'Írásbeli',
    teacherId: 7,
    date: '2026-10-15',
    examBody: 'ORIGÓ',
  };

  it('sends only the studentId for an existing student', () => {
    const student = { id: 42, firstName: 'László', lastName: 'Bodri', participations: [], fullName: 'László Bodri' } as StudentSearchResult;

    const payload = buildLanguageExamPayload({ ...base, student });

    expect(payload).toEqual(expect.objectContaining({ studentId: 42, classYear: 9, classLetter: 'c' }));
    expect(payload).not.toHaveProperty('firstName');
    expect(payload).not.toHaveProperty('lastName');
  });

  it('sends the trimmed name and no studentId for a new student', () => {
    const student = { id: undefined, isNew: true, firstName: ' László ', lastName: 'Bodri ', participations: [], fullName: '' } as unknown as StudentSearchResult;

    const payload = buildLanguageExamPayload({ ...base, student });

    expect(payload).toEqual(expect.objectContaining({ firstName: 'László', lastName: 'Bodri' }));
    expect(payload).not.toHaveProperty('studentId');
  });

  it('sends the teacher as an id of the teacher list, converting select text to a number', () => {
    const student = { id: 1, participations: [], fullName: '' } as unknown as StudentSearchResult;

    expect(buildLanguageExamPayload({ ...base, student }).teacherId).toBe(7);
    expect(buildLanguageExamPayload({ ...base, student, teacherId: '3' as unknown as number }).teacherId).toBe(3);
  });

  it('converts a class year coming from a select as text to a number', () => {
    const student = { id: 1, participations: [], fullName: '' } as unknown as StudentSearchResult;

    expect(buildLanguageExamPayload({ ...base, student, classYear: '11' }).classYear).toBe(11);
  });

  it('refuses to build a payload without a student', () => {
    expect(() => buildLanguageExamPayload({ ...base, student: null })).toThrow();
  });
});
