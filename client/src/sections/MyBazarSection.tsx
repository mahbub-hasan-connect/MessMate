import AddIcon from '@mui/icons-material/Add'
import { Alert, Button, Card, Chip, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import { useState } from 'react'
import { bazarApi } from '../api/endpoints'
import type { BazarStatus } from '../api/types'
import { useApp } from '../auth/AppContext'
import { money } from '../format'
import { AddBazarDialog } from '../pages/BazarPage'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

const statusColor: Record<BazarStatus, 'success' | 'warning' | 'error'> = { Approved: 'success', Pending: 'warning', Rejected: 'error' }

/** The bazar I bought this month: date, what I bought and whether the manager approved it. */
export function MyBazarSection() {
  const { messId, year, month } = useApp()
  const { mess } = useMess()
  const { data, error, reload } = useLoad(() => bazarApi.month(messId!, year, month), [messId, year, month])
  const [open, setOpen] = useState(false)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data || !mess) return <LinearProgress />

  const mine = data.entries.filter((e) => e.buyerMemberId === mess.myMemberId)
  const approved = mine.filter((e) => e.status === 'Approved').reduce((sum, e) => sum + e.total, 0)

  return (
    <Stack spacing={2}>
      <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }}>
        <Typography color="text.secondary" sx={{ flexGrow: 1 }}>
          I bought <b>{money(approved)}</b> of approved bazar this month.
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setOpen(true)}>
          Add my bazar
        </Button>
      </Stack>
      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>What I bought</TableCell>
              <TableCell align="right">Total</TableCell>
              <TableCell>Status</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {mine.length === 0 && (
              <TableRow>
                <TableCell colSpan={4} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  You have not done any bazar this month.
                </TableCell>
              </TableRow>
            )}
            {mine.map((entry) => (
              <TableRow key={entry.entryId}>
                <TableCell sx={{ whiteSpace: 'nowrap' }}>{entry.date}</TableCell>
                <TableCell>{entry.lines.map((l) => `${l.itemName} ${l.quantity} ${l.unit} (${money(l.lineTotal)})`).join(', ')}</TableCell>
                <TableCell align="right">{money(entry.total)}</TableCell>
                <TableCell>
                  <Chip size="small" label={entry.status} color={statusColor[entry.status]} title={entry.decisionNote ?? undefined} />
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>
      <AddBazarDialog
        open={open}
        onClose={() => setOpen(false)}
        onSave={async (date, note, lines) => {
          await bazarApi.create(messId!, date, note, lines)
          setOpen(false)
          await reload()
        }}
      />
    </Stack>
  )
}
