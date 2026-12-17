import type { ImportBatch, ImportMapping, ImportStatus, ImportRow, RowStatus } from './imports-api'

export const importStatusLabels: Record<ImportStatus, string> = {
  Uploaded: 'Awaiting mapping',
  Previewed: 'Awaiting review',
  Confirmed: 'Imported',
  Cancelled: 'Cancelled',
}
export const rowStatusLabels: Record<RowStatus, string> = {
  Pending: 'Pending', Skipped: 'Skipped', Valid: 'Valid', Invalid: 'Invalid', PossibleDuplicate: 'Possible duplicate',
}

export function initialMapping(batch: ImportBatch): ImportMapping {
  return batch.mapping ?? batch.suggestedMapping ?? {
    headerRow: batch.guessedHeaderRow ?? batch.sample[0]?.rowNumber ?? 1,
    dateColumn: null, dateFormat: null, descriptionColumn: null, referenceColumn: null,
    amountLayout: 'Signed', amountColumn: null, debitColumn: null, creditColumn: null,
    invertSign: false, decimalSeparator: '.',
  }
}

export function mappingProblem(mapping: ImportMapping, batch: ImportBatch): string | null {
  if (!batch.sample.some((row) => row.rowNumber === mapping.headerRow)) return 'Choose the header row.'
  if (!mapping.dateFormat) return 'Choose how the dates are written.'
  const fields = [
    mapping.dateColumn, mapping.descriptionColumn,
    ...(mapping.amountLayout === 'Signed' ? [mapping.amountColumn] : [mapping.debitColumn, mapping.creditColumn]),
  ]
  if (fields.some((column) => column === null)) return 'Choose a column for each required field.'
  if (mapping.referenceColumn !== null) fields.push(mapping.referenceColumn)
  if (fields.some((column) => column! < 0 || column! >= batch.columnCount)) return 'Choose columns that exist in the file.'
  if (new Set(fields).size !== fields.length) return 'Each field needs its own column.'
  return null
}

export function canReview(row: ImportRow) {
  return row.status === 'Valid' || row.status === 'PossibleDuplicate'
}
