import { ArrowRight, TriangleAlert } from 'lucide-react'
import { Link } from 'react-router'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { formatDate } from '@/lib/dates'
import { useRecurringSchedules } from './recurring-api'
import { RecurringAmount, RecurringStatusBadge } from './RecurringPresentation'
import { requiresAttention, sortSchedules } from './recurring-display'

const MAX_ROWS = 5
const ROUTE = '/recurring-transactions'

/** Upcoming schedules and action-needed notices. These are not included in actual ledger totals. */
export function RecurringOverviewCard() {
  const schedules = useRecurringSchedules()
  const list = sortSchedules((schedules.data ?? []).filter((item) => item.status === 'Active'))
  const attention = list.filter(requiresAttention).length

  return (
    <Card>
      <CardHeader>
        <h2 className="text-sm font-semibold text-fg">Upcoming recurring transactions</h2>
        <Link to={ROUTE} className="inline-flex items-center gap-1 text-sm font-medium text-brand underline-offset-4 hover:underline">
          Manage recurring <ArrowRight className="size-4 shrink-0" aria-hidden="true" />
        </Link>
      </CardHeader>
      {schedules.isPending ? (
        <CardBody><Skeleton className="h-16 w-full" /></CardBody>
      ) : schedules.isError ? <ErrorState error={schedules.error} onRetry={() => void schedules.refetch()} /> : list.length === 0 ? (
        <EmptyState title="No active recurring transactions" description="Your upcoming scheduled income and expenses will appear here." action={<Link to={ROUTE} className="text-sm font-medium text-brand underline-offset-4 hover:underline">View schedules</Link>} />
      ) : (
        <CardBody className="space-y-4">
          {attention > 0 && (
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-warn/40 bg-warn-soft px-3 py-2 text-sm text-fg">
              <span className="flex items-center gap-2"><TriangleAlert className="size-4 shrink-0 text-warn" aria-hidden="true" /> {attention} {attention === 1 ? 'schedule needs' : 'schedules need'} attention</span>
              <Link to={`${ROUTE}?status=attention`} className="font-medium text-brand underline-offset-4 hover:underline">Review missed or blocked dates</Link>
            </div>
          )}
          <ul className="divide-y divide-line">
            {list.slice(0, MAX_ROWS).map((schedule) => (
              <li key={schedule.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 py-3 first:pt-0 last:pb-0">
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <p className="break-words text-sm font-medium text-fg">{schedule.name}</p>
                    <RecurringStatusBadge schedule={schedule} />
                  </div>
                  <p className="mt-1 text-xs text-muted">{formatDate(schedule.nextOccurrenceDate)} · {schedule.frequency}</p>
                </div>
                <div className="text-sm"><RecurringAmount schedule={schedule} /></div>
              </li>
            ))}
          </ul>
          {list.length > MAX_ROWS && <Link to={ROUTE} className="text-sm font-medium text-brand underline-offset-4 hover:underline">View all {list.length} active schedules</Link>}
        </CardBody>
      )}
    </Card>
  )
}
