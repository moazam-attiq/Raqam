import { useEffect } from 'react'
import { ArrowUpRight, Bell, Check, CheckCheck, Clock, HandCoins, PiggyBank, RefreshCw, Settings, Target } from 'lucide-react'
import { Link, useSearchParams } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Pagination } from '@/components/ui/Pagination'
import { Skeleton } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast-context'
import { useSession } from '@/features/auth/session'
import { pakistanToday } from '@/features/recurring-transactions/recurring-display'
import { errorMessage } from '@/lib/api/errors'
import { cn } from '@/lib/cn'
import { formatTimestamp } from '@/lib/dates'
import { NOTIFICATION_PAGE_SIZE, useNotificationInbox, useNotificationRefresh, useReadNotifications } from './notifications-api'
import type { NotificationItem } from './notifications-api'

function presentation(item: NotificationItem) {
  switch (item.type) {
    case 'BudgetWarning':
    case 'BudgetLimit':
      return { icon: PiggyBank, tone: item.type === 'BudgetLimit' ? 'bg-expense-soft text-expense' : 'bg-warn-soft text-warn',
        to: `/budgets?month=${pakistanToday(new Date(item.createdAtUtc)).slice(0, 7)}`, label: 'View budgets' }
    case 'RecurringUpcoming':
      return { icon: Clock, tone: 'bg-transfer-soft text-transfer', to: '/recurring-transactions', label: 'View recurring transactions' }
    case 'DebtDue':
    case 'DebtOverdue':
      return { icon: HandCoins, tone: item.type === 'DebtOverdue' ? 'bg-expense-soft text-expense' : 'bg-warn-soft text-warn',
        to: `/debts/${encodeURIComponent(item.relatedEntityId)}`, label: 'View debt' }
    case 'SavingsMilestone':
      return { icon: Target, tone: 'bg-income-soft text-income', to: `/savings-goals/${encodeURIComponent(item.relatedEntityId)}`, label: 'View savings goal' }
    default:
      return { icon: Bell, tone: 'bg-sunken text-muted', to: null, label: '' }
  }
}

function NotificationRow({ item, pending, onRead }: { item: NotificationItem; pending: boolean; onRead: () => void }) {
  const { icon: Icon, tone, to, label } = presentation(item)
  return (
    <li className={cn('flex items-start gap-3 px-4 py-4 sm:gap-4 sm:px-5', !item.isRead && 'bg-brand-soft/40')}>
      <div className={cn('mt-0.5 grid size-10 shrink-0 place-items-center rounded-xl', tone)}>
        <Icon aria-hidden="true" className="size-5" />
      </div>
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-baseline gap-x-2 gap-y-1">
          <h2 className={cn('break-words text-sm text-fg', item.isRead ? 'font-medium' : 'font-semibold')}>{item.title}</h2>
          {!item.isRead && <span className="inline-flex items-center gap-1.5 text-xs font-medium text-brand-soft-fg"><span className="size-1.5 rounded-full bg-brand" aria-hidden="true" />Unread</span>}
        </div>
        <p className="mt-1 break-words text-sm text-muted">{item.message}</p>
        <div className="mt-2 flex flex-wrap items-center gap-x-4 gap-y-2">
          <time dateTime={item.createdAtUtc} className="text-xs text-muted">{formatTimestamp(item.createdAtUtc)}</time>
          {to && <Link to={to} className="inline-flex items-center gap-1 text-xs font-medium text-brand hover:underline">{label}<ArrowUpRight className="size-3" aria-hidden="true" /></Link>}
        </div>
      </div>
      <Button variant="ghost" size="sm" className="shrink-0 px-2" disabled={item.isRead || pending}
        aria-label={item.isRead ? `${item.title}, read` : `Mark ${item.title} as read`} title={item.isRead ? 'Read' : 'Mark as read'} onClick={onRead}>
        <Check aria-hidden="true" /><span className="hidden lg:inline">{item.isRead ? 'Read' : 'Mark as read'}</span>
      </Button>
    </li>
  )
}

