import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import DescriptionIcon from '@mui/icons-material/DescriptionOutlined'
import ErrorIcon from '@mui/icons-material/Error'
import PaymentsIcon from '@mui/icons-material/PaymentsOutlined'
import WalletIcon from '@mui/icons-material/AccountBalanceWallet'
import { Alert, Box, LinearProgress, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import { billApi } from '../api/endpoints'
import { useReloadOnChange } from '../approvals'
import { useApp } from '../auth/AppContext'
import { previousMonth, previousMonthLabel, trend } from '../compare'
import { billKey, billLabel, longDate, money, taka } from '../format'
import { BILL_ICONS, BILL_STATUS } from '../shell/billLook'
import { cardGrid, Donut, NumberCard, Panel, Pill } from '../shell/ui'
import { useLoad } from '../useLoad'

/** My rent & bills account for the month: my share of each bill, my payments, and what is due. */
export function MyBillsSection() {
  const { messId, year, month } = useApp()
  const before = previousMonth(year, month)
  const { data: bills, error, reload } = useLoad(() => billApi.mine(messId!, year, month), [messId, year, month])
  const { data: last } = useLoad(() => billApi.mine(messId!, before.year, before.month), [messId, before.year, before.month])
  useReloadOnChange(reload)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!bills) return <LinearProgress />
  const percent = bills.total > 0 ? Math.min(100, Math.round((bills.paid / bills.total) * 100)) : 0
  const [statusLabel, statusTone] = BILL_STATUS[bills.status]

  return (
    <>
      <Box sx={cardGrid(3)}>
        <NumberCard tone="blue" icon={<WalletIcon />} label="My Share" value={taka(bills.total)} trend={trend(bills.total, last?.total ?? 0, previousMonthLabel(year, month), 'bad')} />
        <NumberCard tone="green" icon={<CheckCircleIcon />} label="Paid" value={taka(bills.paid)} hint={`${percent}% of my share`} />
        <NumberCard tone={bills.due > 0 ? 'red' : 'green'} icon={<ErrorIcon />} label="Due" value={taka(bills.due)} hint={bills.due > 0 ? 'Give it to your manager' : 'Nothing to pay'} />
      </Box>
      <Box sx={{ display: 'grid', gap: 2, mb: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.6fr) minmax(0,1fr)' }, alignItems: 'start' }}>
        <Panel title="My Bills" icon={<DescriptionIcon />} action={<Pill label={statusLabel} tone={statusTone} />}>
          {bills.lines.length === 0 ? (
            <Typography color="text.secondary" sx={{ py: 3 }}>No rent or bills recorded for this month yet.</Typography>
          ) : (
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Bill Type</TableCell>
                    <TableCell>Split</TableCell>
                    <TableCell align="right">My Share</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {bills.lines.map((line) => (
                    <TableRow key={billKey(line)} hover>
                      <TableCell>
                        <Stack direction="row" sx={{ alignItems: 'center', gap: 1.5 }}>
                          <Box sx={{ display: 'flex', color: BILL_ICONS[line.category].color }}>{BILL_ICONS[line.category].icon}</Box>
                          {billLabel(line.category, line.customName)}
                        </Stack>
                      </TableCell>
                      <TableCell><Pill label={line.isCustom ? 'Fixed' : 'Equal'} tone={line.isCustom ? 'orange' : 'green'} /></TableCell>
                      <TableCell align="right">{money(line.share)}</TableCell>
                    </TableRow>
                  ))}
                  <TableRow sx={{ '& td': { fontWeight: 700, borderBottom: 0 } }}>
                    <TableCell colSpan={2}>Total</TableCell>
                    <TableCell align="right">{money(bills.total)}</TableCell>
                  </TableRow>
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </Panel>
        <Panel title="Paid and Due">
          <Donut slices={[{ name: 'Paid', value: Math.min(bills.paid, bills.total) }, { name: 'Due', value: bills.due }]} empty="No bills this month yet." />
        </Panel>
      </Box>
      <Panel title="My Payments" icon={<PaymentsIcon />}>
        {bills.payments.length === 0 && <Typography color="text.secondary">No payments for this month yet.</Typography>}
        {bills.payments.map((p) => (
          <Stack key={p.paymentId} direction="row" sx={{ alignItems: 'center', gap: 2, py: 1.25 }}>
            <CheckCircleIcon color="success" />
            <Box sx={{ flexGrow: 1 }}>
              <Typography sx={{ fontWeight: 600 }}>{longDate(p.date)}</Typography>
              {p.note && <Typography variant="caption" color="text.secondary">{p.note}</Typography>}
            </Box>
            <Typography sx={{ fontWeight: 700 }}>{money(p.amount)}</Typography>
          </Stack>
        ))}
      </Panel>
    </>
  )
}
