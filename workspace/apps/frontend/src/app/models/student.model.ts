export interface Student {
  studentId?: number;  // For existing students, to match backend DTO
  name?: string;
  class?: string;
  firstName?: string;
  lastName?: string;
  classYear?: number;
  classLetter?: string;
  schoolYear?: number; // For display purposes only, not sent to backend
  isNew?: boolean;
}

export interface StudentSearchResult extends Student {
  id?: number;
  participations: StudentParticipation[];
  languageExams?: StudentLanguageExam[];
  fullName: string;
  /** Most recent recorded class, from a competition participation or a language exam. */
  currentClassYear?: number | null;
  currentClassLetter?: string | null;
  currentSchoolYear?: number | null;
}

export interface StudentLanguageExam {
  id: number;
  language: string;
  level: string;
  date: string;
  classYear?: number | null;
  classLetter?: string | null;
  schoolYear: number;
}

export interface StudentParticipation {
  competitionId: number;
  competitionName: string;
  competitionDate: string;
  classYear: number;
  classLetter: string;
  schoolYear: number;
  createdAt: string;
}

export interface ExistingParticipant {
  studentId: number;
  classYear: number;
  classLetter: string;
}

export interface NewParticipant {
  firstName: string;
  lastName: string;
  classYear: number;
  classLetter: string;
}
