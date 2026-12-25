import BasketIcon from '@mui/icons-material/ShoppingBasketOutlined'
import CartIcon from '@mui/icons-material/ShoppingCartOutlined'
import PendingIcon from '@mui/icons-material/PendingActionsOutlined'
import ReceiptIcon from '@mui/icons-material/ReceiptLongOutlined'
import SavingsIcon from '@mui/icons-material/SavingsOutlined'
import {
  Box, Button, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, ToggleButton, ToggleButtonGroup, Typography,
} from '@mui/material'
import { useEffect, useRef, useState } from 'react'
import { bazarApi } from '../api/endpoints'
import type { BazarEntry, BazarMonth, BazarStatus, Dashboard } from '../api/types'
import { useApp } from '../auth/AppContext'
import { lastDayToShow, previousMonthLabel, spentUntil, trend } from '../compare'
import { money, taka } from '../format'
import { ExpenseTrend } from './ExpenseTrend'
import { useNavigation } from './navigation'
import type { MonthState } from './useMonthData'
import { AskDialog, cardGrid, Donut, MemberAvatar, NumberCard, Panel, Pill, type Question } from './ui'

const TONE = { Approved: 'green', Pending: 'orange', Rejected: 'red' } as const
const TOP_ITEMS = 5

/**
 * The whole mess's bazar of the month: spending, top items, and every entry with search and approval.
 * For the manager and co-hosts; `mayDecide` says which entries the person may approve or reject.
 */
