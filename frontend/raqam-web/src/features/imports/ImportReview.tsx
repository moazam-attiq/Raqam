import { useState } from 'react'
import { Link } from 'react-router'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardBody, CardHeader } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { FormField } from '@/components/ui/FormField'
import { Pagination } from '@/components/ui/Pagination'
import { Select } from '@/components/ui/Select'
import { Spinner } from '@/components/ui/Spinner'
import { useCategories } from '@/features/categories/categories-api'
import { categoryOptions } from '@/features/categories/category-options'
import { formatDate } from '@/lib/dates'
import { formatPkr } from '@/lib/money'
import { canReview, rowStatusLabels } from './import-display'
import { useImportRows } from './imports-api'
import type { ImportBatch, ImportRow, RowFilter, RowUpdate } from './imports-api'
import type { Category } from '@/features/categories/categories-api'

function CategorySelect({ row, categories, disabled, onUpdate }: {
  row: ImportRow; categories: Category[]; disabled: boolean; onUpdate: (update: RowUpdate) => void
}) {
  const options = row.type ? categoryOptions(categories, { type: row.type }) : []
  const unavailable = row.categoryId && !options.some((option) => option.id === row.categoryId)
  return (
    <FormField label={`Category for row ${row.rowNumber}`}>
      {(field) => <Select {...field} disabled={disabled} value={row.categoryId ?? ''} onChange={(event) => onUpdate({
        rowIds: [row.id], ...(event.target.value ? { categoryId: event.target.value } : { clearCategory: true }),
      })}>
        <option value="">Choose category</option>
        {unavailable && <option value={row.categoryId!} disabled>Unavailable category</option>}
        {options.map((option) => <option key={option.id} value={option.id}>{option.label}</option>)}
      </Select>}
    </FormField>
  )
}

