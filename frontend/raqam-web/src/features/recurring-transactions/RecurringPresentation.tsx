import { Badge } from '@/components/ui/Badge'
import { cn } from '@/lib/cn'
import { formatPkr } from '@/lib/money'
import type { RecurringSchedule } from './recurring-api'
import { recurrenceLabel, requiresAttention } from './recurring-display'

export function RecurringStatusBadge({ schedule }: { schedule: RecurringSchedule }) {
  return <Badge tone={requiresAttention(schedule) ? 'warning' : 'neutral'}>{recurrenceLabel(schedule)}</Badge>
}

export function RecurringAmount({ schedule }: { schedule: RecurringSchedule }) {
  return <span className={cn('num font-semibold break-words', schedule.type === 'Income' ? 'text-income' : 'text-expense')}>
    {schedule.type === 'Income' ? '+ ' : '− '}{formatPkr(schedule.amount)}
  </span>
}

