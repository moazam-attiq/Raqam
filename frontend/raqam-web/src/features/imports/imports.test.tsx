import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { json, mockApi } from '@/test/api-mock'
import { renderApp } from '@/test/render-app'
import type { ImportBatch, ImportMapping, ImportRow, RowUpdate } from './imports-api'

const sample = [
  { rowNumber: 1, cells: ['Sample bank'] },
  { rowNumber: 2, cells: ['Date', 'Description', 'Reference', 'Amount'] },
  { rowNumber: 3, cells: ['01/09/2025', 'Salary', 'SAL', '5000'] },
  { rowNumber: 4, cells: ['02/09/2025', 'Groceries', 'GRO', '-500'] },
]
const signed: ImportMapping = {
  headerRow: 2, dateColumn: 0, dateFormat: 'd/M/yyyy', descriptionColumn: 1, referenceColumn: 2,
  amountLayout: 'Signed', amountColumn: 3, debitColumn: null, creditColumn: null, invertSign: false, decimalSeparator: '.',
}
const batch: ImportBatch = {
  id: 'batch', accountId: 'bank', originalFileName: 'statement.csv', status: 'Uploaded',
  totalRows: 0, importedRows: 0, invalidRows: 0, duplicateRows: 0, createdAtUtc: '2025-09-15T12:00:00Z',
  confirmedAtUtc: null, version: 1, mapping: null, suggestedMapping: null, guessedHeaderRow: 2,
  columnCount: 4, sample, counts: null, previouslyImportedAtUtc: null, warnings: [],
}
function row(rowNumber: number, overrides: Partial<ImportRow>): ImportRow {
  return {
    id: `r${rowNumber}`, rowNumber, status: 'Valid', message: null, rawCells: ['02/09/2025', 'Groceries', 'GRO', '-500'],
    date: '2025-09-02', amount: 500, type: 'Expense', description: 'Groceries', reference: null,
    included: true, categoryId: null, createdTransactionId: null, ...overrides,
  }
}
const originalRows = [
  row(3, { type: 'Income', amount: 5000, description: 'Salary' }),
  row(4, {}),
  row(5, { description: 'Transport' }),
  row(6, { status: 'PossibleDuplicate', included: false, message: 'Same as row 4 in this file.' }),
  row(7, { status: 'Invalid', included: false, type: null, date: null, amount: null, description: null, message: 'Date is invalid.' }),
]
const initialCounts = { valid: 3, invalid: 1, possibleDuplicates: 1, included: 3, needsCategory: 3 }
const category = (id: string, name: string, type: string) => ({ id, name, type, parentCategoryId: null, isArchived: false })
const previewed: ImportBatch = { ...batch, status: 'Previewed', mapping: signed, totalRows: 5, invalidRows: 1, duplicateRows: 1, counts: initialCounts }

