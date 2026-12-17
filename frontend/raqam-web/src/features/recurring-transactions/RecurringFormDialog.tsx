import { useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { DateField } from '@/components/ui/DateField'
import { Dialog, DialogFooter } from '@/components/ui/Dialog'
import { FormField } from '@/components/ui/FormField'
import { Input } from '@/components/ui/Input'
import { Select } from '@/components/ui/Select'
import { useToast } from '@/components/ui/toast-context'
import { errorMessage, isApiError } from '@/lib/api/errors'
import { formatDate, parseTypedDate, toApiDate } from '@/lib/dates'
import { parseAmount } from '@/lib/money'
import type { Account } from '@/features/accounts/accounts-api'
import type { Category } from '@/features/categories/categories-api'
import { categoryOptions } from '@/features/categories/category-options'
import { DESCRIPTION_MAX } from '@/features/transactions/transactions-api'
import { frequencies, recurringApi, useSaveRecurring } from './recurring-api'
import type { Frequency, RecurringInput, RecurringSchedule, RecurringType } from './recurring-api'
import { isOpen, pakistanToday } from './recurring-display'

type Values = Omit<RecurringInput, 'amount' | 'endDate'> & { amount: string; endDate: string }
type Errors = Partial<Record<keyof Values, string>>

interface Props {
  schedule?: RecurringSchedule
  accounts: Account[]
  categories: Category[]
  onClose: () => void
  onReload: (latest: RecurringSchedule) => void
}

const fields: (keyof Values)[] = ['name', 'type', 'amount', 'accountId', 'categoryId', 'frequency', 'startDate', 'endDate']

export function RecurringFormDialog({ schedule, accounts, categories, onClose, onReload }: Props) {
  const { notify } = useToast()
  const save = useSaveRecurring()
  const activeAccounts = accounts.filter((account) => !account.isArchived).sort((a, b) => a.name.localeCompare(b.name))
  const [values, setValues] = useState<Values>(() => schedule ? {
    name: schedule.name,
    type: schedule.type,
    amount: schedule.amount.toFixed(2),
    accountId: activeAccounts.some((account) => account.id === schedule.accountId) ? schedule.accountId : '',
    categoryId: categories.some((category) => category.id === schedule.categoryId && !category.isArchived) ? schedule.categoryId : '',
    frequency: schedule.frequency,
    startDate: schedule.startDate,
    endDate: schedule.endDate ?? '',
  } : {
    name: '', type: 'Expense', amount: '',
    accountId: activeAccounts.length === 1 ? activeAccounts[0]!.id : '',
    categoryId: '', frequency: 'Monthly', startDate: pakistanToday(), endDate: '',
  })
  // Keep the actual typed text even if DateField retains the last valid ISO value.
  // A mistyped start or end date must never post an unintended schedule.
  const startDraft = useRef(formatDate(values.startDate))
  const endDraft = useRef(formatDate(values.endDate))
  const [errors, setErrors] = useState<Errors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [stale, setStale] = useState(false)
  const [reloading, setReloading] = useState(false)
  const matchingCategories = categoryOptions(categories, { type: values.type })
  const pending = save.isPending || reloading

  function change<K extends keyof Values>(key: K, value: Values[K]) {
    setValues((previous) => ({ ...previous, [key]: value }))
    setErrors((previous) => ({ ...previous, [key]: undefined }))
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pending || stale) return
    const next: Errors = {}
    const name = values.name.trim()
    const amount = parseAmount(values.amount)
    const start = parseTypedDate(startDraft.current)
    const end = parseTypedDate(endDraft.current)
    const startDate = start ? toApiDate(start) : ''
    const endDate = end ? toApiDate(end) : null
    if (!name || name.length > DESCRIPTION_MAX) next.name = `Enter a name up to ${DESCRIPTION_MAX} characters.`
    if (amount === null || amount <= 0) next.amount = 'Enter an amount above 0, with up to 2 decimals.'
    if (!activeAccounts.some((account) => account.id === values.accountId)) next.accountId = 'Choose an active account.'
    if (!matchingCategories.some((category) => category.id === values.categoryId)) next.categoryId = 'Choose an active matching category.'
    if (!startDate) next.startDate = 'Choose a valid start date.'
    if (endDraft.current.trim() && !endDate) next.endDate = 'Choose a valid end date or leave it blank.'
    else if (startDate && endDate && endDate < startDate) next.endDate = 'End date cannot be before the start date.'
    setErrors(next)
    setFormError(null)
    if (Object.keys(next).length > 0) return

    const input: RecurringInput = {
      name, amount: amount!, type: values.type, accountId: values.accountId, categoryId: values.categoryId,
      frequency: values.frequency, startDate, endDate,
    }
    save.mutate({ input, schedule }, {
      onSuccess: () => {
        notify(schedule ? 'Recurring schedule saved' : 'Recurring schedule added', 'success')
        onClose()
      },
      onError: (error) => {
        if (isApiError(error)) {
          const fieldErrors: Errors = {}
          for (const field of fields) {
            if (error.fieldErrors[field]?.[0]) fieldErrors[field] = error.fieldErrors[field]![0]
          }
          setErrors(fieldErrors)
          if (error.kind === 'conflict' && schedule) setStale(true)
          if (Object.keys(fieldErrors).length && error.kind === 'validation') return
        }
        setFormError(errorMessage(error))
      },
    })
  }

  async function loadLatest() {
    if (!schedule) return
    setReloading(true)
    try {
      const latest = await recurringApi.get(schedule.id)
      if (!isOpen(latest)) {
        notify('This schedule is now closed and can no longer be edited.', 'info')
        onClose()
      } else {
        onReload(latest)
      }
    } catch (error) {
      setFormError(errorMessage(error))
    } finally {
      setReloading(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && !pending && onClose()}
      title={schedule ? 'Edit recurring transaction' : 'New recurring transaction'}
      description={schedule ? 'Changes apply only to unresolved occurrences. Posted transactions are unchanged.' : 'Set up regular income or expenses. Dates follow Pakistan time.'}
    >
      <form noValidate onSubmit={submit}>
        <fieldset disabled={pending} className="space-y-4">
          <FormField label="Name" error={errors.name}>
            {(field) => <Input {...field} autoFocus autoComplete="off" maxLength={DESCRIPTION_MAX} placeholder="e.g. Monthly rent" value={values.name} onChange={(event) => change('name', event.target.value)} />}
          </FormField>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label="Type" error={errors.type}>
              {(field) => (
                <Select {...field} value={values.type} onChange={(event) => {
                  change('type', event.target.value as RecurringType)
                  change('categoryId', '')
                }}>
                  <option value="Expense">Expense</option>
                  <option value="Income">Income</option>
                </Select>
              )}
            </FormField>
            <FormField label="Amount (PKR)" error={errors.amount}>
              {(field) => <Input {...field} inputMode="decimal" autoComplete="off" value={values.amount} onChange={(event) => change('amount', event.target.value)} />}
            </FormField>
          </div>
          <FormField label="Account" error={errors.accountId}>
            {(field) => (
              <Select {...field} value={values.accountId} onChange={(event) => change('accountId', event.target.value)}>
                <option value="">Choose an active account</option>
                {activeAccounts.map((account) => <option key={account.id} value={account.id}>{account.name}</option>)}
              </Select>
            )}
          </FormField>
          <FormField label="Category" error={errors.categoryId}>
            {(field) => (
              <Select {...field} value={values.categoryId} onChange={(event) => change('categoryId', event.target.value)}>
                <option value="">Choose a category</option>
                {matchingCategories.map((category) => <option key={category.id} value={category.id}>{category.label}</option>)}
              </Select>
            )}
          </FormField>
          <FormField label="Frequency" error={errors.frequency} hint={values.frequency === 'Monthly' ? 'Short months use their last day; the original day is kept for later months.' : undefined}>
            {(field) => (
              <Select {...field} value={values.frequency} onChange={(event) => change('frequency', event.target.value as Frequency)}>
                {frequencies.map((frequency) => <option key={frequency}>{frequency}</option>)}
              </Select>
            )}
          </FormField>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label="Start date" error={errors.startDate}>
              {(field) => <DateField {...field} disabled={pending} calendarLabel="Choose start date" value={values.startDate} onChange={(value) => change('startDate', value)} onDraftChange={(text) => { startDraft.current = text }} />}
            </FormField>
            <FormField label="End date (optional)" error={errors.endDate}>
              {(field) => <DateField {...field} disabled={pending} calendarLabel="Choose end date" value={values.endDate} onChange={(value) => change('endDate', value)} onDraftChange={(text) => { endDraft.current = text }} />}
            </FormField>
          </div>
          <p className="text-xs text-muted">Today’s eligible transactions post automatically. Earlier unresolved dates need your approval.</p>
        </fieldset>
        {formError && <p role="alert" className="mt-4 rounded-lg border border-danger/40 bg-expense-soft px-3 py-2 text-sm text-fg">{formError}</p>}
        <DialogFooter>
          {stale && <Button variant="secondary" loading={reloading} onClick={() => void loadLatest()}>Load latest</Button>}
          <Button variant="secondary" onClick={onClose} disabled={pending}>Cancel</Button>
          <Button type="submit" loading={save.isPending} disabled={stale || reloading}>{schedule ? 'Save changes' : 'Create schedule'}</Button>
        </DialogFooter>
      </form>
    </Dialog>
  )
}
