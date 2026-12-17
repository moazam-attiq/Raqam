import dayjs from 'dayjs'
import { API_DATE_FORMAT, parseApiDate, toApiDate } from '@/lib/dates'

export const periodKeys = ['this-month', 'last-month', 'this-year', 'custom'] as const
export type PeriodKey = (typeof periodKeys)[number]

export const periodLabels: Record<PeriodKey, string> = {
  'this-month': 'This month',
  'last-month': 'Last month',
  'this-year': 'This year',
  custom: 'Custom range',
}

export const DEFAULT_PERIOD: PeriodKey = 'this-month'

/** The API refuses a range of 3660 days or more, and dates before 2000 (D054). */
export const MAX_RANGE_DAYS = 3660
export const MIN_DATE = '2000-01-01'

export interface Period {
  key: PeriodKey
  /** Inclusive, in API format. */
  from: string
  to: string
}

/** A whole calendar month or year, so the previous period is a like-for-like stretch of time. */
function preset(key: Exclude<PeriodKey, 'custom'>, today: string): Period {
  const now = dayjs(today, API_DATE_FORMAT)
  switch (key) {
    case 'this-month':
      return { key, from: toApiDate(now.startOf('month')), to: toApiDate(now.endOf('month')) }
    case 'last-month': {
      const last = now.subtract(1, 'month')
      return { key, from: toApiDate(last.startOf('month')), to: toApiDate(last.endOf('month')) }
    }
    case 'this-year':
      return { key, from: toApiDate(now.startOf('year')), to: toApiDate(now.endOf('year')) }
  }
}

/** True when the range is one the API accepts and that does not reach past today (no transaction can, D051). */
export function isValidRange(from: string, to: string, today: string): boolean {
  const start = parseApiDate(from)
  const end = parseApiDate(to)
  if (!start || !end) {
    return false
  }
  return from >= MIN_DATE && from <= to && to <= today && end.diff(start, 'day') < MAX_RANGE_DAYS
}

/** What the custom range starts as when chosen: the month so far. */
export function defaultCustomRange(today: string): { from: string; to: string } {
  return { from: toApiDate(dayjs(today, API_DATE_FORMAT).startOf('month')), to: today }
}

/**
 * The period held in the address (`?period=last-month`, `?period=custom&from=...&to=...`), so a view
 * can be reloaded or shared. Anything missing or invalid falls back to this month.
 */
export function resolvePeriod(params: URLSearchParams, today: string): Period {
  const key = params.get('period')
  if (key === 'custom') {
    const from = params.get('from') ?? ''
    const to = params.get('to') ?? ''
    if (isValidRange(from, to, today)) {
      return { key: 'custom', from, to }
    }
  }
  if (key === 'last-month' || key === 'this-year') {
    return preset(key, today)
  }
  return preset('this-month', today)
}

/** The address parameters for a period; the default is left out. */
export function periodParams(period: Period): Record<string, string> {
  if (period.key === 'custom') {
    return { period: 'custom', from: period.from, to: period.to }
  }
  return period.key === DEFAULT_PERIOD ? {} : { period: period.key }
}

export function presetPeriod(key: Exclude<PeriodKey, 'custom'>, today: string): Period {
  return preset(key, today)
}
