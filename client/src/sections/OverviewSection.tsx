import {
  Alert, Box, Button, Card, CardContent, Chip, Grid, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { BarChart } from '@mui/x-charts/BarChart'
import { PieChart } from '@mui/x-charts/PieChart'
import { useState } from 'react'
import { dashboardApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { StatCard } from '../components/StatCard'
import { money, monthLabel } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

const balanceColor = (value: number) => (value < 0 ? 'error.main' : 'success.main')

/** Eight clearly different slice colours (the pie shows at most 7 items + "Others", which is grey). */
const ITEM_COLORS = ['#1d6fd8', '#f4a300', '#e8544e', '#00897b', '#8e5cc2', '#5aa832', '#d96fa6', '#9e9e9e']

/**
 * The mess's shared meal account for the month: the five headline numbers, spending charts and
 * every member's meals and balance. The same view for the manager and members (it holds no
 * personal details, rent or bills); only the manager gets the "Close month" button.
 */
export function OverviewSection() {
  const { messId, year, month } = useApp()
  const { mess, isManager } = useMess()
  const { data: d, error, loading, reload } = useLoad(() => dashboardApi.get(messId!, year, month), [messId, year, month])
  const [closeError, setCloseError] = useState<string | null>(null)
  // The pie slice the user clicked, to show its amount and share in words.
  const [picked, setPicked] = useState<number | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!d) return <LinearProgress />

  const itemTotal = d.bazarByItem.reduce((sum, item) => sum + item.amount, 0)
  const percent = (value: number) => (itemTotal > 0 ? `${((value / itemTotal) * 100).toFixed(1)}%` : '0%')
  const pickedItem = picked !== null ? d.bazarByItem[picked] : undefined

  const closeMonth = async () => {
    if (!window.confirm(`Close ${monthLabel(d.year, d.month)}? The meal rate and balances become final.`)) return
    setCloseError(null)
    try {
      await dashboardApi.closeMonth(messId!, year, month)
      await reload()
    } catch (e) {
      setCloseError(e instanceof Error ? e.message : 'Could not close the month.')
    }
  }

  const stats = [
    { label: 'Meal rate', value: money(d.mealRate), hint: d.status === 'Closed' ? 'Final' : 'Running estimate' },
    { label: 'Total meals', value: d.totalMeals, hint: d.mealsToday !== null ? `${d.mealsToday} today` : undefined },
    { label: 'Total expense', value: money(d.totalBazar), hint: 'Approved bazar' },
    { label: 'Total meal deposit', value: money(d.totalDeposits), hint: 'Money for food only' },
    { label: 'Net balance', value: money(d.cashInHand), hint: 'Deposit − expense (cash in hand)', color: balanceColor(d.cashInHand) },
  ]

  return (
    <Stack spacing={3}>
      {loading && <LinearProgress />}
      <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }}>
        <Typography variant="subtitle1" sx={{ flexGrow: 1, color: 'text.secondary' }}>
          {mess?.name} · {monthLabel(d.year, d.month)}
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
        <Alert severity="info">
          {d.pendingBazarCount} bazar {d.pendingBazarCount === 1 ? 'entry is' : 'entries are'} waiting for the manager's approval and not counted yet.
        </Alert>
      )}

      {/* The five headline numbers in one row on a laptop screen. */}
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'repeat(2, 1fr)', md: 'repeat(5, 1fr)' } }}>
        {stats.map((s) => (
          <StatCard key={s.label} label={s.label} value={s.value} hint={s.hint} color={s.color} />
        ))}
      </Box>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Members balance
          </Typography>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Name</TableCell>
                <TableCell align="right">Meal count</TableCell>
                <TableCell align="right">Meal deposit</TableCell>
                <TableCell align="right">Expense</TableCell>
                <TableCell align="right">Net balance</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {d.members.map((m) => (
                <TableRow key={m.memberId} selected={m.memberId === mess?.myMemberId}>
                  <TableCell>{m.fullName}</TableCell>
                  <TableCell align="right">{m.meals}</TableCell>
                  <TableCell align="right">{money(m.deposit)}</TableCell>
                  <TableCell align="right">{money(m.mealCost)}</TableCell>
                  <TableCell align="right" sx={{ color: balanceColor(m.balance), fontWeight: 600 }}>
                    {money(m.balance)}
                  </TableCell>
                </TableRow>
              ))}
              {d.members.length > 0 && (
                <TableRow sx={{ '& td': { fontWeight: 700, borderTop: 2, borderTopColor: 'divider', bgcolor: 'action.hover' } }}>
                  <TableCell>Total</TableCell>
                  <TableCell align="right">{d.members.reduce((sum, m) => sum + m.meals, 0)}</TableCell>
                  <TableCell align="right">{money(d.members.reduce((sum, m) => sum + m.deposit, 0))}</TableCell>
                  <TableCell align="right">{money(d.members.reduce((sum, m) => sum + m.mealCost, 0))}</TableCell>
                  <TableCell align="right" sx={{ color: balanceColor(d.members.reduce((sum, m) => sum + m.balance, 0)) }}>
                    {money(d.members.reduce((sum, m) => sum + m.balance, 0))}
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
          <Typography variant="caption" color="text.secondary">
            Expense = meals × meal rate. A negative balance means the member still has to pay.
          </Typography>
        </CardContent>
      </Card>

      <Grid container spacing={2}>
        <Grid size={{ xs: 12, md: 7 }}>
          <Card variant="outlined" sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Spending by date
              </Typography>
              {d.dailyBazar.length === 0 ? (
                <Typography color="text.secondary" sx={{ py: 8, textAlign: 'center' }}>No approved bazar yet.</Typography>
              ) : (
                <BarChart
                  height={280}
                  dataset={d.dailyBazar.map((x) => ({ day: x.date.slice(8), amount: x.amount }))}
                  xAxis={[{ scaleType: 'band', dataKey: 'day', label: 'Day of month' }]}
                  series={[{ dataKey: 'amount', label: 'Bazar (৳)', color: ITEM_COLORS[0], valueFormatter: (v) => money(v ?? 0) }]}
                  hideLegend
                />
              )}
            </CardContent>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, md: 5 }}>
          <Card variant="outlined" sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Spending by item
              </Typography>
              {d.bazarByItem.length === 0 ? (
                <Typography color="text.secondary" sx={{ py: 8, textAlign: 'center' }}>No approved bazar yet.</Typography>
              ) : (
                <>
                <PieChart
                  height={280}
                  onItemClick={(_, item) => setPicked(item.dataIndex === picked ? null : item.dataIndex)}
                  series={[
                    {
                      innerRadius: 50,
                      paddingAngle: 1,
                      highlightScope: { fade: 'global', highlight: 'item' },
                      valueFormatter: (v) => `${money(v.value)} (${percent(v.value)})`,
                      data: d.bazarByItem.map((item, i) => ({
                        id: i,
                        value: item.amount,
                        label: item.name,
                        color: item.name === 'Others' ? ITEM_COLORS[7] : ITEM_COLORS[i % 7],
                      })),
                    },
                  ]}
                />
                <Typography variant="body2" sx={{ textAlign: 'center', minHeight: 24, fontWeight: pickedItem ? 600 : 400 }} color={pickedItem ? 'text.primary' : 'text.secondary'}>
                  {pickedItem
                    ? `${pickedItem.name}: ${money(pickedItem.amount)} · ${percent(pickedItem.amount)} of bazar spending`
                    : 'Click a slice to see its share.'}
                </Typography>
                </>
              )}
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Stack>
  )
}
