import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Autocomplete, Button, Card, Chip, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, LinearProgress,
  MenuItem, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { bazarApi, catalogApi, messApi, type NewBazarLine } from '../api/endpoints'
import { ITEM_CATEGORIES, MEASURE_UNITS, type BazarStatus, type ItemNameSuggestion } from '../api/types'
import { approvalsChanged } from '../approvals'
import { useApp } from '../auth/AppContext'
import { categoryLabel, money, todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

const statusColor: Record<BazarStatus, 'success' | 'warning' | 'error'> = { Approved: 'success', Pending: 'warning', Rejected: 'error' }
const emptyLine = (): NewBazarLine => ({ itemId: null, customItemName: '', customCategory: 'Vegetables', quantity: 1, unit: 'Kg', lineTotal: 0 })

/**
 * What a line becomes when its item name is typed or picked. A name that matches a known one
 * (ignoring case and spaces) takes the known spelling, category and unit, so "rice" becomes "Rice";
 * anything else is a new custom name.
 */
function lineForName(line: NewBazarLine, typed: string, known: ItemNameSuggestion[]): Partial<NewBazarLine> {
  const match = known.find((s) => s.name.toLowerCase() === typed.trim().toLowerCase())
  if (!match) return { itemId: null, customItemName: typed }
  const sameItem = line.itemId === match.itemId && line.customItemName === match.name
  return {
    itemId: match.itemId,
    customItemName: match.name,
    customCategory: match.category,
    // Keep a unit the user already chose for this item (e.g. Gram for a Kg item).
    unit: sameItem ? line.unit : match.unit,
  }
}

/**
 * Every bazar of the month. The manager and co-hosts approve or reject (a co-host not their own bazar);
 * the manager and co-hosts can add bazar for anyone.
 */
export function BazarPage() {
  const { messId, year, month } = useApp()
  const { mess, isManager, isCoHost } = useMess()
  const canDecide = isManager || isCoHost
  // A co-host does not approve their own bazar; the manager or another co-host does.
  const mayDecide = (buyerMemberId: string) => isManager || (isCoHost && buyerMemberId !== mess?.myMemberId)
  const { data, error, reload } = useLoad(() => bazarApi.month(messId!, year, month), [messId, year, month])
  const [open, setOpen] = useState(false)
  const [actionError, setActionError] = useState<string | null>(null)

  const act = async (action: () => Promise<unknown>) => {
    setActionError(null)
    try {
      await action()
      approvalsChanged()
      await reload()
    } catch (e) {
      setActionError(e instanceof Error ? e.message : 'Failed.')
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Stack direction="row" sx={{ alignItems: 'center', gap: 2 }}>
        <Typography color="text.secondary" sx={{ flexGrow: 1 }}>
          Approved {money(data.approvedTotal)} · Pending {money(data.pendingTotal)}. Only approved bazar counts in the meal rate.
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setOpen(true)}>
          Add bazar
        </Button>
      </Stack>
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
              {canDecide && <TableCell />}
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
                {canDecide && (
                  <TableCell>
                    {entry.status === 'Pending' && !mayDecide(entry.buyerMemberId) && (
                      <Typography variant="caption" color="text.secondary">
                        Your own bazar
                      </Typography>
                    )}
                    {entry.status === 'Pending' && mayDecide(entry.buyerMemberId) && (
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
            {data.entries.length > 0 && (
              <TableRow sx={{ '& td': { fontWeight: 700, borderTop: 2, borderTopColor: 'divider', bgcolor: 'action.hover' } }}>
                <TableCell colSpan={3}>Total bazar (approved)</TableCell>
                <TableCell align="right">{money(data.approvedTotal)}</TableCell>
                <TableCell colSpan={canDecide ? 2 : 1} sx={{ color: 'text.secondary' }}>
                  {data.pendingTotal > 0 ? `+ ${money(data.pendingTotal)} pending` : ''}
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </Card>

      <AddBazarDialog
        open={open}
        chooseBuyer={isManager || isCoHost}
        onClose={() => setOpen(false)}
        onSave={async (date, note, lines, buyer) => {
          await bazarApi.create(messId!, date, note, lines, buyer)
          setOpen(false)
          await reload()
        }}
      />
    </Stack>
  )
}

export function AddBazarDialog(props: {
  open: boolean
  /** The manager and co-hosts may record bazar someone else bought. */
  chooseBuyer?: boolean
  onClose: () => void
  onSave: (date: string, note: string, lines: NewBazarLine[], buyerMemberId: string | null) => Promise<void>
}) {
  const { messId } = useApp()
  const { data: names } = useLoad(() => catalogApi.itemNames(messId!), [messId, props.open])
  const { data: members } = useLoad(
    () => (props.chooseBuyer ? messApi.members(messId!) : Promise.resolve([])),
    [messId, props.chooseBuyer],
  )
  const [buyer, setBuyer] = useState('')
  const known = names ?? []
  const [date, setDate] = useState(todayIso())
  const [note, setNote] = useState('')
  const [lines, setLines] = useState<NewBazarLine[]>([emptyLine()])
  const [error, setError] = useState<string | null>(null)

  const update = (index: number, change: Partial<NewBazarLine>) =>
    setLines(lines.map((line, i) => (i === index ? { ...line, ...change } : line)))

  const save = async () => {
    setError(null)
    try {
      await props.onSave(date, note, lines, buyer || null)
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
            {props.chooseBuyer && (
              <TextField
                select
                size="small"
                label="Bought by"
                value={buyer}
                onChange={(e) => setBuyer(e.target.value)}
                slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }}
                sx={{ minWidth: 170 }}
              >
                <MenuItem value="">Me</MenuItem>
                {(members ?? []).map((m) => (
                  <MenuItem key={m.memberId} value={m.memberId}>
                    {m.fullName}
                  </MenuItem>
                ))}
              </TextField>
            )}
            <TextField size="small" fullWidth label="Note" value={note} onChange={(e) => setNote(e.target.value)} />
          </Stack>
          {lines.map((line, i) => (
            <Stack key={i} direction="row" spacing={1} sx={{ alignItems: 'center' }}>
              <Autocomplete
                freeSolo
                size="small"
                options={known}
                getOptionLabel={(o) => (typeof o === 'string' ? o : o.name)}
                filterOptions={(options, state) => {
                  const q = state.inputValue.trim().toLowerCase()
                  if (!q) return options
                  // Names that start with what was typed first, then names that contain it.
                  return [
                    ...options.filter((o) => o.name.toLowerCase().startsWith(q)),
                    ...options.filter((o) => !o.name.toLowerCase().startsWith(q) && o.name.toLowerCase().includes(q)),
                  ]
                }}
                inputValue={line.customItemName}
                onInputChange={(_, value, reason) => {
                  if (reason !== 'reset') update(i, lineForName(line, value, known))
                }}
                onChange={(_, value) => {
                  if (value) update(i, lineForName(line, typeof value === 'string' ? value : value.name, known))
                }}
                renderOption={(optionProps, o) => (
                  <li {...optionProps} key={o.name}>
                    {o.name}
                    <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
                      {categoryLabel(o.category)}
                    </Typography>
                  </li>
                )}
                renderInput={(params) => <TextField {...params} label="Item" />}
                sx={{ flex: 2 }}
              />
              <TextField select size="small" label="Category" disabled={line.itemId !== null} value={line.customCategory} onChange={(e) => update(i, { customCategory: e.target.value as NewBazarLine['customCategory'] })} sx={{ flex: 1.5 }}>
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