export function BazarBoard({ data, act, mayDecide }: {
  data: { meal: Dashboard; lastMeal: Dashboard; bazar: BazarMonth }
  act: MonthState<unknown>['act']
  mayDecide: (entry: BazarEntry) => boolean
}) {
  const { messId } = useApp()
  const { place } = useNavigation()
  const [status, setStatus] = useState<BazarStatus | 'All'>(place.tab === 'Pending' ? 'Pending' : 'All')
  const [search, setSearch] = useState(place.search ?? '')
  const [question, setQuestion] = useState<Question | null>(null)
  const list = useRef<HTMLDivElement>(null)
  const { meal, lastMeal, bazar } = data

  // Opened from the search box or a notification: go straight to the list.
  const straightToList = place.tab === 'Pending' || Boolean(place.search)
  useEffect(() => {
    if (straightToList) list.current?.scrollIntoView({ block: 'start' })
  }, [straightToList])

  const approved = bazar.entries.filter((e) => e.status === 'Approved')
  const pending = bazar.entries.filter((e) => e.status === 'Pending')
  const until = lastDayToShow(meal.year, meal.month)
  const whole = until === new Date(meal.year, meal.month, 0).getDate()
  const lastSpent = until === 0 ? 0 : spentUntil(lastMeal.dailyBazar, whole ? 31 : until)

  const items = [...meal.bazarByItem].filter((i) => i.name !== 'Others').sort((a, b) => b.amount - a.amount)
  const top = items.slice(0, TOP_ITEMS)
  const rest = meal.totalBazar - top.reduce((sum, i) => sum + i.amount, 0)
  const slices = [...top.map((i) => ({ name: i.name, value: i.amount })), ...(rest > 0.005 ? [{ name: 'Others', value: rest }] : [])]

  const words = search.trim().toLowerCase()
  const shown = bazar.entries
    .filter((e) => status === 'All' || e.status === status)
    .filter((e) => !words || e.buyerName.toLowerCase().includes(words) || e.lines.some((l) => l.itemName.toLowerCase().includes(words)))
    .sort((a, b) => b.date.localeCompare(a.date))

  const reject = (entry: BazarEntry) =>
    setQuestion({
      title: 'Reject this bazar?',
      text: `${entry.buyerName}, ${money(entry.total)}. They will see your reason.`,
      button: 'Reject',
      reason: 'Reason',
      onYes: (reason) => void act(() => bazarApi.reject(messId!, entry.entryId, reason), 'Bazar rejected.'),
    })

  return (
    <>
      <Box sx={cardGrid(4)}>
        <NumberCard tone="blue" icon={<CartIcon />} label="Total Spend" value={taka(meal.totalBazar)} trend={trend(meal.totalBazar, lastSpent, `${previousMonthLabel(meal.year, meal.month)}${whole ? '' : `, day 1–${until}`}`, 'bad')} />
        <NumberCard tone="purple" icon={<BasketIcon />} label="Items Purchased" value={approved.reduce((sum, e) => sum + e.lines.length, 0)} hint={`in ${approved.length} bazar trips`} />
        <NumberCard tone="orange" icon={<ReceiptIcon />} label="Avg per Purchase" value={approved.length > 0 ? taka(Math.round(meal.totalBazar / approved.length)) : '–'} hint="Approved bazar only" />
        {pending.length > 0 ? (
          <NumberCard
            tone="red"
            icon={<PendingIcon />}
            label="Waiting for Approval"
            value={taka(bazar.pendingTotal)}
            hint={`${pending.length} not counted yet`}
            selected={status === 'Pending'}
            onClick={() => {
              setStatus(status === 'Pending' ? 'All' : 'Pending')
              list.current?.scrollIntoView({ behavior: 'smooth', block: 'start' })
            }}
          />
        ) : (
          <NumberCard tone={meal.cashInHand < 0 ? 'red' : 'green'} icon={<SavingsIcon />} label="Meal Fund Left" value={taka(meal.cashInHand)} hint="Deposits − bazar" />
        )}
      </Box>

      <Box sx={{ display: 'grid', gap: 2, mb: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.7fr) minmax(0,1fr)' } }}>
        <ExpenseTrend current={meal} previous={lastMeal} tone="secondary" />
        <Panel title="Top Items">
          <Donut slices={slices} empty="No approved bazar yet." />
        </Panel>
      </Box>

      <Box ref={list} sx={{ scrollMarginTop: 80 }}>
        <Panel title="Bazar Activity">
          <Stack direction="row" sx={{ gap: 1.5, flexWrap: 'wrap', mb: 1.5 }}>
            <TextField size="small" type="search" placeholder="Search item or buyer..." value={search} onChange={(e) => setSearch(e.target.value)} slotProps={{ htmlInput: { 'aria-label': 'Search item or buyer' } }} sx={{ width: { xs: '100%', sm: 260 } }} />
            <ToggleButtonGroup size="small" exclusive value={status} onChange={(_, v) => v && setStatus(v)} aria-label="Status">
              {(['All', 'Pending', 'Approved', 'Rejected'] as const).map((s) => (
                <ToggleButton key={s} value={s}>{s}</ToggleButton>
              ))}
            </ToggleButtonGroup>
          </Stack>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Date</TableCell>
                  <TableCell>Buyer</TableCell>
                  <TableCell>Items</TableCell>
                  <TableCell align="right">Total</TableCell>
                  <TableCell>Status</TableCell>
                  <TableCell />
                </TableRow>
              </TableHead>
              <TableBody>
                {shown.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={6} sx={{ textAlign: 'center', py: 4, color: 'text.secondary' }}>
                      {bazar.entries.length === 0 ? 'No bazar this month.' : 'Nothing matches.'}
                    </TableCell>
                  </TableRow>
                )}
                {shown.map((e) => (
                  <TableRow key={e.entryId} hover>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>{e.date}</TableCell>
                    <TableCell>
                      <Stack direction="row" sx={{ alignItems: 'center', gap: 1 }}>
                        <MemberAvatar id={e.buyerMemberId} name={e.buyerName} size={28} />
                        {e.buyerName}
                      </Stack>
                    </TableCell>
                    <TableCell>{e.lines.map((l) => `${l.itemName} (${l.quantity} ${l.unit})`).join(', ')}</TableCell>
                    <TableCell align="right" sx={{ fontWeight: 700 }}>{money(e.total)}</TableCell>
                    <TableCell title={e.decisionNote ?? undefined}>
                      <Pill label={e.status} tone={TONE[e.status]} />
                    </TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      {e.status === 'Pending' && !mayDecide(e) && <Typography variant="caption" color="text.secondary">Your own bazar</Typography>}
                      {e.status === 'Pending' && mayDecide(e) && (
                        <>
                          <Button size="small" variant="contained" onClick={() => act(() => bazarApi.approve(messId!, e.entryId), 'Bazar approved.')}>
                            Approve
                          </Button>
                          <Button size="small" color="error" onClick={() => reject(e)}>
                            Reject
                          </Button>
                        </>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
          <Typography variant="body2" sx={{ mt: 1.5, textAlign: 'right' }}>
            {shown.length} shown · <b>{money(shown.reduce((sum, e) => sum + e.total, 0))}</b>
          </Typography>
        </Panel>
      </Box>

      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </>
  )
}
