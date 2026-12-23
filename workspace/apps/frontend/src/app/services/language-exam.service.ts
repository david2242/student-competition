import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { LanguageExam } from '@/app/models/language-exam.model';
import { StudentSearchResult } from '@/app/models/student.model';
import { handleBackendResponse, ServerResponse } from '@/app/models/server-response';
import { environment } from '@/environments/environment';

export interface LanguageExamSearchParams {
  studentId?: number;
  studentName?: string;
  language?: string;
  level?: string;
  type?: string;
  teacherId?: number;
  examBody?: string;
  dateFrom?: string;
  dateTo?: string;
  schoolYear?: string;
}

/** The student is either an existing one (studentId) or a new one created from the name. */
export type LanguageExamStudentRef =
  | { studentId: number }
  | { firstName: string; lastName: string };

export type CreateLanguageExamData = LanguageExamStudentRef & {
  classYear: number;
  classLetter: string;
  language: string;
  level: string;
  type: string;
  teacherId: number;
  date: string;
  examBody: string;
};

export interface LanguageExamFormValue {
  student: StudentSearchResult | null;
  classYear: number | string | null;
  classLetter: string | null;
  language: string;
  level: string;
  type: string;
  teacherId: number | null;
  date: string;
  examBody: string;
}

/** Maps the editor's form value to the API payload. A student without an id is a new student. */
export function buildLanguageExamPayload(value: LanguageExamFormValue): CreateLanguageExamData {
  const student = value.student;
  if (!student) {
    throw new Error('A student must be selected');
  }

  const studentRef: LanguageExamStudentRef = student.id != null
    ? { studentId: student.id }
    : { firstName: (student.firstName ?? '').trim(), lastName: (student.lastName ?? '').trim() };

  return {
    ...studentRef,
    classYear: Number(value.classYear),
    classLetter: value.classLetter ?? '',
    language: value.language,
    level: value.level,
    type: value.type,
    teacherId: Number(value.teacherId),
    date: value.date,
    examBody: value.examBody,
  };
}

@Injectable({
  providedIn: 'root'
})
export class LanguageExamService {
  private apiUrl = environment.apiUrl;
  private http = inject(HttpClient);

  getAll() {
    return this.http.get<ServerResponse<LanguageExam[]>>(`${this.apiUrl}/language-exams`).pipe(
      handleBackendResponse<LanguageExam[]>()
    );
  }

  search(params: LanguageExamSearchParams) {
    let httpParams = new HttpParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== null && value !== undefined && value !== '') {
        httpParams = httpParams.set(key, String(value));
      }
    });
    return this.http.get<ServerResponse<LanguageExam[]>>(`${this.apiUrl}/language-exams/search`, { params: httpParams }).pipe(
      handleBackendResponse<LanguageExam[]>()
    );
  }

  get(id: number) {
    return this.http.get<ServerResponse<LanguageExam>>(`${this.apiUrl}/language-exams/${id}`).pipe(
      handleBackendResponse<LanguageExam>()
    );
  }

  create(data: CreateLanguageExamData) {
    return this.http.post<ServerResponse<LanguageExam>>(`${this.apiUrl}/language-exams`, data).pipe(
      handleBackendResponse<LanguageExam>()
    );
  }

  update(id: number, data: CreateLanguageExamData) {
    return this.http.put<ServerResponse<LanguageExam>>(`${this.apiUrl}/language-exams/${id}`, data).pipe(
      handleBackendResponse<LanguageExam>()
    );
  }

  delete(id: number) {
    return this.http.delete<ServerResponse<boolean>>(`${this.apiUrl}/language-exams/${id}`).pipe(
      handleBackendResponse<boolean>()
    );
  }
}
