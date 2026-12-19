import { Component, DestroyRef, Input, forwardRef, inject } from '@angular/core';
import { ControlValueAccessor, FormControl, FormsModule, NG_VALUE_ACCESSOR, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';
import { StudentService } from '@/app/services/student.service';
import { StudentSearchResult } from '@/app/models/student.model';
import { formatClass } from '@/app/models/school-class';
import { HuDatePipe } from '@/app/components/shared/date/hu-date';

const MIN_TERM_LENGTH = 2;

/**
 * Picks exactly one student: an existing one from the search, or a new one by name.
 * Bind it like an input: `formControlName="student"`. The value is the picked student, or null.
 * The class is not asked for here: the form records the class for its own date.
 */
@Component({
  selector: 'app-student-search',
  standalone: true,
  imports: [ReactiveFormsModule, FormsModule, HuDatePipe],
  templateUrl: './student-search.component.html',
  styleUrls: ['./student-search.component.css'],
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => StudentSearchComponent), multi: true }],
})
export class StudentSearchComponent implements ControlValueAccessor {
  @Input() placeholder = 'Kezdje el gépelni a tanuló nevét…';
  @Input() inputId = 'studentSearch';

  private studentService = inject(StudentService);

  student: StudentSearchResult | null = null;
  disabled = false;

  readonly searchControl = new FormControl('', { nonNullable: true });
  results: StudentSearchResult[] = [];
  searched = false;
  isLoading = false;
  /** The typed name, split for a new student; editable before adding. */
  newStudent = { lastName: '', firstName: '' };

  private onChange: (value: StudentSearchResult | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  constructor() {
    this.searchControl.valueChanges.pipe(
      map(term => term.trim()),
      debounceTime(300),
      distinctUntilChanged(),
      tap(term => {
        this.newStudent = splitName(term);
        this.searched = false;
        this.results = [];
        this.isLoading = term.length >= MIN_TERM_LENGTH;
      }),
      switchMap(term => term.length < MIN_TERM_LENGTH
        ? of(null)
        : this.studentService.searchStudents(term).pipe(catchError(() => of([])))),
      takeUntilDestroyed(inject(DestroyRef)),
    ).subscribe(results => {
      this.isLoading = false;
      if (results) {
        this.results = results;
        this.searched = true;
      }
    });
  }

  get canAddNew(): boolean {
    return !!this.newStudent.lastName.trim() && !!this.newStudent.firstName.trim();
  }

  pick(student: StudentSearchResult): void {
    this.setStudent(student);
  }

  addNew(): void {
    if (!this.canAddNew) {
      return;
    }
    const lastName = this.newStudent.lastName.trim();
    const firstName = this.newStudent.firstName.trim();
    this.setStudent({
      id: undefined,
      lastName,
      firstName,
      fullName: `${lastName} ${firstName}`,
      participations: [],
      isNew: true,
    } as StudentSearchResult);
  }

  change(): void {
    this.setStudent(null);
  }

  markTouched(): void {
    this.onTouched();
  }

  name(student: StudentSearchResult): string {
    return `${student.lastName ?? ''} ${student.firstName ?? ''}`.trim();
  }

  /** "9. c (2026/27)" from the most recent recorded class, or '' if none is known. */
  latestClass(student: StudentSearchResult): string {
    return formatClass(student.currentClassYear, student.currentClassLetter, student.currentSchoolYear);
  }

  latestParticipation(student: StudentSearchResult) {
    return [...(student.participations ?? [])]
      .sort((a, b) => new Date(b.competitionDate).getTime() - new Date(a.competitionDate).getTime())[0] ?? null;
  }

  writeValue(student: StudentSearchResult | null): void {
    this.student = student ?? null;
  }

  registerOnChange(fn: (value: StudentSearchResult | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled = isDisabled;
  }

  private setStudent(student: StudentSearchResult | null): void {
    this.student = student;
    this.searchControl.setValue('');
    this.results = [];
    this.searched = false;
    this.newStudent = { lastName: '', firstName: '' };
    this.onChange(student);
    if (student) {
      this.onTouched();
    }
  }
}

/** Hungarian order: family name first, the rest is the given name. */
function splitName(term: string): { lastName: string; firstName: string } {
  const [lastName = '', ...firstNames] = term.split(/\s+/).filter(Boolean);
  return { lastName, firstName: firstNames.join(' ') };
}
