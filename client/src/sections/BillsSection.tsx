import AddIcon from '@mui/icons-material/Add'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import DeleteIcon from '@mui/icons-material/Delete'
import PaymentsIcon from '@mui/icons-material/Payments'
import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel,
  IconButton, LinearProgress, MenuItem, Radio, RadioGroup, Stack, Table, TableBody, TableCell, TableHead, TableRow,
  TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi, messApi } from '../api/endpoints'
import { BILL_CATEGORIES, type BillCategory, type MemberBillsRow } from '../api/types'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { billLabel, money, todayIso } from '../format'
import { useLoad } from '../useLoad'

/**
 * The manager's bills: a totals board (flat rent, gas, electricity, cook...), the bills themselves,
 * and a member board with each person's share of every bill, what they paid and what is due.
 * Bills split equally by default; any member can get a custom amount (e.g. the master bed room).
 */
export function BillsSection() {
  const { messId, year, month } = useApp()
  const { data, error, reload: reloadMonth } = useLoad(() => billApi.month(messId!, year, month), [messId, year, month])
  const { data: rows, reload: reloadRows } = useLoad(() => billApi.members(messId!, year, month), [messId, year, month])
  const [adding, setAdding] = useState(false)
  const [paying, setPaying] = useState<MemberBillsRow | null>(null)
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const reload = async () => {
    await Promise.all([reloadMonth(), reloadRows()])
  }

  const act = async (action: () => Promise<unknown>, success: string) => {
    setMessage(null)
    try {
      await action()
      setMessage({ type: 'success', text: success })
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Failed.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data || !rows) return <LinearProgress />

  // Member board columns: every kind of bill that anyone has a share of this month.
  const categories = BILL_CATEGORIES.filter((c) => rows.some((r) => r.shares.some((s) => s.category === c)))
  const shareOf = (row: MemberBillsRow, category: BillCategory) => row.shares.find((s) => s.category === category)

  return (
    <Stack spacing={3}>
      <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', gap: 1 }}>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setAdding(true)}>
          Add bill
        </Button>
        {data.bills.length === 0 && (
          <Button
            variant="outlined"
            startIcon={<ContentCopyIcon />}
            onClick={() => act(() => billApi.copyPrevious(messId!, year, month), 'Copied last month’s bills.')}
          >
            Copy last month’s bills
          </Button>
        )}
      </Stack>
      {message && <Alert severity={message.type}>{message.text}</Alert>}

      {/* Totals board: only the total of each kind of bill. */}
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'repeat(2, 1fr)', md: 'repeat(auto-fill, minmax(170px, 1fr))' } }}>
        {data.categories.map((c) => (
          <Card key={c.category} variant="outlined">
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                {billLabel(c.category)}
              </Typography>
              <Typography variant="h6" sx={{ fontWeight: 700 }}>
                {money(c.total)}
              </Typography>
            </CardContent>
          </Card>
        ))}
        <Card variant="outlined" sx={{ bgcolor: 'primary.main', color: 'primary.contrastText' }}>
          <CardContent>
            <Typography variant="body2" sx={{ opacity: 0.85 }}>
              All bills
            </Typography>
            <Typography variant="h6" sx={{ fontWeight: 700 }}>
              {money(data.total)}
            </Typography>
          </CardContent>
        </Card>
      </Box>

      {/* Member board. */}
      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            Member board
          </Typography>
          {rows.length === 0 ? (
            <Typography color="text.secondary">Nobody lived in the mess this month.</Typography>
          ) : (
            <Box sx={{ overflowX: 'auto' }}>
              <Table size="small" sx={{ '& td, & th': { px: 1, whiteSpace: 'nowrap' } }}>
                <TableHead>
                  <TableRow>
                    <TableCell>Member</TableCell>
                    {categories.map((c) => (
                      <TableCell key={c} align="right">
                        {billLabel(c)}
                      </TableCell>
                    ))}
                    <TableCell align="right">Total</TableCell>
                    <TableCell align="right">Paid</TableCell>
                    <TableCell align="right">Due</TableCell>
                    <TableCell>Status</TableCell>
                    <TableCell />
                  </TableRow>
                </TableHead>
                <TableBody>
                  {rows.map((row) => (
                    <TableRow key={row.memberId}>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{row.fullName}</TableCell>
                      {categories.map((c) => {
                        const share = shareOf(row, c)
                        return (
                          <TableCell key={c} align="right" title={share?.isCustom ? 'Custom amount' : 'Equal share'}>
                            {share ? money(share.share) : '—'}
                            {share?.isCustom && <b> *</b>}
                          </TableCell>
                        )
                      })}
                      <TableCell align="right" sx={{ fontWeight: 600 }}>{money(row.total)}</TableCell>
                      <TableCell align="right" sx={{ color: 'success.main' }}>{money(row.paid)}</TableCell>
                      <TableCell align="right" sx={{ color: row.due > 0 ? 'error.main' : undefined, fontWeight: 600 }}>{money(row.due)}</TableCell>
                      <TableCell>
                        <PaymentStatusChip status={row.status} />
                      </TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>
                        {row.due > 0 && (
                          <>
                            <Button
                              size="small"
                              color="success"
                              onClick={() =>
                                act(
                                  () => billApi.pay(messId!, { memberId: row.memberId, year, month, amount: null, date: todayIso(), note: null }),
                                  `${row.fullName} marked as paid (${money(row.due)}).`,
                                )
                              }
                            >
                              Mark paid
                            </Button>
                            <IconButton size="small" title="Record a part payment" aria-label={`Part payment from ${row.fullName}`} onClick={() => setPaying(row)}>
                              <PaymentsIcon fontSize="small" />
                            </IconButton>
                          </>
                        )}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
          )}
          <Typography variant="caption" color="text.secondary">
            * custom amount. Everyone else splits the rest of that bill equally.
          </Typography>
        </CardContent>
      </Card>

      <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: 'flex-start' }}>
        <Card variant="outlined" sx={{ flex: 3, width: '100%' }}>
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
              Bills this month
            </Typography>
            {data.bills.length === 0 ? (
              <Typography color="text.secondary">No bills yet. Add the flat rent, gas, electricity, cook…</Typography>
            ) : (
              <Table size="small">
                <TableBody>
                  {data.bills.map((bill) => (
                    <TableRow key={bill.billId}>
                      <TableCell>{bill.date}</TableCell>
                      <TableCell>
                        {billLabel(bill.category)}
                        {bill.note && (
                          <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
                            {bill.note}
                          </Typography>
                        )}
                      </TableCell>
                      <TableCell>
                        {bill.isCustomSplit ? (
                          <Chip
                            size="small"
                            label="Custom split"
                            title={bill.fixedShares.map((s) => `${s.fullName}: ${money(s.amount)}`).join(', ')}
                          />
                        ) : (
                          <Chip size="small" variant="outlined" label="Equal split" />
                        )}
                      </TableCell>
                      <TableCell align="right">{money(bill.amount)}</TableCell>
                      <TableCell align="right">
                        <IconButton
                          size="small"
                          aria-label={`Delete ${billLabel(bill.category)} bill`}
                          onClick={() => window.confirm('Delete this bill?') && act(() => billApi.remove(messId!, bill.billId), 'Bill deleted.')}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            )}
          </CardContent>
        </Card>
        <Card variant="outlined" sx={{ flex: 2, width: '100%' }}>
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
              Payments received
            </Typography>
            {data.payments.length === 0 ? (
              <Typography color="text.secondary">No payments yet.</Typography>
            ) : (
              <Table size="small">
                <TableBody>
                  {data.payments.map((p) => (
                    <TableRow key={p.paymentId}>
                      <TableCell>{p.date}</TableCell>
                      <TableCell>{p.fullName}</TableCell>
                      <TableCell align="right">{money(p.amount)}</TableCell>
                      <TableCell align="right">
                        <IconButton
                          size="small"
                          aria-label={`Undo payment of ${p.fullName}`}
                          onClick={() => window.confirm('Remove this payment?') && act(() => billApi.removePayment(messId!, p.paymentId), 'Payment removed.')}
                        >
                          <DeleteIcon fontSize="small" />
                        </IconButton>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            )}
          </CardContent>
        </Card>
      </Stack>

      {adding && <AddBillDialog onClose={() => setAdding(false)} onSaved={async () => { setAdding(false); await reload() }} />}
      {paying && (
        <PartPaymentDialog
          row={paying}
          onClose={() => setPaying(null)}
          onSave={async (amount, note) => {
            await billApi.pay(messId!, { memberId: paying.memberId, year, month, amount, date: todayIso(), note: note || null })
            setPaying(null)
            await reload()
          }}
        />
      )}
    </Stack>
  )
}

/** Record a bill. Equal split by default; "Custom amounts" lets you fix what some members pay. */
function AddBillDialog({ onClose, onSaved }: { onClose: () => void; onSaved: () => Promise<void> }) {
  const { messId } = useApp()
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [category, setCategory] = useState<BillCategory>('Rent')
  const [amount, setAmount] = useState('')
  const [date, setDate] = useState(todayIso())
  const [note, setNote] = useState('')
  const [split, setSplit] = useState<'equal' | 'custom'>('equal')
  const [custom, setCustom] = useState<Record<string, string>>({})
  const [error, setError] = useState<string | null>(null)

  const total = Number(amount) || 0
  const fixed = Object.entries(custom).filter(([, v]) => v.trim() !== '').map(([memberId, v]) => ({ memberId, amount: Number(v) }))
  const fixedSum = fixed.reduce((sum, f) => sum + f.amount, 0)
  const others = (members?.length ?? 0) - fixed.length
  const eachOther = others > 0 ? (total - fixedSum) / others : 0

  const save = async () => {
    setError(null)
    try {
      await billApi.record(messId!, {
        category,
        amount: total,
        date,
        note: note || null,
        fixedShares: split === 'custom' && fixed.length > 0 ? fixed : null,
      })
      await onSaved()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save the bill.')
    }
  }

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Add bill</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Stack direction="row" spacing={2}>
            <TextField select size="small" label="Bill" value={category} onChange={(e) => setCategory(e.target.value as BillCategory)} sx={{ flex: 1 }}>
              {BILL_CATEGORIES.map((c) => (
                <MenuItem key={c} value={c}>
                  {billLabel(c)}
                </MenuItem>
              ))}
            </TextField>
            <TextField size="small" type="number" label="Total amount (৳)" value={amount} onChange={(e) => setAmount(e.target.value)} sx={{ flex: 1 }} />
          </Stack>
          <Stack direction="row" spacing={2}>
            <TextField size="small" type="date" label="Date" value={date} onChange={(e) => setDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" fullWidth label="Note" value={note} onChange={(e) => setNote(e.target.value)} placeholder="e.g. December rent" />
          </Stack>
          <RadioGroup row value={split} onChange={(e) => setSplit(e.target.value as 'equal' | 'custom')}>
            <FormControlLabel value="equal" control={<Radio />} label="Split equally" />
            <FormControlLabel value="custom" control={<Radio />} label="Custom amounts" />
          </RadioGroup>
          {split === 'equal' ? (
            <Typography variant="body2" color="text.secondary">
              Everyone living in the mess that month pays the same share
              {members && members.length > 0 && total > 0 && ` (about ${money(total / members.length)} each now)`}.
            </Typography>
          ) : (
            <Stack spacing={1}>
              <Typography variant="body2" color="text.secondary">
                Type an amount for members who pay a fixed share (for example the master bed with attached washroom). Leave
                the others empty: they split the rest equally.
              </Typography>
              {members?.map((m) => (
                <Stack key={m.memberId} direction="row" spacing={2} sx={{ alignItems: 'center' }}>
                  <Typography sx={{ flex: 1 }}>{m.fullName}</Typography>
                  <TextField
                    size="small"
                    type="number"
                    placeholder={custom[m.memberId]?.trim() ? undefined : `equal: ${money(Math.max(eachOther, 0))}`}
                    value={custom[m.memberId] ?? ''}
                    onChange={(e) => setCustom({ ...custom, [m.memberId]: e.target.value })}
                    slotProps={{ htmlInput: { 'aria-label': `Amount for ${m.fullName}`, min: 0 } }}
                    sx={{ width: 170 }}
                  />
                </Stack>
              ))}
              <Alert severity={fixedSum > total ? 'error' : 'info'}>
                Fixed {money(fixedSum)} of {money(total)} · the other {others} {others === 1 ? 'member pays' : 'members pay'}{' '}
                {money(Math.max(eachOther, 0))} each.
              </Alert>
            </Stack>
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={total <= 0} onClick={save}>
          Save bill
        </Button>
      </DialogActions>
    </Dialog>
  )
}

function PartPaymentDialog(props: { row: MemberBillsRow; onClose: () => void; onSave: (amount: number, note: string) => Promise<void> }) {
  const [amount, setAmount] = useState('')
  const [note, setNote] = useState('')
  const [error, setError] = useState<string | null>(null)

  const save = async () => {
    setError(null)
    try {
      await props.onSave(Number(amount), note)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save the payment.')
    }
  }

  return (
    <Dialog open onClose={props.onClose}>
      <DialogTitle>Payment from {props.row.fullName}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            Due: {money(props.row.due)}
          </Typography>
          <TextField size="small" type="number" label="Amount (৳)" value={amount} onChange={(e) => setAmount(e.target.value)} autoFocus />
          <TextField size="small" label="Note (bKash, cash…)" value={note} onChange={(e) => setNote(e.target.value)} />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" disabled={!(Number(amount) > 0)} onClick={save}>
          Save payment
        </Button>
      </DialogActions>
    </Dialog>
  )
}
