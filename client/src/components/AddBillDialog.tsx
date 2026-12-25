import {
  Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, Radio, RadioGroup, Stack,
  TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { billApi, messApi } from '../api/endpoints'
import { BILL_CATEGORIES, type BillCategory } from '../api/types'
import { useApp } from '../auth/AppContext'
import { billLabel, money, startDate } from '../format'
import { useLoad } from '../useLoad'

/** Record a bill. Equal split by default; "Custom amounts" lets you fix what some members pay. */
export function AddBillDialog({ onClose, onSaved }: { onClose: () => void; onSaved: () => void }) {
  const { messId, year, month } = useApp()
  const { data: members } = useLoad(() => messApi.members(messId!), [messId])
  const [category, setCategory] = useState<BillCategory>('Rent')
  const [customName, setCustomName] = useState('')
  const [amount, setAmount] = useState('')
  const [date, setDate] = useState(startDate(year, month))
  const [note, setNote] = useState('')
  const [split, setSplit] = useState<'equal' | 'custom'>('equal')
  const [custom, setCustom] = useState<Record<string, string>>({})
  const [error, setError] = useState<string | null>(null)

  const total = Number(amount) || 0
  const fixed = Object.entries(custom).filter(([, v]) => v.trim() !== '').map(([memberId, v]) => ({ memberId, amount: Number(v) }))
  const fixedSum = fixed.reduce((sum, f) => sum + f.amount, 0)
  const others = (members?.length ?? 0) - fixed.length
  const eachOther = others > 0 ? (total - fixedSum) / others : 0

  const save = async () => {
    setError(null)
    try {
      await billApi.record(messId!, {
        category,
        amount: total,
        date,
        note: note || null,
        fixedShares: split === 'custom' && fixed.length > 0 ? fixed : null,
        customName: category === 'Custom' ? customName.trim() : null,
      })
      onSaved()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save the bill.')
    }
  }

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Add bill</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Stack direction="row" spacing={2}>
            <TextField select size="small" label="Bill" value={category} onChange={(e) => setCategory(e.target.value as BillCategory)} sx={{ flex: 1 }}>
              {BILL_CATEGORIES.map((c) => (
                <MenuItem key={c} value={c}>
                  {billLabel(c)}
                </MenuItem>
              ))}
            </TextField>
            <TextField size="small" type="number" label="Total amount (৳)" value={amount} onChange={(e) => setAmount(e.target.value)} sx={{ flex: 1 }} />
          </Stack>
          {category === 'Custom' && (
            <TextField
              size="small"
              label="Bill name"
              autoFocus
              value={customName}
              onChange={(e) => setCustomName(e.target.value)}
              placeholder="e.g. Cleaning, Security, Dish TV"
              helperText="Bills with the same name add up together on the boards."
              slotProps={{ htmlInput: { maxLength: 40 } }}
            />
          )}
          <Stack direction="row" spacing={2}>
            <TextField size="small" type="date" label="Date" value={date} onChange={(e) => setDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" fullWidth label="Note" value={note} onChange={(e) => setNote(e.target.value)} placeholder="e.g. December rent" />
          </Stack>
          <RadioGroup row value={split} onChange={(e) => setSplit(e.target.value as 'equal' | 'custom')}>
            <FormControlLabel value="equal" control={<Radio />} label="Split equally" />
            <FormControlLabel value="custom" control={<Radio />} label="Custom amounts" />
          </RadioGroup>
          {split === 'equal' ? (
            <Typography variant="body2" color="text.secondary">
              Everyone living in the mess that month pays the same share
              {members && members.length > 0 && total > 0 && ` (about ${money(total / members.length)} each now)`}.
            </Typography>
          ) : (
            <Stack spacing={1}>
              <Typography variant="body2" color="text.secondary">
                Type an amount for members who pay a fixed share (for example the master bed with attached washroom). Leave
                the others empty: they split the rest equally.
              </Typography>
              {members?.map((m) => (
                <Stack key={m.memberId} direction="row" spacing={2} sx={{ alignItems: 'center' }}>
                  <Typography sx={{ flex: 1 }}>{m.fullName}</Typography>
                  <TextField
                    size="small"
                    type="number"
                    placeholder={custom[m.memberId]?.trim() ? undefined : `equal: ${money(Math.max(eachOther, 0))}`}
                    value={custom[m.memberId] ?? ''}
                    onChange={(e) => setCustom({ ...custom, [m.memberId]: e.target.value })}
                    slotProps={{ htmlInput: { 'aria-label': `Amount for ${m.fullName}`, min: 0 } }}
                    sx={{ width: 170 }}
                  />
                </Stack>
              ))}
              <Alert severity={fixedSum > total ? 'error' : 'info'}>
                Fixed {money(fixedSum)} of {money(total)} · the other {others} {others === 1 ? 'member pays' : 'members pay'}{' '}
                {money(Math.max(eachOther, 0))} each.
              </Alert>
            </Stack>
          )}
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={total <= 0 || (category === 'Custom' && !customName.trim())} onClick={save}>
          Save bill
        </Button>
      </DialogActions>
    </Dialog>
  )
}
