import GroupsIcon from '@mui/icons-material/Groups'
import PersonIcon from '@mui/icons-material/PersonOutlined'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import SavingsIcon from '@mui/icons-material/SavingsOutlined'
import { Box, Chip, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { ITEM_CATEGORIES, type Dashboard } from '../api/types'
import { lastDayToShow, previousMonthLabel, spentUntil, trend } from '../compare'
import { categoryLabel, mealCount, money, taka } from '../format'
import { ExpenseTrend } from './ExpenseTrend'
import { chartColors } from './theme'
import { useThemeMode } from './themeMode'
import { cardGrid, Donut, MemberAvatar, NumberCard, Panel } from './ui'

/**
 * The mess's shared meal account for a month: spending, categories and every member's meals and balance.
 * The same for the manager and members (no personal details, rent or bills). The cards open something only
 * where a click is given.
 */
export function MealOverview({ meal, lastMeal, highlight, onExpense, onMembers, onDeposits, action, children }: {
  meal: Dashboard
  lastMeal: Dashboard
  /** The signed-in member, marked in the table. */
  highlight?: string
  onExpense?: () => void
  onMembers?: () => void
  onDeposits?: () => void
  /** A button beside the meal rate, e.g. Close month. */
  action?: ReactNode
  children?: ReactNode
}) {
  const { mode } = useThemeMode()
  const people = meal.members.length

  // A running month is compared with the same days of the month before.
  const until = lastDayToShow(meal.year, meal.month)
  const whole = until === new Date(meal.year, meal.month, 0).getDate()
  const lastSpent = until === 0 ? 0 : spentUntil(lastMeal.dailyBazar, whole ? 31 : until)
  const against = `${previousMonthLabel(meal.year, meal.month)}${whole ? '' : `, day 1–${until}`}`
  const perHead = people > 0 ? meal.totalBazar / people : 0
  const lastPerHead = lastMeal.members.length > 0 ? lastSpent / lastMeal.members.length : 0
  const categories = ITEM_CATEGORIES.map((c, i) => ({
    name: categoryLabel(c),
    value: meal.bazarByCategory.find((x) => x.category === c)?.amount ?? 0,
    color: chartColors(mode)[i],
  })).filter((c) => c.value > 0)

  return (
    <>
      <Box sx={cardGrid(4)}>
        <NumberCard tone="blue" icon={<RestaurantIcon />} label="Total Expense" value={taka(meal.totalBazar)} trend={trend(meal.totalBazar, lastSpent, against, 'bad')} onClick={onExpense} />
        <NumberCard tone="purple" icon={<GroupsIcon />} label="Total Members" value={people} hint={`${mealCount(meal.totalMeals)} this month`} onClick={onMembers} />
        <NumberCard tone="orange" icon={<PersonIcon />} label="Per Head Cost" value={taka(Math.round(perHead))} trend={trend(perHead, lastPerHead, against, 'bad')} />
        <NumberCard tone={meal.cashInHand < 0 ? 'red' : 'green'} icon={<SavingsIcon />} label="Remaining Balance" value={taka(meal.cashInHand)} hint={`${taka(meal.totalDeposits)} deposited`} onClick={onDeposits} />
      </Box>

      <Stack direction="row" sx={{ flexWrap: 'wrap', gap: 1, alignItems: 'center', mb: 2 }}>
        <Chip color="primary" label={`Meal rate ${money(meal.mealRate)}`} sx={{ fontWeight: 700 }} />
        <Typography variant="body2" color="text.secondary" sx={{ flexGrow: 1 }}>
          {meal.status === 'Closed' ? 'Month closed, final rate' : 'Running estimate'}
          {lastMeal.mealRate > 0 && ` · ${previousMonthLabel(meal.year, meal.month)}: ${money(lastMeal.mealRate)}`}
          {meal.mealsToday !== null && ` · ${mealCount(meal.mealsToday)} today`}
        </Typography>
        {action}
      </Stack>

      <Box sx={{ display: 'grid', gap: 2, mb: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.7fr) minmax(0,1fr)' } }}>
        <ExpenseTrend current={meal} previous={lastMeal} tone="primary" />
        <Panel title="Food Category">
          <Donut slices={categories} empty="No approved bazar yet." />
        </Panel>
      </Box>

      <Box sx={{ mb: 2 }}>
        <Panel title="Members Balance">
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Member</TableCell>
                  <TableCell align="right">Meals</TableCell>
                  <TableCell align="right">Deposit</TableCell>
                  <TableCell align="right">Expense</TableCell>
                  <TableCell align="right">Balance</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {meal.members.map((m) => (
                  <TableRow key={m.memberId} hover selected={m.memberId === highlight}>
                    <TableCell>
                      <Stack direction="row" sx={{ alignItems: 'center', gap: 1.25 }}>
                        <MemberAvatar id={m.memberId} name={m.fullName} size={28} />
                        {m.memberId === highlight ? `${m.fullName} (you)` : m.fullName}
                      </Stack>
                    </TableCell>
                    <TableCell align="right">{m.meals}</TableCell>
                    <TableCell align="right">{money(m.deposit)}</TableCell>
                    <TableCell align="right">{money(m.mealCost)}</TableCell>
                    <TableCell align="right" sx={{ fontWeight: 700, color: m.balance < 0 ? 'error.main' : 'success.main' }}>
                      {money(m.balance)}
                    </TableCell>
                  </TableRow>
                ))}
                {/* The mess's own totals, not a sum of rounded member costs. */}
                <TableRow sx={{ '& td': { fontWeight: 700, borderBottom: 0 } }}>
                  <TableCell>Total</TableCell>
                  <TableCell align="right">{meal.totalMeals}</TableCell>
                  <TableCell align="right">{money(meal.totalDeposits)}</TableCell>
                  <TableCell align="right">{money(meal.totalBazar)}</TableCell>
                  <TableCell align="right">{money(meal.cashInHand)}</TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </TableContainer>
          <Typography variant="caption" color="text.secondary">
            Expense = meals × meal rate. A negative balance means the member still has to pay.
          </Typography>
        </Panel>
      </Box>

      {children}
    </>
  )
}
