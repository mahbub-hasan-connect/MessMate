import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import BalanceIcon from '@mui/icons-material/DonutLarge'
import ErrorIcon from '@mui/icons-material/Error'
import RestaurantIcon from '@mui/icons-material/Restaurant'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import { Alert, Box, Button, LinearProgress, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { useState } from 'react'
import { depositApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { previousMonth } from '../compare'
import { longDate, mealCount, money, taka } from '../format'
import { cardGrid, gridTable, NumberCard, PageHead, Panel, SideCard, withSide } from '../shell/ui'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'
import { useMember } from './data'

const FEW_MONTHS = 3
const MANY_MONTHS = 12

/** The member's own meal account: deposits against meal cost for the month, and the deposits of the last months. */
export function MemberMealPage() {
  const { data } = useMember()
  const { mine } = data
  const owes = mine.mealBalance < 0
  return (
    <>
      <PageHead title="My Meal Account" subtitle="Your meal deposit and current balance" />
      <Box sx={cardGrid(3)}>
        <NumberCard tone="green" icon={<WalletIcon />} label="Meal Deposit" value={taka(mine.deposit)} />
        <NumberCard tone="blue" icon={<RestaurantIcon />} label="Meal Cost" value={taka(mine.mealCost)} hint={`${mealCount(mine.meals)} × ${money(mine.mealRate)}`} />
        <NumberCard tone={owes ? 'red' : 'purple'} icon={<BalanceIcon />} label="Current Balance" value={taka(mine.mealBalance)} />
      </Box>
      <Box sx={withSide}>
        <DepositHistory />
        {owes ? (
          <SideCard tone="red" icon={<ErrorIcon />} title={`You have to pay ${taka(-mine.mealBalance)}`}>
            <Typography>Your meals cost more than you deposited. Give a deposit to your manager.</Typography>
          </SideCard>
        ) : (
          <SideCard tone="green" title="You are all set!">
            <Typography>Your meal account is in good standing.</Typography>
          </SideCard>
        )}
      </Box>
    </>
  )
}

function DepositHistory() {
  const { messId, year, month } = useApp()
  const { mess } = useMess()
  const [months, setMonths] = useState(FEW_MONTHS)
  const { data: deposits, error, loading } = useLoad(async () => {
    const wanted = [{ year, month }]
    while (wanted.length < months) wanted.push(previousMonth(wanted[wanted.length - 1].year, wanted[wanted.length - 1].month))
    const loaded = await Promise.all(wanted.map((m) => depositApi.month(messId!, m.year, m.month)))
    return loaded
      .flatMap((m) => m.deposits)
      .filter((d) => d.memberId === mess?.myMemberId)
      .sort((a, b) => b.date.localeCompare(a.date))
  }, [messId, year, month, months, mess?.myMemberId])
  const all = months === MANY_MONTHS

  return (
    <Panel
      title="Deposit History"
      action={
        <Button size="small" endIcon={all ? undefined : <ArrowForwardIcon />} disabled={loading} onClick={() => setMonths(all ? FEW_MONTHS : MANY_MONTHS)}>
          {all ? 'Show less' : 'View All'}
        </Button>
      }
    >
      {error && <Alert severity="error">{error}</Alert>}
      {!deposits && !error && <LinearProgress />}
      {deposits && (
        <>
          <TableContainer sx={gridTable}>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Date</TableCell>
                  <TableCell>Amount</TableCell>
                  <TableCell>Description</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {deposits.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={3} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>No meal deposits in these months.</TableCell>
                  </TableRow>
                )}
                {deposits.map((d) => (
                  <TableRow key={d.depositId} hover>
                    <TableCell>{longDate(d.date)}</TableCell>
                    <TableCell>{taka(d.amount)}</TableCell>
                    <TableCell>{d.note ?? 'Meal deposit'}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          <Typography variant="caption" color="text.secondary" component="div" sx={{ mt: 1, px: 0.5 }}>The last {months} months. The cards above are for the chosen month only.</Typography>
        </>
      )}
    </Panel>
  )
}
