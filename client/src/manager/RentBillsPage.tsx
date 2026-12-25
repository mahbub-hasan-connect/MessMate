import AddIcon from '@mui/icons-material/Add'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import DeleteIcon from '@mui/icons-material/DeleteOutlined'
import DescriptionIcon from '@mui/icons-material/DescriptionOutlined'
import ErrorIcon from '@mui/icons-material/Error'
import GroupsIcon from '@mui/icons-material/Groups'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import SearchIcon from '@mui/icons-material/Search'
import VisibilityIcon from '@mui/icons-material/VisibilityOutlined'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import {
  Box, Button, Dialog, DialogContent, DialogTitle, IconButton, InputAdornment, ListItemIcon, Menu, MenuItem, Stack, Tab, Table,
  TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi } from '../api/endpoints'
import type { Bill, MemberBillsRow } from '../api/types'
import { useApp } from '../auth/AppContext'
import { AddBillDialog } from '../components/AddBillDialog'
import { previousMonthLabel, trend } from '../compare'
import { billKey, billLabel, longDate, money, taka, todayIso } from '../format'
import { MyBillsSection } from '../sections/MyBillsSection'
import { RentDepositsSection } from '../sections/RentDepositsSection'
import { useLoad } from '../useLoad'
import { BILL_ICONS, BILL_STATUS } from '../shell/billLook'
import { useManager } from './data'
import { useNavigation } from '../shell/navigation'
import { AskDialog, cardGrid, MemberAvatar, NumberCard, PageHead, Panel, Pill, type Question } from '../shell/ui'

/** How many months before this one the small waves on the cards show. */
const HISTORY = 5

/** The rent & bills account: what the bills are, who pays what and who still owes. No meal money here. */
export function RentBillsPage() {
  const { place } = useNavigation()
  const [tab, setTab] = useState(place.tab === 'deposits' ? 'deposits' : 'overview')
  return (
    <>
      <PageHead title="Rent & Bills" subtitle="Manage household bills and track payments" />
      <Tabs value={tab} onChange={(_, v) => setTab(v)} variant="scrollable" allowScrollButtonsMobile sx={{ mb: 2.5, borderBottom: 1, borderColor: 'divider' }}>
        <Tab value="overview" label="Overview" />
        <Tab value="deposits" label="Payments received" />
        <Tab value="mine" label="My rent & bills" />
      </Tabs>
      {tab === 'overview' && <Overview onPayments={() => setTab('deposits')} />}
      {tab === 'deposits' && <RentDepositsSection />}
      {tab === 'mine' && <MyBillsSection />}
    </>
  )
}

