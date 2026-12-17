import { ArrowLeft } from 'lucide-react'
import { Link } from 'react-router'
import { formatPkr } from '@/lib/money'
import { Badge } from '@/components/ui/Badge'
import type { SavingsGoal } from '@/features/savings-goals/savings-api'
import type { Debt } from '@/features/debts/debts-api'

export function BackTo({ to, label }: { to: string; label: string }) {
  return <Link to={to} className="mb-4 inline-flex items-center gap-2 text-sm font-medium text-brand hover:underline"><ArrowLeft className="size-4" aria-hidden="true" />{label}</Link>
}

export function Progress({ value, target, label }: { value: number; target: number; label: string }) {
  const percent = target > 0 ? Math.max(0, Math.min(100, value / target * 100)) : 0
  return (
    <div>
      <div className="mb-2 flex flex-wrap items-baseline justify-between gap-1 text-sm">
        <span className="num font-medium text-fg">{formatPkr(value)} <span className="font-normal text-muted">of {formatPkr(target)}</span></span>
        <span className="num text-xs text-muted">{Math.floor(percent)}%</span>
      </div>
      <div role="progressbar" aria-label={label} aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.floor(percent)} aria-valuetext={`${formatPkr(value)} of ${formatPkr(target)}`} className="h-2 overflow-hidden rounded-full bg-sunken">
        <div className="h-full rounded-full bg-brand" style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}
export function GoalBadge({ goal }: { goal: SavingsGoal }) {
  return <Badge tone={goal.status === 'Completed' ? 'income' : 'neutral'}>{goal.status}</Badge>
}
export function DebtBadge({ debt }: { debt: Debt }) {
  return debt.status === 'Settled' ? <Badge tone="income">Settled</Badge>
    : debt.isOverdue ? <Badge tone="expense">Overdue</Badge>
    : debt.isDueToday ? <Badge tone="warning">Due today</Badge>
    : <Badge>Outstanding</Badge>
}
