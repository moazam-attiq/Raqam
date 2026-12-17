import { useQuery } from '@tanstack/react-query'
import { api } from '@/lib/api/client'

export type SavingsStatus = 'Active' | 'Completed' | 'Archived'
export interface GoalInput {
  name: string
  targetAmount: number
  targetDate: string | null
  notes: string | null
}
export interface SavingsGoal extends GoalInput {
  id: string
  status: SavingsStatus
  savedAmount: number
  remainingAmount: number
  createdAtUtc: string
  updatedAtUtc: string
  version: number
}
export interface Contribution {
  id: string
  requestId: string
  kind: 'Contribution' | 'Reversal'
  amount: number
  contributionDate: string
  notes: string | null
  reversesContributionId: string | null
  isReversed: boolean
  createdAtUtc: string
}
interface HistoryResult {
  goal: SavingsGoal
  contribution: Contribution
  alreadyRecorded: boolean
}

const ROOT = '/savings-goals'
export const savingsKeys = {
  all: ['savings-goals'] as const,
  list: (includeArchived: boolean) => ['savings-goals', 'list', includeArchived] as const,
  detail: (id: string) => ['savings-goals', 'detail', id] as const,
  history: (id: string) => ['savings-goals', 'history', id] as const,
}

export const savingsApi = {
  list: (includeArchived: boolean) => api.get<SavingsGoal[]>(ROOT, { includeArchived }),
  get: (id: string) => api.get<SavingsGoal>(`${ROOT}/${id}`),
  create: (input: GoalInput) => api.post<SavingsGoal>(ROOT, input),
  update: (goal: SavingsGoal, input: GoalInput) => api.put<SavingsGoal>(`${ROOT}/${goal.id}`, { ...input, version: goal.version }),
  archive: (goal: SavingsGoal) => api.post<SavingsGoal>(`${ROOT}/${goal.id}/archive`, { version: goal.version }),
  history: (id: string) => api.get<Contribution[]>(`${ROOT}/${id}/contributions`),
  contribute: (goal: SavingsGoal, input: { requestId: string; amount: number; contributionDate: string; notes: string | null }) =>
    api.post<HistoryResult>(`${ROOT}/${goal.id}/contributions`, { ...input, version: goal.version }),
  reverse: (goal: SavingsGoal, entry: Contribution, input: { requestId: string; reversalDate: string; notes: string | null }) =>
    api.post<HistoryResult>(`${ROOT}/${goal.id}/contributions/${entry.id}/reverse`, { ...input, version: goal.version }),
}
export const useSavingsGoals = (includeArchived = false) => useQuery({ queryKey: savingsKeys.list(includeArchived), queryFn: () => savingsApi.list(includeArchived) })
export const useSavingsGoal = (id: string) => useQuery({ queryKey: savingsKeys.detail(id), queryFn: () => savingsApi.get(id), enabled: Boolean(id) })
export const useContributions = (id: string) => useQuery({ queryKey: savingsKeys.history(id), queryFn: () => savingsApi.history(id), enabled: Boolean(id) })
