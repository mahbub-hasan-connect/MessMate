import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import PaymentsIcon from '@mui/icons-material/PaymentsOutlined'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import SavingsIcon from '@mui/icons-material/SavingsOutlined'
import { Alert, Box, LinearProgress, Stack, Typography } from '@mui/material'
import { dashboardApi, depositApi } from '../api/endpoints'
import { useReloadOnChange } from '../approvals'
import { useApp } from '../auth/AppContext'
import { longDate, mealCount, money, taka } from '../format'
import { cardGrid, NumberCard, Panel } from '../shell/ui'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/** My meal account for the month: my meal deposits against my meal cost, and the list of my meal deposits. */
export function MyMealAccountSection() {
  const { messId, year, month } = useApp()
  const { mess } = useMess()
  const { data: me, error, reload } = useLoad(() => dashboardApi.mine(messId!, year, month), [messId, year, month])
  const { data: deposits, reload: reloadDeposits } = useLoad(() => depositApi.month(messId!, year, month), [messId, year, month])
  useReloadOnChange(reload)
  useReloadOnChange(reloadDeposits)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!me || !deposits) return <LinearProgress />
  const mine = deposits.deposits.filter((d) => d.memberId === mess?.myMemberId)
  const used = me.deposit > 0 ? (me.mealCost / me.deposit) * 100 : 0

  return (
    <>
      <Box sx={cardGrid(3)}>
        <NumberCard tone="green" icon={<PaymentsIcon />} label="My Meal Deposits" value={taka(me.deposit)} hint={`${mine.length} this month`} />
        <NumberCard tone="blue" icon={<RestaurantIcon />} label="My Meal Cost" value={taka(me.mealCost)} hint={`${mealCount(me.meals)} × ${money(me.mealRate)}`} />
        <NumberCard tone={me.mealBalance < 0 ? 'red' : 'green'} icon={<SavingsIcon />} label="Meal Balance" value={taka(me.mealBalance)} hint={me.mealBalance < 0 ? 'I still have to pay this' : 'I get this back'} />
      </Box>
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.6fr) minmax(0,1fr)' }, alignItems: 'start' }}>
        <Panel title="My Meal Deposits" icon={<PaymentsIcon />}>
          {mine.length === 0 && <Typography color="text.secondary">No meal deposits this month yet.</Typography>}
          {mine.map((d) => (
            <Stack key={d.depositId} direction="row" sx={{ alignItems: 'center', gap: 2, py: 1.25 }}>
              <CheckCircleIcon color="success" />
              <Box sx={{ flexGrow: 1 }}>
                <Typography sx={{ fontWeight: 600 }}>{longDate(d.date)}</Typography>
                {d.note && <Typography variant="caption" color="text.secondary">{d.note}</Typography>}
              </Box>
              <Typography sx={{ fontWeight: 700 }}>{money(d.amount)}</Typography>
            </Stack>
          ))}
        </Panel>
        <Panel title="Deposit Used">
          <Typography sx={{ fontSize: 34, fontWeight: 800, color: used > 100 ? 'error.main' : 'success.main' }}>{Math.round(used)}%</Typography>
          <LinearProgress variant="determinate" value={Math.min(100, used)} color={used > 100 ? 'error' : 'primary'} aria-label="Meal deposit used" sx={{ height: 10, borderRadius: 5, my: 1 }} />
          <Typography variant="body2" color="text.secondary">Meal deposits pay for food (bazar) only.</Typography>
        </Panel>
      </Box>
    </>
  )
}
