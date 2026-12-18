import {
  Alert, Card, CardContent, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { billApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { PaymentStatusChip } from '../components/PaymentStatusChip'
import { billKey, billLabel, money } from '../format'
import { useLoad } from '../useLoad'

/** My rent & bills account for the month: my share of each bill, my rent & bills deposits, and what is due. */
export function MyBillsSection() {
  const { messId, year, month } = useApp()
  const { data: bills, error } = useLoad(() => billApi.mine(messId!, year, month), [messId, year, month])

  if (error) return <Alert severity="error">{error}</Alert>
  if (!bills) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Card variant="outlined">
        <CardContent>
          <Stack direction="row" sx={{ alignItems: 'center', mb: 1 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, flexGrow: 1 }}>
              Rent & bills board
            </Typography>
            <PaymentStatusChip status={bills.status} size="medium" />
          </Stack>
          {bills.lines.length === 0 ? (
            <Typography color="text.secondary">No rent or bills recorded for this month yet.</Typography>
          ) : (
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Bill</TableCell>
                  <TableCell align="right">My share</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {bills.lines.map((line) => (
                  <TableRow key={billKey(line)}>
                    <TableCell>
                      {billLabel(line.category, line.customName)}
                      {line.isCustom && (
                        <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
                          (custom amount)
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell align="right">{money(line.share)}</TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell sx={{ fontWeight: 700 }}>Total</TableCell>
                  <TableCell align="right" sx={{ fontWeight: 700 }}>{money(bills.total)}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell>Deposited</TableCell>
                  <TableCell align="right" sx={{ color: 'success.main', fontWeight: 600 }}>{money(bills.paid)}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell sx={{ fontWeight: 700 }}>Due</TableCell>
                  <TableCell align="right" sx={{ fontWeight: 700, color: bills.due > 0 ? 'error.main' : 'success.main' }}>
                    {money(bills.due)}
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            My rent &amp; bills deposits
          </Typography>
          {bills.payments.length === 0 ? (
            <Typography color="text.secondary">No rent &amp; bills deposits for this month yet.</Typography>
          ) : (
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Date</TableCell>
                  <TableCell>Note</TableCell>
                  <TableCell align="right">Amount</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {bills.payments.map((p) => (
                  <TableRow key={p.paymentId}>
                    <TableCell>{p.date}</TableCell>
                    <TableCell>{p.note}</TableCell>
                    <TableCell align="right">{money(p.amount)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>
    </Stack>
  )
}
