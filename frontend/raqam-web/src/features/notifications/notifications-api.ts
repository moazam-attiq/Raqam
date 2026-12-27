import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { QueryClient } from '@tanstack/react-query'
import type { SessionUser } from '@/features/auth/auth-api'
import { SESSION_QUERY_KEY } from '@/lib/query-client'
import { api } from '@/lib/api/client'

export type NotificationType = 'BudgetWarning' | 'BudgetLimit' | 'RecurringUpcoming' | 'DebtDue' | 'DebtOverdue' | 'SavingsMilestone'

export interface NotificationItem {
  id: string
  type: NotificationType
  title: string
  message: string
  relatedEntityId: string
  isRead: boolean
  createdAtUtc: string
  readAtUtc: string | null
}

export interface NotificationPage {
  items: NotificationItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  unreadCount: number
}

export interface NotificationSettings {
  budgetWarningEnabled: boolean
  budgetWarningPercent: number
  budgetLimitEnabled: boolean
  recurringUpcomingEnabled: boolean
  recurringLeadDays: number
  debtDueEnabled: boolean
  debtLeadDays: number
  debtOverdueEnabled: boolean
  savingsMilestoneEnabled: boolean
  savingsMilestonePercent: number
}

interface ReadResult { unreadCount: number }
interface RefreshResult extends ReadResult { createdCount: number }

export const NOTIFICATION_PAGE_SIZE = 20
export const NOTIFICATION_REFRESH_MS = 60_000
const ROOT = '/notifications'
const PREFERENCES = '/notification-preferences'

// Include the identity even though the signed-in server always scopes by cookie.
// No cached inbox, count, or settings can be shown to a different account.
export const notificationKeys = {
  inbox: (owner: string) => ['notifications', owner, 'inbox'] as const,
  page: (owner: string, unreadOnly: boolean, page: number, pageSize: number) =>
    [...notificationKeys.inbox(owner), unreadOnly, page, pageSize] as const,
  refresh: (owner: string) => ['notifications', owner, 'refresh'] as const,
  preferences: (owner: string) => ['notifications', owner, 'preferences'] as const,
}

export const notificationsApi = {
  list: (unreadOnly: boolean, page: number, pageSize: number, signal?: AbortSignal) =>
    api.get<NotificationPage>(ROOT, { unreadOnly, page, pageSize }, signal),
  refresh: (signal?: AbortSignal) => api.post<RefreshResult>(`${ROOT}/refresh`, undefined, { signal }),
  read: (id: string) => api.post<ReadResult>(`${ROOT}/${encodeURIComponent(id)}/read`),
  readAll: () => api.post<ReadResult>(`${ROOT}/read-all`),
  preferences: (signal?: AbortSignal) => api.get<NotificationSettings>(PREFERENCES, undefined, signal),
  savePreferences: (settings: NotificationSettings) => api.put<NotificationSettings>(PREFERENCES, settings),
}

export function useNotificationInbox(owner: string, unreadOnly = false, page = 1, pageSize = NOTIFICATION_PAGE_SIZE) {
  return useQuery({
    queryKey: notificationKeys.page(owner, unreadOnly, page, pageSize),
    queryFn: ({ signal }) => notificationsApi.list(unreadOnly, page, pageSize, signal),
    enabled: Boolean(owner),
  })
}

/** The shell is the sole enabled observer. The inbox observes the same operation for
 * manual refresh without adding a second poller. POST is explicitly idempotent on the server.
 * Periodic refresh pauses in hidden tabs; an aborted request cannot publish stale results. */
export function useNotificationRefresh(owner: string, watch = false) {
  const client = useQueryClient()
  return useQuery({
    queryKey: notificationKeys.refresh(owner),
    enabled: Boolean(owner) && watch,
    queryFn: async ({ signal }) => {
      const result = await notificationsApi.refresh(signal)
      if (!signal.aborted) {
        // Discard a GET already in progress: it may have read before refresh committed.
        await client.cancelQueries({ queryKey: notificationKeys.inbox(owner) })
        if (!signal.aborted) await client.invalidateQueries({ queryKey: notificationKeys.inbox(owner) })
      }
      return result
    },
    retry: false,
    refetchOnMount: 'always',
    refetchOnWindowFocus: 'always',
    refetchOnReconnect: 'always',
    refetchInterval: watch ? NOTIFICATION_REFRESH_MS : false,
    refetchIntervalInBackground: false,
  })
}

/** Evaluate after a successful state-changing operation, without making the financial
 * operation wait for notifications. Cancel an older read of state before requesting a new one. */
export async function refreshNotificationsAfterChange(client: QueryClient) {
  const owner = client.getQueryData<SessionUser | null>(SESSION_QUERY_KEY)?.id
  if (!owner) return
  const queryKey = notificationKeys.refresh(owner)
  await client.cancelQueries({ queryKey })
  if (client.getQueryData<SessionUser | null>(SESSION_QUERY_KEY)?.id === owner) {
    void client.invalidateQueries({ queryKey })
  }
}

export function useReadNotifications(owner: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: string | null) => id === null ? notificationsApi.readAll() : notificationsApi.read(id),
    onSuccess: async () => {
      await client.cancelQueries({ queryKey: notificationKeys.inbox(owner) })
      await client.invalidateQueries({ queryKey: notificationKeys.inbox(owner) })
    },
  })
}

export function useNotificationPreferences(owner: string) {
  return useQuery({
    queryKey: notificationKeys.preferences(owner),
    queryFn: ({ signal }) => notificationsApi.preferences(signal),
    enabled: Boolean(owner),
  })
}

export function useSaveNotificationPreferences(owner: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: notificationsApi.savePreferences,
    onSuccess: async (saved) => {
      await client.cancelQueries({ queryKey: notificationKeys.preferences(owner) })
      client.setQueryData(notificationKeys.preferences(owner), saved)
      // Check the new settings now, not on the next poll. Existing alerts remain history.
      void refreshNotificationsAfterChange(client)
    },
  })
}
