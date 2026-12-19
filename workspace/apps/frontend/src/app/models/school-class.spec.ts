import { formatClass } from './school-class';

describe('formatClass', () => {
  it('formats class year and letter', () => {
    expect(formatClass(9, 'c')).toBe('9. c');
  });

  it('adds the school year when known', () => {
    expect(formatClass(9, 'c', 2026)).toBe('9. c (2026/27)');
  });

  it('returns an empty string when the class is not known', () => {
    expect(formatClass(null, null, 2026)).toBe('');
    expect(formatClass(9, undefined)).toBe('');
  });
});
