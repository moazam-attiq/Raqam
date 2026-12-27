import { refreshNotificationsAfterChange } from '@/features/notifications/notifications-api'
import { reportKeys } from '@/features/reports/report-keys'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api/client'
import { recurringKeys } from '@/features/recurring-transactions/recurring-keys'
import { accountKeys } from '@/features/accounts/accounts-api'
import { budgetKeys } from '@/features/budgets/budgets-api'
import { dashboardKeys } from '@/features/dashboard/dashboard-api'
import { transactionKeys } from '@/features/transactions/transactions-api'
import type { Paged } from '@/features/transactions/types'

export type ImportStatus = 'Uploaded' | 'Previewed' | 'Confirmed' | 'Cancelled'
export type RowStatus = 'Pending' | 'Skipped' | 'Valid' | 'Invalid' | 'PossibleDuplicate'
export type ImportType = 'Income' | 'Expense'

export interface ImportMapping {
  headerRow: number
  dateColumn: number | null
  dateFormat: string | null
  descriptionColumn: number | null
  referenceColumn: number | null
  amountLayout: 'Signed' | 'DebitCredit'
  amountColumn: number | null
  debitColumn: number | null
  creditColumn: number | null
  invertSign: boolean
  decimalSeparator: '.' | ','
}

export interface ImportOptions {
  dateFormats: { format: string; label: string }[]
  maxFileBytes: number
  maxRows: number
}

export interface ImportCounts {
  valid: number
  invalid: number
  possibleDuplicates: number
  included: number
  needsCategory: number
}

export interface ImportSummary {
  id: string
  accountId: string
  originalFileName: string
  status: ImportStatus
  totalRows: number
  importedRows: number
  duplicateRows: number
  invalidRows: number
  createdAtUtc: string
  confirmedAtUtc: string | null
}

export interface ImportBatch extends ImportSummary {
  version: number
  mapping: ImportMapping | null
  suggestedMapping: ImportMapping | null
  guessedHeaderRow: number | null
  columnCount: number
  sample: { rowNumber: number; cells: string[] }[]
  counts: ImportCounts | null
  previouslyImportedAtUtc: string | null
  warnings: string[]
}

export interface ImportRow {
  id: string
  rowNumber: number
  status: RowStatus
  message: string | null
  rawCells: string[]
  date: string | null
  amount: number | null
  type: ImportType | null
  description: string | null
  reference: string | null
  included: boolean
  categoryId: string | null
  createdTransactionId: string | null
}

export interface RowUpdate {
  rowIds: string[]
  included?: boolean
  categoryId?: string
  clearCategory?: boolean
}

export const REVIEW_PAGE_SIZE = 50
export type RowFilter = 'all' | 'Valid' | 'Invalid' | 'PossibleDuplicate' | 'needsCategory'

export const importKeys = {
  list: ['imports', 'list'] as const,
  options: ['imports', 'options'] as const,
  detail: (id: string) => ['imports', 'detail', id] as const,
  rows: (id: string) => ['imports', 'rows', id] as const,
}

export const importsApi = {
  list: () => api.get<ImportSummary[]>('/imports'),
  options: () => api.get<ImportOptions>('/imports/options'),
  get: (id: string) => api.get<ImportBatch>(`/imports/${id}`),
  upload: (accountId: string, file: File) => {
    const body = new FormData()
    body.append('accountId', accountId)
    body.append('file', file)
    return api.post<ImportBatch>('/imports', body)
  },
  map: (id: string, mapping: ImportMapping) => api.put<ImportBatch>(`/imports/${id}/mapping`, mapping),
  rows: (id: string, filter: RowFilter, page: number) =>
    api.get<Paged<ImportRow>>(`/imports/${id}/rows`, {
      status: filter === 'all' || filter === 'needsCategory' ? undefined : filter,
      needsCategory: filter === 'needsCategory' ? true : undefined,
      page,
      pageSize: REVIEW_PAGE_SIZE,
    }),
  updateRows: (id: string, update: RowUpdate) => api.patch<ImportCounts>(`/imports/${id}/rows`, update),
  confirm: (id: string) => api.post<ImportBatch>(`/imports/${id}/confirm`),
  cancel: (id: string) => api.post<ImportBatch>(`/imports/${id}/cancel`),
}

export function useImportOptions() {
  return useQuery({ queryKey: importKeys.options, queryFn: importsApi.options })
}

export function useImports() {
  return useQuery({ queryKey: importKeys.list, queryFn: importsApi.list })
}

export function useImportBatch(id: string) {
  return useQuery({ queryKey: importKeys.detail(id), queryFn: () => importsApi.get(id) })
}

export function useImportRows(id: string, filter: RowFilter, page: number) {
  return useQuery({
    queryKey: [...importKeys.rows(id), filter, page],
    queryFn: () => importsApi.rows(id, filter, page),
  })
}

export function useUploadImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ accountId, file }: { accountId: string; file: File }) => importsApi.upload(accountId, file),
    onSuccess: async (batch) => {
      client.setQueryData(importKeys.detail(batch.id), batch)
      await client.invalidateQueries({ queryKey: importKeys.list })
    },
  })
}

type BatchAction = { kind: 'map'; mapping: ImportMapping } | { kind: 'confirm' } | { kind: 'cancel' }

export function useBatchAction(id: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (action: BatchAction) => action.kind === 'map'
      ? importsApi.map(id, action.mapping)
      : action.kind === 'confirm' ? importsApi.confirm(id) : importsApi.cancel(id),
    onSuccess: async (batch, action) => {
      if (action.kind === 'confirm') void refreshNotificationsAfterChange(client)
      await client.cancelQueries({ queryKey: importKeys.detail(id) })
      client.setQueryData(importKeys.detail(id), batch)
      const keys: readonly (readonly string[])[] = action.kind === 'confirm'
        ? [importKeys.list, importKeys.rows(id), transactionKeys.all, accountKeys.all, budgetKeys.all, dashboardKeys.all, reportKeys.all, recurringKeys.all]
        : [importKeys.list, importKeys.rows(id)]
      await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })))
    },
  })
}

export function useUpdateImportRows(id: string) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (update: RowUpdate) => importsApi.updateRows(id, update),
    onSuccess: async (counts) => {
      await client.cancelQueries({ queryKey: importKeys.detail(id) })
      client.setQueryData<ImportBatch>(importKeys.detail(id), (batch) => batch && { ...batch, counts })
      await client.invalidateQueries({ queryKey: importKeys.rows(id) })
    },
  })
}
