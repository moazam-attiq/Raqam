import { ArrowLeft } from 'lucide-react'
import { Link } from 'react-router'
import { useForm } from 'react-hook-form'
import { PageHeader } from '@/components/layout/PageHeader'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ErrorState } from '@/components/ui/ErrorState'
import { FormField } from '@/components/ui/FormField'
import { Input } from '@/components/ui/Input'
import { Skeleton } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast-context'
import { useSession } from '@/features/auth/session'
import { errorMessage, isApiError } from '@/lib/api/errors'
import { useNotificationPreferences, useSaveNotificationPreferences } from './notifications-api'
import { BrowserPushSettings } from './BrowserPushSettings'
import type { NotificationSettings } from './notifications-api'

type ToggleField = { [K in keyof NotificationSettings]: NotificationSettings[K] extends boolean ? K : never }[keyof NotificationSettings]
type NumberField = { [K in keyof NotificationSettings]: NotificationSettings[K] extends number ? K : never }[keyof NotificationSettings]

const groups: { title: string; fields: { name: ToggleField; label: string; description?: string; number?: { name: NumberField; label: string; min: number; max: number } }[] }[] = [
  { title: 'Budgets', fields: [
    { name: 'budgetWarningEnabled', label: 'Budget warning', description: 'Warn when spending reaches a percentage of a monthly budget.', number: { name: 'budgetWarningPercent', label: 'Warning threshold (%)', min: 1, max: 99 } },
    { name: 'budgetLimitEnabled', label: 'Budget limit reached', description: 'Alert when spending reaches or exceeds 100% of a budget.' },
  ] },
  { title: 'Recurring transactions', fields: [
    { name: 'recurringUpcomingEnabled', label: 'Upcoming transaction', description: 'Remind me before a scheduled transaction is due.', number: { name: 'recurringLeadDays', label: 'Days before transaction', min: 0, max: 30 } },
  ] },
  { title: 'Debts', fields: [
    { name: 'debtDueEnabled', label: 'Repayment due', description: 'Remind me of an outstanding repayment before its due date.', number: { name: 'debtLeadDays', label: 'Days before repayment', min: 0, max: 30 } },
    { name: 'debtOverdueEnabled', label: 'Overdue repayment', description: 'Alert when an outstanding repayment is past its due date.' },
  ] },
  { title: 'Savings goals', fields: [
    { name: 'savingsMilestoneEnabled', label: 'Savings milestones and completion', description: 'Celebrate reaching a configured milestone and the full savings target.', number: { name: 'savingsMilestonePercent', label: 'Milestone threshold (%)', min: 1, max: 99 } },
  ] },
]

function PreferencesForm({ owner, settings }: { owner: string; settings: NotificationSettings }) {
  const save = useSaveNotificationPreferences(owner)
  const { notify } = useToast()
  const { register, handleSubmit, reset, setError, formState: { errors, isDirty, dirtyFields } } = useForm<NotificationSettings>({
    defaultValues: settings,
    values: settings,
    // A background server response must not erase edits the user is making.
    resetOptions: { keepDirtyValues: true },
  })

  function submit(values: NotificationSettings) {
    save.mutate(values, {
      onSuccess: (saved) => {
        reset(saved, { keepDirtyValues: false, keepDirty: false })
        notify('Notification preferences saved', 'success')
      },
      onError: (error) => {
        if (isApiError(error)) {
          for (const [name, messages] of Object.entries(error.fieldErrors)) {
            if (Object.hasOwn(settings, name) && messages[0]) setError(name as keyof NotificationSettings, { message: messages[0] })
          }
        }
        notify(errorMessage(error), 'error')
      },
    })
  }

  return (
    <form onSubmit={handleSubmit(submit)} noValidate className="space-y-4">
      {groups.map(({ title, fields }) => (
        <Card key={title}>
          <fieldset disabled={save.isPending} className="min-w-0 px-4 pb-1 pt-4 sm:px-5">
            <legend className="float-left mb-1 w-full text-base font-semibold text-fg">{title}</legend>
            <div className="clear-both divide-y divide-line">
              {fields.map(({ name, label, description, number }) => (
                <div key={name} className="grid gap-3 py-4 sm:grid-cols-[minmax(0,1fr)_12rem] sm:items-center">
                  <div className="min-w-0">
                    <label className="flex cursor-pointer items-start gap-3 text-sm font-medium text-fg">
                      <input type="checkbox" className="mt-0.5 size-4 shrink-0 accent-brand" {...register(name)}
                        aria-invalid={errors[name] ? true : undefined}
                        aria-describedby={[description ? `${name}-hint` : null, errors[name] ? `${name}-error` : null].filter(Boolean).join(' ') || undefined} />
                      {label}
                    </label>
                    {description && <p id={`${name}-hint`} className="ml-7 mt-1 text-xs text-muted">{description}</p>}
                    {errors[name]?.message && <p id={`${name}-error`} role="alert" className="ml-7 mt-1 text-xs text-danger">{errors[name]?.message}</p>}
                  </div>
                  {number && (
                    <div className="ml-7 sm:ml-0">
                      <FormField label={number.label} error={errors[number.name]?.message}
                        hint={number.min === 0 ? '0 means on the due date.' : undefined}>
                        {(field) => <Input {...field} type="number" min={number.min} max={number.max} step={1} inputMode="numeric"
                          invalid={field['aria-invalid'] === true} {...register(number.name, {
                            valueAsNumber: true,
                            validate: (value) => (Number.isInteger(value) && value >= number.min && value <= number.max) || `Enter a whole number from ${number.min} to ${number.max}.`,
                          })} />}
                      </FormField>
                    </div>
                  )}
                </div>
              ))}
            </div>
          </fieldset>
        </Card>
      ))}
      {save.isError && <p role="alert" className="text-sm text-danger">{errorMessage(save.error)}</p>}
      <div className="flex flex-wrap items-center gap-3">
        <Button type="submit" loading={save.isPending} disabled={!isDirty}>Save preferences</Button>
        <Button variant="secondary" disabled={save.isPending || !Object.keys(dirtyFields).length} onClick={() => { reset(settings, { keepDirtyValues: false, keepDirty: false }); save.reset() }}>Discard changes</Button>
      </div>
      <p className="text-xs text-muted">Changes apply to future alerts. Existing notification history is kept.</p>
    </form>
  )
}

export function NotificationPreferencesPage() {
  const owner = useSession().data?.id ?? ''
  const preferences = useNotificationPreferences(owner)
  return (
    <>
      <Link to="/notifications" className="mb-3 inline-flex items-center gap-1.5 text-sm font-medium text-muted hover:text-fg"><ArrowLeft className="size-4" aria-hidden="true" /> Notifications</Link>
      <PageHeader title="Notification preferences" description="Choose which alerts you receive and when they appear." />
      <BrowserPushSettings key={owner} owner={owner} />
      {preferences.isPending ? (
        <Card role="status" aria-label="Loading notification preferences" className="space-y-4 p-5">
          {[1, 2, 3, 4].map((i) => <Skeleton key={i} className="h-16 w-full" />)}
        </Card>
      ) : preferences.isError ? (
        <Card><ErrorState error={preferences.error} onRetry={() => void preferences.refetch()} /></Card>
      ) : preferences.data ? <PreferencesForm key={owner} owner={owner} settings={preferences.data} /> : null}
    </>
  )
}
