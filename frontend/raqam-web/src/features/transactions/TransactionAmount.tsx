import { cn } from '@/lib/cn'
import { formatPkr } from '@/lib/money'
import { isIncoming, isOutgoing, type Transaction } from './types'

/** The amount with its sign and colour: income "+", expense "−", a transfer plain. */
export function TransactionAmount({ transaction }: { transaction: Transaction }) {
  const { type, amount } = transaction
  return (
    <span className={cn('num', isIncoming(type) && 'text-income', isOutgoing(type) && 'text-expense')}>
      {isIncoming(type) ? '+ ' : isOutgoing(type) ? '− ' : ''}
      {formatPkr(amount)}
    </span>
  )
}
