import { Student } from "@/app/models/student.model";
import { ReferenceItem } from "@/app/models/reference-item.model";

export interface Result {
  position: number | null;
  specialPrize: boolean;
  compliment: boolean;
  nextRound: boolean;
}

export interface Competition {
  id?: number;
  created?: string;
  creatorId?: string;
  name: string;
  location: string;
  /** At least one; entries of the admin-managed subject list (archived ones may stay on old records). */
  subjects: ReferenceItem[];
  teachers: ReferenceItem[];
  date: string;
  level: Level | null;
  round: Round | null;
  forms: (Form | null)[];
  result: Result;
  other: string;
  participants: Student[];
}

export enum Level {
  Local     = 'LOCAL',
  Regional  = 'REGIONAL',
  State     = 'STATE',
  National  = 'NATIONAL',
}

export enum Round {
  School = 'SCHOOL',
  Regional = 'REGIONAL',
  State = 'STATE',
  National = 'NATIONAL',
  OktvRoundOne = 'OKTV_ROUND_ONE',
  OktvRoundTwo = 'OKTV_ROUND_TWO',
  OktvFinal = 'OKTV_FINAL',
}

export enum Form {
  Written = 'WRITTEN',
  Oral = 'ORAL',
  Sport = 'SPORT',
  Submission = 'SUBMISSION',
}
