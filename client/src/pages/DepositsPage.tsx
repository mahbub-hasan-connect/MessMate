import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Button, Card, CardContent, IconButton, LinearProgress, MenuItem, Stack, Table, TableBody, TableCell, TableHead,
  TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { depositApi, messApi } from '../api/endpoints'
import { approvalsChanged, useReloadOnChange } from '../approvals'
import { useApp } from '../auth/AppContext'
import { money, startDate } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/**
 * The meal account's deposits: money members give for food (bazar). It is compared with each
 * member's meal cost. Rent and bills money is not recorded here but in "Rent & bills deposits".
 */
export function DepositsPage() {
  const { messId, year, month } = useApp()
  const { isManager } = useMess()
  const { data, error, reload } = useLoad(() => depositApi.month(messId!, year, month), [messId, year, month])
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  useReloadOnChange(reload)
  const [form, setForm] = useState({ memberId: '', amount: '', date: startDate(year, month), note: '' })
  const [message, setMessage] = useState<string | null>(null)
  // A member id to show only their deposits; '' shows everyone.
  const [filter, setFilter] = useState('')

  const act = async (action: () => Promise<unknown>) => {
    setMessage(null)
    try {
      await action()
      approvalsChanged()
    } catch (e) {
      setMessage(e instanceof Error ? e.message : 'Failed.')
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <LinearProgress />

  const shown = filter ? data.deposits.filter((d) => d.memberId === filter) : data.deposits

  return (
    <Stack spacing={3}>
      <Alert severity="info" icon={false} sx={{ borderLeft: 4, borderColor: 'primary.main' }}>
        <b>Meal account only.</b> Money given for food (bazar). Meal deposits this month: <b>{money(data.total)}</b>.
      </Alert>

      {isManager && (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
              Record a meal deposit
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

      {/* Who has deposited how much: members at 0 are listed too, so nobody is missed. */}
      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Meal deposits by member
          </Typography>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Member</TableCell>
                <TableCell align="right">Deposits</TableCell>
                <TableCell>Last deposit</TableCell>
                <TableCell align="right">Total</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {data.byMember.map((t) => (
                <TableRow key={t.memberId} selected={t.memberId === filter}>
                  <TableCell>
                    <Button size="small" sx={{ textTransform: 'none' }} onClick={() => setFilter(filter === t.memberId ? '' : t.memberId)}>
                      {t.memberName}
                    </Button>
                  </TableCell>
                  <TableCell align="right">{t.count}</TableCell>
                  <TableCell>{t.lastDate ?? '—'}</TableCell>
                  <TableCell align="right" sx={{ fontWeight: 600, color: t.total === 0 ? 'error.main' : undefined }}>
                    {money(t.total)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
          <Typography variant="caption" color="text.secondary">
            Click a name to show only their deposits below.
          </Typography>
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
              {isManager && <TableCell />}
            </TableRow>
          </TableHead>
          <TableBody>
            {shown.length === 0 && (
              <TableRow>
                <TableCell colSpan={5} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  No meal deposits this month.
                </TableCell>
              </TableRow>
            )}
            {shown.map((d) => (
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
