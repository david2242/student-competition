/** An entry of an admin-managed list: a subject or a teacher. Archived entries stay on old records. */
export interface ReferenceItem {
  id: number;
  name: string;
  isArchived: boolean;
}

/** The two admin-managed lists, named after their API path. */
export type ReferenceListKind = 'subjects' | 'teachers';

/**
 * What a picker on a record may offer: every active entry, plus the archived entries the record
 * already had when it was loaded (they may stay, but cannot be chosen anew).
 */
export function pickerOptions(active: ReferenceItem[], alreadyOnRecord: ReferenceItem[]): ReferenceItem[] {
  const archivedOnRecord = alreadyOnRecord.filter(item => item.isArchived && !active.some(a => a.id === item.id));
  return [...active, ...archivedOnRecord].sort(byHungarianName);
}

export function byHungarianName(a: ReferenceItem, b: ReferenceItem): number {
  return a.name.localeCompare(b.name, 'hu');
}
