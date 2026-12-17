import dayjs from 'dayjs'
import { formatPkr, sumMoney } from '@/lib/money'
import type { CategorySpending, MonthlyTotals } from './dashboard-api'

export interface Change {
  direction: 'up' | 'down' | 'flat'
  /** "Up 12.5%", "Down from Rs 200.00", "No change". Never "Infinity%" when the earlier figure is 0. */
  text: string
}

/**
 * How a figure moved against the previous period. The server leaves this to the client (D054), and
 * the previous figure can be 0, so a percentage is only given when there is something to divide by.
 * A negative previous figure (a net loss) is measured against its size, so improving reads as "Up".
 */
export function changeBetween(current: number, previous: number): Change {
  const difference = sumMoney([current, -previous])
  if (difference === 0) {
    return { direction: 'flat', text: 'No change' }
  }
  const direction = difference > 0 ? 'up' : 'down'
  const word = direction === 'up' ? 'Up' : 'Down'
  if (previous === 0) {
    return { direction, text: `${word} from ${formatPkr(0)}` }
  }
  const percent = (Math.abs(difference) / Math.abs(previous)) * 100
  return { direction, text: `${word} ${percent.toFixed(1)}%` }
}

export interface CategoryRow {
  key: string
  name: string
  amount: number
  percent: number
  /** Share of the largest row, 0 to 100, for the bar length. */
  width: number
}

const MAX_ROWS = 8

/**
 * The ranked rows for the category chart: the largest few, then one "Other categories" row for the
 * tail so the list stays readable. The server's percentages are kept; the folded row's is worked out
 * the same way (truncated to 2 decimals).
 */
export function categoryRows(categories: CategorySpending[]): CategoryRow[] {
  const rows: Omit<CategoryRow, 'width'>[] = categories.map((category) => ({
    key: category.categoryId,
    name: category.name,
    amount: category.amount,
    percent: category.percentOfExpense,
  }))

  if (rows.length > MAX_ROWS) {
    const total = sumMoney(categories.map((category) => category.amount))
    const tail = categories.slice(MAX_ROWS - 1)
    const amount = sumMoney(tail.map((category) => category.amount))
    rows.splice(MAX_ROWS - 1, rows.length, {
      key: 'other',
      name: `Other categories (${tail.length})`,
      amount,
      percent: total === 0 ? 0 : Math.floor((amount / total) * 10000) / 100,
    })
  }

  const largest = Math.max(...rows.map((row) => row.amount), 0)
  return rows.map((row) => ({ ...row, width: largest === 0 ? 0 : (row.amount / largest) * 100 }))
}

/** "12%" for the list: a whole number, or one decimal when under 10; a sliver is "<0.1%", never "0%". */
export function sharePercent(percent: number): string {
  if (percent > 0 && percent < 0.1) {
    return '<0.1%'
  }
  return percent >= 10 ? `${Math.floor(percent)}%` : `${(Math.floor(percent * 10) / 10).toString()}%`
}

/** A round upper bound and ticks for the monthly chart's axis: 0, step, 2 steps ... up to at least `max`. */
export function axisTicks(max: number, count = 4): number[] {
  if (max <= 0) {
    return [0]
  }
  const rough = max / count
  const magnitude = 10 ** Math.floor(Math.log10(rough))
  const step = [1, 2, 5, 10].map((multiple) => multiple * magnitude).find((candidate) => candidate >= rough)!
  const top = Math.ceil(max / step)
  return Array.from({ length: top + 1 }, (_, index) => index * step)
}

const compact = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 })

/** "50K", "1.2M": short enough for an axis. */
export function compactAmount(value: number): string {
  return compact.format(value)
}

/** "Nov 2026" for a monthly row. */
export function monthName(row: Pick<MonthlyTotals, 'year' | 'month'>): string {
  return dayjs(new Date(row.year, row.month - 1, 1)).format('MMM YYYY')
}

/** "Nov" for the chart's axis. */
export function shortMonthName(row: Pick<MonthlyTotals, 'year' | 'month'>): string {
  return dayjs(new Date(row.year, row.month - 1, 1)).format('MMM')
}
