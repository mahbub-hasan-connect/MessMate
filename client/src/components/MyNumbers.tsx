import { Alert, Grid, LinearProgress, Stack, Typography } from '@mui/material'
import { dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { money } from '../format'
import { useLoad } from '../useLoad'
import { StatCard } from './StatCard'

const balanceColor = (value: number) => (value < 0 ? 'error.main' : 'success.main')

/** Plain words for a balance: who pays whom. */
const balanceHint = (value: number) =>
  value < 0 ? `You must pay ${money(-value)}` : value > 0 ? `You will get ${money(value)} back` : 'All settled'

/** The signed-in member's own numbers: meal account, other bills and the net balance. */
export function MyNumbers({ title }: { title?: string }) {
  const { messId, year, month } = useApp()
  const { data: d, error } = useLoad(() => dashboardApi.mine(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!d) return <LinearProgress />

  return (
    <Stack spacing={2}>
      {title && (
        <Typography variant="h6" sx={{ fontWeight: 700 }}>
          {title}
        </Typography>
      )}
      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 4 }}>
          <StatCard
            label="My net balance"
            value={money(d.netBalance)}
            color={balanceColor(d.netBalance)}
            hint={`${balanceHint(d.netBalance)} (meal balance − other bills)`}
          />
        </Grid>
        <Grid size={{ xs: 6, md: 4 }}>
          <StatCard label="My meal balance" value={money(d.mealBalance)} color={balanceColor(d.mealBalance)} hint={`Deposit ${money(d.deposit)} − meal cost ${money(d.mealCost)}`} />
        </Grid>
        <Grid size={{ xs: 6, md: 4 }}>
          <StatCard label="My other bills" value={money(d.otherBills)} hint={`Rent ${money(d.rent)} + bill shares ${money(d.billShares)}`} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My meals" value={d.meals} hint={`Cost ${money(d.mealCost)}`} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="Meal rate" value={money(d.mealRate)} hint={d.status === 'Closed' ? 'Final' : 'Running estimate'} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My deposit" value={money(d.deposit)} />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }}>
          <StatCard label="My meals today" value={d.myMealsToday ?? '—'} />
        </Grid>
      </Grid>
    </Stack>
  )
}
