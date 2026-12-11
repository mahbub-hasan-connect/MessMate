import {
  Alert, Box, Button, Card, CardContent, Checkbox, FormControlLabel, LinearProgress, MenuItem, Stack, Table, TableBody,
  TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { mealApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

export function MealsPage() {
  const { messId, year, month } = useApp()
  const { isManager } = useMess()
  const { data: board, error, reload } = useLoad(() => mealApi.board(messId!, year, month), [messId, year, month])

  const [form, setForm] = useState({ memberId: '', from: todayIso(), to: todayIso(), breakfast: false, lunch: true, dinner: true, guestMeals: 0 })
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const save = async () => {
    setMessage(null)
    try {
      await mealApi.set(messId!, { ...form, memberId: form.memberId || null })
      setMessage({ type: 'success', text: 'Meals saved.' })
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save meals.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!board) return <LinearProgress />

  const days = board.members[0]?.days.length ? Array.from({ length: new Date(year, month, 0).getDate() }, (_, i) => i + 1) : []

  return (
    <Stack spacing={3}>
      <Typography variant="h5" sx={{ fontWeight: 700 }}>
        Meals
      </Typography>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Change meals
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Everyone has 3 meals a day by default. You can change your own meals until the cut-off time the night before.
          </Typography>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: { md: 'center' }, flexWrap: 'wrap' }}>
            {isManager && (
              <TextField select size="small" label="Member" value={form.memberId} onChange={(e) => setForm({ ...form, memberId: e.target.value })} slotProps={{ select: { displayEmpty: true }, inputLabel: { shrink: true } }} sx={{ minWidth: 180 }}>
                <MenuItem value="">Me</MenuItem>
                {board.members.map((m) => (
                  <MenuItem key={m.memberId} value={m.memberId}>
                    {m.fullName}
                  </MenuItem>
                ))}
              </TextField>
            )}
            <TextField size="small" type="date" label="From" value={form.from} onChange={(e) => setForm({ ...form, from: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" type="date" label="To" value={form.to} onChange={(e) => setForm({ ...form, to: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            {(['breakfast', 'lunch', 'dinner'] as const).map((meal) => (
              <FormControlLabel
                key={meal}
                control={<Checkbox checked={form[meal]} onChange={(e) => setForm({ ...form, [meal]: e.target.checked })} />}
                label={meal[0].toUpperCase() + meal.slice(1)}
              />
            ))}
            <TextField size="small" type="number" label="Guest meals" value={form.guestMeals} onChange={(e) => setForm({ ...form, guestMeals: Number(e.target.value) })} sx={{ width: 120 }} />
            <Button variant="contained" onClick={save}>
              Save
            </Button>
          </Stack>
          {message && <Alert severity={message.type} sx={{ mt: 2 }}>{message.text}</Alert>}
        </CardContent>
      </Card>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Meal board · {board.mealsToDate} meals so far ({board.totalMeals} planned for the whole month)
          </Typography>
          <Box sx={{ overflowX: 'auto' }}>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Member</TableCell>
                  {days.map((day) => (
                    <TableCell key={day} align="center" sx={{ px: 0.5 }}>
                      {day}
                    </TableCell>
                  ))}
                  <TableCell align="right">So far</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {board.members.map((member) => {
                  const byDay = new Map(member.days.map((d) => [Number(d.date.slice(8)), d]))
                  return (
                    <TableRow key={member.memberId}>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{member.fullName}</TableCell>
                      {days.map((day) => {
                        const d = byDay.get(day)
                        return (
                          <TableCell
                            key={day}
                            align="center"
                            title={d ? `B${+d.breakfast} L${+d.lunch} D${+d.dinner} Guests ${d.guestMeals}` : 'Not living here'}
                            sx={{ px: 0.5, color: !d ? 'text.disabled' : d.total === 0 ? 'error.main' : undefined }}
                          >
                            {d ? d.total : '·'}
                          </TableCell>
                        )
                      })}
                      <TableCell align="right" sx={{ fontWeight: 600 }}>
                        {member.mealsToDate}
                      </TableCell>
                    </TableRow>
                  )
                })}
              </TableBody>
            </Table>
          </Box>
        </CardContent>
      </Card>
    </Stack>
  )
}
