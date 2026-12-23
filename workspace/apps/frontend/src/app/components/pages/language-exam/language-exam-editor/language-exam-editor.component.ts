import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { HU_DATE_PLACEHOLDER, HU_FLATPICKR_DEFAULTS, HuDatePipe } from '@/app/components/shared/date/hu-date';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BehaviorSubject, combineLatest, map } from 'rxjs';

import { LanguageExamService, buildLanguageExamPayload } from '@/app/services/language-exam.service';
import { CLASS_LETTERS, CLASS_YEARS, formatClass } from '@/app/models/school-class';
import { LanguageExam, EXAM_LANGUAGES, EXAM_LEVELS, EXAM_TYPES, EXAM_BODIES } from '@/app/models/language-exam.model';
import { NotificationService } from '@/app/services/notification.service';
import { ReferenceListService } from '@/app/services/reference-list.service';
import { ReferenceItem, pickerOptions } from '@/app/models/reference-item.model';
import { AuthService } from '@/app/services/auth.service';
import { Role } from '@/app/models/current-user';
import { StudentSearchComponent } from '@/app/components/shared/student-search/student-search.component';
import { StudentSearchResult } from '@/app/models/student.model';
import { FlatpickrDirective, provideFlatpickrDefaults } from 'angularx-flatpickr';
import { dateValidatorsForRole, isInCurrentSchoolYear, parseLocalDate } from '../../competition/competition-editor/schoolYearValidator';

@Component({
  selector: 'app-language-exam-editor',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, StudentSearchComponent, FlatpickrDirective, HuDatePipe],
  templateUrl: './language-exam-editor.component.html',
  styleUrl: './language-exam-editor.component.css',
  providers: [provideFlatpickrDefaults(HU_FLATPICKR_DEFAULTS)]
})
export class LanguageExamEditorComponent implements OnInit {
  protected readonly datePlaceholder = HU_DATE_PLACEHOLDER;

  private destroyRef = inject(DestroyRef);
  private fb = inject(FormBuilder);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private service = inject(LanguageExamService);
  private notification = inject(NotificationService);
  private authService = inject(AuthService);
  private referenceLists = inject(ReferenceListService);

  id: number | null = null;
  $displayMode = new BehaviorSubject<'show' | 'edit'>('show');
  private exam$ = new BehaviorSubject<LanguageExam | null>(null);
  userRole: Role = Role.VIEWER;
  isLoading = false;

  readonly languages = EXAM_LANGUAGES;
  readonly levels = EXAM_LEVELS;
  readonly types = EXAM_TYPES;
  readonly examBodies = EXAM_BODIES;
  readonly classYears = CLASS_YEARS;
  readonly classLetters = CLASS_LETTERS;

  protected readonly Role = Role;

  form: FormGroup = this.fb.group({
    /** Existing student (has id) or a new one to be created from the name (no id). */
    student:     [null as StudentSearchResult | null, Validators.required],
    /** The student's class at the time of the exam. */
    classYear:   [null as number | null, Validators.required],
    classLetter: [null as string | null, Validators.required],
    language:  ['', Validators.required],
    level:     ['', Validators.required],
    type:      ['', Validators.required],
    teacherId: [null as number | null, Validators.required],
    date:      ['', Validators.required],
    examBody:  ['', Validators.required],
  });

  private activeTeachers$ = new BehaviorSubject<ReferenceItem[]>([]);

  /** Active teachers, plus the archived one this exam already had: it may stay. */
  teacherOptions$ = combineLatest([this.activeTeachers$, this.exam$]).pipe(
    map(([active, exam]) => pickerOptions(active, exam ? [exam.teacher] : []))
  );

  isModifiable$ = combineLatest([this.authService.$currentUser, this.exam$]).pipe(
    map(([user, exam]) => {
      if (!user) return false;
      if (user.role === Role.ADMIN) return true;
      if (user.role === Role.CONTRIBUTOR) {
        if (!exam) return true; // new exam
        return exam.creatorId === user.id && isInCurrentSchoolYear(parseLocalDate(exam.date));
      }
      return false;
    })
  );

