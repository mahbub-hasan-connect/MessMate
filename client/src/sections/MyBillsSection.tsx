import {
  Alert, Card, CardContent, Grid, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { billApi, dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { StatCard } from '../components/StatCard'
import { billLabel, money } from '../format'
import { useLoad } from '../useLoad'

/** What I owe this month: the meal board (deposit vs meal cost) and the rent board (each bill, paid / due). */
export function MyBillsSection() {
  const { messId, year, month } = useApp()
  const { data: bills, error } = useLoad(() => billApi.mine(messId!, year, month), [messId, year, month])
  const { data: me } = useLoad(() => dashboardApi.mine(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!bills || !me) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
        Meal board
      </Typography>
      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="Total paid (deposit)" value={money(me.deposit)} />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="Current meal cost" value={money(me.mealCost)} hint={`${me.meals} meals × ${money(me.mealRate)}`} />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="Net balance" value={money(me.mealBalance)} color={me.mealBalance < 0 ? 'error.main' : 'success.main'} />
        </Grid>
      </Grid>

      <Card variant="outlined">
        <CardContent>
          <Stack direction="row" sx={{ alignItems: 'center', mb: 1 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, flexGrow: 1 }}>
              Rent board
            </Typography>
            <PaymentStatusChip status={bills.status} size="medium" />
          </Stack>
          {bills.lines.length === 0 ? (
            <Typography color="text.secondary">No rent or bills recorded for this month yet.</Typography>
          ) : (
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Bill</TableCell>
                  <TableCell align="right">My share</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {bills.lines.map((line) => (
                  <TableRow key={line.category}>
                    <TableCell>
                      {billLabel(line.category)}
                      {line.isCustom && (
                        <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
                          (custom amount)
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell align="right">{money(line.share)}</TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell sx={{ fontWeight: 700 }}>Total</TableCell>
                  <TableCell align="right" sx={{ fontWeight: 700 }}>{money(bills.total)}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell>Paid</TableCell>
                  <TableCell align="right" sx={{ color: 'success.main', fontWeight: 600 }}>{money(bills.paid)}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell sx={{ fontWeight: 700 }}>Due</TableCell>
                  <TableCell align="right" sx={{ fontWeight: 700, color: bills.due > 0 ? 'error.main' : 'success.main' }}>
                    {money(bills.due)}
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          )}
          {bills.payments.length > 0 && (
            <>
              <Typography variant="subtitle2" sx={{ mt: 2 }}>
                My payments
              </Typography>
              {bills.payments.map((p) => (
                <Typography key={p.paymentId} variant="body2" color="text.secondary">
                  {p.date} · {money(p.amount)}
                  {p.note && ` · ${p.note}`}
                </Typography>
              ))}
            </>
          )}
        </CardContent>
      </Card>
    </Stack>
  )
}
