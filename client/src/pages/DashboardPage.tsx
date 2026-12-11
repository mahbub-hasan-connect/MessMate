import {
  Alert, Button, Card, CardContent, Chip, Grid, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { BarChart } from '@mui/x-charts/BarChart'
import { PieChart } from '@mui/x-charts/PieChart'
import { useState } from 'react'
import { dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { StatCard } from '../components/StatCard'
import { categoryLabel, money, monthLabel } from '../format'
import { useLoad } from '../useLoad'

export function DashboardPage() {
  const { messId, year, month } = useApp()
  const { data: d, error, loading, reload } = useLoad(() => dashboardApi.get(messId!, year, month), [messId, year, month])
  const [closeError, setCloseError] = useState<string | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!d) return <LinearProgress />

  const isManager = d.me.role === 'Manager'
  const balanceColor = (value: number) => (value < 0 ? 'error.main' : 'success.main')

  const closeMonth = async () => {
    setCloseError(null)
    try {
      await dashboardApi.closeMonth(messId!, year, month)
      await reload()
    } catch (e) {
      setCloseError(e instanceof Error ? e.message : 'Could not close the month.')
    }
  }

  return (
    <Stack spacing={3}>
      {loading && <LinearProgress />}
      <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }}>
        <Typography variant="h5" sx={{ fontWeight: 700, flexGrow: 1 }}>
          {d.messName} · {monthLabel(d.year, d.month)}
        </Typography>
        <Chip label={d.status === 'Closed' ? 'Closed (final)' : 'Open (running estimate)'} color={d.status === 'Closed' ? 'default' : 'primary'} />
        {isManager && d.status === 'Open' && (
          <Button variant="outlined" onClick={closeMonth}>
            Close month
          </Button>
        )}
      </Stack>
      {closeError && <Alert severity="warning">{closeError}</Alert>}
      {d.pendingBazarCount > 0 && (
        <Alert severity="info">{d.pendingBazarCount} bazar {d.pendingBazarCount === 1 ? 'entry is' : 'entries are'} waiting for the Manager's approval and not counted yet.</Alert>
      )}

      <Grid container spacing={2}>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Meal rate" value={money(d.mealRate)} hint={`${d.totalMeals} meals so far`} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard
            label="My balance"
            value={money(d.me.balance)}
            color={balanceColor(d.me.balance)}
            hint={d.me.balance < 0 ? 'You need to pay this' : 'You will get this back'}
          />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My meals" value={d.me.meals} hint={`Cost ${money(d.me.mealCost)} · Deposit ${money(d.me.deposit)}`} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Meals today" value={d.mealsToday ?? '—'} hint="For the cook" />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Total bazar" value={money(d.totalBazar)} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Total deposits" value={money(d.totalDeposits)} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Cash in hand" value={money(d.cashInHand)} color={balanceColor(d.cashInHand)} hint="Deposits − bazar" />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My room rent" value={money(d.me.monthlyRent)} hint="Separate from meal cost" />
        </Grid>
      </Grid>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 7 }}>
          <Card variant="outlined">
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Bazar spending per day
              </Typography>
              {d.dailyBazar.length === 0 ? (
                <Typography color="text.secondary" sx={{ py: 6, textAlign: 'center' }}>No approved bazar yet.</Typography>
              ) : (
                <BarChart
                  height={260}
                  dataset={d.dailyBazar.map((x) => ({ day: x.date.slice(8), amount: x.amount }))}
                  xAxis={[{ scaleType: 'band', dataKey: 'day', label: 'Day of month' }]}
                  series={[{ dataKey: 'amount', label: 'Bazar (৳)' }]}
                />
              )}
            </CardContent>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, md: 5 }}>
          <Card variant="outlined">
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Bazar by category
              </Typography>
              {d.bazarByCategory.length === 0 ? (
                <Typography color="text.secondary" sx={{ py: 6, textAlign: 'center' }}>No approved bazar yet.</Typography>
              ) : (
                <PieChart
                  height={260}
                  series={[
                    {
                      innerRadius: 50,
                      data: d.bazarByCategory.map((c, i) => ({ id: i, value: c.amount, label: categoryLabel(c.category) })),
                    },
                  ]}
                />
              )}
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Member balances
          </Typography>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Member</TableCell>
                <TableCell align="right">Meals</TableCell>
                <TableCell align="right">Meal cost</TableCell>
                <TableCell align="right">Deposit</TableCell>
                <TableCell align="right">Balance</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {d.members.map((m) => (
                <TableRow key={m.memberId} selected={m.memberId === d.me.memberId}>
                  <TableCell>{m.fullName}</TableCell>
                  <TableCell align="right">{m.meals}</TableCell>
                  <TableCell align="right">{money(m.mealCost)}</TableCell>
                  <TableCell align="right">{money(m.deposit)}</TableCell>
                  <TableCell align="right" sx={{ color: balanceColor(m.balance), fontWeight: 600 }}>
                    {money(m.balance)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </Stack>
  )
}
