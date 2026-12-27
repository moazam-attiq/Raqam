import { useRef, useState } from 'react'
import { DateField } from '@/components/ui/DateField'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/dates'
import { defaultCustomRange, isValidRange, MAX_RANGE_DAYS, periodKeys, periodLabels, presetPeriod } from './dashboard-period'
import type { Period, PeriodKey } from './dashboard-period'

interface PeriodFilterProps {
  period: Period
  /** Today in API format: the latest date a custom range can end on. */
  today: string
  onChange: (period: Period) => void
  /** True only once both custom dates have been committed as a valid range. */
  onRangeReady?: (ready: boolean) => void
}

/** This month, last month, this year, or a custom range. The chosen range is spelled out beside the buttons. */
export function PeriodFilter({ period, today, onChange, onRangeReady }: PeriodFilterProps) {
  function choose(key: PeriodKey) {
    if (key === period.key) {
      return
    }
    onRangeReady?.(true)
    onChange(key === 'custom' ? { key, ...defaultCustomRange(today) } : presetPeriod(key, today))
  }

  return (
    <section aria-label="Period" className="mb-5 space-y-3">
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
        <div role="group" aria-label="Choose a period" className="inline-flex flex-wrap gap-1 rounded-lg border border-line bg-surface p-0.5">
          {periodKeys.map((key) => (
            <button
              key={key}
              type="button"
              aria-pressed={period.key === key}
              onClick={() => choose(key)}
              className={cn(
                'h-8 rounded-md px-3 text-sm font-medium transition-colors',
                period.key === key ? 'bg-brand text-on-brand' : 'text-muted hover:bg-sunken hover:text-fg',
              )}
            >
              {periodLabels[key]}
            </button>
          ))}
        </div>
        <p className="num text-sm text-muted" aria-live="polite">
          {formatDate(period.from)} – {formatDate(period.to)}
        </p>
      </div>

      {period.key === 'custom' && <CustomRange key={`${period.from}|${period.to}`} period={period} today={today} onChange={onChange} onRangeReady={onRangeReady} />}
    </section>
  )
}

function CustomRange({ period, today, onChange, onRangeReady }: PeriodFilterProps) {
  // The dates being edited: kept here until they make a valid range, so a half-changed range never reaches the API.
  const [draft, setDraft] = useState({ from: period.from, to: period.to })

  const uncommitted = useRef(new Set<'from' | 'to'>())
  function edit(field: 'from' | 'to') {
    uncommitted.current.add(field)
    onRangeReady?.(false)
  }

  function update(field: 'from' | 'to', value: string) {
    const next = { ...draft, [field]: value }
    setDraft(next)
    uncommitted.current.delete(field)
    const ready = uncommitted.current.size === 0 && isValidRange(next.from, next.to, today)
    onRangeReady?.(ready)
    if (ready) {
      onChange({ key: 'custom', ...next })
    }
  }

  const error =
    !draft.from || !draft.to
      ? 'Choose both dates.'
      : draft.from > draft.to
        ? 'The start date must be on or before the end date.'
        : !isValidRange(draft.from, draft.to, today)
          ? `Choose a range shorter than ${Math.floor(MAX_RANGE_DAYS / 365)} years, starting in 2000 or later.`
          : null

  return (
    <div className="flex flex-wrap items-start gap-3">
      <div className="w-44">
        <label htmlFor="dashboard-from" className="mb-1 block text-xs font-medium text-muted">
          From
        </label>
        <DateField id="dashboard-from" value={draft.from} maxDate={today} onDraftChange={() => edit('from')} onChange={(value) => update('from', value)} aria-invalid={error ? true : undefined} aria-describedby={error ? 'dashboard-range-error' : undefined} />
      </div>
      <div className="w-44">
        <label htmlFor="dashboard-to" className="mb-1 block text-xs font-medium text-muted">
          To
        </label>
        <DateField id="dashboard-to" value={draft.to} maxDate={today} onDraftChange={() => edit('to')} onChange={(value) => update('to', value)} aria-invalid={error ? true : undefined} aria-describedby={error ? 'dashboard-range-error' : undefined} />
      </div>
      {error && (
        <p id="dashboard-range-error" role="alert" className="self-end pb-2.5 text-sm text-danger">
          {error}
        </p>
      )}
    </div>
  )
}