function fakeApi({ initial = batch, rows = originalRows, history = true, confirmError = false }: {
  initial?: ImportBatch; rows?: ImportRow[]; history?: boolean; confirmError?: boolean
} = {}) {
  let current = { ...initial }
  let data = rows.map((r) => ({ ...r }))
  const counts = () => ({
    valid: data.filter((r) => r.status === 'Valid').length,
    invalid: data.filter((r) => r.status === 'Invalid').length,
    possibleDuplicates: data.filter((r) => r.status === 'PossibleDuplicate').length,
    included: data.filter((r) => r.included).length,
    needsCategory: data.filter((r) => r.included && !r.categoryId).length,
  })
  return mockApi(({ method, path, body, query }) => {
    if (path === '/auth/me') return json({ id: 'user', email: 'test@example.com' })
    if (path === '/accounts') return json([{ id: 'bank', name: 'Bank', isArchived: false }, { id: 'old', name: 'Old bank', isArchived: true }])
    if (path === '/categories') return json([category('food', 'Food', 'Expense'), category('salary', 'Salary category', 'Income')])
    if (path === '/imports/options') return json({ maxFileBytes: 2097152, maxRows: 5000, dateFormats: [{ format: 'd/M/yyyy', label: 'Day/month/year, 31/12/2026' }] })
    if (path === '/imports' && method === 'GET') return json(history || current.status !== 'Uploaded' ? [current] : [])
    if (path === '/imports' && method === 'POST') return json(current, 201)
    if (path === '/imports/batch' && method === 'GET') return json(current)
    if (path === '/imports/batch/mapping' && method === 'PUT') {
      data = originalRows.map((r) => ({ ...r }))
      current = { ...previewed, mapping: body as ImportMapping, warnings: ['Check that the dates are correct.'], counts: counts() }
      return json(current)
    }
    if (path === '/imports/batch/rows' && method === 'GET') {
      const filtered = data.filter((r) => (!query.status || r.status === query.status) && (!query.needsCategory || (r.included && !r.categoryId)))
      const page = Number(query.page)
      return json({ items: filtered.slice((page - 1) * 50, page * 50), page, pageSize: 50, totalPages: Math.ceil(filtered.length / 50), totalCount: filtered.length })
    }
    if (path === '/imports/batch/rows' && method === 'PATCH') {
      const update = body as RowUpdate
      data = data.map((r) => update.rowIds.includes(r.id) ? { ...r,
        included: update.included ?? r.included,
        categoryId: update.clearCategory ? null : update.categoryId ?? r.categoryId,
      } : r)
      current = { ...current, counts: counts() }
      return json(current.counts)
    }
    if (path === '/imports/batch/confirm' && method === 'POST') {
      if (confirmError) return json({ detail: 'The final balance would be negative.' }, 400)
      current = { ...current, status: 'Confirmed', importedRows: counts().included, confirmedAtUtc: '2025-09-15T12:10:00Z' }
      return json(current)
    }
    if (path === '/imports/batch/cancel' && method === 'POST') {
      current = { ...current, status: 'Cancelled' }
      return json(current)
    }
    return undefined
  })
}

afterEach(() => vi.unstubAllGlobals())

