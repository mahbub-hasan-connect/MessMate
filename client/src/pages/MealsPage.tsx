import {
  Alert, Box, Button, Card, CardContent, LinearProgress, MenuItem, Stack, Table, TableBody,
  TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { mealApi, messApi } from '../api/endpoints'
import { approvalsChanged } from '../approvals'
import { useApp } from '../auth/AppContext'
import { DailyMealSheet } from '../components/DailyMealSheet'
import { startDate, todayIso } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

type Message = { type: 'success' | 'error'; text: string } | null

/** Meal entry for the whole mess: the manager and co-hosts edit everyone, the manager also sets the auto count. */
export function MealsPage() {
  const { messId, year, month } = useApp()
  const { mess, isManager, isCoHost, reload: reloadMess } = useMess()
  const { data: board, error, reload } = useLoad(() => mealApi.board(messId!, year, month), [messId, year, month])

  const [form, setForm] = useState({ memberId: '', from: startDate(year, month), to: startDate(year, month), count: 2 })
  const [message, setMessage] = useState<Message>(null)
  // What the Manager typed; null = show the saved setting.
  const [autoDraft, setAutoDraft] = useState<number | null>(null)
  const autoMeals = autoDraft ?? mess?.autoMealsPerDay ?? 0
  const [autoMessage, setAutoMessage] = useState<Message>(null)

  const save = async () => {
    setMessage(null)
    try {
      await mealApi.set(messId!, { ...form, memberId: form.memberId || null })
      setMessage({ type: 'success', text: 'Meals saved.' })
      approvalsChanged()
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save meals.' })
    }
  }

  const saveAutoMeals = async () => {
    if (!mess) return
    setAutoMessage(null)
    try {
      await messApi.updateSettings(messId!, {
        mealCutoffTime: mess.mealCutoffTime,
        rentNoticeDay: mess.rentNoticeDay,
        lowBalanceThreshold: mess.lowBalanceThreshold,
        autoMealsPerDay: autoMeals,
      })
      setAutoMessage({ type: 'success', text: autoMeals === 0 ? 'Auto count is off.' : `Auto count set to ${autoMeals}.` })
      await Promise.all([reloadMess(), reload()])
      setAutoDraft(null)
    } catch (e) {
      setAutoMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save the auto count.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!board) return <LinearProgress />

  const days = board.members[0]?.days.length ? Array.from({ length: new Date(year, month, 0).getDate() }, (_, i) => i + 1) : []

  // Only days up to today count: later days of the current month have not been eaten yet.
  const today = todayIso()
  const shownMonth = `${year}-${String(month).padStart(2, '0')}`
  const isCurrentMonth = today.slice(0, 7) === shownMonth
  const lastCountedDay = shownMonth > today.slice(0, 7) ? 0 : isCurrentMonth ? Number(today.slice(8)) : 31

  // Meals of the whole mess on each day of the month (entered and auto counts).
  const dayTotals = new Map<number, number>()
  for (const member of board.members) {
    for (const d of member.days) {
      const day = Number(d.date.slice(8))
      dayTotals.set(day, (dayTotals.get(day) ?? 0) + d.count)
    }
  }

  return (
    <Stack spacing={3}>
      <DailyMealSheet
        onSaved={async () => {
          approvalsChanged()
          await reload()
        }}
      />

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Set a range of days for one member
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            For example 0 meals while someone is away for a week. An entered count always wins over the auto count.
          </Typography>
          <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} sx={{ alignItems: { md: 'center' }, flexWrap: 'wrap' }}>
            {(isManager || isCoHost) && (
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
          {message && <Alert severity={message.type} sx={{ mt: 2 }}>{message.text}</Alert>}

          {isManager && mess && (
            <Box sx={{ mt: 3 }}>
              <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                Optional auto count: meals charged on days nobody entered a count for (0 = off).
              </Typography>
              <Stack direction="row" spacing={2} sx={{ alignItems: 'center' }}>
                <TextField
                  size="small"
                  type="number"
                  label="Auto meals per day"
                  value={autoMeals}
                  onChange={(e) => setAutoDraft(Number(e.target.value))}
                  slotProps={{ htmlInput: { min: 0, max: 10 } }}
                  sx={{ width: 160 }}
                />
                <Button variant="outlined" onClick={saveAutoMeals}>
                  Save auto count
                </Button>
              </Stack>
              {autoMessage && <Alert severity={autoMessage.type} sx={{ mt: 2 }}>{autoMessage.text}</Alert>}
            </Box>
          )}
        </CardContent>
      </Card>

      <Card variant="outlined">
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
            Meal board · {board.mealsToDate} meals up to today
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
            Bold = entered count, grey = auto count. Half meals like 1.5 are fine. Days after today are not counted yet (–).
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
                  <TableCell align="right">Total</TableCell>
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
                        const future = day > lastCountedDay
                        return (
                          <TableCell
                            key={day}
                            align="center"
                            title={!d ? 'Not living here' : future ? 'Not counted yet' : d.isCustom ? 'Entered count' : 'Auto count'}
                            sx={{
                              px: 0.5,
                              color: !d || future || !d.isCustom ? 'text.disabled' : undefined,
                              fontWeight: d?.isCustom && !future ? 700 : undefined,
                              bgcolor: day === lastCountedDay && isCurrentMonth ? 'action.selected' : undefined,
                            }}
                          >
                            {!d ? '·' : future ? '–' : d.count}
                          </TableCell>
                        )
                      })}
                      <TableCell align="right" sx={{ fontWeight: 600 }}>
                        {member.mealsToDate}
                      </TableCell>
                    </TableRow>
                  )
                })}
                {/* Grand total: how many meals the whole mess had each day. */}
                <TableRow sx={{ bgcolor: 'action.hover', '& td': { fontWeight: 700, borderTop: 2, borderColor: 'divider' } }}>
                  <TableCell>Total</TableCell>
                  {days.map((day) => (
                    <TableCell key={day} align="center" sx={{ px: 0.5 }}>
                      {day > lastCountedDay ? '–' : (dayTotals.get(day) ?? 0)}
                    </TableCell>
                  ))}
                  <TableCell align="right">{board.mealsToDate}</TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </Box>
        </CardContent>
      </Card>
    </Stack>
  )
}
