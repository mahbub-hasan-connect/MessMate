// Comparing a month with the one before it.
import { monthLabel, todayIso } from './format'

export interface Trend {
  /** Change in percent, e.g. 12.5 or -4. */
  percent: number
  /** What it is compared with, e.g. "November, first 24 days". */
  against: string
  /** For money spent, more is bad (red); for money collected, more is good (green). */
  moreIs: 'good' | 'bad'
}

export const previousMonth = (year: number, month: number) =>
  month === 1 ? { year: year - 1, month: 12 } : { year, month: month - 1 }

const daysIn = (year: number, month: number) => new Date(year, month, 0).getDate()

/**
 * The last day of the month that has data to show: today for the running month, the whole month
 * once it is over, and 0 for a month that has not started.
 */
export function lastDayToShow(year: number, month: number, today = todayIso()) {
  const key = `${year}-${String(month).padStart(2, '0')}`
  if (key > today.slice(0, 7)) return 0
  return key === today.slice(0, 7) ? Number(today.slice(8)) : daysIn(year, month)
}

/** Percent change, or undefined when there is nothing to compare with. */
export function trend(now: number, before: number, against: string, moreIs: Trend['moreIs']): Trend | undefined {
  if (before <= 0) return undefined
  return { percent: ((now - before) / before) * 100, against, moreIs }
}

/** Name of the month before, e.g. "November 2026". */
export const previousMonthLabel = (year: number, month: number) => {
  const previous = previousMonth(year, month)
  return monthLabel(previous.year, previous.month)
}

/** Money spent on days 1 to `day`. */
export const spentUntil = (days: { date: string; amount: number }[], day: number) =>
  days.reduce((sum, d) => (Number(d.date.slice(8)) <= day ? sum + d.amount : sum), 0)

/** Running total for each day 1..length; null after `until`, so the line stops there. */
export function runningTotals(days: { date: string; amount: number }[], length: number, until: number) {
  return Array.from({ length }, (_, i) => (i + 1 <= until ? spentUntil(days, i + 1) : null))
}
