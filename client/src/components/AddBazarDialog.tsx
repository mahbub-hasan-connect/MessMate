import AddIcon from '@mui/icons-material/Add'
import DeleteIcon from '@mui/icons-material/Delete'
import {
  Alert, Autocomplete, Button, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, MenuItem, Stack, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { catalogApi, messApi, type NewBazarLine } from '../api/endpoints'
import { ITEM_CATEGORIES, MEASURE_UNITS, type ItemNameSuggestion } from '../api/types'
import { useApp } from '../auth/AppContext'
import { categoryLabel, money, startDate } from '../format'
import { useLoad } from '../useLoad'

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

/** The bazar memo: date, buyer and one line per item. */
export function AddBazarDialog(props: {
  open: boolean
  /** The manager and co-hosts may record bazar someone else bought. */
  chooseBuyer?: boolean
  onClose: () => void
  onSave: (date: string, note: string, lines: NewBazarLine[], buyerMemberId: string | null) => Promise<void>
}) {
  const { messId, year, month } = useApp()
  const { data: names } = useLoad(() => catalogApi.itemNames(messId!), [messId, props.open])
  const { data: members } = useLoad(
    () => (props.chooseBuyer ? messApi.members(messId!) : Promise.resolve([])),
    [messId, props.chooseBuyer],
  )
  const [buyer, setBuyer] = useState('')
  const known = names ?? []
  const [date, setDate] = useState(startDate(year, month))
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
