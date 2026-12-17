import { ArrowRight } from 'lucide-react'
import { Link } from 'react-router'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { useSavingsGoals } from '@/features/savings-goals/savings-api'
import { useDebts } from '@/features/debts/debts-api'
import { debtDirectionLabel, debtTotals, sortDebts } from '@/features/debts/debt-display'
import { DebtBadge, GoalBadge, Progress } from './PlanningPresentation'

const linkStyle = 'inline-flex items-center gap-1 text-sm font-medium text-brand hover:underline underline-offset-4'

export function SavingsOverviewCard() {
  const goals = useSavingsGoals()
  const list = (goals.data ?? []).filter((g) => g.status !== 'Archived')
  return (
    <Card>
      <CardHeader><h2 className="text-sm font-semibold text-fg">Savings goals</h2><Link to="/savings-goals" className={linkStyle}>All goals <ArrowRight className="size-4" aria-hidden="true" /></Link></CardHeader>
      {goals.isPending ? <CardBody><Skeleton className="h-24 w-full" /></CardBody> : goals.isError ? <ErrorState error={goals.error} onRetry={() => void goals.refetch()} />
        : list.length === 0 ? <EmptyState title="No savings goals yet" description="Set a target and track your virtual savings." action={<Link className={linkStyle} to="/savings-goals">Create a goal</Link>} />
        : <CardBody><ul className="divide-y divide-line">
          {list.slice(0, 3).map((goal) => <li className="space-y-2 py-3 first:pt-0 last:pb-0" key={goal.id}>
            <div className="flex flex-wrap items-center justify-between gap-2"><Link className="min-w-0 break-words text-sm font-medium text-fg hover:text-brand hover:underline" to={`/savings-goals/${goal.id}`}>{goal.name}</Link><GoalBadge goal={goal} /></div>
            <Progress value={goal.savedAmount} target={goal.targetAmount} label={`${goal.name} progress`} />
          </li>)}
        </ul>{list.length > 3 && <Link className={`${linkStyle} mt-4`} to="/savings-goals">View all {list.length} goals</Link>}</CardBody>}
    </Card>
  )
}

export function DebtOverviewCard() {
  const debts = useDebts()
  const list = sortDebts((debts.data ?? []).filter((d) => d.status === 'Outstanding'))
  const totals = debtTotals(list)
  return (
    <Card>
      <CardHeader><h2 className="text-sm font-semibold text-fg">Outstanding debts</h2><Link to="/debts" className={linkStyle}>All debts <ArrowRight className="size-4" aria-hidden="true" /></Link></CardHeader>
      {debts.isPending ? <CardBody><Skeleton className="h-24 w-full" /></CardBody> : debts.isError ? <ErrorState error={debts.error} onRetry={() => void debts.refetch()} />
        : list.length === 0 ? <EmptyState title="No outstanding debts" description="Money owed to you and by you appears here." action={<Link className={linkStyle} to="/debts">Manage debts</Link>} />
        : <CardBody className="space-y-4">
          <dl className="grid grid-cols-2 gap-3">
            <div><dt className="text-xs text-muted">Owed to you</dt><dd className="num mt-1 break-words text-lg font-semibold text-income">{formatPkr(totals.lent)}</dd></div>
            <div><dt className="text-xs text-muted">You owe</dt><dd className="num mt-1 break-words text-lg font-semibold text-expense">{formatPkr(totals.borrowed)}</dd></div>
          </dl>
          {totals.attention > 0 && <Link to="/debts?status=Attention" className="block rounded-lg border border-warn/40 bg-warn-soft p-2 text-sm font-medium text-fg hover:underline">{totals.attention} {totals.attention === 1 ? 'debt needs' : 'debts need'} attention — due today or overdue</Link>}
          <ul className="divide-y divide-line">
            {list.slice(0, 3).map((debt) => <li key={debt.id} className="flex flex-wrap items-start justify-between gap-2 py-3 first:pt-0 last:pb-0">
              <div className="min-w-0 flex-1"><div className="flex flex-wrap items-center gap-2"><Link to={`/debts/${debt.id}`} className="break-words text-sm font-medium text-fg hover:text-brand hover:underline">{debt.personName}</Link><DebtBadge debt={debt} /></div>
                <p className="mt-1 text-xs text-muted">{debtDirectionLabel(debt)}{debt.dueDate && ` · Due ${formatDate(debt.dueDate)}`}</p>
              </div>
              <span className="num text-sm font-medium">{formatPkr(debt.outstandingAmount)}</span>
            </li>)}
          </ul>
          {list.length > 3 && <Link to="/debts" className={linkStyle}>View all {list.length} outstanding debts</Link>}
        </CardBody>}
    </Card>
  )
}
