import CheckBoxIcon from '@mui/icons-material/CheckBox'
import ClockIcon from '@mui/icons-material/WatchLater'
import ErrorIcon from '@mui/icons-material/Error'
import HomeIcon from '@mui/icons-material/Home'
import ReceiptIcon from '@mui/icons-material/ReceiptLong'
import { Box, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material'
import type { MyBills } from '../api/types'
import { billKey, billLabel, longDate, taka } from '../format'
import { BILL_ICONS, BILL_STATUS } from '../shell/billLook'
import { cardGrid, gridTable, NumberCard, PageHead, Panel, Pill, SideCard, withSide } from '../shell/ui'
import { useMember } from './data'

/**
 * Payments are recorded for the whole month, not per bill. So a single bill's paid amount is only known
 * when everything or nothing is paid; in between it stays open and only the total row is exact.
 */
const paidOf = (bills: MyBills, share: number) => (bills.due <= 0 ? share : bills.paid <= 0 ? 0 : null)

/** The member's own share of the rent and bills, and what is paid and due. */
export function MemberRentPage() {
  const { bills } = useMember().data
  const [statusLabel, statusTone] = BILL_STATUS[bills.status]
  const partly = bills.paid > 0 && bills.due > 0

  return (
    <>
      <PageHead title="My Rent & Bills" subtitle="Your bill share and payment status" />
      <Box sx={cardGrid(4)}>
        <NumberCard tone="blue" icon={<HomeIcon />} label="Bill Share" value={taka(bills.total)} />
        <NumberCard tone="green" icon={<CheckBoxIcon />} label="Deposited" value={taka(bills.paid)} />
        <NumberCard tone="orange" icon={<ClockIcon />} label="Due Amount" value={taka(bills.due)} />
        <NumberCard tone={bills.due > 0 ? 'red' : 'green'} icon={bills.due > 0 ? <ErrorIcon /> : <CheckBoxIcon />} label="Status" value={statusLabel} />
      </Box>
      <Box sx={withSide}>
        <Panel>
          <TableContainer sx={gridTable}>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Bill Type</TableCell>
                  <TableCell>Share Amount</TableCell>
                  <TableCell>Deposited</TableCell>
                  <TableCell>Due</TableCell>
                  <TableCell>Status</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {bills.lines.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={5} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>No rent or bills recorded for this month yet.</TableCell>
                  </TableRow>
                )}
                {bills.lines.map((line) => {
                  const paid = paidOf(bills, line.share)
                  return (
                    <TableRow key={billKey(line)} hover>
                      <TableCell>
                        <Stack direction="row" sx={{ alignItems: 'center', gap: 1.25 }}>
                          <Box sx={{ display: 'flex', color: BILL_ICONS[line.category].color }}>{BILL_ICONS[line.category].icon}</Box>
                          {billLabel(line.category, line.customName)}
                        </Stack>
                      </TableCell>
                      <TableCell>{taka(line.share)}</TableCell>
                      <TableCell>{paid === null ? '–' : taka(paid)}</TableCell>
                      <TableCell>{paid === null ? '–' : taka(line.share - paid)}</TableCell>
                      <TableCell>{paid === null ? '–' : <Pill label={paid > 0 ? 'Paid' : 'Due'} tone={paid > 0 ? 'green' : 'red'} />}</TableCell>
                    </TableRow>
                  )
                })}
                {bills.lines.length > 0 && (
                  <TableRow sx={{ '& td': { fontWeight: 700 } }}>
                    <TableCell>Total</TableCell>
                    <TableCell>{taka(bills.total)}</TableCell>
                    <TableCell>{taka(bills.paid)}</TableCell>
                    <TableCell>{taka(bills.due)}</TableCell>
                    <TableCell><Pill label={statusLabel} tone={statusTone} /></TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
          {partly && <Typography variant="caption" color="text.secondary" component="div" sx={{ mt: 1, px: 0.5 }}>You paid a part of the whole month’s bill, so it is not split per bill.</Typography>}
          {bills.payments.length > 0 && (
            <Box sx={{ mt: 2, px: 0.5 }}>
              <Typography component="h2" sx={{ fontWeight: 700, mb: 0.5 }}>My payments</Typography>
              {bills.payments.map((p) => (
                <Stack key={p.paymentId} direction="row" sx={{ justifyContent: 'space-between', gap: 2, py: 0.75 }}>
                  <Typography variant="body2">{longDate(p.date)}{p.note && ` · ${p.note}`}</Typography>
                  <Typography variant="body2" sx={{ fontWeight: 700 }}>{taka(p.amount)}</Typography>
                </Stack>
              ))}
            </Box>
          )}
        </Panel>
        {bills.total <= 0 ? (
          <SideCard tone="blue" icon={<ReceiptIcon />} title="No bills yet">
            <Typography>Your manager has not added bills for this month.</Typography>
          </SideCard>
        ) : bills.due > 0 ? (
          <SideCard tone="orange" icon={<ClockIcon />} title={`${taka(bills.due)} is due`}>
            <Typography>Give it to your manager. It shows here once it is recorded.</Typography>
          </SideCard>
        ) : (
          <SideCard tone="green" title="All bills are paid!" />
        )}
      </Box>
    </>
  )
}