  ngOnInit(): void {
    this.id = this.resolveId();
    this.subscribeToCurrentUser();
    this.referenceLists.getAll('teachers').subscribe({
      next: items => this.activeTeachers$.next(items),
      error: () => this.notification.error('Nem sikerült betölteni a tanárok listáját!'),
    });
    this.prefillClassFromStudent();

    if (this.id) {
      this.$displayMode.next('show');
      this.service.get(this.id).subscribe({
        next: (exam) => this.onExamLoaded(exam),
        error: () => {
          this.notification.error('Nem sikerült betölteni a nyelvvizsgát!');
          this.router.navigate(['/language-exams']);
        }
      });
    } else {
      this.$displayMode.next('edit');
    }

    this.$displayMode.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(mode => {
      if (mode === 'show') {
        this.form.disable();
      } else {
        this.form.enable();
      }
    });
  }

  /**
   * Picking an existing student prefills the class with their most recent known class; it stays editable.
   * "Másik tanuló" clears the student: no "required" warning while the user is still searching.
   */
  private prefillClassFromStudent(): void {
    const studentControl = this.form.controls['student'];
    studentControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((student: StudentSearchResult | null) => {
      if (!student) {
        studentControl.markAsUntouched();
      } else if (student.currentClassYear && student.currentClassLetter) {
        this.form.patchValue({ classYear: student.currentClassYear, classLetter: student.currentClassLetter.toLowerCase() });
      }
    });
  }

  private resolveId(): number | null {
    const param = this.route.snapshot.paramMap.get('id');
    return param ? +param : null;
  }

  private subscribeToCurrentUser(): void {
    this.authService.$currentUser.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(user => {
      this.userRole = user?.role || Role.VIEWER;
      const dateControl = this.form.controls['date'];
      dateControl.setValidators(dateValidatorsForRole(this.userRole));
      dateControl.updateValueAndValidity();
    });
  }

  private onExamLoaded(exam: LanguageExam): void {
    this.exam$.next(exam);
    const student = {
      id: exam.studentId,
      studentId: exam.studentId,
      firstName: exam.studentFirstName,
      lastName:  exam.studentLastName,
      classYear: exam.classYear ?? undefined,
      classLetter: exam.classLetter ?? undefined,
      participations: [],
      fullName: `${exam.studentFirstName} ${exam.studentLastName}`,
    } as StudentSearchResult;

    this.form.patchValue({
      student,
      classYear:   exam.classYear ?? null,
      classLetter: exam.classLetter ?? null,
      language:    exam.language,
      level:       exam.level,
      type:        exam.type,
      teacherId:   exam.teacher.id,
      date:        exam.date,
      examBody:    exam.examBody,
    });
    this.form.disable();
  }

  /** The exam as loaded; null for a new one. */
  get exam(): LanguageExam | null {
    return this.exam$.getValue();
  }

  /** Read-only label, e.g. "Bodri László – 9. c (2025/26)". */
  get studentLabel(): string {
    const student = this.form.get('student')?.value as StudentSearchResult | null;
    if (!student) {
      return '';
    }
    const name = `${student.lastName} ${student.firstName}`;
    const schoolClass = formatClass(this.form.get('classYear')?.value, this.form.get('classLetter')?.value, this.exam$.getValue()?.schoolYear);
    return schoolClass ? `${name} – ${schoolClass}` : name;
  }

  editMode(): void {
    this.$displayMode.next('edit');
  }

  cancelEdit(): void {
    const exam = this.exam$.getValue();
    if (exam) {
      this.onExamLoaded(exam);
    }
    this.$displayMode.next('show');
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isLoading = true;
    const data = buildLanguageExamPayload(this.form.getRawValue());

    const request$ = this.id
      ? this.service.update(this.id, data)
      : this.service.create(data);

    request$.subscribe({
      next: (exam) => {
        this.notification.success(this.id ? 'A nyelvvizsga sikeresen frissítve!' : 'A nyelvvizsga sikeresen rögzítve!');
        if (!this.id) {
          this.router.navigate(['/language-exams', exam.id]);
        } else {
          this.onExamLoaded(exam);
          this.$displayMode.next('show');
        }
        this.isLoading = false;
      },
      error: (err) => {
        console.error(err);
        const reason = err instanceof Error && err.message ? ` ${err.message}` : '';
        this.notification.error(`Hiba történt a mentés során.${reason}`);
        this.isLoading = false;
      }
    });
  }

  deleteExam(): void {
    if (this.id == null) return;
    if (!window.confirm('Biztosan törölni szeretné ezt a nyelvvizsgát?')) return;

    this.service.delete(this.id).subscribe({
      next: () => {
        this.notification.success('A nyelvvizsga sikeresen törölve!');
        this.router.navigate(['/language-exams']);
      },
      error: () => this.notification.error('Hiba történt a törlés során.')
    });
  }
}
