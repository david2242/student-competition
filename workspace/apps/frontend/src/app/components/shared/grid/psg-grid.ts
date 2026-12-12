import { themeQuartz } from 'ag-grid-community';
import type { ColDef } from 'ag-grid-community';

/**
 * Shared ag-Grid look for every list in the app. Colours follow the Bootstrap theme
 * (src/styles/_theme.scss); keep accentColor in step with $psg-primary.
 */
export const psgGridTheme = themeQuartz.withParams({
  accentColor: '#1e5aa8',
  fontFamily: 'inherit',
  fontSize: 16,
  dataFontSize: 16,
  headerFontSize: 15,
  headerFontWeight: 600,
  headerTextColor: '#374151',
  headerBackgroundColor: '#f3f5f9',
  foregroundColor: '#1f2937',
  borderColor: '#e3e7ee',
  rowBorder: { color: '#eef1f5' },
  columnBorder: false,
  headerColumnBorder: false,
  oddRowBackgroundColor: '#ffffff',
  rowHoverColor: '#eef4fc',
  rowHeight: 52,
  headerHeight: 48,
  cellHorizontalPadding: 16,
  wrapperBorderRadius: 14,
  borderRadius: 8,
});

/** Column defaults for clickable lists: sortable and filterable, without always-visible icon noise. */
export const PSG_DEFAULT_COL_DEF = {
  sortable: true,
  filter: true,
  resizable: true,
} satisfies ColDef;

/** "2026-10-15" → "2026. 10. 15." (Hungarian date format); other values pass through. */
export function formatHuDate(value: unknown): string {
  if (value == null || value === '') return '';
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(value));
  return match ? `${match[1]}. ${match[2]}. ${match[3]}.` : String(value);
}

/** Hungarian texts for the grid's built-in UI (filter menu, empty and loading states). */
export const PSG_GRID_LOCALE_TEXT: Record<string, string> = {
  noRowsToShow: 'Nincs megjeleníthető adat',
  loadingOoo: 'Betöltés…',
  filterOoo: 'Szűrés…',
  searchOoo: 'Keresés…',
  selectAll: 'Összes kijelölése',
  equals: 'Egyenlő',
  notEqual: 'Nem egyenlő',
  contains: 'Tartalmazza',
  notContains: 'Nem tartalmazza',
  startsWith: 'Ezzel kezdődik',
  endsWith: 'Ezzel végződik',
  blank: 'Üres',
  notBlank: 'Nem üres',
  lessThan: 'Kisebb mint',
  greaterThan: 'Nagyobb mint',
  lessThanOrEqual: 'Kisebb vagy egyenlő',
  greaterThanOrEqual: 'Nagyobb vagy egyenlő',
  inRange: 'Tartományban',
  inRangeStart: 'Ettől',
  inRangeEnd: 'Eddig',
  andCondition: 'ÉS',
  orCondition: 'VAGY',
  applyFilter: 'Alkalmaz',
  resetFilter: 'Visszaállítás',
  clearFilter: 'Törlés',
  cancelFilter: 'Mégse',
  sortAscending: 'Növekvő sorrend',
  sortDescending: 'Csökkenő sorrend',
  sortUnSort: 'Rendezés törlése',
  ariaFilterInput: 'Szűrő mező',
  ariaSortableColumn: 'Kattintson a rendezéshez',
};
