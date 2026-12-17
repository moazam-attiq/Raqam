import { CalendarClock, Plus, RefreshCw, Repeat, TriangleAlert } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardBody } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Select } from '@/components/ui/Select'
import { Skeleton } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast-context'
import { errorMessage } from '@/lib/api/errors'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { useAccounts } from '@/features/accounts/accounts-api'
import { useCategories } from '@/features/categories/categories-api'
import { categoryOptions } from '@/features/categories/category-options'
import { RecurringFormDialog } from './RecurringFormDialog'
import { RecurringAmount, RecurringStatusBadge } from './RecurringPresentation'
import { useRecurringCommand, useRecurringSchedules } from './recurring-api'
import type { RecurringCommand, RecurringSchedule } from './recurring-api'
import { blockedMessages, canResolve, isOpen, requiresAttention, sortSchedules } from './recurring-display'

type Filter = 'all' | 'attention' | 'active' | 'paused' | 'closed'
type Action = { schedule: RecurringSchedule; action: RecurringCommand }

const filters: Record<Filter, string> = {
  all: 'All schedules', attention: 'Needs attention', active: 'Active', paused: 'Paused', closed: 'Completed or cancelled',
}

function matchesFilter(schedule: RecurringSchedule, filter: Filter) {
  if (filter === 'attention') return requiresAttention(schedule)
  if (filter === 'active') return schedule.status === 'Active'
  if (filter === 'paused') return schedule.status === 'Paused'
  if (filter === 'closed') return !isOpen(schedule)
  return true
}

function confirmation({ schedule, action }: Action) {
  const date = formatDate(schedule.nextOccurrenceDate)
  const name = schedule.name
  switch (action) {
    case 'generate':
      return { title: 'Post this occurrence?', description: `Post ${name} as ${schedule.type.toLowerCase()} of ${formatPkr(schedule.amount)} on ${date}. Only this occurrence will be posted; the next date advances after success.`, confirmLabel: 'Post transaction', destructive: false }
    case 'skip':
      return { title: 'Skip this occurrence?', description: `Skip ${name} on ${date} without creating a transaction. This date will be resolved and cannot be posted from the schedule later.`, confirmLabel: 'Skip occurrence', destructive: true }
    case 'pause':
      return { title: 'Pause this schedule?', description: `Pause ${name}. Automatic generation stops, but unresolved dates are kept for when you resume.`, confirmLabel: 'Pause schedule', destructive: false }
    case 'resume':
      return { title: 'Resume this schedule?', description: `Resume ${name}. Today’s eligible occurrence may post automatically; any missed dates still require review.`, confirmLabel: 'Resume schedule', destructive: false }
    case 'cancel':
      return { title: 'Cancel this schedule?', description: `Permanently stop ${name}. Existing ledger transactions are kept. You will not be able to resume this schedule.`, confirmLabel: 'Cancel schedule', destructive: true }
  }
}

