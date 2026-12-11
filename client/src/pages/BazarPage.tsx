import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Button, Card, Chip, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, LinearProgress,
  MenuItem, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { bazarApi, type NewBazarLine } from '../api/endpoints'
import { ITEM_CATEGORIES, MEASURE_UNITS, type BazarStatus } from '../api/types'
import { useApp } from '../auth/AppContext'
import { categoryLabel, money, todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

const statusColor: Record<BazarStatus, 'success' | 'warning' | 'error'> = { Approved: 'success', Pending: 'warning', Rejected: 'error' }
const emptyLine = (): NewBazarLine => ({ customItemName: '', customCategory: 'Vegetables', quantity: 1, unit: 'Kg', lineTotal: 0 })

export function BazarPage() {
  const { messId, year, month } = useApp()
  const { isManager } = useMess()
  const { data, error, reload } = useLoad(() => bazarApi.month(messId!, year, month), [messId, year, month])
  const [open, setOpen] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)

  const act = async (action: () => Promise<unknown>) => {
    setActionError(null)
    try {
      await action()
      await reload()
    } catch (e) {
      setActionError(e instanceof Error ? e.message : 'Failed.')
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ alignItems: 'center' }}>
        <Typography variant="h5" sx={{ fontWeight: 700, flexGrow: 1 }}>
          Bazar
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setOpen(true)}>
          Add bazar
        </Button>
      </Stack>
      <Typography color="text.secondary">
        Approved {money(data.approvedTotal)} · Pending {money(data.pendingTotal)}. Only approved bazar counts in the meal rate.
      </Typography>
      {actionError && <Alert severity="error">{actionError}</Alert>}

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>Buyer</TableCell>
              <TableCell>Items</TableCell>
              <TableCell align="right">Total</TableCell>
              <TableCell>Status</TableCell>
              {isManager && <TableCell />}
            </TableRow>
          </TableHead>
          <TableBody>
            {data.entries.length === 0 && (
              <TableRow>
                <TableCell colSpan={6} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>
                  No bazar this month.
                </TableCell>
              </TableRow>
            )}
            {data.entries.map((entry) => (
              <TableRow key={entry.entryId}>
                <TableCell>{entry.date}</TableCell>
                <TableCell>{entry.buyerName}</TableCell>
                <TableCell>{entry.lines.map((l) => `${l.itemName} (${l.quantity} ${l.unit})`).join(', ')}</TableCell>
                <TableCell align="right">{money(entry.total)}</TableCell>
                <TableCell>
                  <Chip size="small" label={entry.status} color={statusColor[entry.status]} title={entry.decisionNote ?? undefined} />
                </TableCell>
                {isManager && (
                  <TableCell>
                    {entry.status === 'Pending' && (
                      <Stack direction="row" spacing={1}>
                        <Button size="small" onClick={() => act(() => bazarApi.approve(messId!, entry.entryId))}>
                          Approve
                        </Button>
                        <Button
                          size="small"
                          color="error"
                          onClick={() => {
                            const reason = window.prompt('Why are you rejecting this bazar?')
                            if (reason) void act(() => bazarApi.reject(messId!, entry.entryId, reason))
                          }}
                        >
                          Reject
                        </Button>
                      </Stack>
                    )}
                  </TableCell>
                )}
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

function AddBazarDialog(props: {
  open: boolean
  onClose: () => void
  onSave: (date: string, note: string, lines: NewBazarLine[]) => Promise<void>
}) {
  const [date, setDate] = useState(todayIso())
  const [note, setNote] = useState('')
  const [lines, setLines] = useState<NewBazarLine[]>([emptyLine()])
  const [error, setError] = useState<string | null>(null)

  const update = (index: number, change: Partial<NewBazarLine>) =>
    setLines(lines.map((line, i) => (i === index ? { ...line, ...change } : line)))

  const save = async () => {
    setError(null)
    try {
      await props.onSave(date, note, lines)
      setLines([emptyLine()])
      setNote('')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save.')
    }
  }

  return (
    <Dialog open={props.open} onClose={props.onClose} maxWidth="md" fullWidth>
      <DialogTitle>Add bazar (memo)</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Stack direction="row" spacing={2}>
            <TextField size="small" type="date" label="Date" value={date} onChange={(e) => setDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" fullWidth label="Note" value={note} onChange={(e) => setNote(e.target.value)} />
          </Stack>
          {lines.map((line, i) => (
            <Stack key={i} direction="row" spacing={1} sx={{ alignItems: 'center' }}>
              <TextField size="small" label="Item" value={line.customItemName} onChange={(e) => update(i, { customItemName: e.target.value })} sx={{ flex: 2 }} />
              <TextField select size="small" label="Category" value={line.customCategory} onChange={(e) => update(i, { customCategory: e.target.value as NewBazarLine['customCategory'] })} sx={{ flex: 1.5 }}>
                {ITEM_CATEGORIES.map((c) => (
                  <MenuItem key={c} value={c}>
                    {categoryLabel(c)}
                  </MenuItem>
                ))}
              </TextField>
              <TextField size="small" type="number" label="Qty" value={line.quantity} onChange={(e) => update(i, { quantity: Number(e.target.value) })} sx={{ flex: 0.8 }} />
              <TextField select size="small" label="Unit" value={line.unit} onChange={(e) => update(i, { unit: e.target.value as NewBazarLine['unit'] })} sx={{ flex: 1 }}>
                {MEASURE_UNITS.map((u) => (
                  <MenuItem key={u} value={u}>
                    {u}
                  </MenuItem>
                ))}
              </TextField>
              <TextField size="small" type="number" label="Price (৳)" value={line.lineTotal} onChange={(e) => update(i, { lineTotal: Number(e.target.value) })} sx={{ flex: 1 }} />
              <IconButton aria-label="Remove line" disabled={lines.length === 1} onClick={() => setLines(lines.filter((_, j) => j !== i))}>
                <DeleteIcon />
              </IconButton>
            </Stack>
          ))}
          <Button startIcon={<AddIcon />} onClick={() => setLines([...lines, emptyLine()])} sx={{ alignSelf: 'flex-start' }}>
            Add line
          </Button>
          <Typography sx={{ fontWeight: 600 }}>Total: {money(lines.reduce((sum, l) => sum + (l.lineTotal || 0), 0))}</Typography>
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={props.onClose}>Cancel</Button>
        <Button variant="contained" onClick={save}>
          Save
        </Button>
      </DialogActions>
    </Dialog>
  )
}
