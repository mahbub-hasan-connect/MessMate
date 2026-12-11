import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Button, Card, CardContent, IconButton, LinearProgress, MenuItem, Stack, Table, TableBody, TableCell, TableHead,
  TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { depositApi, messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { money, todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

export function DepositsPage() {
  const { messId, year, month } = useApp()
  const { isManager } = useMess()
  const { data, error, reload } = useLoad(() => depositApi.month(messId!, year, month), [messId, year, month])
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [form, setForm] = useState({ memberId: '', amount: '', date: todayIso(), note: '' })
  const [message, setMessage] = useState<string | null>(null)

  const act = async (action: () => Promise<unknown>) => {
    setMessage(null)
    try {
      await action()
      await reload()
    } catch (e) {
      setMessage(e instanceof Error ? e.message : 'Failed.')
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Typography variant="h5" sx={{ fontWeight: 700 }}>
        Deposits · {money(data.total)}
      </Typography>

      {isManager && (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
              Record money received
            </Typography>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
              <TextField select size="small" label="Member" value={form.memberId} onChange={(e) => setForm({ ...form, memberId: e.target.value })} sx={{ minWidth: 180 }}>
                {(members ?? []).map((m) => (
                  <MenuItem key={m.memberId} value={m.memberId}>
                    {m.fullName}
                  </MenuItem>
                ))}
              </TextField>
              <TextField size="small" type="number" label="Amount (৳)" value={form.amount} onChange={(e) => setForm({ ...form, amount: e.target.value })} />
              <TextField size="small" type="date" label="Date" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
              <TextField size="small" label="Note (bKash, cash…)" value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
              <Button
                variant="contained"
                disabled={!form.memberId || !form.amount}
                onClick={() =>
                  act(async () => {
                    await depositApi.record(messId!, form.memberId, Number(form.amount), form.date, form.note)
                    setForm({ ...form, amount: '', note: '' })
                  })
                }
              >
                Save
              </Button>
            </Stack>
          </CardContent>
        </Card>
      )}
      {message && <Alert severity="error">{message}</Alert>}

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>Member</TableCell>
              <TableCell>Note</TableCell>
              <TableCell align="right">Amount</TableCell>
              {isManager && <TableCell />}
            </TableRow>
          </TableHead>
          <TableBody>
            {data.deposits.length === 0 && (
              <TableRow>
                <TableCell colSpan={5} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  No deposits this month.
                </TableCell>
              </TableRow>
            )}
            {data.deposits.map((d) => (
              <TableRow key={d.depositId}>
                <TableCell>{d.date}</TableCell>
                <TableCell>{d.memberName}</TableCell>
                <TableCell>{d.note}</TableCell>
                <TableCell align="right">{money(d.amount)}</TableCell>
                {isManager && (
                  <TableCell align="right">
                    <IconButton size="small" aria-label="Delete deposit" onClick={() => act(() => depositApi.remove(messId!, d.depositId))}>
                      <DeleteIcon fontSize="small" />
                    </IconButton>
                  </TableCell>
                )}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>
    </Stack>
  )
}
