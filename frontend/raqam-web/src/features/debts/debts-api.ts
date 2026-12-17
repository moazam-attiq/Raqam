import { useQuery } from '@tanstack/react-query'
import { api } from '@/lib/api/client'

export type DebtDirection = 'Lent' | 'Borrowed'
export type DebtStatus = 'Outstanding' | 'Settled'
export interface DebtDetails {
  personName: string
  dueDate: string | null
  notes: string | null
}
export interface DebtInput extends DebtDetails {
  requestId: string
  direction: DebtDirection
  originalAmount: number
  transactionDate: string
  accountId: string
}
export interface Debt extends Omit<DebtInput, 'requestId'> {
  id: string
  status: DebtStatus
  repaidAmount: number
  outstandingAmount: number
  isDueToday: boolean
  isOverdue: boolean
  createdAtUtc: string
  updatedAtUtc: string
  version: number
}
export interface Repayment {
  id: string
  requestId: string
  amount: number
  repaymentDate: string
  accountId: string
  notes: string | null
  createdAtUtc: string
}
interface RepaymentResult {
  debt: Debt
  repayment: Repayment
  alreadyRecorded: boolean
}

const ROOT = '/debts'
export const debtKeys = {
  all: ['debts'] as const,
  list: ['debts', 'list'] as const,
  detail: (id: string) => ['debts', 'detail', id] as const,
  history: (id: string) => ['debts', 'history', id] as const,
}
export const debtsApi = {
  list: () => api.get<Debt[]>(ROOT),
  get: (id: string) => api.get<Debt>(`${ROOT}/${id}`),
  create: (input: DebtInput) => api.post<Debt>(ROOT, input),
  update: (debt: Debt, input: DebtDetails) => api.put<Debt>(`${ROOT}/${debt.id}`, { ...input, version: debt.version }),
  history: (id: string) => api.get<Repayment[]>(`${ROOT}/${id}/repayments`),
  repay: (debt: Debt, input: Omit<Repayment, 'id' | 'createdAtUtc'>) =>
    api.post<RepaymentResult>(`${ROOT}/${debt.id}/repayments`, { ...input, version: debt.version }),
}
export const useDebts = () => useQuery({ queryKey: debtKeys.list, queryFn: debtsApi.list, refetchOnWindowFocus: true })
export const useDebt = (id: string) => useQuery({ queryKey: debtKeys.detail(id), queryFn: () => debtsApi.get(id), enabled: Boolean(id), refetchOnWindowFocus: true })
export const useRepayments = (id: string) => useQuery({ queryKey: debtKeys.history(id), queryFn: () => debtsApi.history(id), enabled: Boolean(id) })
