import { useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { FormField } from '@/components/ui/FormField'
import { Select } from '@/components/ui/Select'
import { Spinner } from '@/components/ui/Spinner'
import { Table, Td, Th } from '@/components/ui/Table'
import { initialMapping, mappingProblem } from './import-display'
import { useImportOptions } from './imports-api'
import type { ImportBatch, ImportMapping } from './imports-api'

type ColumnField = 'dateColumn' | 'descriptionColumn' | 'referenceColumn' | 'amountColumn' | 'debitColumn' | 'creditColumn'

export function ImportMappingForm({ batch, busy, onApply, onBack }: {
  batch: ImportBatch
  busy: boolean
  onApply: (mapping: ImportMapping) => void
  onBack?: () => void
}) {
  const [mapping, setMapping] = useState(() => initialMapping(batch))
  const [error, setError] = useState('')
  const [confirmReset, setConfirmReset] = useState(false)
  const options = useImportOptions()
  const header = batch.sample.find((row) => row.rowNumber === mapping.headerRow)
  const headings = Array.from({ length: batch.columnCount }, (_, index) =>
    `${index + 1}: ${header?.cells[index]?.trim() || 'Unnamed column'}`)

  function change<K extends keyof ImportMapping>(key: K, value: ImportMapping[K]) {
    setMapping((previous) => ({ ...previous, [key]: value }))
    setError('')
  }

  function chooseHeader(rowNumber: number) {
    setMapping((previous) => ({
      ...previous,
      headerRow: rowNumber,
      dateColumn: null, descriptionColumn: null, referenceColumn: null,
      amountColumn: null, debitColumn: null, creditColumn: null,
    }))
    setError('')
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    const problem = mappingProblem(mapping, batch)
    if (problem) { setError(problem); return }
    if (batch.status === 'Previewed') setConfirmReset(true)
    else onApply(mapping)
  }

  function columnField(label: string, key: ColumnField, optional = false) {
    return (
      <FormField label={label}>
        {(field) => (
          <Select {...field} value={mapping[key] ?? ''} disabled={busy} required={!optional} onChange={(event) => change(key, event.target.value === '' ? null : Number(event.target.value))}>
            <option value="">{optional ? 'None' : 'Choose column'}</option>
            {headings.map((heading, index) => <option key={index} value={index}>{heading}</option>)}
          </Select>
        )}
      </FormField>
    )
  }

  return (
    <div className="space-y-5">
      <Card>
        <CardHeader><h2 className="font-semibold">Statement sample</h2><span className="text-xs text-muted">First {batch.sample.length} rows</span></CardHeader>
        <div className="max-h-72 overflow-auto" tabIndex={0} role="region" aria-label="Scrollable statement sample">
          <Table aria-label="Statement sample">
            <thead><tr><Th>Row</Th>{headings.map((_, index) => <Th key={index}>{`Column ${index + 1}`}</Th>)}</tr></thead>
            <tbody>{batch.sample.map((row) => (
              <tr key={row.rowNumber} className={row.rowNumber === mapping.headerRow ? 'bg-sunken font-semibold' : ''}>
                <Td className="whitespace-nowrap">{row.rowNumber}{row.rowNumber === mapping.headerRow && ' (header)'}</Td>
                {headings.map((_, index) => <Td key={index} className="min-w-28 max-w-xs break-words">{row.cells[index] ?? ''}</Td>)}
              </tr>
            ))}</tbody>
          </Table>
        </div>
      </Card>
      <Card>
        <CardHeader><h2 className="font-semibold">Map columns</h2></CardHeader>
        <CardBody>
          {options.isPending ? <Spinner /> : options.isError ? <ErrorState error={options.error} onRetry={() => void options.refetch()} /> : (
            <form onSubmit={submit} className="space-y-5">
              {batch.suggestedMapping && <p className="rounded-lg bg-sunken p-3 text-sm">Your account's saved mapping has been pre-filled where column names match. Check it against this file.</p>}
              <FormField label="Header row" hint="Select the row containing the column names. Earlier rows will be ignored.">
                {(field) => <Select {...field} disabled={busy} value={mapping.headerRow} onChange={(event) => chooseHeader(Number(event.target.value))}>
                  {batch.sample.map((row) => <option key={row.rowNumber} value={row.rowNumber}>Row {row.rowNumber}</option>)}
                </Select>}
              </FormField>
              <div className="grid gap-4 sm:grid-cols-2">
                {columnField('Date column', 'dateColumn')}
                <FormField label="Date format">
                  {(field) => <Select {...field} required disabled={busy} value={mapping.dateFormat ?? ''} onChange={(event) => change('dateFormat', event.target.value || null)}>
                    <option value="">Choose date format</option>
                    {options.data.dateFormats.map((format) => <option key={format.format} value={format.format}>{format.label}</option>)}
                  </Select>}
                </FormField>
                {columnField('Description column', 'descriptionColumn')}
                {columnField('Reference column (optional)', 'referenceColumn', true)}
                <FormField label="Amount layout">
                  {(field) => <Select {...field} disabled={busy} value={mapping.amountLayout} onChange={(event) => change('amountLayout', event.target.value as ImportMapping['amountLayout'])}>
                    <option value="Signed">One signed amount column</option>
                    <option value="DebitCredit">Separate debit and credit columns</option>
                  </Select>}
                </FormField>
                <FormField label="Decimal separator">
                  {(field) => <Select {...field} disabled={busy} value={mapping.decimalSeparator} onChange={(event) => change('decimalSeparator', event.target.value as ImportMapping['decimalSeparator'])}>
                    <option value=".">Full stop (1,234.50)</option>
                    <option value=",">Comma (1.234,50)</option>
                  </Select>}
                </FormField>
                {mapping.amountLayout === 'Signed' ? <>
                  {columnField('Amount column', 'amountColumn')}
                  <label className="flex items-center gap-2 text-sm">
                    <input type="checkbox" checked={mapping.invertSign} disabled={busy} onChange={(event) => change('invertSign', event.target.checked)} className="size-4 accent-brand" />
                    Reverse sign (positive is expense)
                  </label>
                </> : <>
                  {columnField('Debit (expense) column', 'debitColumn')}
                  {columnField('Credit (income) column', 'creditColumn')}
                </>}
              </div>
              {error && <p role="alert" className="text-sm text-danger">{error}</p>}
              <div className="flex flex-wrap gap-2">
                {onBack && <Button variant="secondary" disabled={busy} onClick={onBack}>Back to review</Button>}
                <Button type="submit" loading={busy}>Preview rows</Button>
              </div>
            </form>
          )}
        </CardBody>
      </Card>
      <ConfirmDialog open={confirmReset} onOpenChange={setConfirmReset} title="Change the mapping?" description="All inclusion and category choices will reset when the rows are re-evaluated." confirmLabel="Reset and preview" onConfirm={() => { setConfirmReset(false); onApply(mapping) }} />
    </div>
  )
}
