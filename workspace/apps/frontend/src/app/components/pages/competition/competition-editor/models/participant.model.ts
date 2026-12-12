import { StudentLanguageExam } from '@/app/models/student.model';

// Participant in the context of a competition
export interface CompetitionParticipant {
  studentId?: number;   // Defined for existing students, undefined for new participants
  firstName: string;    // Required for new participants
  lastName: string;     // Required for new participants
  classYear: number;
  classLetter: string;
}

// Search result for existing students
export interface StudentSearchResult {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  participations: StudentParticipation[];
  languageExams?: StudentLanguageExam[];
  /** Most recent recorded class, from a competition participation or a language exam. */
  currentClassYear?: number | null;
  currentClassLetter?: string | null;
  currentSchoolYear?: number | null;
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

// Type guard to check if a participant is an existing student
export function isExistingStudent(participant: CompetitionParticipant): participant is CompetitionParticipant & { studentId: number } {
  return participant.studentId !== undefined;
}
