import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from '@/lib/api/client'

/** Income and expense for a date range. Transfers are never counted (spec rule 3). */
export interface PeriodTotals {
  from: string
  to: string
  income: number
  expense: number
  net: number
  transactionCount: number
}

/** What one top-level category took from the period's expenses, subcategories included (D054). */
export interface CategorySpending {
  categoryId: string
  name: string
  amount: number
  /** Truncated to 2 decimals by the server. */
  percentOfExpense: number
}

export interface DashboardSummary {
  current: PeriodTotals
  /** The same number of days immediately before the period (D054). */
  previous: PeriodTotals
  /** Largest first. */
  expenseByCategory: CategorySpending[]
}

export interface MonthlyTotals {
  year: number
  /** 1 to 12. */
  month: number
  income: number
  expense: number
  net: number
}

export const dashboardKeys = {
  all: ['dashboard'] as const,
  summary: (from: string, to: string) => ['dashboard', 'summary', from, to] as const,
  monthly: (months: number, to: string) => ['dashboard', 'monthly', months, to] as const,
}

export const dashboardApi = {
  summary: (from: string, to: string) => api.get<DashboardSummary>('/dashboard/summary', { from, to }),
  /** `to` is the person's own today, so the last month is the one they are in (D054). */
  monthly: (months: number, to: string) => api.get<MonthlyTotals[]>('/dashboard/monthly', { months, to }),
}

export function useDashboardSummary(from: string, to: string) {
  return useQuery({
    queryKey: dashboardKeys.summary(from, to),
    queryFn: () => dashboardApi.summary(from, to),
    placeholderData: keepPreviousData,
  })
}

export function useMonthlyTotals(months: number, to: string) {
  return useQuery({ queryKey: dashboardKeys.monthly(months, to), queryFn: () => dashboardApi.monthly(months, to) })
}
