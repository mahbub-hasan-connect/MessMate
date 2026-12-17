import { Chip } from '@mui/material'
import type { BillPaymentStatus } from '../api/types'

const look: Record<BillPaymentStatus, { label: string; color: 'success' | 'warning' | 'error' | 'default' }> = {
  Paid: { label: 'Paid', color: 'success' },
  PartlyPaid: { label: 'Partly paid', color: 'warning' },
  Due: { label: 'Due', color: 'error' },
  NoBills: { label: 'No bills', color: 'default' },
}

/** Green "Paid", amber "Partly paid", red "Due". */
export function PaymentStatusChip({ status, size = 'small' }: { status: BillPaymentStatus; size?: 'small' | 'medium' }) {
  const { label, color } = look[status]
  return <Chip size={size} label={label} color={color} sx={{ fontWeight: 600 }} />
}