export function NotificationsPage() {
  const owner = useSession().data?.id ?? ''
  const [params, setParams] = useSearchParams()
  const unreadOnly = params.get('filter') === 'unread'
  const rawPage = Number(params.get('page') ?? '1')
  const page = Number.isInteger(rawPage) && rawPage >= 1 && rawPage <= 100000 ? rawPage : 1
  const inbox = useNotificationInbox(owner, unreadOnly, page)
  const refresh = useNotificationRefresh(owner)
  const read = useReadNotifications(owner)
  const { notify } = useToast()

  // Marking the last unread item on a page removes it from this filtered view.
  // Clamp to the remaining last page, including when no results remain.
  const totalPages = inbox.data?.totalPages
  useEffect(() => {
    if (totalPages !== undefined && page > Math.max(1, totalPages)) {
      setParams((previous) => {
        const next = new URLSearchParams(previous)
        next.set('page', String(Math.max(1, totalPages)))
        return next
      }, { replace: true })
    }
  }, [page, totalPages, setParams])

  function changeFilter(unread: boolean) {
    setParams(unread ? { filter: 'unread' } : {})
  }

  async function checkNow() {
    const result = await refresh.refetch({ cancelRefetch: false })
    if (result.isError) notify(errorMessage(result.error), 'error')
    else if (result.data) notify(result.data.createdCount === 0 ? 'You’re up to date' : 'Notifications refreshed', 'success')
  }

  function mark(id: string | null) {
    read.mutate(id, { onError: (error) => notify(errorMessage(error), 'error') })
  }

  const data = inbox.data
  return (
    <>
      <PageHeader title="Notifications" description="Budget alerts, reminders and savings milestones." actions={
        <>
          <Button variant="secondary" loading={refresh.isFetching} onClick={() => void checkNow()}><RefreshCw aria-hidden="true" /> Refresh</Button>
          <Link to="/notifications/preferences" className="inline-flex h-10 items-center gap-2 rounded-lg border border-line bg-surface px-4 text-sm font-medium text-fg hover:bg-sunken"><Settings aria-hidden="true" className="size-4" /> Preferences</Link>
        </>
      } />
      {refresh.isError && <p role="alert" className="mb-4 rounded-lg border border-line bg-surface p-3 text-sm text-danger">Could not check for new notifications. Use Refresh to try again.</p>}
      <Card>
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-line px-4 py-3 sm:px-5">
          <div className="inline-flex flex-wrap items-center gap-1 rounded-lg bg-sunken p-1" role="group" aria-label="Filter notifications">
            <Button size="sm" variant={unreadOnly ? 'ghost' : 'secondary'} aria-pressed={!unreadOnly} onClick={() => changeFilter(false)}>All</Button>
            <Button size="sm" variant={unreadOnly ? 'secondary' : 'ghost'} aria-pressed={unreadOnly} onClick={() => changeFilter(true)}>Unread{data ? ` (${data.unreadCount})` : ''}</Button>
          </div>
          <Button size="sm" variant="ghost" disabled={!data?.unreadCount || read.isPending} onClick={() => mark(null)}><CheckCheck aria-hidden="true" /> Mark all as read</Button>
        </div>
        {inbox.isPending ? (
          <div role="status" aria-label="Loading notifications" className="space-y-4 p-5">
            {[1, 2, 3].map((i) => <Skeleton key={i} className="h-16 w-full" />)}
          </div>
        ) : inbox.isError ? (
          <ErrorState error={inbox.error} onRetry={() => void inbox.refetch()} />
        ) : data && data.items.length > 0 ? (
          <>
            <ul aria-label="Notification history" className="divide-y divide-line">
              {data.items.map((item) => <NotificationRow key={item.id} item={item} pending={read.isPending} onRead={() => mark(item.id)} />)}
            </ul>
            <Pagination page={page} pageSize={NOTIFICATION_PAGE_SIZE} totalCount={data.totalCount} totalPages={data.totalPages}
              disabled={inbox.isFetching || read.isPending} onPageChange={(next) => setParams({ ...(unreadOnly ? { filter: 'unread' } : {}), page: String(next) })} />
          </>
        ) : (
          <EmptyState title={unreadOnly ? 'No unread notifications' : 'No notifications yet'} description={unreadOnly ? 'You’re all caught up.' : 'Alerts will appear here as your financial activity reaches your configured thresholds.'} />
        )}
      </Card>
    </>
  )
}
