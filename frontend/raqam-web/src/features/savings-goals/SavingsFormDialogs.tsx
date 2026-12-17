import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { FinanceFormDialog, type Field } from '@/features/financial-planning/FinanceFormDialog'
import { optional } from '@/features/financial-planning/planning-form-values'
import { refreshSavings } from '@/features/financial-planning/finance-cache'
import { pakistanToday } from '@/features/recurring-transactions/recurring-display'
import { formatPkr } from '@/lib/money'
import { savingsApi, savingsKeys, type Contribution, type SavingsGoal } from './savings-api'

const notesField: Field = { name: 'notes', label: 'Notes (optional)', kind: 'notes', maxLength: 500 }

export function SavingsGoalDialog({ goal, onClose }: { goal?: SavingsGoal; onClose: () => void }) {
  const client = useQueryClient()
  const navigate = useNavigate()
  return <FinanceFormDialog
    title={goal ? 'Edit savings goal' : 'New savings goal'}
    description="A savings goal tracks allocations only. It does not reserve or move money in your accounts."
    submitLabel={goal ? 'Save changes' : 'Create goal'}
    fields={[
      { name: 'name', label: 'Goal name', kind: 'text', required: true, maxLength: 100 },
      { name: 'targetAmount', label: 'Target amount (PKR)', kind: 'amount' },
      { name: 'targetDate', label: 'Target date (optional)', kind: 'date' },
      notesField,
    ]}
    initial={{ name: goal?.name ?? '', targetAmount: goal?.targetAmount.toFixed(2) ?? '', targetDate: goal?.targetDate ?? '', notes: goal?.notes ?? '' }}
    versioned={Boolean(goal)}
    submit={async (values) => {
      const input = { name: values.name!, targetAmount: Number(values.targetAmount), targetDate: optional(values.targetDate), notes: optional(values.notes) }
      const result = goal ? await savingsApi.update(goal, input) : await savingsApi.create(input)
      client.setQueryData(savingsKeys.detail(result.id), result)
      if (!goal) navigate(`/savings-goals/${result.id}`)
    }}
    refresh={() => refreshSavings(client)}
    successMessage={goal ? 'Savings goal updated' : 'Savings goal created'}
    onClose={onClose}
  />
}

export function ContributionDialog({ goal, entry, onClose }: { goal: SavingsGoal; entry?: Contribution; onClose: () => void }) {
  const client = useQueryClient()
  const dateName = entry ? 'reversalDate' : 'contributionDate'
  return <FinanceFormDialog
    title={entry ? 'Reverse contribution' : 'Add contribution'}
    description={entry
      ? `Reverse the full ${formatPkr(entry.amount)} allocation? The original stays in your history. No money moves in your accounts.`
      : 'Record how much you have allocated to this goal. This does not create a transaction or change any account balance.'}
    submitLabel={entry ? 'Reverse contribution' : 'Add contribution'}
    fields={[
      ...(!entry ? [{ name: 'amount', label: 'Amount (PKR)', kind: 'amount' } satisfies Field] : []),
      { name: dateName, label: entry ? 'Reversal date' : 'Contribution date', kind: 'date', required: true, maxDate: pakistanToday(), minDate: entry?.contributionDate },
      notesField,
    ]}
    initial={{ amount: '', [dateName]: pakistanToday(), notes: '' }}
    idempotent versioned
    submit={async (values, requestId) => {
      const notes = optional(values.notes)
      const result = entry
        ? await savingsApi.reverse(goal, entry, { requestId, reversalDate: values.reversalDate!, notes })
        : await savingsApi.contribute(goal, { requestId, amount: Number(values.amount), contributionDate: values.contributionDate!, notes })
      client.setQueryData(savingsKeys.detail(goal.id), result.goal)
    }}
    refresh={() => refreshSavings(client)}
    successMessage={entry ? 'Contribution reversed' : 'Contribution recorded'}
    onClose={onClose}
  />
}
