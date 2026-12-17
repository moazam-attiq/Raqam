import { ArrowRight, Plus } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/Button'
import { Card, CardBody } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { GoalBadge, Progress } from '@/features/financial-planning/PlanningPresentation'
import { formatDate } from '@/lib/dates'
import { formatPkr, sumMoney } from '@/lib/money'
import { useSavingsGoals } from './savings-api'
import { SavingsGoalDialog } from './SavingsFormDialogs'

export function SavingsGoalsPage() {
  const [showArchived, setShowArchived] = useState(false)
  const [adding, setAdding] = useState(false)
  const goals = useSavingsGoals(showArchived)
  const current = goals.data?.filter((goal) => goal.status !== 'Archived') ?? []
  return (
    <>
      <PageHeader title="Savings goals" description="Plan what you want to save, without changing your account balances."
        actions={<Button onClick={() => setAdding(true)}><Plus /> New goal</Button>} />
      {goals.isSuccess && (
        <div className="mb-5 grid gap-3 sm:grid-cols-3">
          <Card><CardBody><p className="text-sm text-muted">Total allocated</p><p className="num mt-1 text-xl font-semibold text-fg">{formatPkr(sumMoney(current.map((goal) => goal.savedAmount)))}</p></CardBody></Card>
          <Card><CardBody><p className="text-sm text-muted">Remaining to targets</p><p className="num mt-1 text-xl font-semibold text-fg">{formatPkr(sumMoney(current.map((goal) => goal.remainingAmount)))}</p></CardBody></Card>
          <Card><CardBody><p className="text-sm text-muted">Goals completed</p><p className="num mt-1 text-xl font-semibold text-fg">{current.filter((goal) => goal.status === 'Completed').length} <span className="text-sm font-normal text-muted">/ {current.length}</span></p></CardBody></Card>
        </div>
      )}
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-sm font-semibold text-fg">Your goals</h2>
        <label className="flex cursor-pointer items-center gap-2 text-sm text-muted">
          <input type="checkbox" checked={showArchived} onChange={(event) => setShowArchived(event.target.checked)} className="size-4 accent-brand" /> Show archived
        </label>
      </div>
      {goals.isPending ? <Skeleton className="h-40 w-full" />
        : goals.isError ? <Card><ErrorState error={goals.error} onRetry={() => void goals.refetch()} /></Card>
        : goals.data.length === 0 ? <Card><EmptyState title="No savings goals yet" description="Create a goal and add virtual contributions to track your progress." action={<Button onClick={() => setAdding(true)}><Plus /> New goal</Button>} /></Card>
        : <ul className="grid gap-4 sm:grid-cols-2">
          {goals.data.map((goal) => (
            <li key={goal.id} className="min-w-0">
              <Card className="h-full">
                <CardBody className="space-y-4">
                  <div className="flex items-start justify-between gap-2">
                    <h3 className="min-w-0 break-words text-base font-semibold"><Link to={`/savings-goals/${goal.id}`} className="text-fg hover:text-brand hover:underline">{goal.name}</Link></h3>
                    <GoalBadge goal={goal} />
                  </div>
                  <Progress value={goal.savedAmount} target={goal.targetAmount} label={`${goal.name} progress`} />
                  <p className="text-sm text-muted">{formatPkr(goal.remainingAmount)} remaining{goal.targetDate && ` · Target ${formatDate(goal.targetDate)}`}</p>
                  <Link to={`/savings-goals/${goal.id}`} className="inline-flex items-center gap-2 text-sm font-medium text-brand hover:underline">View goal <ArrowRight className="size-4" aria-hidden="true" /></Link>
                </CardBody>
              </Card>
            </li>
          ))}
        </ul>}
      {adding && <SavingsGoalDialog onClose={() => setAdding(false)} />}
    </>
  )
}
