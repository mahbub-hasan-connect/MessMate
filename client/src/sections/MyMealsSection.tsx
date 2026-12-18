import { Alert, Box, Button, Card, CardContent, LinearProgress, Stack, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { mealApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/** My meals by date this month, and a quick way to change my own meals (before the cut-off). */
export function MyMealsSection() {
  const { messId, year, month } = useApp()
  const { mess } = useMess()
  const { data: board, error, reload } = useLoad(() => mealApi.board(messId!, year, month), [messId, year, month])
  const [form, setForm] = useState({ from: todayIso(), to: todayIso(), count: 2 })
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!board || !mess) return <LinearProgress />

  const me = board.members.find((m) => m.memberId === mess.myMemberId)
  const today = todayIso()

  const save = async () => {
    setMessage(null)
    try {
      await mealApi.set(messId!, { memberId: null, ...form })
      setMessage({ type: 'success', text: 'Your meals are saved.' })
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save your meals.' })
    }
  }

  return (
    <Stack spacing={2}>
      <Typography color="text.secondary">
        {me ? (
          <>
            <b>{me.mealsToDate}</b> meals this month up to today.
          </>
        ) : (
          'You did not live in the mess this month.'
        )}
      </Typography>

      {me && (
        <Box sx={{ display: 'grid', gap: 1, gridTemplateColumns: 'repeat(auto-fill, minmax(92px, 1fr))' }}>
          {me.days.map((d) => (
            <Card
              key={d.date}
              variant="outlined"
              sx={{
                textAlign: 'center',
                borderColor: d.date === today ? 'primary.main' : undefined,
                bgcolor: d.date > today ? 'grey.50' : undefined,
              }}
            >
              <CardContent sx={{ p: 1, '&:last-child': { pb: 1 } }}>
                <Typography variant="caption" color="text.secondary">
                  {new Date(`${d.date}T00:00`).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', weekday: 'short' })}
                </Typography>
                <Typography variant="h6" sx={{ fontWeight: d.isCustom && d.date <= today ? 700 : 400, color: d.isCustom && d.date <= today ? undefined : 'text.secondary' }}>
                  {d.date > today ? '–' : d.count}
                </Typography>
              </CardContent>
            </Card>
          ))}
        </Box>
      )}
      <Typography variant="caption" color="text.secondary">
        Bold = entered count, grey = the mess's auto count. Half meals like 1.5 are fine. Days after today are not counted yet (–).
      </Typography>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Change my meals
          </Typography>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: { md: 'center' } }}>
            <TextField size="small" type="date" label="From" value={form.from} onChange={(e) => setForm({ ...form, from: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" type="date" label="To" value={form.to} onChange={(e) => setForm({ ...form, to: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField
              size="small"
              type="number"
              label="Meals per day"
              value={form.count}
              onChange={(e) => setForm({ ...form, count: Number(e.target.value) })}
              slotProps={{ htmlInput: { min: 0, max: 10, step: 0.5 } }}
              sx={{ width: 130 }}
            />
            <Button variant="contained" onClick={save}>
              Save
            </Button>
          </Stack>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
            You can change a day until {mess.mealCutoffTime.slice(0, 5)} the night before. For example, 0 meals while you are away.
          </Typography>
          {message && <Alert severity={message.type} sx={{ mt: 2 }}>{message.text}</Alert>}
        </CardContent>
      </Card>
    </Stack>
  )
}