function Overview({ onPayments }: { onPayments: () => void }) {
  const { messId, year, month } = useApp()
  const { data, act } = useManager()
  const { place } = useNavigation()
  const [search, setSearch] = useState(place.search ?? '')
  const [onlyDue, setOnlyDue] = useState(place.tab === 'due')
  const [adding, setAdding] = useState(false)
  const [viewing, setViewing] = useState<Bill | null>(null)
  const [question, setQuestion] = useState<Question | null>(null)
  const [menu, setMenu] = useState<{ anchor: HTMLElement; bill?: Bill; row?: MemberBillsRow } | null>(null)
  const { bills, lastBills, billRows: rows } = data

  const { data: history } = useLoad(
    () =>
      Promise.all(
        Array.from({ length: HISTORY }, async (_, i) => {
          const date = new Date(year, month - 1 - HISTORY + i, 1)
          const [m, r] = await Promise.all([
            billApi.month(messId!, date.getFullYear(), date.getMonth() + 1),
            billApi.members(messId!, date.getFullYear(), date.getMonth() + 1),
          ])
          return { total: m.total, collected: m.payments.reduce((s, p) => s + p.amount, 0), due: r.reduce((s, x) => s + x.due, 0), owing: r.filter((x) => x.due > 0).length }
        }),
      ),
    [messId, year, month],
  )

  const collected = bills.payments.reduce((sum, p) => sum + p.amount, 0)
  const due = rows.reduce((sum, r) => sum + r.due, 0)
  const owing = rows.filter((r) => r.due > 0).length
  const percent = (part: number, all: number) => (all > 0 ? Math.min(100, Math.round((part / all) * 100)) : 0)
  // The small waves appear only when an earlier month has bills.
  const wave = (key: 'total' | 'collected' | 'due' | 'owing', now: number) =>
    history?.some((h) => h.total > 0) ? [...history.map((h) => h[key]), now] : undefined

  const words = search.trim().toLowerCase()
  const shownBills = bills.bills.filter((b) => billLabel(b.category, b.customName).toLowerCase().includes(words))
  const shownRows = onlyDue ? rows.filter((r) => r.due > 0) : rows
  const toggleDue = () => setOnlyDue((v) => !v)

  return (
    <>
      <Stack direction="row" sx={{ justifyContent: 'flex-end', mb: 2 }}>
        <TextField
          size="small"
          type="search"
          placeholder="Search bills..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          slotProps={{ htmlInput: { 'aria-label': 'Search bills' }, input: { startAdornment: <InputAdornment position="start"><SearchIcon fontSize="small" /></InputAdornment> } }}
          sx={{ width: { xs: '100%', sm: 270 }, bgcolor: 'background.paper', borderRadius: '14px' }}
        />
      </Stack>
      <Box sx={cardGrid(4)}>
        <NumberCard tone="blue" icon={<WalletIcon />} label="Total Monthly Bills" value={taka(bills.total)} trend={trend(bills.total, lastBills.total, previousMonthLabel(year, month), 'bad')} history={wave('total', bills.total)} />
        <NumberCard tone="green" icon={<CheckCircleIcon />} label="Collected" value={taka(collected)} hint={`${percent(collected, bills.total)}% of total`} history={wave('collected', collected)} onClick={onPayments} />
        <NumberCard tone="red" icon={<ErrorIcon />} label="Outstanding" value={taka(due)} hint={`${percent(due, bills.total)}% pending`} history={wave('due', due)} onClick={toggleDue} selected={onlyDue} />
        <NumberCard tone="orange" icon={<GroupsIcon />} label="Members Due" value={owing} hint={`${percent(owing, rows.length)}% of members`} history={wave('owing', owing)} onClick={toggleDue} selected={onlyDue} />
      </Box>

      <Box sx={{ mb: 2 }}>
        <Panel
          title="Bills Breakdown"
          icon={<DescriptionIcon />}
          action={
            <Button variant="contained" color="secondary" startIcon={<AddIcon />} onClick={() => setAdding(true)}>
              Add Bill
            </Button>
          }
        >
          {bills.bills.length === 0 ? (
            <Stack sx={{ alignItems: 'center', py: 5, gap: 1.5 }}>
              <Typography color="text.secondary">No bills yet this month. Add the flat rent, gas, electricity, cook…</Typography>
              <Button variant="outlined" startIcon={<ContentCopyIcon />} onClick={() => act(() => billApi.copyPrevious(messId!, year, month), 'Copied last month’s bills.')}>
                Copy last month’s bills
              </Button>
            </Stack>
          ) : (
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Bill Type</TableCell>
                    <TableCell>Amount</TableCell>
                    <TableCell>Split</TableCell>
                    <TableCell>Bill Date</TableCell>
                    <TableCell align="right">Actions</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {shownBills.length === 0 && (
                    <TableRow>
                      <TableCell colSpan={5} sx={{ textAlign: 'center', py: 4, color: 'text.secondary' }}>No bill matches “{search}”.</TableCell>
                    </TableRow>
                  )}
                  {shownBills.map((bill) => (
                    <TableRow key={bill.billId} hover onClick={() => setViewing(bill)} sx={{ cursor: 'pointer' }}>
                      <TableCell>
                        <Stack direction="row" sx={{ alignItems: 'center', gap: 1.5 }}>
                          <Box sx={{ display: 'flex', color: BILL_ICONS[bill.category].color }}>{BILL_ICONS[bill.category].icon}</Box>
                          <Box>
                            {billLabel(bill.category, bill.customName)}
                            {bill.note && <Typography variant="caption" color="text.secondary" component="div">{bill.note}</Typography>}
                          </Box>
                        </Stack>
                      </TableCell>
                      <TableCell>{taka(bill.amount)}</TableCell>
                      <TableCell>
                        <Pill label={bill.isCustomSplit ? 'Custom' : 'Equal'} tone={bill.isCustomSplit ? 'orange' : 'green'} />
                      </TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{longDate(bill.date)}</TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }} onClick={(e) => e.stopPropagation()}>
                        <IconButton size="small" aria-label={`See who pays ${billLabel(bill.category, bill.customName)}`} onClick={() => setViewing(bill)}>
                          <VisibilityIcon fontSize="small" />
                        </IconButton>
                        <IconButton size="small" aria-label={`More for ${billLabel(bill.category, bill.customName)}`} onClick={(e) => setMenu({ anchor: e.currentTarget, bill })}>
                          <MoreVertIcon fontSize="small" />
                        </IconButton>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </Panel>
      </Box>

      <Panel
        title="Member-wise Bill Split"
        icon={<GroupsIcon />}
        action={
          onlyDue ? (
            <Button size="small" onClick={toggleDue}>Showing who owes · Show everyone</Button>
          ) : (
            <Typography variant="caption" color="text.secondary">Equal split by default • Custom shares supported</Typography>
          )
        }
      >
        <TableContainer>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Member</TableCell>
                <TableCell>Share</TableCell>
                <TableCell align="right">Total</TableCell>
                <TableCell align="right">Paid</TableCell>
                <TableCell align="right">Due</TableCell>
                <TableCell>Status</TableCell>
                <TableCell />
              </TableRow>
            </TableHead>
            <TableBody>
              {shownRows.length === 0 && (
                <TableRow>
                  <TableCell colSpan={7} sx={{ textAlign: 'center', py: 4, color: 'text.secondary' }}>{onlyDue ? 'Everyone has paid.' : 'Nobody lived in the mess this month.'}</TableCell>
                </TableRow>
              )}
              {shownRows.map((row) => {
                const fixed = row.shares.some((s) => s.isCustom)
                const [label, tone] = BILL_STATUS[row.status]
                return (
                  <TableRow key={row.memberId} hover>
                    <TableCell>
                      <Stack direction="row" sx={{ alignItems: 'center', gap: 1.5 }}>
                        <MemberAvatar id={row.memberId} name={row.fullName} />
                        {row.fullName}
                      </Stack>
                    </TableCell>
                    <TableCell>
                      <Pill label={fixed ? 'Fixed' : `${percent(row.total, bills.total)}%`} tone={fixed ? 'green' : 'grey'} />
                    </TableCell>
                    <TableCell align="right">{taka(row.total)}</TableCell>
                    <TableCell align="right">{taka(row.paid)}</TableCell>
                    <TableCell align="right" sx={{ fontWeight: 700, color: row.due > 0 ? 'error.main' : undefined }}>{taka(row.due)}</TableCell>
                    <TableCell>
                      <Pill label={label} tone={tone} />
                    </TableCell>
                    <TableCell align="right">
                      <IconButton size="small" aria-label={`More for ${row.fullName}`} onClick={(e) => setMenu({ anchor: e.currentTarget, row })}>
                        <MoreVertIcon fontSize="small" />
                      </IconButton>
                    </TableCell>
                  </TableRow>
                )
              })}
            </TableBody>
          </Table>
        </TableContainer>
      </Panel>

      <Menu anchorEl={menu?.anchor} open={menu !== null} onClose={() => setMenu(null)}>
        {menu?.bill && [
          <MenuItem key="view" onClick={() => { setViewing(menu.bill!); setMenu(null) }}>
            <ListItemIcon><VisibilityIcon fontSize="small" /></ListItemIcon>See who pays
          </MenuItem>,
          <MenuItem
            key="delete"
            onClick={() => {
              const bill = menu.bill!
              setMenu(null)
              setQuestion({
                title: `Delete ${billLabel(bill.category, bill.customName)}?`,
                text: `${money(bill.amount)} is taken off everyone’s share.`,
                button: 'Delete bill',
                onYes: () => void act(() => billApi.remove(messId!, bill.billId), 'Bill deleted.'),
              })
            }}
          >
            <ListItemIcon><DeleteIcon fontSize="small" color="error" /></ListItemIcon>Delete bill
          </MenuItem>,
        ]}
        {menu?.row && [
          <MenuItem
            key="paid"
            disabled={menu.row.due <= 0}
            onClick={() => {
              const row = menu.row!
              setMenu(null)
              void act(
                () => billApi.pay(messId!, { memberId: row.memberId, year, month, amount: null, date: todayIso(), note: null }),
                `${row.fullName} paid everything due (${money(row.due)}).`,
              )
            }}
          >
            <ListItemIcon><CheckCircleIcon fontSize="small" color="success" /></ListItemIcon>Mark all paid
          </MenuItem>,
          <MenuItem key="part" onClick={onPayments}>
            <ListItemIcon><WalletIcon fontSize="small" /></ListItemIcon>Record a payment
          </MenuItem>,
        ]}
      </Menu>
      <BillDialog bill={viewing} rows={rows} onClose={() => setViewing(null)} />
      <AskDialog question={question} onClose={() => setQuestion(null)} />
      {adding && <AddBillDialog onClose={() => setAdding(false)} onSaved={async () => { setAdding(false); await act(async () => {}, 'Bill added.') }} />}
    </>
  )
}

/** Who pays how much of one kind of bill. */
function BillDialog({ bill, rows, onClose }: { bill: Bill | null; rows: MemberBillsRow[]; onClose: () => void }) {
  return (
    <Dialog open={bill !== null} onClose={onClose} maxWidth="xs" fullWidth>
      {bill && (
        <>
          <DialogTitle sx={{ fontWeight: 700 }}>
            {billLabel(bill.category, bill.customName)} · {money(bill.amount)}
          </DialogTitle>
          <DialogContent>
            <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
              {longDate(bill.date)}. Each member’s share of all {billLabel(bill.category, bill.customName)} bills this month:
            </Typography>
            {rows.map((row) => {
              const share = row.shares.find((s) => billKey(s) === billKey(bill))
              return (
                <Stack key={row.memberId} direction="row" sx={{ alignItems: 'center', gap: 1.5, py: 0.75 }}>
                  <MemberAvatar id={row.memberId} name={row.fullName} size={28} />
                  <Typography sx={{ flexGrow: 1 }}>{row.fullName}</Typography>
                  {share?.isCustom && <Pill label="Fixed" tone="green" />}
                  <Typography sx={{ fontWeight: 700 }}>{share ? money(share.share) : '—'}</Typography>
                </Stack>
              )
            })}
          </DialogContent>
        </>
      )}
    </Dialog>
  )
}
