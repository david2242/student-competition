import { Component } from '@angular/core';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';
import { StudentSearchComponent } from './student-search.component';
import { StudentService } from '@/app/services/student.service';
import { StudentSearchResult } from '@/app/models/student.model';

const existing: StudentSearchResult = {
  id: 7,
  firstName: 'László',
  lastName: 'Bodri',
  fullName: 'Bodri László',
  participations: [],
  languageExams: [],
  currentClassYear: 9,
  currentClassLetter: 'c',
  currentSchoolYear: 2026,
} as StudentSearchResult;

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, StudentSearchComponent],
  template: '<app-student-search [formControl]="student" />',
})
class HostComponent {
  student = new FormControl<StudentSearchResult | null>(null);
}

describe('StudentSearchComponent (one student)', () => {
  let fixture: ComponentFixture<HostComponent>;
  let host: HostComponent;
  let studentService: { searchStudents: jest.Mock };

  const el = (selector: string): HTMLElement | null =>
    fixture.debugElement.query(By.css(selector))?.nativeElement ?? null;

  const typeSearch = (term: string) => {
    const input = el('[data-test="student-search-input"]') as HTMLInputElement;
    input.value = term;
    input.dispatchEvent(new Event('input'));
    tick(300);
    fixture.detectChanges();
  };

  beforeEach(async () => {
    studentService = { searchStudents: jest.fn().mockReturnValue(of([existing])) };
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [{ provide: StudentService, useValue: studentService }],
    }).compileComponents();

    fixture = TestBed.createComponent(HostComponent);
    host = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('does not search for fewer than 2 characters', fakeAsync(() => {
    typeSearch('B');
    expect(studentService.searchStudents).not.toHaveBeenCalled();
    expect(el('[data-test="student-search-results"]')).toBeNull();
  }));

  it('lists the matching students with their latest known class', fakeAsync(() => {
    typeSearch('Bodri');
    expect(studentService.searchStudents).toHaveBeenCalledWith('Bodri');
    const results = el('[data-test="student-search-results"]')!;
    expect(results.textContent).toContain('Bodri László');
    expect(results.textContent).toContain('9. c (2026/27)');
  }));

  it('picking an existing student sets the form value and replaces the search with the student card', fakeAsync(() => {
    typeSearch('Bodri');
    (el('[data-test="student-result"]') as HTMLButtonElement).click();
    tick(300);
    fixture.detectChanges();

    expect(host.student.value?.id).toBe(7);
    expect(host.student.touched).toBe(true);
    expect(el('[data-test="student-search-input"]')).toBeNull();
    expect(el('[data-test="selected-student"]')!.textContent).toContain('Bodri László');
  }));

  it('offers the typed name as a new student, family name first, without asking for the class', fakeAsync(() => {
    studentService.searchStudents.mockReturnValue(of([]));
    typeSearch('Nagy Dávid');

    const lastName = el('[data-test="new-student-last-name"]') as HTMLInputElement;
    const firstName = el('[data-test="new-student-first-name"]') as HTMLInputElement;
    tick();
    expect(lastName.value).toBe('Nagy');
    expect(firstName.value).toBe('Dávid');
    expect(el('[data-test="new-student"] select')).toBeNull();

    (el('[data-test="new-student-add"]') as HTMLButtonElement).click();
    tick(300);
    fixture.detectChanges();

    expect(host.student.value).toEqual(expect.objectContaining({ id: undefined, lastName: 'Nagy', firstName: 'Dávid', isNew: true }));
    expect(el('[data-test="selected-student"]')!.textContent).toContain('Nagy Dávid');
    expect(el('[data-test="selected-student"]')!.textContent).toContain('Új tanuló');
  }));

  it('"Másik tanuló" clears the value and brings the search back', fakeAsync(() => {
    host.student.setValue(existing);
    fixture.detectChanges();

    (el('[data-test="change-student"]') as HTMLButtonElement).click();
    tick(300);
    fixture.detectChanges();

    expect(host.student.value).toBeNull();
    expect(el('[data-test="student-search-input"]')).not.toBeNull();
  }));

  it('shows a student set from the form (e.g. a loaded exam)', () => {
    host.student.setValue(existing);
    fixture.detectChanges();
    expect(el('[data-test="selected-student"]')!.textContent).toContain('Bodri László');
  });

  it('hides "Másik tanuló" when the control is disabled', () => {
    host.student.setValue(existing);
    host.student.disable();
    fixture.detectChanges();
    expect(el('[data-test="change-student"]')).toBeNull();
  });
});
