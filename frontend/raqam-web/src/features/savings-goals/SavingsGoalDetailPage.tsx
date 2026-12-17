import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Archive, Pencil, Plus, Undo2 } from 'lucide-react'
import { useParams } from 'react-router'
import { PageHeader } from '@/components/layout/PageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Skeleton } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast-context'
import { BackTo, GoalBadge, Progress } from '@/features/financial-planning/PlanningPresentation'
import { refreshSavings } from '@/features/financial-planning/finance-cache'
import { errorMessage, isApiError } from '@/lib/api/errors'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { savingsApi, useContributions, useSavingsGoal, type Contribution, type SavingsGoal } from './savings-api'
import { ContributionDialog, SavingsGoalDialog } from './SavingsFormDialogs'

type Action = { kind: 'edit' | 'add' | 'archive'; goal: SavingsGoal } | { kind: 'reverse'; goal: SavingsGoal; entry: Contribution }

export function SavingsGoalDetailPage() {
  const { id = '' } = useParams()
  const goal = useSavingsGoal(id)
  const history = useContributions(id)
  const [action, setAction] = useState<Action | null>(null)
  const { notify } = useToast()
  const client = useQueryClient()
  const archive = useMutation({ mutationFn: savingsApi.archive })
  const close = () => setAction(null)

  function confirmArchive(snapshot: SavingsGoal) {
    archive.mutate(snapshot, {
      onSuccess: () => { notify('Savings goal archived', 'success'); close(); void refreshSavings(client) },
      onError: (error) => { notify(errorMessage(error), 'error'); close(); void refreshSavings(client) },
    })
  }

  return (
    <>
      <BackTo to="/savings-goals" label="All savings goals" />
      {goal.isPending ? <Skeleton className="h-44 w-full" /> : goal.isError ? <>
        <PageHeader title="Savings goal" />
        <Card>{isApiError(goal.error) && goal.error.kind === 'notFound' ? <EmptyState title="Goal not found" /> : <ErrorState error={goal.error} onRetry={() => void goal.refetch()} />}</Card>
      </> : <>
        <PageHeader title={goal.data.name} description={goal.data.targetDate ? `Target date: ${formatDate(goal.data.targetDate)}` : 'No target date set'}
          actions={goal.data.status !== 'Archived' && <Button onClick={() => setAction({ kind: 'add', goal: goal.data })}><Plus /> Add contribution</Button>} />
        <Card className="mb-5">
          <CardBody className="space-y-5">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <GoalBadge goal={goal.data} />
              {goal.data.status !== 'Archived' && <div className="flex flex-wrap gap-2">
                <Button size="sm" variant="secondary" onClick={() => setAction({ kind: 'edit', goal: goal.data })}><Pencil /> Edit goal</Button>
                <Button size="sm" variant="secondary" onClick={() => setAction({ kind: 'archive', goal: goal.data })}><Archive /> Archive</Button>
              </div>}
            </div>
            <Progress value={goal.data.savedAmount} target={goal.data.targetAmount} label="Savings progress" />
            <dl className="grid gap-3 sm:grid-cols-3">
              <div><dt className="text-xs text-muted">Saved</dt><dd className="num mt-1 text-xl font-semibold break-words">{formatPkr(goal.data.savedAmount)}</dd></div>
              <div><dt className="text-xs text-muted">Target</dt><dd className="num mt-1 text-xl font-semibold break-words">{formatPkr(goal.data.targetAmount)}</dd></div>
              <div><dt className="text-xs text-muted">Remaining</dt><dd className="num mt-1 text-xl font-semibold break-words">{formatPkr(goal.data.remainingAmount)}</dd></div>
            </dl>
            {goal.data.notes && <p className="whitespace-pre-wrap break-words text-sm text-muted">{goal.data.notes}</p>}
            <p className="text-xs text-muted">{goal.data.status === 'Archived' ? 'Archived goals retain their history and cannot be changed.' : 'Virtual allocations only. Account balances and income/expense totals are unchanged.'}</p>
          </CardBody>
        </Card>
        <Card>
          <CardHeader><h2 className="text-sm font-semibold">Contribution history</h2></CardHeader>
          {history.isPending ? <CardBody><Skeleton className="h-20 w-full" /></CardBody>
            : history.isError ? <ErrorState error={history.error} onRetry={() => void history.refetch()} />
            : history.data.length === 0 ? <EmptyState title="No contributions yet" description="Your contributions and reversals will appear here." />
            : <ul className="divide-y divide-line">
              {history.data.map((entry) => (
                <li key={entry.id} className="flex flex-wrap items-start justify-between gap-3 px-5 py-4">
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2"><p className="text-sm font-medium">{entry.kind === 'Reversal' ? 'Reversal' : 'Contribution'}</p>{entry.isReversed && <Badge>Reversed</Badge>}</div>
                    <p className="mt-1 text-xs text-muted">{formatDate(entry.contributionDate)}</p>
                    {entry.notes && <p className="mt-1 whitespace-pre-wrap break-words text-sm text-muted">{entry.notes}</p>}
                  </div>
                  <div className="flex flex-wrap items-center gap-3">
                    <span className="num text-sm font-medium">{entry.kind === 'Reversal' ? '− ' : '+ '}{formatPkr(entry.amount)}</span>
                    {entry.kind === 'Contribution' && !entry.isReversed && goal.data.status !== 'Archived' &&
                      <Button size="sm" variant="secondary" onClick={() => setAction({ kind: 'reverse', goal: goal.data, entry })}><Undo2 /> Reverse</Button>}
                  </div>
                </li>
              ))}
            </ul>}
        </Card>
      </>}
      {action?.kind === 'edit' && <SavingsGoalDialog goal={action.goal} onClose={close} />}
      {action?.kind === 'add' && <ContributionDialog goal={action.goal} onClose={close} />}
      {action?.kind === 'reverse' && <ContributionDialog goal={action.goal} entry={action.entry} onClose={close} />}
      {action?.kind === 'archive' && <ConfirmDialog open title="Archive savings goal?" description="The goal and its contributions will remain in your history but cannot be edited or reversed. No account balance will change." confirmLabel="Archive goal" pending={archive.isPending} onOpenChange={(open) => !open && !archive.isPending && close()} onConfirm={() => confirmArchive(action.goal)} />}
    </>
  )
}
