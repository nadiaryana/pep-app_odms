export type PeWaterfallPeriodMode = 'daily' | 'weekly';

export interface PeWaterfallPeriodRanges {
  period1Start: Date;
  period1End: Date;
  period2Start: Date;
  period2End: Date;
}

export type PeWaterfallPeriodKind = 'daily' | 'weekly' | 'custom';

function rangeLengthInDays(start: Date, end: Date): number {
  if (!start || !end || start.getTime() > end.getTime()) return 0;

  const startDay = Date.UTC(start.getFullYear(), start.getMonth(), start.getDate());
  const endDay = Date.UTC(end.getFullYear(), end.getMonth(), end.getDate());
  return Math.round((endDay - startDay) / 86400000) + 1;
}

export function getWaterfallPeriodKind(
  period1Start: Date,
  period1End: Date,
  period2Start: Date,
  period2End: Date
): PeWaterfallPeriodKind {
  const period1Length = rangeLengthInDays(period1Start, period1End);
  const period2Length = rangeLengthInDays(period2Start, period2End);

  if (period1Length === 1 && period2Length === 1) return 'daily';
  if (period1Length === 7 && period2Length === 7) return 'weekly';
  return 'custom';
}

export function getWaterfallPeriodLabel(
  period1Start: Date,
  period1End: Date,
  period2Start: Date,
  period2End: Date
): string {
  const kind = getWaterfallPeriodKind(period1Start, period1End, period2Start, period2End);
  if (kind === 'daily') return 'Day to Day';
  if (kind === 'weekly') return 'Weekly';
  return 'Rentang kustom';
}

export function getWaterfallPeriodRanges(
  mode: PeWaterfallPeriodMode,
  currentDate: Date = new Date()
): PeWaterfallPeriodRanges {
  const today = new Date(currentDate);
  today.setHours(0, 0, 0, 0);

  const daysAgo = (days: number): Date => {
    const date = new Date(today);
    date.setDate(date.getDate() - days);
    return date;
  };

  if (mode === 'weekly') {
    return {
      period1Start: daysAgo(14),
      period1End: daysAgo(8),
      period2Start: daysAgo(7),
      period2End: daysAgo(1)
    };
  }

  return {
    period1Start: daysAgo(2),
    period1End: daysAgo(2),
    period2Start: daysAgo(1),
    period2End: daysAgo(1)
  };
}
