import { getWaterfallPeriodKind, getWaterfallPeriodRanges } from './pe-waterfall-period';

describe('getWaterfallPeriodRanges', () => {
  it('creates two single-day periods for day-to-day comparison', () => {
    const ranges = getWaterfallPeriodRanges('daily', new Date(2026, 11, 2, 15));

    expect(ranges.period1Start.getTime()).toBe(new Date(2026, 10, 30).getTime());
    expect(ranges.period1End.getTime()).toBe(new Date(2026, 10, 30).getTime());
    expect(ranges.period2Start.getTime()).toBe(new Date(2026, 11, 1).getTime());
    expect(ranges.period2End.getTime()).toBe(new Date(2026, 11, 1).getTime());
  });

  it('creates two consecutive seven-day periods for weekly comparison', () => {
    const ranges = getWaterfallPeriodRanges('weekly', new Date(2026, 11, 2, 15));

    expect(ranges.period1Start.getTime()).toBe(new Date(2026, 10, 18).getTime());
    expect(ranges.period1End.getTime()).toBe(new Date(2026, 10, 24).getTime());
    expect(ranges.period2Start.getTime()).toBe(new Date(2026, 10, 25).getTime());
    expect(ranges.period2End.getTime()).toBe(new Date(2026, 11, 1).getTime());
  });

  it('detects daily, weekly, and custom ranges from the selected dates', () => {
    const daily = getWaterfallPeriodRanges('daily', new Date(2026, 11, 2));
    const weekly = getWaterfallPeriodRanges('weekly', new Date(2026, 11, 2));

    expect(getWaterfallPeriodKind(
      daily.period1Start, daily.period1End, daily.period2Start, daily.period2End
    )).toBe('daily');
    expect(getWaterfallPeriodKind(
      weekly.period1Start, weekly.period1End, weekly.period2Start, weekly.period2End
    )).toBe('weekly');
    expect(getWaterfallPeriodKind(
      new Date(2026, 10, 28), new Date(2026, 10, 30),
      new Date(2026, 11, 1), new Date(2026, 11, 2)
    )).toBe('custom');
  });
});
