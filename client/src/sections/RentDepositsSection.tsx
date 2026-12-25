import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Box, Button, Card, CardContent, IconButton, LinearProgress, MenuItem, Stack, Table, TableBody, TableCell, TableHead,
  TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi } from '../api/endpoints'
import { approvalsChanged, useReloadOnChange } from '../approvals'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { money, monthLabel, todayIso } from '../format'
import { useLoad } from '../useLoad'

/**
 * The rent & bills account's deposits (manager): money members give for flat rent and shared bills
 * of the selected month. Kept apart from meal deposits, so it is always clear what money was for.
 * Each member's bills total, what they deposited and what is still due are shown side by side.
 */
export function RentDepositsSection() {
  const { messId, year, month } = useApp()
  const { data, error, reload: reloadMonth } = useLoad(() => billApi.month(messId!, year, month), [messId, year, month])
  const { data: rows, reload: reloadRows } = useLoad(() => billApi.members(messId!, year, month), [messId, year, month])
  // Bills added or deleted in "Bills" change what is due here.
  useReloadOnChange(reloadMonth)
  useReloadOnChange(reloadRows)
  const [form, setForm] = useState({ memberId: '', amount: '', date: todayIso(), note: '' })
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const act = async (action: () => Promise<unknown>, success: string) => {
    setMessage(null)
    try {
      await action()
      setMessage({ type: 'success', text: success })
      approvalsChanged()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Failed.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data || !rows) return <LinearProgress />

  const paidTotal = data.payments.reduce((sum, p) => sum + p.amount, 0)
  const selected = rows.find((r) => r.memberId === form.memberId)

  return (
    <Stack spacing={3}>
      <Alert severity="info" icon={false} sx={{ borderLeft: 4, borderColor: 'warning.main' }}>
        <b>Rent &amp; bills account only.</b> Money given for flat rent, gas, electricity, cook and other bills of{' '}
        {monthLabel(year, month)}. Bills this month: <b>{money(data.total)}</b> · deposited: <b>{money(paidTotal)}</b>.
      </Alert>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
            Record a rent &amp; bills deposit
          </Typography>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
            <TextField select size="small" label="Member" value={form.memberId} onChange={(e) => setForm({ ...form, memberId: e.target.value })} sx={{ minWidth: 180 }}>
              {rows.map((r) => (
                <MenuItem key={r.memberId} value={r.memberId}>
                  {r.fullName}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              size="small"
              type="number"
              label="Amount (৳)"
              value={form.amount}
              onChange={(e) => setForm({ ...form, amount: e.target.value })}
              helperText={selected ? `Due: ${money(selected.due)}` : `For the bills of ${monthLabel(year, month)}`}
            />
            <TextField size="small" type="date" label="Date received" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" label="Note (bKash, cash…)" value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
            <Box>
              <Button
                variant="contained"
                disabled={!form.memberId || !(Number(form.amount) > 0)}
                onClick={() =>
                  act(async () => {
                    await billApi.pay(messId!, { memberId: form.memberId, year, month, amount: Number(form.amount), date: form.date, note: form.note || null })
                    setForm({ ...form, amount: '', note: '' })
                  }, 'Rent & bills deposit saved.')
                }
              >
                Save
              </Button>
            </Box>
          </Stack>
        </CardContent>
      </Card>
      {message && <Alert severity={message.type}>{message.text}</Alert>}

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Rent &amp; bills by member
          </Typography>
          {rows.length === 0 ? (
            <Typography color="text.secondary">Nobody lived in the mess this month.</Typography>
          ) : (
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Member</TableCell>
                  <TableCell align="right">Rent &amp; bills</TableCell>
                  <TableCell align="right">Deposited</TableCell>
                  <TableCell align="right">Due</TableCell>
                  <TableCell>Status</TableCell>
                  <TableCell />
                </TableRow>
              </TableHead>
              <TableBody>
                {rows.map((row) => (
                  <TableRow key={row.memberId}>
                    <TableCell>{row.fullName}</TableCell>
                    <TableCell align="right">{money(row.total)}</TableCell>
                    <TableCell align="right" sx={{ color: 'success.main' }}>{money(row.paid)}</TableCell>
                    <TableCell align="right" sx={{ color: row.due > 0 ? 'error.main' : undefined, fontWeight: 600 }}>{money(row.due)}</TableCell>
                    <TableCell>
                      <PaymentStatusChip status={row.status} />
                    </TableCell>
                    <TableCell align="right">
                      {row.due > 0 && (
                        <Button
                          size="small"
                          color="success"
                          onClick={() =>
                            act(
                              () => billApi.pay(messId!, { memberId: row.memberId, year, month, amount: null, date: todayIso(), note: null }),
                              `${row.fullName} paid everything due (${money(row.due)}).`,
                            )
                          }
                        >
                          Mark paid
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>Member</TableCell>
              <TableCell>Note</TableCell>
              <TableCell align="right">Amount</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {data.payments.length === 0 && (
              <TableRow>
                <TableCell colSpan={5} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  No rent &amp; bills deposits for this month.
                </TableCell>
              </TableRow>
            )}
            {data.payments.map((p) => (
              <TableRow key={p.paymentId}>
                <TableCell>{p.date}</TableCell>
                <TableCell>{p.fullName}</TableCell>
                <TableCell>{p.note}</TableCell>
                <TableCell align="right">{money(p.amount)}</TableCell>
                <TableCell align="right">
                  <IconButton
                    size="small"
                    aria-label={`Remove deposit of ${p.fullName}`}
                    onClick={() => window.confirm('Remove this deposit?') && act(() => billApi.removePayment(messId!, p.paymentId), 'Deposit removed.')}
                  >
                    <DeleteIcon fontSize="small" />
                  </IconButton>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>
    </Stack>
  )
}
