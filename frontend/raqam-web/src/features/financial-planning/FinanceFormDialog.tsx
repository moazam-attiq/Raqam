import { useRef, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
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
import { formatPkr, parseAmount } from '@/lib/money'

export type Values = Record<string, string>
export type Field = {
  name: string
  label: string
  kind: 'text' | 'notes' | 'amount' | 'date' | 'select'
  required?: boolean
  maxLength?: number
  maxAmount?: number
  maxDate?: string
  minDate?: string
  options?: { value: string; label: string }[]
  hint?: string
}
interface Props {
  title: string
  description: string
  submitLabel: string
  fields: Field[]
  initial: Values
  /** For protected writes, a retry uses the exact first payload and request identity. */
  idempotent?: boolean
  /** Versioned writes require reviewing the latest state on a conflict. */
  versioned?: boolean
  validate?: (values: Values) => Values
  preview?: (values: Values) => string | null
  submit: (values: Values, requestId: string) => Promise<unknown>
  refresh: () => Promise<unknown>
  successMessage: string
  onClose: () => void
}

/** A snapshot-based form, rather than silently overwriting a newer server version.
 * Keep typed dates (including invalid drafts) separate from DateField's last valid ISO value.
 */
export function FinanceFormDialog(props: Props) {
  const { fields, onClose, idempotent, versioned } = props
  const { notify } = useToast()
  // Use the shared mutation cache so session expiry is handled consistently. Never auto-retry writes.
  const write = useMutation({ mutationFn: ({ values, id }: { values: Values; id: string }) => props.submit(values, id), retry: false })
  const [values, setValues] = useState<Values>(props.initial)
  const dateDrafts = useRef<Values>(Object.fromEntries(fields.filter((f) => f.kind === 'date').map((f) => [f.name, formatDate(props.initial[f.name])])))
  const [errors, setErrors] = useState<Values>({})
  const [failure, setFailure] = useState<string | null>(null)
  const [pending, setPending] = useState(false)
  const busy = useRef(false)
  const [uncertain, setUncertain] = useState(false)
  const [stale, setStale] = useState(false)
  const attempt = useRef<{ values: Values; id: string } | null>(null)

  function change(name: string, value: string) {
    setValues((old) => ({ ...old, [name]: value }))
    setErrors((old) => ({ ...old, [name]: '' }))
  }

  function close() {
    if (busy.current) return
    if (uncertain) {
      notify('Check the latest records before submitting another entry; the previous result was not confirmed.', 'info')
      void props.refresh()
    }
    onClose()
  }

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy.current || stale || (uncertain && !idempotent)) return
    // Network/server failure may mean the operation committed. Retry the frozen request;
    // do not revalidate it against newly changed balances or a now-settled record.
    let current = uncertain ? attempt.current : null
    if (!current) {
      const next: Values = {}
      const normalized = { ...values }
      for (const field of fields) {
        const raw = (values[field.name] ?? '').trim()
        if (field.kind === 'date') {
          const draft = (dateDrafts.current[field.name] ?? '').trim()
          const date = parseTypedDate(draft)
          const iso = date ? toApiDate(date) : ''
          normalized[field.name] = iso
          if ((draft || field.required) && !date) next[field.name] = 'Enter a valid date.'
          else if (iso && field.minDate && iso < field.minDate) next[field.name] = `Date cannot be before ${formatDate(field.minDate)}.`
          else if (iso && field.maxDate && iso > field.maxDate) next[field.name] = `Date cannot be after ${formatDate(field.maxDate)}.`
        } else if (field.kind === 'amount') {
          const amount = parseAmount(raw)
          if (amount === null || amount <= 0) next[field.name] = 'Enter an amount above 0, with up to 2 decimals.'
          else if (field.maxAmount !== undefined && amount > field.maxAmount) next[field.name] = `Amount cannot exceed ${formatPkr(field.maxAmount)}.`
          else normalized[field.name] = String(amount)
        } else if (field.required && !raw) next[field.name] = `Enter ${field.label.toLowerCase()}.`
        else if (field.kind === 'select' && !field.options?.some((o) => o.value === raw)) next[field.name] = 'Choose an available option.'
        else if (field.maxLength && raw.length > field.maxLength) next[field.name] = `Use at most ${field.maxLength} characters.`
        else normalized[field.name] = raw
      }
      Object.assign(next, props.validate?.(normalized))
      setErrors(next)
      setFailure(null)
      if (Object.keys(next).length > 0) return
      // Reuse identity for a matching payload even after a definitive conflict or rule error.
      current = attempt.current && JSON.stringify(attempt.current.values) === JSON.stringify(normalized)
        ? attempt.current : { values: normalized, id: crypto.randomUUID() }
      attempt.current = current
    }
    busy.current = true
    setPending(true)
    setFailure(null)
    try {
      await write.mutateAsync(current)
      notify(props.successMessage, 'success')
      void props.refresh()
      onClose()
    } catch (error) {
      const apiError = isApiError(error) ? error : null
      const unconfirmed = !apiError || ['network', 'server', 'unknown'].includes(apiError.kind)
        || (uncertain && ['unauthorized', 'tooManyRequests'].includes(apiError.kind))
      setUncertain(unconfirmed)
      setStale(Boolean(versioned && apiError?.kind === 'conflict'))
      const fieldErrors = Object.fromEntries(Object.entries(apiError?.fieldErrors ?? {}).map(([key, messages]) => [key, messages[0] ?? 'Invalid value.']))
      setErrors(fieldErrors)
      if (unconfirmed) {
        setFailure(idempotent
          ? 'The result could not be confirmed. Retry the same request safely, or close and check the latest records before adding another entry.'
          : 'The result could not be confirmed. Close and check the latest records before submitting again.')
      } else {
        setFailure(errorMessage(error) + (versioned && apiError?.kind === 'conflict' ? ' Close and review the latest record before trying again.' : ''))
      }
      if (unconfirmed || apiError?.kind === 'conflict') void props.refresh()
    } finally {
      busy.current = false
      setPending(false)
    }
  }

  const hint = props.preview?.(values)
  return (
    <Dialog open onOpenChange={(open) => !open && close()} title={props.title} description={props.description}>
      <form noValidate onSubmit={send}>
        <fieldset disabled={pending || uncertain || stale} className="space-y-4">
          {fields.map((field) => (
            <FormField key={field.name} label={field.label} hint={field.hint} error={errors[field.name]}>
              {(control) => field.kind === 'select' ? (
                <Select {...control} value={values[field.name] ?? ''} onChange={(event) => change(field.name, event.target.value)}>
                  <option value="">Choose {field.label.toLowerCase()}</option>
                  {field.options?.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
                </Select>
              ) : field.kind === 'date' ? (
                <DateField {...control} value={values[field.name] ?? ''} maxDate={field.maxDate}
                  disabled={pending || uncertain || stale} onChange={(value) => change(field.name, value)}
                  onDraftChange={(draft) => { dateDrafts.current[field.name] = draft }}
                />
              ) : field.kind === 'notes' ? (
                <textarea {...control} rows={3} maxLength={field.maxLength} value={values[field.name] ?? ''}
                  className="w-full rounded-lg border border-line bg-surface px-3 py-2 text-sm text-fg outline-none focus-visible:ring-2 focus-visible:ring-brand"
                  onChange={(event) => change(field.name, event.target.value)} />
              ) : (
                <Input {...control} autoComplete="off" inputMode={field.kind === 'amount' ? 'decimal' : 'text'} maxLength={field.maxLength}
                  placeholder={field.kind === 'amount' ? '0.00' : undefined} value={values[field.name] ?? ''} onChange={(event) => change(field.name, event.target.value)} />
              )}
            </FormField>
          ))}
        </fieldset>
        {hint && <p className="mt-4 rounded-lg border border-line bg-sunken px-3 py-2 text-sm text-fg">{hint}</p>}
        {failure && <p role="alert" className="mt-4 rounded-lg border border-danger/40 bg-expense-soft px-3 py-2 text-sm text-danger">{failure}</p>}
        <DialogFooter>
          <Button variant="secondary" disabled={pending} onClick={close}>{stale || uncertain ? 'Close and review' : 'Cancel'}</Button>
          <Button type="submit" loading={pending} disabled={stale || (uncertain && !idempotent)}>{uncertain && idempotent ? 'Retry safely' : props.submitLabel}</Button>
        </DialogFooter>
      </form>
    </Dialog>
  )
}
