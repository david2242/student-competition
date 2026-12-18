import { formatHuDate, HuDatePipe } from './hu-date';

describe('formatHuDate', () => {
  it('formats an ISO date the Hungarian way', () => {
    expect(formatHuDate('2026-10-15')).toBe('2026. 10. 15.');
  });

  it('ignores a time part', () => {
    expect(formatHuDate('2026-03-01T00:00:00')).toBe('2026. 03. 01.');
  });

  it('returns an empty string for missing values', () => {
    expect(formatHuDate(null)).toBe('');
    expect(formatHuDate(undefined)).toBe('');
    expect(formatHuDate('')).toBe('');
  });

  it('passes unknown formats through unchanged', () => {
    expect(formatHuDate('nem dátum')).toBe('nem dátum');
  });
});

describe('HuDatePipe', () => {
  it('formats like formatHuDate', () => {
    expect(new HuDatePipe().transform('2026-10-15')).toBe('2026. 10. 15.');
  });
});
