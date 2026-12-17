import { useState } from 'react'
import { Pencil, Plus } from 'lucide-react'
import { Link, useParams } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { useAccounts } from '@/features/accounts/accounts-api'
import { BackTo, DebtBadge, Progress } from '@/features/financial-planning/PlanningPresentation'
import { isApiError } from '@/lib/api/errors'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { useDebt, useRepayments, type Debt } from './debts-api'
import { debtDirectionLabel } from './debt-display'
import { DebtFormDialog, RepaymentDialog } from './DebtFormDialogs'

export function DebtDetailPage() {
  const { id = '' } = useParams()
  const debt = useDebt(id)
  const history = useRepayments(id)
  const accounts = useAccounts(true)
  const [action, setAction] = useState<{ kind: 'edit' | 'repay'; debt: Debt } | null>(null)
  const names = new Map((accounts.data ?? []).map((a) => [a.id, a.name + (a.isArchived ? ' (archived)' : '')]))
  const canRepay = accounts.isSuccess && accounts.data.some((a) => !a.isArchived)
  return (
    <>
      <BackTo to="/debts" label="All debts" />
      {debt.isPending ? <Skeleton className="h-44 w-full" /> : debt.isError ? <>
        <PageHeader title="Debt" />
        <Card>{isApiError(debt.error) && debt.error.kind === 'notFound' ? <EmptyState title="Debt not found" /> : <ErrorState error={debt.error} onRetry={() => void debt.refetch()} />}</Card>
      </> : <>
        <PageHeader title={debt.data.personName} description={debtDirectionLabel(debt.data)}
          actions={debt.data.status === 'Outstanding' && <Button disabled={!canRepay} onClick={() => setAction({ kind: 'repay', debt: debt.data })}><Plus /> Record repayment</Button>} />
        {accounts.isError && <Card className="mb-4"><ErrorState error={accounts.error} onRetry={() => void accounts.refetch()} /></Card>}
        {debt.data.status === 'Outstanding' && accounts.isSuccess && !canRepay && <p className="mb-4 rounded-lg border border-line bg-sunken p-3 text-sm text-muted">An active account is needed to record a repayment. <Link to="/accounts" className="font-medium text-brand hover:underline">Manage accounts</Link></p>}
        <Card className="mb-5"><CardBody className="space-y-5">
          <div className="flex items-center justify-between gap-3"><DebtBadge debt={debt.data} /><Button size="sm" variant="secondary" onClick={() => setAction({ kind: 'edit', debt: debt.data })}><Pencil /> Edit details</Button></div>
          <dl className="grid gap-4 sm:grid-cols-3">
            <div><dt className="text-xs text-muted">Original amount</dt><dd className="num mt-1 break-words text-xl font-semibold">{formatPkr(debt.data.originalAmount)}</dd></div>
            <div><dt className="text-xs text-muted">Repaid</dt><dd className="num mt-1 break-words text-xl font-semibold">{formatPkr(debt.data.repaidAmount)}</dd></div>
            <div><dt className="text-xs text-muted">Outstanding</dt><dd className="num mt-1 break-words text-xl font-semibold">{formatPkr(debt.data.outstandingAmount)}</dd></div>
          </dl>
          <Progress value={debt.data.repaidAmount} target={debt.data.originalAmount} label="Repayment progress" />
          <dl className="grid gap-3 text-sm sm:grid-cols-3">
            <div><dt className="text-xs text-muted">Original account</dt><dd className="mt-1 break-words"><Link to={`/accounts/${debt.data.accountId}`} className="text-brand hover:underline">{names.get(debt.data.accountId) ?? 'Account'}</Link></dd></div>
            <div><dt className="text-xs text-muted">Transaction date</dt><dd className="mt-1">{formatDate(debt.data.transactionDate)}</dd></div>
            <div><dt className="text-xs text-muted">Due date</dt><dd className="mt-1">{formatDate(debt.data.dueDate) || 'No due date'}</dd></div>
          </dl>
          {debt.data.notes && <p className="whitespace-pre-wrap break-words text-sm text-muted">{debt.data.notes}</p>}
          <p className="text-xs text-muted">Principal and repayments are linked account movements. Original financial details and history are protected.</p>
        </CardBody></Card>
        <Card>
          <CardHeader><h2 className="text-sm font-semibold">Repayment history</h2></CardHeader>
          {history.isPending ? <CardBody><Skeleton className="h-20 w-full" /></CardBody>
            : history.isError ? <ErrorState error={history.error} onRetry={() => void history.refetch()} />
            : history.data.length === 0 ? <EmptyState title="No repayments yet" description="Record a partial or full repayment when money changes hands." />
            : <ul className="divide-y divide-line">
              {history.data.map((entry) => <li key={entry.id} className="flex flex-wrap items-start justify-between gap-3 px-5 py-4">
                <div className="min-w-0 flex-1">
                  <p className="text-sm font-medium">{debt.data.direction === 'Lent' ? 'Repayment received' : 'Repayment paid'}</p>
                  <p className="mt-1 text-xs text-muted">{formatDate(entry.repaymentDate)} · <Link to={`/accounts/${entry.accountId}`} className="text-brand hover:underline">{names.get(entry.accountId) ?? 'Account'}</Link></p>
                  {entry.notes && <p className="mt-1 whitespace-pre-wrap break-words text-sm text-muted">{entry.notes}</p>}
                </div>
                <span className={`num text-sm font-medium ${debt.data.direction === 'Lent' ? 'text-income' : 'text-expense'}`}>{debt.data.direction === 'Lent' ? '+ ' : '− '}{formatPkr(entry.amount)}</span>
              </li>)}
            </ul>}
        </Card>
      </>}
      {action?.kind === 'edit' && <DebtFormDialog debt={action.debt} accounts={accounts.data ?? []} onClose={() => setAction(null)} />}
      {action?.kind === 'repay' && <RepaymentDialog debt={action.debt} accounts={accounts.data ?? []} onClose={() => setAction(null)} />}
    </>
  )
}
