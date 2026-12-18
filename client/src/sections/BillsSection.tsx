import AddIcon from '@mui/icons-material/Add'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel,
  IconButton, LinearProgress, MenuItem, Radio, RadioGroup, Stack, Table, TableBody, TableCell, TableHead, TableRow,
  TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi, messApi } from '../api/endpoints'
import { BILL_CATEGORIES, type BillCategory, type MemberBillShare, type MemberBillsRow } from '../api/types'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { billKey, billLabel, money, todayIso } from '../format'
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
  // A Custom bill (Cleaning, Security...) gets its own column per name. The server sends shares in board order.
  const kinds: MemberBillShare[] = []
  for (const s of rows.flatMap((r) => r.shares)) if (!kinds.some((k) => billKey(k) === billKey(s))) kinds.push(s)
  const shareOf = (row: MemberBillsRow, kind: MemberBillShare) => row.shares.find((s) => billKey(s) === billKey(kind))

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
          <Card key={billKey(c)} variant="outlined">
            <CardContent>
              <Typography variant="body2" color="text.secondary">
                {billLabel(c.category, c.customName)}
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
                    {kinds.map((k) => (
                      <TableCell key={billKey(k)} align="right">
                        {billLabel(k.category, k.customName)}
                      </TableCell>
                    ))}
                    <TableCell align="right">Total</TableCell>
                    <TableCell align="right">Deposited</TableCell>
                    <TableCell align="right">Due</TableCell>
                    <TableCell>Status</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {rows.map((row) => (
                    <TableRow key={row.memberId}>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{row.fullName}</TableCell>
                      {kinds.map((k) => {
                        const share = shareOf(row, k)
                        return (
                          <TableCell key={billKey(k)} align="right" title={share?.isCustom ? 'Custom amount' : 'Equal share'}>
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
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </Box>
          )}
          <Typography variant="caption" color="text.secondary">
            * custom amount. Everyone else splits the rest of that bill equally. Record money received in Rent & bills deposits.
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
                        {billLabel(bill.category, bill.customName)}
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
                          aria-label={`Delete ${billLabel(bill.category, bill.customName)} bill`}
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
      </Stack>

      {adding && <AddBillDialog onClose={() => setAdding(false)} onSaved={async () => { setAdding(false); await reload() }} />}
    </Stack>
  )
}

/** Record a bill. Equal split by default; "Custom amounts" lets you fix what some members pay. */
function AddBillDialog({ onClose, onSaved }: { onClose: () => void; onSaved: () => Promise<void> }) {
  const { messId } = useApp()
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [category, setCategory] = useState<BillCategory>('Rent')
  const [customName, setCustomName] = useState('')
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
        customName: category === 'Custom' ? customName.trim() : null,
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
          {category === 'Custom' && (
            <TextField
              size="small"
              label="Bill name"
              autoFocus
              value={customName}
              onChange={(e) => setCustomName(e.target.value)}
              placeholder="e.g. Cleaning, Security, Dish TV"
              helperText="Bills with the same name add up together on the boards."
              slotProps={{ htmlInput: { maxLength: 40 } }}
            />
          )}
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
        <Button variant="contained" disabled={total <= 0 || (category === 'Custom' && !customName.trim())} onClick={save}>
          Save bill
        </Button>
      </DialogActions>
    </Dialog>
  )
}
