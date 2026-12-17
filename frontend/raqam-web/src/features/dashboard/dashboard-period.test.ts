import { describe, expect, it } from 'vitest'
import { defaultCustomRange, isValidRange, periodParams, resolvePeriod } from './dashboard-period'

const TODAY = '2026-11-23'
const resolve = (query: string, today = TODAY) => resolvePeriod(new URLSearchParams(query), today)

describe('resolvePeriod', () => {
  it('defaults to the whole of this month', () => {
    expect(resolve('')).toEqual({ key: 'this-month', from: '2026-11-01', to: '2026-11-30' })
  })

  it('knows last month, including across a year boundary', () => {
    expect(resolve('period=last-month')).toEqual({ key: 'last-month', from: '2026-10-01', to: '2026-10-31' })
    expect(resolve('period=last-month', '2026-01-15')).toEqual({ key: 'last-month', from: '2025-12-01', to: '2025-12-31' })
  })

  it('takes February in a leap year as 29 days', () => {
    expect(resolve('period=last-month', '2028-03-10')).toEqual({ key: 'last-month', from: '2028-02-01', to: '2028-02-29' })
  })

  it('knows this year', () => {
    expect(resolve('period=this-year')).toEqual({ key: 'this-year', from: '2026-01-01', to: '2026-12-31' })
  })

  it('accepts a valid custom range', () => {
    expect(resolve('period=custom&from=2026-10-05&to=2026-11-02')).toEqual({ key: 'custom', from: '2026-10-05', to: '2026-11-02' })
  })

  it.each([
    ['missing dates', 'period=custom'],
    ['an end before the start', 'period=custom&from=2026-11-10&to=2026-11-01'],
    ['an end after today', 'period=custom&from=2026-11-01&to=2026-11-24'],
    ['a date that does not exist', 'period=custom&from=2026-02-31&to=2026-03-05'],
    ['a start before 2000', 'period=custom&from=1999-12-31&to=2000-01-31'],
    ['an unknown period', 'period=forever'],
  ])('falls back to this month for %s', (_name, query) => {
    expect(resolve(query).key).toBe('this-month')
  })
})

describe('isValidRange', () => {
  it('allows a single day and today as the end', () => {
    expect(isValidRange('2026-11-23', '2026-11-23', TODAY)).toBe(true)
  })

  it('refuses a range of 3660 days or more, as the API does', () => {
    expect(isValidRange('2000-01-01', '2010-01-07', TODAY)).toBe(true) // 3659 days apart
    expect(isValidRange('2000-01-01', '2010-01-08', TODAY)).toBe(false) // 3660 days apart
  })
})

describe('periodParams and defaultCustomRange', () => {
  it('leaves the default out of the address', () => {
    expect(periodParams(resolve(''))).toEqual({})
    expect(periodParams(resolve('period=this-year'))).toEqual({ period: 'this-year' })
    expect(periodParams(resolve('period=custom&from=2026-10-05&to=2026-11-02'))).toEqual({
      period: 'custom',
      from: '2026-10-05',
      to: '2026-11-02',
    })
  })

  it('starts a custom range as the month so far', () => {
    expect(defaultCustomRange(TODAY)).toEqual({ from: '2026-11-01', to: '2026-11-23' })
  })
})
