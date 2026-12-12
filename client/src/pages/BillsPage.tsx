import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Button, Card, CardContent, Grid, IconButton, LinearProgress, MenuItem, Stack, Table, TableBody, TableCell,
  TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi } from '../api/endpoints'
import { BILL_CATEGORIES, type BillCategory } from '../api/types'
import { useApp } from '../auth/AppContext'
import { StatCard } from '../components/StatCard'
import { billLabel, money, monthLabel, todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/** Manager only: every member's rent, share of each bill category and total for the month. */
function MemberBillsTable() {
  const { messId, year, month } = useApp()
  const { data: rows, error } = useLoad(() => billApi.members(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!rows) return <LinearProgress />

  const categories = BILL_CATEGORIES.filter((c) => rows.some((r) => r.shares.some((s) => s.category === c)))

  return (
    <Card variant="outlined">
      <CardContent sx={{ pb: 0 }}>
        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
          Every member's bills (Manager view)
        </Typography>
      </CardContent>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Member</TableCell>
            <TableCell align="right">Rent</TableCell>
            {categories.map((c) => (
              <TableCell key={c} align="right">
                {billLabel(c)}
              </TableCell>
            ))}
            <TableCell align="right">Total</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((r) => (
            <TableRow key={r.memberId}>
              <TableCell>{r.fullName}</TableCell>
              <TableCell align="right">{money(r.rent)}</TableCell>
              {categories.map((c) => (
                <TableCell key={c} align="right">
                  {money(r.shares.find((s) => s.category === c)?.share ?? 0)}
                </TableCell>
              ))}
              <TableCell align="right" sx={{ fontWeight: 700 }}>
                {money(r.total)}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </Card>
  )
}

/** My room rent and my share of the shared bills (electricity, gas, cook, ...). The meal account is separate. */
export function BillsPage() {
  const { messId, year, month } = useApp()
  const { isManager } = useMess()
  const { data: mine, error, reload: reloadMine } = useLoad(() => billApi.mine(messId!, year, month), [messId, year, month])
  const { data: list, reload: reloadList } = useLoad(() => billApi.month(messId!, year, month), [messId, year, month])
  const [form, setForm] = useState<{ category: BillCategory; amount: string; date: string; note: string }>({
    category: 'Electricity', amount: '', date: todayIso(), note: '',
  })
  const [message, setMessage] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  const act = async (action: () => Promise<unknown>) => {
    setMessage(null)
    try {
      await action()
      await Promise.all([reloadMine(), reloadList()])
      setVersion((v) => v + 1)
    } catch (e) {
      setMessage(e instanceof Error ? e.message : 'Failed.')
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!mine) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Typography variant="h5" sx={{ fontWeight: 700 }}>
        My bills · {monthLabel(year, month)}
      </Typography>
      <Typography variant="body2" color="text.secondary">
        Room rent and your share of the shared bills. Your meal account is on the Dashboard.
      </Typography>

      <Grid container spacing={2}>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My room rent" value={money(mine.rent)} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard
            label="My bill shares"
            value={money(mine.otherBillsTotal - mine.rent)}
            hint={`Split among ${mine.residentCount} ${mine.residentCount === 1 ? 'member' : 'members'}`}
          />
        </Grid>
        <Grid size={{ xs: 12, md: 3 }}>
          <StatCard label="My total (without meals)" value={money(mine.otherBillsTotal)} />
        </Grid>
      </Grid>

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Bill</TableCell>
              <TableCell align="right">Mess total</TableCell>
              <TableCell align="right">My share</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            <TableRow>
              <TableCell>Room rent</TableCell>
              <TableCell align="right">—</TableCell>
              <TableCell align="right">{money(mine.rent)}</TableCell>
            </TableRow>
            {mine.lines.map((l) => (
              <TableRow key={l.category}>
                <TableCell>{billLabel(l.category)}</TableCell>
                <TableCell align="right">{money(l.total)}</TableCell>
                <TableCell align="right">{money(l.myShare)}</TableCell>
              </TableRow>
            ))}
            <TableRow>
              <TableCell sx={{ fontWeight: 700 }}>Total</TableCell>
              <TableCell />
              <TableCell align="right" sx={{ fontWeight: 700 }}>
                {money(mine.otherBillsTotal)}
              </TableCell>
            </TableRow>
          </TableBody>
        </Table>
      </Card>

      {/* key: reload the table after a bill is added or deleted. */}
      {isManager && <MemberBillsTable key={version} />}

      {isManager && (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
              Add bill
            </Typography>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
              <TextField select size="small" label="Category" value={form.category} onChange={(e) => setForm({ ...form, category: e.target.value as BillCategory })} sx={{ minWidth: 180 }}>
                {BILL_CATEGORIES.map((c) => (
                  <MenuItem key={c} value={c}>
                    {billLabel(c)}
                  </MenuItem>
                ))}
              </TextField>
              <TextField size="small" type="number" label="Amount (৳)" value={form.amount} onChange={(e) => setForm({ ...form, amount: e.target.value })} />
              <TextField size="small" type="date" label="Date" value={form.date} onChange={(e) => setForm({ ...form, date: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
              <TextField size="small" label="Note" value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
              <Button
                variant="contained"
                disabled={!form.amount}
                onClick={() =>
                  act(async () => {
                    await billApi.record(messId!, form.category, Number(form.amount), form.date, form.note)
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
        <CardContent sx={{ pb: 0 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
            This month's bills · {money(list?.total ?? 0)}
          </Typography>
        </CardContent>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>Bill</TableCell>
              <TableCell>Note</TableCell>
              <TableCell align="right">Amount</TableCell>
              {isManager && <TableCell />}
            </TableRow>
          </TableHead>
          <TableBody>
            {(list?.bills.length ?? 0) === 0 && (
              <TableRow>
                <TableCell colSpan={5} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  No bills this month.
                </TableCell>
              </TableRow>
            )}
            {list?.bills.map((b) => (
              <TableRow key={b.billId}>
                <TableCell>{b.date}</TableCell>
                <TableCell>{billLabel(b.category)}</TableCell>
                <TableCell>{b.note}</TableCell>
                <TableCell align="right">{money(b.amount)}</TableCell>
                {isManager && (
                  <TableCell align="right">
                    <IconButton size="small" aria-label="Delete bill" onClick={() => act(() => billApi.remove(messId!, b.billId))}>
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
