import {
  Alert, Card, CardContent, Grid, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { dashboardApi, depositApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { StatCard } from '../components/StatCard'
import { money } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/** My meal account for the month: my meal deposits against my meal cost, and the list of my meal deposits. */
export function MyMealAccountSection() {
  const { messId, year, month } = useApp()
  const { mess } = useMess()
  const { data: me, error } = useLoad(() => dashboardApi.mine(messId!, year, month), [messId, year, month])
  const { data: deposits } = useLoad(() => depositApi.month(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!me || !deposits) return <LinearProgress />

  const mine = deposits.deposits.filter((d) => d.memberId === mess?.myMemberId)

  return (
    <Stack spacing={3}>
      <Grid container spacing={2}>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="My meal deposits" value={money(me.deposit)} />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="My meal cost" value={money(me.mealCost)} hint={`${me.meals} meals × ${money(me.mealRate)}`} />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }}>
          <StatCard label="Meal balance" value={money(me.mealBalance)} color={me.mealBalance < 0 ? 'error.main' : 'success.main'} />
        </Grid>
      </Grid>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            My meal deposits
          </Typography>
          {mine.length === 0 ? (
            <Typography color="text.secondary">No meal deposits this month yet.</Typography>
          ) : (
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Date</TableCell>
                  <TableCell>Note</TableCell>
                  <TableCell align="right">Amount</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {mine.map((d) => (
                  <TableRow key={d.depositId}>
                    <TableCell>{d.date}</TableCell>
                    <TableCell>{d.note}</TableCell>
                    <TableCell align="right">{money(d.amount)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
          <Typography variant="caption" color="text.secondary">
            Meal deposits pay for food only. Rent and bills deposits are in My rent &amp; bills.
          </Typography>
        </CardContent>
      </Card>
    </Stack>
  )
}