export function ImportReview({ batch, busy, onUpdate, onConfirm, onMapping }: {
  batch: ImportBatch
  busy: boolean
  onUpdate: (update: RowUpdate) => Promise<boolean>
  onConfirm: () => void
  onMapping: () => void
}) {
  const counts = batch.counts
  const [filter, setFilter] = useState<RowFilter>('all')
  const [page, setPage] = useState(1)
  const [selected, setSelected] = useState<string[]>([])
  const [bulkCategory, setBulkCategory] = useState('')
  const rowsQuery = useImportRows(batch.id, filter, page)
  const categoriesQuery = useCategories(false)
  const rows = rowsQuery.data?.items ?? []
  const categories = categoriesQuery.data ?? []
  const selectable = rows.filter(canReview)
  const selectedRows = selectable.filter((row) => selected.includes(row.id))
  const type = selectedRows[0]?.type
  const sameType = !!type && selectedRows.every((row) => row.type === type)
  const bulkOptions = sameType ? categoryOptions(categories, { type }) : []
  const locked = busy || rowsQuery.isFetching
  const confirmDisabled = locked || rowsQuery.isError || categoriesQuery.isError || categoriesQuery.isPending || !counts || counts.included === 0 || counts.needsCategory > 0

  function changeSelection(ids: string[]) {
    setSelected(ids)
    setBulkCategory('')
  }
  function changePage(next: number) {
    setPage(next)
    changeSelection([])
  }
  async function update(request: RowUpdate) {
    if (await onUpdate(request)) {
      changeSelection([])
      // Categorising a row can remove it from the current filter; go to the first remaining page.
      if (filter === 'needsCategory') changePage(1)
    }
  }

  return (
    <div className="space-y-5">
      <Card>
        <CardHeader className="flex-wrap">
          <h2 className="font-semibold">Review rows</h2>
          <Button variant="secondary" disabled={busy} onClick={onMapping}>Change mapping</Button>
        </CardHeader>
        <CardBody className="space-y-4">
          <dl className="grid grid-cols-2 gap-3 sm:grid-cols-5" aria-label="Review totals">
            {([['Valid', counts?.valid], ['Invalid', counts?.invalid], ['Possible duplicates', counts?.possibleDuplicates], ['Included', counts?.included], ['Need category', counts?.needsCategory]] as const).map(([label, value]) =>
              <div key={label} className="rounded-lg border border-line p-3"><dt className="text-xs text-muted">{label}</dt><dd className="num mt-1 text-xl font-semibold">{value ?? '—'}</dd></div>)}
          </dl>
          {batch.warnings.map((warning) => <p key={warning} className="rounded-lg bg-warn-soft p-3 text-sm text-warn" role="status">{warning}</p>)}
          <p className="text-sm text-muted">Check dates and amounts against the statement. Invalid rows cannot be included. Possible duplicates are excluded unless you choose to include them. Assign a category to every included row.</p>
          <div className="flex flex-wrap items-center gap-3">
            <Button disabled={confirmDisabled} onClick={onConfirm}>Confirm {counts?.included ?? 0} rows</Button>
            {counts?.needsCategory ? <p className="text-sm text-muted" role="status">{counts.needsCategory} included rows still need a category.</p> : null}
          </div>
        </CardBody>
      </Card>
      <Card>
        <CardBody className="space-y-4">
          <FormField label="Show rows">
            {(field) => <Select {...field} className="max-w-xs" disabled={busy} value={filter} onChange={(event) => { setFilter(event.target.value as RowFilter); changePage(1) }}>
              <option value="all">All rows</option><option value="Valid">Valid</option><option value="Invalid">Invalid</option><option value="PossibleDuplicate">Possible duplicates</option><option value="needsCategory">Included, needs category</option>
            </Select>}
          </FormField>
          {categoriesQuery.isError && <ErrorState error={categoriesQuery.error} onRetry={() => void categoriesQuery.refetch()} />}
          {categoriesQuery.isPending && <Spinner label="Loading categories" />}
          {categoriesQuery.isSuccess && categories.length === 0 && <p className="text-sm text-muted">No active categories. <Link to="/categories" className="text-brand underline">Create categories</Link>, then return to this import.</p>}
          {rowsQuery.isPending ? <Spinner label="Loading rows" /> : rowsQuery.isError ? <ErrorState error={rowsQuery.error} onRetry={() => void rowsQuery.refetch()} /> : (
            <>
              {selectable.length > 0 && <div className="space-y-3 rounded-lg border border-line bg-sunken/40 p-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <label className="flex items-center gap-2 text-sm font-medium"><input type="checkbox" className="size-4 accent-brand" disabled={locked} checked={selectedRows.length === selectable.length} onChange={(event) => changeSelection(event.target.checked ? selectable.map((row) => row.id) : [])} />Select all importable rows on this page</label>
                  <span role="status" className="text-xs text-muted">{selectedRows.length} selected</span>
                </div>
                {selectedRows.length > 0 && <>
                  <div className="flex flex-wrap gap-2">
                    <Button size="sm" variant="secondary" disabled={locked} onClick={() => void update({ rowIds: selectedRows.map((row) => row.id), included: true })}>Include selected</Button>
                    <Button size="sm" variant="secondary" disabled={locked} onClick={() => void update({ rowIds: selectedRows.map((row) => row.id), included: false })}>Exclude selected</Button>
                    <Button size="sm" variant="secondary" disabled={locked} onClick={() => void update({ rowIds: selectedRows.map((row) => row.id), clearCategory: true })}>Clear categories</Button>
                  </div>
                  {sameType ? <div className="flex flex-wrap items-end gap-2">
                    <div className="min-w-0 flex-1">
                      <FormField label="Category for selected rows">
                        {(field) => <Select {...field} disabled={locked || categoriesQuery.isPending || categoriesQuery.isError} value={bulkCategory} onChange={(event) => setBulkCategory(event.target.value)}>
                          <option value="">Choose category</option>{bulkOptions.map((option) => <option key={option.id} value={option.id}>{option.label}</option>)}
                        </Select>}
                      </FormField>
                    </div>
                    <Button disabled={locked || !bulkCategory || categoriesQuery.isError} onClick={() => void update({ rowIds: selectedRows.map((row) => row.id), categoryId: bulkCategory })}>Apply category</Button>
                  </div> : <p className="text-xs text-muted">Select only income rows or only expense rows to apply one category.</p>}
                </>}
              </div>}
              {rows.length === 0 ? <EmptyState title="No matching rows" /> : (
                <ul className="divide-y divide-line">
                  {rows.map((row) => (
                    <li key={row.id} className="grid min-w-0 gap-3 py-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,16rem)]">
                      <div className="min-w-0 space-y-2">
                        <div className="flex flex-wrap items-center gap-2">
                          {canReview(row) && <input type="checkbox" aria-label={`Select row ${row.rowNumber}`} className="size-4 shrink-0 accent-brand" disabled={locked} checked={selected.includes(row.id)} onChange={(event) => changeSelection(event.target.checked ? [...selected, row.id] : selected.filter((id) => id !== row.id))} />}
                          <span className="text-xs font-medium text-muted">Row {row.rowNumber}</span>
                          <Badge tone={row.status === 'Invalid' ? 'expense' : row.status === 'PossibleDuplicate' ? 'warning' : 'neutral'}>{rowStatusLabels[row.status]}</Badge>
                        </div>
                        <p className="break-words text-sm font-medium">{row.description ?? 'Unparsed row'}</p>
                        {row.amount !== null && <p className="flex flex-wrap gap-x-3 text-sm"><span className="text-muted">{formatDate(row.date)}</span><span className={row.type === 'Income' ? 'num text-income' : 'num text-expense'}>{row.type === 'Income' ? '+ ' : '− '}{formatPkr(row.amount)}</span><span>{row.type}</span></p>}
                        {row.reference && <p className="break-words text-xs text-muted">Reference: {row.reference}</p>}
                        {row.message && <p className="break-words text-sm text-muted">{row.message}</p>}
                        <details className="text-xs text-muted">
                          <summary className="cursor-pointer">Original CSV cells</summary>
                          <ol className="mt-2 list-decimal space-y-1 pl-5">{row.rawCells.map((cell, index) => <li className="break-all" key={index}>{cell || 'Empty'}</li>)}</ol>
                        </details>
                      </div>
                      {canReview(row) ? <div className="min-w-0 space-y-2">
                        <label className="flex items-center gap-2 text-sm"><input type="checkbox" className="size-4 accent-brand" aria-label={`Include row ${row.rowNumber}`} checked={row.included} disabled={locked} onChange={(event) => void update({ rowIds: [row.id], included: event.target.checked })} />Include in import</label>
                        <CategorySelect row={row} categories={categories} disabled={locked || !categoriesQuery.isSuccess} onUpdate={(request) => void update(request)} />
                      </div> : <p className="self-center text-sm text-muted">Excluded — cannot be imported</p>}
                    </li>
                  ))}
                </ul>
              )}
              <Pagination {...rowsQuery.data} disabled={locked} onPageChange={changePage} />
            </>
          )}
        </CardBody>
      </Card>
    </div>
  )
}