export function RecurringTransactionsPage() {
  const schedules = useRecurringSchedules()
  const accounts = useAccounts(true)
  const categories = useCategories(true)
  const command = useRecurringCommand()
  const { notify } = useToast()
  const [params, setParams] = useSearchParams()
  const selected = params.get('status') ?? 'all'
  const filter: Filter = Object.hasOwn(filters, selected) ? selected as Filter : 'all'
  const [form, setForm] = useState<{ schedule?: RecurringSchedule } | null>(null)
  const [action, setAction] = useState<Action | null>(null)
  const [formKey, setFormKey] = useState(0)

  const list = sortSchedules(schedules.data ?? [])
  const visible = list.filter((schedule) => matchesFilter(schedule, filter))
  const accountList = accounts.data ?? []
  const categoryList = categories.data ?? []
  const accountNames = new Map(accountList.map((account) => [account.id, account.name + (account.isArchived ? ' (archived)' : '')]))
  const categoryNames = new Map(categoryOptions(categoryList, { includeArchived: true }).map((category) => [category.id, category.label]))
  const referencesReady = accounts.isSuccess && categories.isSuccess
  const canCreate = referencesReady && accountList.some((account) => !account.isArchived) && categoryList.some((category) => !category.isArchived)
  const attention = list.filter(requiresAttention).length

  function confirmAction() {
    if (!action || command.isPending) return
    // Use the version/date from when the user opened confirmation, never whatever a poll just loaded.
    const requested = action
    command.mutate(requested, {
      onSuccess: (result) => {
        if (result?.status === 'AlreadyResolved') notify('This occurrence was already resolved. Nothing was posted again.', 'info')
        else if (result?.status === 'NotDue') notify('This occurrence is no longer due. The schedule has been refreshed.', 'info')
        else if (result?.status === 'Generated') notify('Recurring transaction posted', 'success')
        else if (result?.status === 'Skipped') notify('Occurrence skipped', 'success')
        else notify({ pause: 'Schedule paused', resume: 'Schedule resumed', cancel: 'Schedule cancelled', generate: 'Schedule refreshed', skip: 'Schedule refreshed' }[requested.action], 'success')
        setAction(null)
      },
      onError: (error) => {
        notify(errorMessage(error), 'error')
        setAction(null)
      },
    })
  }

  return (
    <>
      <PageHeader
        title="Recurring transactions"
        description="Schedule regular income and expenses, and review dates that need your attention."
        actions={<Button disabled={!canCreate} onClick={() => setForm({})}><Plus aria-hidden="true" /> New schedule</Button>}
      />
      {(accounts.isError || categories.isError) && <Card className="mb-4"><ErrorState error={accounts.error ?? categories.error} onRetry={() => { void accounts.refetch(); void categories.refetch() }} /></Card>}
      {referencesReady && !canCreate && (
        <Card className="mb-4">
          <CardBody className="text-sm text-muted">
            To create a schedule, add an active <Link to="/accounts" className="font-medium text-brand underline">account</Link> and <Link to="/categories" className="font-medium text-brand underline">category</Link>.
          </CardBody>
        </Card>
      )}

      {schedules.isPending ? <Skeleton className="h-48 w-full" /> : schedules.isError ? (
        <Card><ErrorState error={schedules.error} onRetry={() => void schedules.refetch()} /></Card>
      ) : (
        <>
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-sm font-medium text-fg">{list.filter((item) => item.status === 'Active').length} active</span>
              {attention > 0 && <Badge tone="warning">{attention} need attention</Badge>}
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <Select aria-label="Filter schedules" value={filter} onChange={(event) => setParams(event.target.value === 'all' ? {} : { status: event.target.value }, { replace: true })}>
                {Object.entries(filters).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </Select>
              <Button variant="secondary" aria-label="Refresh schedules" loading={schedules.isFetching} onClick={() => void schedules.refetch()}><RefreshCw aria-hidden="true" /> Refresh</Button>
            </div>
          </div>

          {list.length === 0 ? (
            <Card>
              <EmptyState title="No recurring transactions yet" description="Set up a salary, rent, subscription or another regular transaction." action={canCreate && <Button onClick={() => setForm({})}><Plus aria-hidden="true" /> Create schedule</Button>} />
            </Card>
          ) : visible.length === 0 ? (
            <Card><EmptyState title="No matching schedules" action={<Button variant="secondary" onClick={() => setParams({}, { replace: true })}>Show all schedules</Button>} /></Card>
          ) : (
            <ul aria-label="Recurring schedules" className="space-y-3">
              {visible.map((schedule) => (
                <li key={schedule.id}>
                  <Card>
                    <CardBody className="space-y-4">
                      <div className="flex flex-wrap items-start justify-between gap-3">
                        <div className="min-w-0 flex-1">
                          <div className="flex flex-wrap items-center gap-2">
                            <h2 className="break-words text-base font-semibold text-fg">{schedule.name}</h2>
                            <RecurringStatusBadge schedule={schedule} />
                          </div>
                          <p className="mt-1 text-sm text-muted break-words">
                            {accountNames.get(schedule.accountId) ?? 'Unknown account'} · {categoryNames.get(schedule.categoryId) ?? 'Unknown category'}
                          </p>
                        </div>
                        <div className="min-w-0 text-right">
                          <RecurringAmount schedule={schedule} />
                          <p className="text-xs text-muted">{schedule.type} · {schedule.frequency}</p>
                        </div>
                      </div>
                      <div className="grid gap-3 rounded-lg bg-sunken p-3 text-sm sm:grid-cols-3">
                        <div>
                          <p className="flex items-center gap-1 text-xs font-medium text-muted"><CalendarClock className="size-3.5" aria-hidden="true" /> Next occurrence</p>
                          <p className="mt-1 font-medium text-fg">{formatDate(schedule.nextOccurrenceDate) || 'None'}</p>
                        </div>
                        <div>
                          <p className="text-xs font-medium text-muted">Starts / ends</p>
                          <p className="mt-1 text-fg">{formatDate(schedule.startDate)}{schedule.endDate ? ` – ${formatDate(schedule.endDate)}` : ' · No end date'}</p>
                        </div>
                        <div>
                          <p className="text-xs font-medium text-muted">Last posted</p>
                          <p className="mt-1 text-fg">{formatDate(schedule.lastGeneratedOccurrence) || 'Not yet posted'}</p>
                          {schedule.lastResolvedOccurrence && schedule.lastResolvedOccurrence !== schedule.lastGeneratedOccurrence && (
                            <p className="mt-1 text-xs text-muted">Last skipped: {formatDate(schedule.lastResolvedOccurrence)}</p>
                          )}
                        </div>
                      </div>

                      {requiresAttention(schedule) && (
                        <div className="flex items-start gap-2 rounded-lg border border-warn/40 bg-warn-soft px-3 py-2 text-sm text-fg">
                          <TriangleAlert className="mt-0.5 size-4 shrink-0 text-warn" aria-hidden="true" />
                          <div>
                            {schedule.needsReview && <p>Missed occurrence: post or skip the oldest unresolved date before the next date can advance.</p>}
                            {schedule.blockedReason && <p>{blockedMessages[schedule.blockedReason]}</p>}
                          </div>
                        </div>
                      )}
                      {schedule.status === 'Active' && schedule.dueToday && !schedule.blockedReason && <p className="text-xs text-muted flex items-center gap-1"><Repeat className="size-3.5" aria-hidden="true" /> Eligible for automatic posting today.</p>}

                      {isOpen(schedule) && (
                        <div className="flex flex-wrap items-center gap-2 border-t border-line pt-3">
                          {canResolve(schedule) && <>
                            <Button size="sm" disabled={command.isPending} onClick={() => setAction({ schedule, action: 'generate' })}>Post now</Button>
                            <Button size="sm" variant="secondary" disabled={command.isPending} onClick={() => setAction({ schedule, action: 'skip' })}>Skip</Button>
                          </>}
                          <Button size="sm" variant="secondary" disabled={!canCreate || command.isPending} onClick={() => setForm({ schedule })}>Edit</Button>
                          <Button size="sm" variant="ghost" disabled={command.isPending} onClick={() => setAction({ schedule, action: schedule.status === 'Paused' ? 'resume' : 'pause' })}>{schedule.status === 'Paused' ? 'Resume' : 'Pause'}</Button>
                          <Button size="sm" variant="ghost" className="text-danger" disabled={command.isPending} onClick={() => setAction({ schedule, action: 'cancel' })}>Cancel schedule</Button>
                        </div>
                      )}
                    </CardBody>
                  </Card>
                </li>
              ))}
            </ul>
          )}
        </>
      )}

      {form && <RecurringFormDialog
        key={formKey}
        schedule={form.schedule}
        accounts={accountList}
        categories={categoryList}
        onClose={() => setForm(null)}
        onReload={(latest) => { setForm({ schedule: latest }); setFormKey((key) => key + 1) }}
      />}
      {action && <ConfirmDialog open onOpenChange={(open) => !open && !command.isPending && setAction(null)} {...confirmation(action)} pending={command.isPending} onConfirm={confirmAction} />}
    </>
  )
}
