import {
  formatActivityTime,
  formatCatalogDate,
  formatDayHeading,
  formatDaysUntil,
  formatEpisodeCode,
  formatNumber,
  getInitials,
  localDateKey,
  parseLocalDateTimeInput,
  toLocalDateTimeInput,
} from '@/lib/format';

// TZ is fixed to America/Sao_Paulo (UTC-3) in jest.config.js.
describe('pt-BR formatting', () => {
  it('formats catalog dates without shifting the day', () => {
    expect(formatCatalogDate('2024-03-01')).toBe('1 de mar. de 2024');
  });

  it('formats numbers with pt-BR separators', () => {
    expect(formatNumber(1234.5, { maximumFractionDigits: 1 })).toBe('1.234,5');
  });

  it('formats the episode code', () => {
    expect(formatEpisodeCode(2, 8)).toBe('T2 E8');
    expect(formatEpisodeCode(3)).toBe('T3');
  });

  it('uses the local day for keys and headings', () => {
    const now = new Date('2030-06-15T12:00:00-03:00');
    expect(localDateKey(new Date('2030-06-16T01:00:00Z'))).toBe('2030-06-15');
    expect(formatDayHeading('2030-06-15T08:00:00-03:00', now)).toBe('Hoje');
    expect(formatDayHeading('2030-06-14T08:00:00-03:00', now)).toBe('Ontem');
    expect(formatDayHeading('2030-06-10T08:00:00-03:00', now)).toBe('10 de junho de 2030');
  });

  it('describes recent activity in relative words', () => {
    jest.useFakeTimers().setSystemTime(new Date('2030-06-15T12:00:00Z'));
    expect(formatActivityTime('2030-06-15T11:59:40Z')).toBe('Agora');
    expect(formatActivityTime('2030-06-15T11:55:00Z')).toBe('Há 5 min');
    expect(formatActivityTime('2030-06-15T09:00:00Z')).toBe('Há 3 h');
    jest.useRealTimers();
  });

  it('round-trips the local date-time text used by the watch-date editor', () => {
    const iso = parseLocalDateTimeInput('15/06/2030 20:30');
    expect(iso).toBe('2030-06-15T23:30:00.000Z');
    expect(toLocalDateTimeInput(iso!)).toBe('15/06/2030 20:30');
  });

  it('rejects impossible or malformed dates', () => {
    expect(parseLocalDateTimeInput('31/02/2030 10:00')).toBeNull();
    expect(parseLocalDateTimeInput('2030-06-15 10:00')).toBeNull();
    expect(parseLocalDateTimeInput('15/06/2030 24:00')).toBeNull();
  });

  it('uses the first letter of the name, or the fallback', () => {
    expect(getInitials(' ana souza')).toBe('A');
    expect(getInitials('', 'R')).toBe('R');
  });
});

describe('formatDaysUntil (spec 0033, R8)', () => {
  // 23:30 local on 30/11: the next day is "Amanhã" even with half an hour left.
  const lateEvening = new Date(2030, 10, 30, 23, 30);

  it.each([
    ['2030-11-30', 'Hoje'],
    ['2030-12-01', 'Amanhã'],
    ['2030-12-03', 'Em 3 dias'],
    ['2031-01-01', 'Em 32 dias'],
    ['2030-11-29', 'Hoje'],
  ])('%s reads as %s', (dateKey, expected) => {
    expect(formatDaysUntil(dateKey, lateEvening)).toBe(expected);
  });
});
