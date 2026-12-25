import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import BalanceIcon from '@mui/icons-material/Balance'
import BarChartIcon from '@mui/icons-material/BarChart'
import DepositIcon from '@mui/icons-material/MoveToInboxOutlined'
import GroupsIcon from '@mui/icons-material/Groups'
import LightbulbIcon from '@mui/icons-material/LightbulbOutlined'
import PieChartIcon from '@mui/icons-material/PieChart'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import { Box, Button, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { useTheme } from '@mui/material/styles'
import { BarChart } from '@mui/x-charts/BarChart'
import { PieChart } from '@mui/x-charts/PieChart'
import { lastDayToShow } from '../compare'
import { longDay, money, taka } from '../format'
import { MealOverview } from '../shell/MealOverview'
import { useNavigation } from '../shell/navigation'
import { useNotifications } from '../shell/notifications'
import { cardGrid, gridTable, InfoBar, NumberCard, PageHead, Panel } from '../shell/ui'
import { useMess } from '../useMess'
import { useMember } from './data'

const SHOWN_MEMBERS = 5
const USAGE_DAYS = 7

/** A member's first page: their own meal account in four numbers, then the mess's balances and meals. */
export function MemberDashboard() {
  const { place } = useNavigation()
  return place.tab === 'mess' ? <WholeMess /> : <Overview />
}

/** "View All": the complete shared meal account. */
function WholeMess() {
  const { data } = useMember()
  const { mess } = useMess()
  const { go } = useNavigation()
  return (
    <>
      <PageHead title="Members Balance" subtitle="The meal account of the whole mess">
        <Button startIcon={<ArrowBackIcon />} onClick={() => go('dashboard')}>Back</Button>
      </PageHead>
      <MealOverview meal={data.meal} lastMeal={data.lastMeal} highlight={mess?.myMemberId} />
    </>
  )
}

function Overview() {
  const { data } = useMember()
  const { mess } = useMess()
  const { go } = useNavigation()
  const { mine, meal } = data
  const members = meal.members

  return (
    <>
      <PageHead title="Meal Dashboard" subtitle="Overview of your meal and financial status" />
      <Box sx={cardGrid(4)}>
        <NumberCard tone="blue" icon={<RestaurantIcon />} label="Total Meal" value={mine.meals} hint="(till today)" />
        <NumberCard tone="green" icon={<WalletIcon />} label="Total Expense" value={taka(mine.mealCost)} hint={`${money(mine.mealRate)} a meal`} />
        <NumberCard tone="purple" icon={<DepositIcon />} label="Total Deposit" value={taka(mine.deposit)} />
        <NumberCard tone={mine.mealBalance < 0 ? 'red' : 'green'} icon={<BalanceIcon />} label="Net Balance" value={taka(mine.mealBalance)} hint={mine.mealBalance < 0 ? 'You have to pay this' : undefined} />
      </Box>
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'repeat(2, minmax(0,1fr))', lg: 'minmax(0,1.42fr) minmax(0,1.15fr) minmax(0,1fr)' } }}>
        <Panel
          title="Members Balance"
          icon={<GroupsIcon />}
          action={<Button size="small" endIcon={<ArrowForwardIcon />} onClick={() => go('dashboard', 'mess')}>View All</Button>}
        >
          <TableContainer sx={gridTable}>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>#</TableCell>
                  <TableCell>Name</TableCell>
                  <TableCell align="center">Total Meal</TableCell>
                  <TableCell align="right">Balance</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {members.slice(0, SHOWN_MEMBERS).map((m, i) => (
                  <TableRow key={m.memberId} selected={m.memberId === mess?.myMemberId}>
                    <TableCell>{i + 1}</TableCell>
                    <TableCell>{m.fullName}{m.memberId === mess?.myMemberId && ' (you)'}</TableCell>
                    <TableCell align="center">{m.meals}</TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap', color: m.balance < 0 ? 'error.main' : undefined }}>{taka(m.balance)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          {members.length > SHOWN_MEMBERS && <Typography variant="caption" color="text.secondary">and {members.length - SHOWN_MEMBERS} more</Typography>}
        </Panel>
        <MealUsage />
        <MealDistribution />
      </Box>
      <GoodToKnow />
    </>
  )
}

/** Meals of the whole mess on the last seven days. */
function MealUsage() {
  const { data } = useMember()
  const theme = useTheme()
  const last = lastDayToShow(data.year, data.month)
  const days = Array.from({ length: Math.min(USAGE_DAYS, last) }, (_, i) => {
    const day = last - Math.min(USAGE_DAYS, last) + 1 + i
    const date = `${data.year}-${String(data.month).padStart(2, '0')}-${String(day).padStart(2, '0')}`
    return { date, meals: data.board.members.reduce((sum, m) => sum + (m.days.find((d) => d.date === date)?.count ?? 0), 0) }
  })
  return (
    <Panel title="Meal Usage" icon={<BarChartIcon />}>
      <Typography variant="caption" color="text.secondary" sx={{ px: 0.5 }}>Meals of the whole mess, last 7 days</Typography>
      {days.every((d) => d.meals === 0) ? (
        <Typography color="text.secondary" sx={{ py: 8, textAlign: 'center' }}>No meals in these days.</Typography>
      ) : (
        <BarChart
          height={230}
          margin={{ top: 12, right: 4, bottom: 0, left: 0 }}
          hideLegend
          borderRadius={4}
          grid={{ horizontal: true }}
          xAxis={[{ data: days.map((d) => d.date), scaleType: 'band', categoryGapRatio: 0.4, disableLine: true, disableTicks: true, valueFormatter: (d: string, c) => (c.location === 'tick' ? new Date(`${d}T00:00:00`).toLocaleDateString('en-US', { weekday: 'short' }) : longDay(d)) }]}
          yAxis={[{ min: 0, width: 28, disableLine: true, disableTicks: true, tickNumber: 4 }]}
          series={[{ data: days.map((d) => d.meals), label: 'Meals', color: theme.palette.mode === 'light' ? '#3b86f7' : '#5b97f2' }]}
        />
      )}
    </Panel>
  )
}

/** The member's own days: whole meal counts against days with a half meal (1.5, 0.5...). */
function MealDistribution() {
  const { data } = useMember()
  const { mess } = useMess()
  const light = useTheme().palette.mode === 'light'
  const last = lastDayToShow(data.year, data.month)
  const eaten = (data.board.members.find((m) => m.memberId === mess?.myMemberId)?.days ?? []).filter((d) => Number(d.date.slice(8)) <= last && d.count > 0)
  const half = eaten.filter((d) => !Number.isInteger(d.count)).length
  const parts = [
    { name: 'Full Meal', days: eaten.length - half, color: light ? '#2f7df6' : '#4f8ff0' },
    { name: 'Half Meal', days: half, color: light ? '#ffab3d' : '#d98a24' },
  ]
  const share = (n: number) => `${Math.round((n / eaten.length) * 100)}%`
  return (
    <Panel title="Meal Distribution" icon={<PieChartIcon />}>
      <Typography variant="caption" color="text.secondary" sx={{ px: 0.5 }}>Your days this month</Typography>
      {eaten.length === 0 ? (
        <Typography color="text.secondary" sx={{ py: 8, textAlign: 'center' }}>No meals yet.</Typography>
      ) : (
        <>
          <Box sx={{ display: 'flex', justifyContent: 'center', my: 1 }}>
            <PieChart
              width={180}
              height={180}
              margin={{ top: 4, right: 4, bottom: 4, left: 4 }}
              hideLegend
              series={[{ data: parts.filter((p) => p.days > 0).map((p) => ({ id: p.name, value: p.days, label: p.name, color: p.color })), valueFormatter: (v) => `${v.value} days (${share(v.value)})` }]}
            />
          </Box>
          <Stack direction="row" sx={{ justifyContent: 'center', gap: 2.5, flexWrap: 'wrap' }}>
            {parts.map((p) => (
              <Stack key={p.name} direction="row" sx={{ alignItems: 'center', gap: 1 }}>
                <Box sx={{ width: 13, height: 13, borderRadius: '50%', bgcolor: p.color }} />
                <Typography variant="body2">{p.name} <b>{share(p.days)}</b></Typography>
              </Stack>
            ))}
          </Stack>
        </>
      )}
    </Panel>
  )
}

/** The most important thing to know now: something to do, or that all is well. */
function GoodToKnow() {
  const { items, markRead } = useNotifications()
  const { go } = useNavigation()
  const todo = items.filter((i) => i.todo)
  const first = todo[0]
  return (
    <InfoBar icon={<LightbulbIcon sx={{ fontSize: 42 }} />}>
      <Box sx={{ flexGrow: 1, py: 0.5 }}>
        <Typography component="h2" sx={{ fontWeight: 700, fontSize: 18 }}>Good to know!</Typography>
        <Typography variant="body2">
          {first ? `${first.title}. ${first.detail}${todo.length > 1 ? ` (and ${todo.length - 1} more)` : ''}` : 'You are on track with your meal. Keep it up!'}
        </Typography>
      </Box>
      {first ? (
        <Button
          variant="contained"
          onClick={() => {
            if (todo.length > 1) return go('notifications')
            markRead(first.key)
            go(first.page, first.tab)
          }}
        >
          {todo.length > 1 ? 'See all' : 'Open'}
        </Button>
      ) : (
        <Box component="svg" viewBox="0 0 190 80" aria-hidden sx={{ width: 170, color: 'primary.main', display: { xs: 'none', sm: 'block' } }}>
          <path d="M4 46c30 26 78 32 100 8 14-16-8-26-10-10-2 14 26 14 48-6" fill="none" stroke="currentColor" strokeWidth="2" strokeDasharray="5 5" />
          <path d="M142 26 186 6l-12 42-14-10-8 10-2-14z" fill="currentColor" />
        </Box>
      )}
    </InfoBar>
  )
}
