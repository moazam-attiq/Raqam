import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'
import { PageHeader } from '@/components/layout/PageHeader'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Card, CardBody } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { Spinner } from '@/components/ui/Spinner'
import { useAccounts } from '@/features/accounts/accounts-api'
import { errorMessage, isApiError } from '@/lib/api/errors'
import { formatTimestamp } from '@/lib/dates'
import { ImportMappingForm } from './ImportMappingForm'
import { ImportReview } from './ImportReview'
import { importStatusLabels } from './import-display'
import { importKeys, useBatchAction, useImportBatch, useUpdateImportRows } from './imports-api'
import type { ImportBatch, ImportMapping, RowUpdate } from './imports-api'

function BatchDetail({ batch, reload }: { batch: ImportBatch; reload: () => void }) {
  const accounts = useAccounts(true)
  const action = useBatchAction(batch.id)
  const rowUpdate = useUpdateImportRows(batch.id)
  const [mappingOpen, setMappingOpen] = useState(false)
  const [dialog, setDialog] = useState<'confirm' | 'cancel' | null>(null)
  const [error, setError] = useState<unknown>(null)
  const busy = action.isPending || rowUpdate.isPending
  const open = batch.status === 'Uploaded' || batch.status === 'Previewed'
  const accountName = accounts.data?.find((account) => account.id === batch.accountId)?.name

  async function applyMapping(mapping: ImportMapping) {
    setError(null)
    try {
      await action.mutateAsync({ kind: 'map', mapping })
      setMappingOpen(false)
    } catch (cause) {
      setError(cause)
    }
  }

  async function updateRows(update: RowUpdate) {
    setError(null)
    try {
      await rowUpdate.mutateAsync(update)
      return true
    } catch (cause) {
      setError(cause)
      return false
    }
  }

  async function finish() {
    if (!dialog || busy) return
    setError(null)
    try {
      await action.mutateAsync({ kind: dialog })
    } catch (cause) {
      setError(cause)
    } finally {
      setDialog(null)
    }
  }

  const mapping = batch.status === 'Uploaded' || mappingOpen
  return (
    <>
      <PageHeader title={open ? mapping ? 'Map statement' : 'Review import' : 'Import details'} actions={open ? <Button variant="secondary" disabled={busy} onClick={() => setDialog('cancel')}>Cancel import</Button> : undefined} />
      <Card className="mb-5">
        <CardBody className="space-y-2">
          <div className="flex flex-wrap items-center gap-2"><h2 className="min-w-0 break-all font-semibold">{batch.originalFileName}</h2><Badge tone={batch.status === 'Confirmed' ? 'income' : 'neutral'}>{importStatusLabels[batch.status]}</Badge></div>
          <p className="text-sm text-muted">{accountName ?? 'Account'} · Uploaded {formatTimestamp(batch.createdAtUtc)}</p>
          {open && batch.previouslyImportedAtUtc && <p role="status" className="rounded-lg bg-warn-soft p-3 text-sm text-warn">This file was previously imported into this account on {formatTimestamp(batch.previouslyImportedAtUtc)}. Check duplicate rows carefully.</p>}
        </CardBody>
      </Card>
      {error !== null && <div className="mb-5 rounded-lg border border-danger bg-surface p-3" role="alert">
        <p className="text-sm text-danger">{errorMessage(error)}</p>
        {isApiError(error) && error.kind === 'validation' && Object.values(error.fieldErrors).flat().map((message, index) => <p key={index} className="text-sm text-danger">{message}</p>)}
        {isApiError(error) && error.kind === 'conflict' && <Button className="mt-2" variant="secondary" size="sm" disabled={busy} onClick={() => { setError(null); setMappingOpen(false); reload() }}>Reload import</Button>}
      </div>}
      {open ? mapping ? <ImportMappingForm batch={batch} busy={busy} onApply={(value) => void applyMapping(value)} onBack={batch.status === 'Previewed' ? () => { setError(null); setMappingOpen(false) } : undefined} />
        : <ImportReview batch={batch} busy={busy} onMapping={() => { setError(null); setMappingOpen(true) }} onUpdate={updateRows} onConfirm={() => setDialog('confirm')} />
        : <Card><CardBody className="space-y-4">
          <h2 className="text-lg font-semibold">{batch.status === 'Confirmed' ? 'Import complete' : 'Import cancelled'}</h2>
          <p className="text-sm text-muted">{batch.status === 'Confirmed' ? 'Approved rows have been added to your transactions. You can edit or delete individual transactions there.' : 'No transactions were added. The staged CSV rows have been removed.'}</p>
          <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            {([['Data rows', batch.totalRows], ['Imported', batch.importedRows], ['Invalid', batch.invalidRows], ['Possible duplicates', batch.duplicateRows]] as const).map(([label, value]) =>
              <div className="rounded-lg border border-line p-3" key={label}><dt className="text-xs text-muted">{label}</dt><dd className="num text-xl font-semibold">{value}</dd></div>)}
          </dl>
          {batch.confirmedAtUtc && <p className="text-sm text-muted">Confirmed {formatTimestamp(batch.confirmedAtUtc)}</p>}
          {batch.status === 'Confirmed' && <Link to="/transactions" className="inline-block font-medium text-brand underline">View transactions</Link>}
        </CardBody></Card>}
      <ConfirmDialog
        open={dialog !== null} onOpenChange={(value) => { if (!value && !busy) setDialog(null) }}
        title={dialog === 'confirm' ? 'Confirm import?' : 'Cancel import?'}
        description={dialog === 'confirm' ? `Add ${batch.counts?.included ?? 0} approved rows to your transactions? This import cannot be undone as a batch.` : 'The staged rows and review choices will be discarded. No transactions will be created.'}
        confirmLabel={dialog === 'confirm' ? 'Import transactions' : 'Discard statement'}
        pending={busy} destructive={dialog !== 'confirm'} onConfirm={() => void finish()}
      />
    </>
  )
}

export function ImportDetailPage() {
  const { id = '' } = useParams()
  const batch = useImportBatch(id)
  const client = useQueryClient()
  return <>
    <Link to="/imports" className="mb-4 inline-flex items-center gap-2 text-sm font-medium text-brand underline"><ArrowLeft className="size-4" aria-hidden="true" /> Import history</Link>
    {batch.isPending ? <Spinner /> : batch.isError ? <ErrorState error={batch.error} onRetry={() => void batch.refetch()} /> : <BatchDetail key={id} batch={batch.data} reload={() => { void batch.refetch(); void client.invalidateQueries({ queryKey: importKeys.rows(id) }) }} />}
  </>
}