describe('CSV imports', () => {
  it('uploads multipart, maps columns, reviews categories and confirms the approved rows', async () => {
    const { sent } = fakeApi()
    const user = userEvent.setup()
    renderApp('/imports')

    await user.selectOptions(await screen.findByLabelText('Account'), 'bank')
    expect(screen.queryByRole('option', { name: 'Old bank' })).not.toBeInTheDocument()
    const file = new File(['Date,Amount\n01/09/2025,5000'], 'statement.csv', { type: 'text/csv' })
    await user.upload(screen.getByLabelText('CSV file'), file)
    await user.click(screen.getByRole('button', { name: 'Upload and map columns' }))
    await screen.findByRole('heading', { name: 'Map statement' })

    const request = sent('POST', '/imports')[0]!
    expect(request.body).toBeInstanceOf(FormData)
    expect((request.body as FormData).get('accountId')).toBe('bank')
    expect(((request.body as FormData).get('file') as File).name).toBe('statement.csv')
    expect(request.headers['X-CSRF-TOKEN']).toBe('test-token')
    expect(request.headers['Content-Type']).toBeUndefined()

    expect(await screen.findByLabelText('Header row')).toHaveValue('2')
    await user.selectOptions(screen.getByLabelText('Date column'), '0')
    await user.selectOptions(screen.getByLabelText('Date format'), signed.dateFormat!)
    await user.selectOptions(screen.getByLabelText('Description column'), '1')
    await user.selectOptions(screen.getByLabelText('Reference column (optional)'), '2')
    await user.selectOptions(screen.getByLabelText('Amount column'), '3')
    await user.click(screen.getByRole('button', { name: 'Preview rows' }))
    expect(await screen.findByText('Date is invalid.')).toBeInTheDocument()
    expect(sent('PUT', '/imports/batch/mapping')[0]?.body).toEqual(signed)
    expect(screen.getByText('Check that the dates are correct.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Confirm 3 rows' })).toBeDisabled()
    expect(screen.queryByLabelText('Include row 7')).not.toBeInTheDocument()
    expect(screen.getByLabelText('Include row 6')).not.toBeChecked()

    await user.selectOptions(await screen.findByLabelText('Category for row 3'), 'salary')
    await waitFor(() => expect(screen.getByLabelText('Category for row 3')).toHaveValue('salary'))
    await user.click(screen.getByLabelText('Select row 4'))
    await user.click(screen.getByLabelText('Select row 5'))
    const bulk = screen.getByLabelText('Category for selected rows')
    expect(within(bulk).queryByRole('option', { name: 'Salary category' })).not.toBeInTheDocument()
    await user.selectOptions(bulk, 'food')
    await user.click(screen.getByRole('button', { name: 'Apply category' }))
    await waitFor(() => expect(screen.getByRole('button', { name: 'Confirm 3 rows' })).toBeEnabled())
    expect(sent('PATCH', '/imports/batch/rows').at(-1)?.body).toEqual({ rowIds: ['r4', 'r5'], categoryId: 'food' })

    await user.click(screen.getByRole('button', { name: 'Confirm 3 rows' }))
    const dialog = screen.getByRole('alertdialog')
    expect(within(dialog).getByText(/Add 3 approved rows/)).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Import transactions' }))
    expect(await screen.findByRole('heading', { name: 'Import complete' })).toBeInTheDocument()
    expect(sent('POST', '/imports/batch/confirm')).toHaveLength(1)
    await user.click(screen.getByRole('link', { name: 'Import history' }))
    expect(await screen.findByText('Imported', { selector: 'span' })).toBeInTheDocument()
    expect(screen.getByText(/3 imported/)).toBeInTheDocument()
  })

  it('rejects an oversized CSV before sending it to the API', async () => {
    const { sent } = fakeApi()
    const user = userEvent.setup()
    renderApp('/imports')
    await user.selectOptions(await screen.findByLabelText('Account'), 'bank')
    const file = new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'large.csv', { type: 'text/csv' })
    await user.upload(screen.getByLabelText('CSV file'), file)
    await user.click(screen.getByRole('button', { name: 'Upload and map columns' }))
    expect(screen.getByText('The file exceeds the upload size limit.')).toBeInTheDocument()
    expect(sent('POST', '/imports')).toHaveLength(0)
  })

  it('limits bulk selection to the current review page', async () => {
    const manyRows = Array.from({ length: 51 }, (_, i) => row(i + 3, {}))
    const { sent } = fakeApi({ initial: { ...previewed, counts: { ...initialCounts, included: 51, needsCategory: 51 } }, rows: manyRows })
    renderApp('/imports/batch')
    const selectAll = await screen.findByLabelText('Select all importable rows on this page')
    await waitFor(() => expect(selectAll).toBeEnabled())
    fireEvent.click(selectAll)
    expect(screen.getByText('50 selected')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Next' }))
    await screen.findByLabelText('Select row 53')
    expect(screen.getByText('0 selected')).toBeInTheDocument()
    fireEvent.click(screen.getByLabelText('Select all importable rows on this page'))
    fireEvent.click(screen.getByRole('button', { name: 'Exclude selected' }))
    await waitFor(() => expect(screen.getByLabelText('Include row 53')).not.toBeChecked())
    expect(sent('PATCH', '/imports/batch/rows').at(-1)?.body).toEqual({ rowIds: ['r53'], included: false })
  }, 15000)

  it('pre-fills a remembered debit/credit mapping and warns when the file was imported before', async () => {
    const remembered: ImportMapping = { ...signed, amountLayout: 'DebitCredit', amountColumn: null, referenceColumn: null, debitColumn: 2, creditColumn: 3 }
    const { sent } = fakeApi({ initial: { ...batch, suggestedMapping: remembered, previouslyImportedAtUtc: batch.createdAtUtc } })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    expect(await screen.findByText(/previously imported into this account/)).toBeInTheDocument()
    expect(await screen.findByLabelText('Amount layout')).toHaveValue('DebitCredit')
    expect(screen.getByLabelText('Debit (expense) column')).toHaveValue('2')
    expect(screen.getByLabelText('Credit (income) column')).toHaveValue('3')
    await user.click(screen.getByRole('button', { name: 'Preview rows' }))
    await screen.findByRole('heading', { name: 'Review import' })
    expect(sent('PUT', '/imports/batch/mapping')[0]?.body).toEqual(remembered)
  })

  it('refuses mapping with a reused column and does not send a request', async () => {
    const { sent } = fakeApi({ initial: { ...batch, suggestedMapping: { ...signed, amountColumn: 0 } } })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    await user.click(await screen.findByRole('button', { name: 'Preview rows' }))
    expect(screen.getByText('Each field needs its own column.')).toBeInTheDocument()
    expect(sent('PUT', '/imports/batch/mapping')).toHaveLength(0)
  })

  it('allows opting into a duplicate and refreshes the required category count', async () => {
    const { sent } = fakeApi({ initial: previewed })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    await user.click(await screen.findByLabelText('Include row 6'))
    await waitFor(() => expect(screen.getByLabelText('Include row 6')).toBeChecked())
    expect(screen.getByText('4 included rows still need a category.')).toBeInTheDocument()
    expect(sent('PATCH', '/imports/batch/rows')[0]?.body).toEqual({ rowIds: ['r6'], included: true })
  })

  it('does not offer mixed income/expense categories, and filters rows needing a category', async () => {
    const { sent } = fakeApi({ initial: previewed })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    await user.click(await screen.findByLabelText('Select row 3'))
    await user.click(screen.getByLabelText('Select row 4'))
    expect(screen.queryByLabelText('Category for selected rows')).not.toBeInTheDocument()
    expect(screen.getByText(/Select only income rows/)).toBeInTheDocument()
    await user.selectOptions(screen.getByLabelText('Show rows'), 'needsCategory')
    await waitFor(() => expect(sent('GET', '/imports/batch/rows').at(-1)?.query.needsCategory).toBe('true'))
    expect(await screen.findByLabelText('Select row 3')).toBeInTheDocument()
    expect(screen.queryByLabelText('Select row 6')).not.toBeInTheDocument()
  })

  it('asks before resetting review choices when applying another mapping', async () => {
    const { sent } = fakeApi({ initial: previewed })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    await user.click(await screen.findByRole('button', { name: 'Change mapping' }))
    await user.click(await screen.findByRole('button', { name: 'Preview rows' }))
    expect(screen.getByRole('alertdialog')).toHaveTextContent(/All inclusion and category choices will reset/)
    expect(sent('PUT', '/imports/batch/mapping')).toHaveLength(0)
    await user.click(screen.getByRole('button', { name: 'Reset and preview' }))
    await screen.findByRole('heading', { name: 'Review import' })
    expect(sent('PUT', '/imports/batch/mapping')).toHaveLength(1)
  })

  it('shows a rejected confirmation without losing the reviewed rows', async () => {
    fakeApi({
      initial: { ...previewed, counts: { ...initialCounts, needsCategory: 0 } },
      rows: originalRows.map((r) => ({ ...r, categoryId: r.type === 'Income' ? 'salary' : r.included ? 'food' : null })),
      confirmError: true,
    })
    const user = userEvent.setup()
    renderApp('/imports/batch')
    const button = await screen.findByRole('button', { name: 'Confirm 3 rows' })
    await waitFor(() => expect(button).toBeEnabled())
    await user.click(button)
    await user.click(screen.getByRole('button', { name: 'Import transactions' }))
    expect(await screen.findByText('The final balance would be negative.')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Review import' })).toBeInTheDocument()
    expect(screen.getByLabelText('Category for row 3')).toHaveValue('salary')
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
  })

  it('requires confirmation to cancel and shows a closed batch summary', async () => {
    const { sent } = fakeApi()
    const user = userEvent.setup()
    renderApp('/imports/batch')
    await user.click(await screen.findByRole('button', { name: 'Cancel import' }))
    expect(sent('POST', '/imports/batch/cancel')).toHaveLength(0)
    await user.click(screen.getByRole('button', { name: 'Discard statement' }))
    expect(await screen.findByRole('heading', { name: 'Import cancelled' })).toBeInTheDocument()
    expect(sent('POST', '/imports/batch/cancel')).toHaveLength(1)
    expect(screen.queryByRole('button', { name: 'Cancel import' })).not.toBeInTheDocument()
  })
})
