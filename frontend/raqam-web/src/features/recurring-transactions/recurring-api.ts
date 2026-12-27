import { refreshNotificationsAfterChange } from '@/features/notifications/notifications-api'
import { reportKeys } from '@/features/reports/report-keys'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { QueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api/client'
import { accountKeys } from '@/features/accounts/accounts-api'
import { budgetKeys } from '@/features/budgets/budgets-api'
import { dashboardKeys } from '@/features/dashboard/dashboard-api'
import { transactionKeys } from '@/features/transactions/transactions-api'
import { recurringKeys } from './recurring-keys'

export const frequencies = ['Daily', 'Weekly', 'Monthly'] as const
export type Frequency = (typeof frequencies)[number]
export type RecurringType = 'Income' | 'Expense'
export type RecurringStatus = 'Active' | 'Paused' | 'Completed' | 'Cancelled'
export type BlockedReason = 'AccountUnavailable' | 'CategoryUnavailable' | 'CategoryMismatch' | 'InsufficientBalance'
export type RecurringCommand = 'pause' | 'resume' | 'cancel' | 'generate' | 'skip'

export interface RecurringInput {
  name: string
  type: RecurringType
  amount: number
  accountId: string
  categoryId: string
  frequency: Frequency
  startDate: string
  endDate: string | null
}

export interface RecurringSchedule extends RecurringInput {
  id: string
  nextOccurrenceDate: string | null
  lastResolvedOccurrence: string | null
  lastGeneratedOccurrence: string | null
  status: RecurringStatus
  createdAtUtc: string
  updatedAtUtc: string
  version: number
  needsReview: boolean
  dueToday: boolean
  blockedReason: BlockedReason | null
}

export interface OccurrenceResult {
  status: 'Generated' | 'Skipped' | 'AlreadyResolved' | 'NotDue'
  schedule: RecurringSchedule
  transactionId: string | null
}

const ROOT = '/recurring-transactions'
export const recurringApi = {
  list: () => api.get<RecurringSchedule[]>(ROOT),
  get: (id: string) => api.get<RecurringSchedule>(`${ROOT}/${id}`),
  create: (input: RecurringInput) => api.post<RecurringSchedule>(ROOT, input),
  update: (id: string, input: RecurringInput, version: number) => api.put<RecurringSchedule>(`${ROOT}/${id}`, { ...input, version }),
  lifecycle: (schedule: RecurringSchedule, action: 'pause' | 'resume' | 'cancel') =>
    api.post<RecurringSchedule>(`${ROOT}/${schedule.id}/${action}`, { version: schedule.version }),
  resolve: (schedule: RecurringSchedule, action: 'generate' | 'skip') => {
    if (!schedule.nextOccurrenceDate) throw new Error('No unresolved occurrence.')
    return api.post<OccurrenceResult>(`${ROOT}/${schedule.id}/${action}`, {
      occurrenceDate: schedule.nextOccurrenceDate,
      version: schedule.version,
    })
  },
}

function refreshLedger(client: QueryClient) {
  return Promise.all([
    client.invalidateQueries({ queryKey: transactionKeys.all }),
    client.invalidateQueries({ queryKey: accountKeys.all }),
    client.invalidateQueries({ queryKey: budgetKeys.all }),
    client.invalidateQueries({ queryKey: dashboardKeys.all }),
    client.invalidateQueries({ queryKey: reportKeys.all }),
  ])
}

/** A different generated date means the worker (or another session) posted while this client was open. */
export function observedPosting(previous: RecurringSchedule[] | undefined, next: RecurringSchedule[]) {
  if (!previous) return false
  const generated = new Map(previous.map((schedule) => [schedule.id, schedule.lastGeneratedOccurrence]))
  return next.some((schedule) => schedule.lastGeneratedOccurrence !== null && schedule.lastGeneratedOccurrence !== generated.get(schedule.id))
}

/** A single poller in the signed-in shell; dashboard and page share the same query.
 * Polling is suspended in hidden tabs by TanStack Query; refocusing also refreshes.
 */
export function useRecurringSchedules(watch = false) {
  const client = useQueryClient()
  return useQuery({
    queryKey: recurringKeys.all,
    queryFn: async () => {
      const next = await recurringApi.list()
      if (observedPosting(client.getQueryData<RecurringSchedule[]>(recurringKeys.all), next)) {
        void refreshLedger(client)
        void refreshNotificationsAfterChange(client)
      }
      return next
    },
    refetchInterval: watch ? 30_000 : false,
    refetchOnWindowFocus: watch ? 'always' : false,
  })
}

export function useSaveRecurring() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ input, schedule }: { input: RecurringInput; schedule?: RecurringSchedule }) =>
      schedule ? recurringApi.update(schedule.id, input, schedule.version) : recurringApi.create(input),
    onSuccess: () => {
      void refreshNotificationsAfterChange(client)
      return client.invalidateQueries({ queryKey: recurringKeys.all })
    },
  })
}

export function useRecurringCommand() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: async ({ schedule, action }: { schedule: RecurringSchedule; action: RecurringCommand }) => {
      if (action === 'generate' || action === 'skip') {
        return recurringApi.resolve(schedule, action)
      }
      await recurringApi.lifecycle(schedule, action)
      return null
    },
    onSuccess: async (result) => {
      void refreshNotificationsAfterChange(client)
      await client.invalidateQueries({ queryKey: recurringKeys.all })
      if (result?.status === 'Generated' || result?.status === 'AlreadyResolved') await refreshLedger(client)
    },
    // A worker may have advanced the date while a confirmation was open.
    onError: () => client.invalidateQueries({ queryKey: recurringKeys.all }),
  })
}
