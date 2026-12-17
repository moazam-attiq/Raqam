import { ArrowRight, Plus } from 'lucide-react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/Button'
import { Card, CardBody } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Select } from '@/components/ui/Select'
import { Skeleton } from '@/components/ui/Spinner'
import { useAccounts } from '@/features/accounts/accounts-api'
import { DebtBadge, Progress } from '@/features/financial-planning/PlanningPresentation'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { useDebts, type DebtDirection } from './debts-api'
import { debtDirectionLabel, debtTotals, sortDebts } from './debt-display'
import { DebtFormDialog } from './DebtFormDialogs'

export function DebtsPage() {
  const debts = useDebts()
  const accounts = useAccounts(true)
  const [adding, setAdding] = useState(false)
  const [params, setParams] = useSearchParams()
  const rawStatus = params.get('status') ?? ''
  const status = ['Outstanding', 'Attention', 'Settled', 'All'].includes(rawStatus) ? rawStatus : 'Outstanding'
  const rawDirection = params.get('direction')
  const direction: DebtDirection | '' = rawDirection === 'Lent' || rawDirection === 'Borrowed' ? rawDirection : ''
  const list = debts.data ?? []
  const totals = debtTotals(list)
  const filtered = sortDebts(list.filter((d) => (!direction || d.direction === direction)
    && (status === 'All' || (status === 'Attention' ? d.status === 'Outstanding' && (d.isOverdue || d.isDueToday) : d.status === status))))
  const canAdd = accounts.isSuccess && accounts.data.some((a) => !a.isArchived)
  const change = (key: string, value: string) => {
    const next = new URLSearchParams(params)
    if (!value || (key === 'status' && value === 'Outstanding')) next.delete(key)
    else next.set(key, value)
    setParams(next, { replace: true })
  }

  return (
    <>
      <PageHeader title="Debts" description="Track what people owe you and what you owe others."
        actions={<Button onClick={() => setAdding(true)} disabled={!canAdd}><Plus /> Record debt</Button>} />
      {accounts.isError && <Card className="mb-4"><ErrorState error={accounts.error} onRetry={() => void accounts.refetch()} /></Card>}
      {accounts.isSuccess && !canAdd && <p className="mb-4 rounded-lg border border-line bg-sunken px-4 py-3 text-sm text-muted">An active account is required to record a debt or repayment. <Link to="/accounts" className="font-medium text-brand hover:underline">Manage accounts</Link></p>}
      {debts.isSuccess && (
        <div className="mb-5 grid gap-3 sm:grid-cols-3">
          <Card><CardBody><p className="text-sm text-muted">Owed to you</p><p className="num mt-1 break-words text-xl font-semibold text-income">{formatPkr(totals.lent)}</p></CardBody></Card>
          <Card><CardBody><p className="text-sm text-muted">You owe</p><p className="num mt-1 break-words text-xl font-semibold text-expense">{formatPkr(totals.borrowed)}</p></CardBody></Card>
          <Card><CardBody><p className="text-sm text-muted">Due today or overdue</p><p className="num mt-1 text-xl font-semibold">{totals.attention}</p></CardBody></Card>
        </div>
      )}
      <div className="mb-4 grid gap-3 sm:grid-cols-2">
        <label className="text-sm text-muted">Status<Select className="mt-1" value={status} onChange={(e) => change('status', e.target.value)}>
          <option value="Outstanding">Outstanding</option><option value="Attention">Due today or overdue</option><option value="Settled">Settled</option><option value="All">All statuses</option>
        </Select></label>
        <label className="text-sm text-muted">Direction<Select className="mt-1" value={direction} onChange={(e) => change('direction', e.target.value)}>
          <option value="">All directions</option><option value="Lent">Money lent</option><option value="Borrowed">Money borrowed</option>
        </Select></label>
      </div>
      {debts.isPending ? <Skeleton className="h-40 w-full" />
        : debts.isError ? <Card><ErrorState error={debts.error} onRetry={() => void debts.refetch()} /></Card>
        : filtered.length === 0 ? <Card><EmptyState title={list.length ? 'No matching debts' : 'No debts recorded yet'} description={list.length ? 'Choose a different status or direction.' : 'Record money you lend or borrow, then track repayments as they happen.'} /></Card>
        : <ul className="grid gap-4 sm:grid-cols-2">
          {filtered.map((debt) => (
            <li key={debt.id} className="min-w-0">
              <Card className="h-full"><CardBody className="space-y-4">
                <div className="flex items-start justify-between gap-2">
                  <div className="min-w-0"><h2 className="break-words text-base font-semibold"><Link to={`/debts/${debt.id}`} className="hover:text-brand hover:underline">{debt.personName}</Link></h2>
                    <p className="mt-1 text-xs text-muted">{debtDirectionLabel(debt)} · {formatDate(debt.transactionDate)}</p></div>
                  <DebtBadge debt={debt} />
                </div>
                <div><p className="text-xs text-muted">Outstanding</p><p className="num mt-1 text-xl font-semibold break-words">{formatPkr(debt.outstandingAmount)}</p></div>
                <Progress value={debt.repaidAmount} target={debt.originalAmount} label={`${debt.personName} repayment progress`} />
                <p className="text-sm text-muted">{debt.dueDate ? `Due ${formatDate(debt.dueDate)}` : 'No due date'}</p>
                <Link to={`/debts/${debt.id}`} className="inline-flex items-center gap-1 text-sm font-medium text-brand hover:underline">View debt <ArrowRight className="size-4" aria-hidden="true" /></Link>
              </CardBody></Card>
            </li>
          ))}
        </ul>}
      {adding && <DebtFormDialog accounts={accounts.data ?? []} onClose={() => setAdding(false)} />}
    </>
  )
}
