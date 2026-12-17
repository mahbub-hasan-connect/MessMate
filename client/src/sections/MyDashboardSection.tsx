import { Alert, Box, Card, CardContent, Divider, Grid, LinearProgress, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { money } from '../format'
import { useLoad } from '../useLoad'

const balanceColor = (value: number) => (value < 0 ? 'error.main' : 'success.main')

/** Plain words for a balance: who pays whom. */
const balanceHint = (value: number) =>
  value < 0 ? `You must pay ${money(-value)}` : value > 0 ? `You will get ${money(value)} back` : 'All settled'

function Row({ label, value, color, strong }: { label: string; value: ReactNode; color?: string; strong?: boolean }) {
  return (
    <Stack direction="row" sx={{ justifyContent: 'space-between', py: 0.75 }}>
      <Typography color={strong ? 'text.primary' : 'text.secondary'} sx={{ fontWeight: strong ? 700 : 400 }}>
        {label}
      </Typography>
      <Typography sx={{ fontWeight: strong ? 700 : 600, color }}>{value}</Typography>
    </Stack>
  )
}

/** The signed-in member's own month: one board for the meal account, one for rent and bills. */
export function MyDashboardSection() {
  const { messId, year, month } = useApp()
  const { data: d, error } = useLoad(() => dashboardApi.mine(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!d) return <LinearProgress />

  return (
    <Stack spacing={2}>
      <Card variant="outlined" sx={{ borderColor: d.netBalance < 0 ? 'error.light' : 'success.light' }}>
        <CardContent>
          <Typography variant="body2" color="text.secondary">
            My net balance this month
          </Typography>
          <Typography variant="h4" sx={{ fontWeight: 700, color: balanceColor(d.netBalance) }}>
            {money(d.netBalance)}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {balanceHint(d.netBalance)} · meal balance {money(d.mealBalance)} − bills still due {money(d.billsDue)}
          </Typography>
        </CardContent>
      </Card>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 6 }}>
          <Card variant="outlined" sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Meal account
              </Typography>
              <Row label="My meals" value={d.meals} />
              <Row label="Meals today" value={d.myMealsToday ?? '—'} />
              <Row label={`Meal rate (${d.status === 'Closed' ? 'final' : 'running'})`} value={money(d.mealRate)} />
              <Row label="My meal expense" value={money(d.mealCost)} />
              <Row label="My meal deposits" value={money(d.deposit)} />
              <Divider sx={{ my: 1 }} />
              <Row label="Meal balance" value={money(d.mealBalance)} color={balanceColor(d.mealBalance)} strong />
            </CardContent>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, md: 6 }}>
          <Card variant="outlined" sx={{ height: '100%' }}>
            <CardContent>
              <Stack direction="row" sx={{ alignItems: 'center', mb: 1 }}>
                <Typography variant="subtitle1" sx={{ fontWeight: 700, flexGrow: 1 }}>
                  Rent & bills
                </Typography>
                <PaymentStatusChip status={d.billsStatus} size="medium" />
              </Stack>
              <Row label="Flat rent (my share)" value={money(d.rent)} />
              <Row label="Other bills (my share)" value={money(d.billShares)} />
              <Row label="Total" value={money(d.otherBills)} />
              <Row label="Deposited (rent & bills)" value={money(d.billsPaid)} color="success.main" />
              <Divider sx={{ my: 1 }} />
              <Row label="Due" value={money(d.billsDue)} color={d.billsDue > 0 ? 'error.main' : 'success.main'} strong />
              {d.billsStatus === 'Paid' && (
                <Box sx={{ mt: 1, p: 1, borderRadius: 1, bgcolor: 'success.light', color: 'success.contrastText', textAlign: 'center', fontWeight: 700 }}>
                  Paid in full — thank you!
                </Box>
              )}
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Stack>
  )
}
