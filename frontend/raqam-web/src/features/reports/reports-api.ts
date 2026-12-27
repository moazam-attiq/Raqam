import { useQuery } from '@tanstack/react-query'
import { api } from '@/lib/api/client'
import type { BudgetStatus } from '@/features/budgets/budgets-api'
import type { TransactionFilters } from '@/features/transactions/transactions-api'
import { reportKeys } from './report-keys'

export const reportTypes = {
  'cash-flow': 'Cash flow',
  'monthly-summary': 'Monthly summary',
  'savings-trend': 'Savings trend',
  'category-breakdown': 'By category',
  'account-breakdown': 'By account',
  'budget-performance': 'Budget performance',
} as const

export type ReportType = keyof typeof reportTypes
export const groupings = ['Daily', 'Weekly', 'Monthly', 'Yearly'] as const
export type ReportGrouping = typeof groupings[number]
type FlowType = 'cash-flow' | 'monthly-summary' | 'savings-trend'
type BreakdownType = 'category-breakdown' | 'account-breakdown'
export type ExportQuery = Record<string, string | number | undefined>

export interface ReportAmounts {
  income: number
  expense: number
  net: number
  transfers: number
  debtLent: number
  debtBorrowed: number
  repaymentReceived: number
  repaymentPaid: number
  incomeExpenseCount: number
  ledgerEntryCount: number
}
export interface CashFlowReport {
  from: string
  to: string
  grouping: ReportGrouping
  totals: ReportAmounts
  periods: { from: string; to: string; totals: ReportAmounts }[]
}
export interface BreakdownReport {
  from: string
  to: string
  income: number
  expense: number
  rows: { id: string; name: string; income: number; expense: number; net: number }[]
}
export interface BudgetReportRow {
  categoryId: string | null
  category: string
  budget: number
  spent: number
  remaining: number
  percentUsed: number
  status: BudgetStatus
}
export type ReportRequest =
  | { type: Exclude<ReportType, 'budget-performance'>; from: string; to: string; accountId: string; categoryId: string; grouping: ReportGrouping }
  | { type: 'budget-performance'; year: number; month: number; categoryId: string }

export function reportQuery(request: ReportRequest): ExportQuery {
  if (request.type === 'budget-performance') {
    return { year: request.year, month: request.month, categoryId: request.categoryId }
  }
  return {
    from: request.from, to: request.to, accountId: request.accountId, categoryId: request.categoryId,
    grouping: request.type === 'cash-flow' ? request.grouping : undefined,
  }
}

type ReportResult =
  | { kind: 'flow'; type: FlowType; data: CashFlowReport }
  | { kind: 'breakdown'; type: BreakdownType; data: BreakdownReport }
  | { kind: 'budget'; data: BudgetReportRow[] }

async function loadReport(request: ReportRequest, signal?: AbortSignal): Promise<ReportResult> {
  const path = '/reports/' + request.type
  const query = reportQuery(request)
  switch (request.type) {
    case 'budget-performance':
      return { kind: 'budget', data: await api.get<BudgetReportRow[]>(path, query, signal) }
    case 'category-breakdown':
    case 'account-breakdown':
      return { kind: 'breakdown', type: request.type, data: await api.get<BreakdownReport>(path, query, signal) }
    default:
      return { kind: 'flow', type: request.type, data: await api.get<CashFlowReport>(path, query, signal) }
  }
}

export function useReport(request: ReportRequest) {
  return useQuery({
    queryKey: [...reportKeys.all, request.type, reportQuery(request)],
    queryFn: ({ signal }) => loadReport(request, signal),
  })
}

export interface ExportRequest {
  path: string
  query: ExportQuery
  filenameBase: string
}
export function reportExport(request: ReportRequest): ExportRequest {
  return { path: '/exports/report', query: { ...reportQuery(request), type: request.type }, filenameBase: 'raqam-' + request.type }
}
export function transactionExport(filters: Omit<TransactionFilters, 'page'> | { accountId: string }): ExportRequest {
  // Pick the supported filters rather than copying pagination or any other UI state.
  const query: ExportQuery = { accountId: filters.accountId }
  if ('from' in filters) {
    Object.assign(query, { from: filters.from, to: filters.to, type: filters.type, categoryId: filters.categoryId, search: filters.search, sort: filters.sort })
  }
  return { path: '/exports/transactions', query, filenameBase: filters.accountId ? 'raqam-account-history' : 'raqam-transactions' }
}
