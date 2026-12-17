import { describe, expect, it } from 'vitest'
import { formatPkr } from '@/lib/money'
import { axisTicks, categoryRows, changeBetween, compactAmount, monthName, sharePercent, shortMonthName } from './dashboard-display'

describe('changeBetween', () => {
  it('gives a percentage up or down against the previous figure', () => {
    expect(changeBetween(1125, 1000)).toEqual({ direction: 'up', text: 'Up 12.5%' })
    expect(changeBetween(750, 1000)).toEqual({ direction: 'down', text: 'Down 25.0%' })
  })

  it('says "No change" when the figures match, including two zeros', () => {
    expect(changeBetween(500, 500)).toEqual({ direction: 'flat', text: 'No change' })
    expect(changeBetween(0, 0)).toEqual({ direction: 'flat', text: 'No change' })
  })

  it('never divides by zero: a previous figure of 0 is "from Rs 0.00"', () => {
    expect(changeBetween(200, 0)).toEqual({ direction: 'up', text: `Up from ${formatPkr(0)}` })
    expect(changeBetween(-200, 0)).toEqual({ direction: 'down', text: `Down from ${formatPkr(0)}` })
  })

  it('measures a move out of a loss against the size of the loss', () => {
    expect(changeBetween(-50, -100)).toEqual({ direction: 'up', text: 'Up 50.0%' })
  })

  it('does not report drift from adding decimals as a change', () => {
    expect(changeBetween(0.1 + 0.2, 0.3)).toEqual({ direction: 'flat', text: 'No change' })
  })
})

const spending = (name: string, amount: number, percentOfExpense: number) => ({ categoryId: name, name, amount, percentOfExpense })

describe('categoryRows', () => {
  it('keeps the server order and sizes each bar against the largest', () => {
    const rows = categoryRows([spending('Food', 600, 60), spending('Fuel', 300, 30), spending('Fun', 100, 10)])
    expect(rows.map((row) => row.name)).toEqual(['Food', 'Fuel', 'Fun'])
    expect(rows.map((row) => row.width)).toEqual([100, 50, (100 / 600) * 100])
  })

  it('gives no width at all when nothing was spent', () => {
    expect(categoryRows([spending('Food', 0, 0)])[0]!.width).toBe(0)
    expect(categoryRows([])).toEqual([])
  })

  it('folds the tail into one row past eight categories, adding exactly', () => {
    const many = Array.from({ length: 10 }, (_, index) => spending(`C${index + 1}`, 100 - index * 10, 10))
    // 100, 90, 80, 70, 60, 50, 40 stay; 30, 20, 10 fold into 60.
    const rows = categoryRows(many)
    expect(rows).toHaveLength(8)
    expect(rows[6]!.name).toBe('C7')
    expect(rows[7]).toMatchObject({ key: 'other', name: 'Other categories (3)', amount: 60 })
    // 60 of 550 is 10.909...%, truncated to 2 decimals like the server does.
    expect(rows[7]!.percent).toBe(10.9)
  })

  it('does not fold exactly eight', () => {
    const eight = Array.from({ length: 8 }, (_, index) => spending(`C${index + 1}`, 10, 12.5))
    expect(categoryRows(eight)).toHaveLength(8)
    expect(categoryRows(eight).some((row) => row.key === 'other')).toBe(false)
  })
})

describe('sharePercent', () => {
  it('shows whole numbers, one decimal under 10, and never rounds a sliver to 0', () => {
    expect(sharePercent(60)).toBe('60%')
    expect(sharePercent(12.99)).toBe('12%')
    expect(sharePercent(5.67)).toBe('5.6%')
    expect(sharePercent(0.04)).toBe('<0.1%')
    expect(sharePercent(0)).toBe('0%')
  })
})

describe('axisTicks', () => {
  it('has a single tick when there is nothing to show', () => {
    expect(axisTicks(0)).toEqual([0])
  })

  it('uses round steps that reach past the largest value', () => {
    expect(axisTicks(1234)).toEqual([0, 500, 1000, 1500])
    expect(axisTicks(50000)).toEqual([0, 20000, 40000, 60000])
    expect(axisTicks(80000)).toEqual([0, 20000, 40000, 60000, 80000])
  })
})

describe('labels', () => {
  it('shortens big amounts for the axis', () => {
    expect(compactAmount(50000)).toBe('50K')
    expect(compactAmount(1500000)).toBe('1.5M')
    expect(compactAmount(0)).toBe('0')
  })

  it('names months', () => {
    expect(monthName({ year: 2026, month: 11 })).toBe('Nov 2026')
    expect(shortMonthName({ year: 2026, month: 1 })).toBe('Jan')
  })
})
