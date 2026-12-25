import AddIcon from '@mui/icons-material/Add'
import CalendarIcon from '@mui/icons-material/CalendarMonthOutlined'
import InfoIcon from '@mui/icons-material/Info'
import RemoveIcon from '@mui/icons-material/Remove'
import { Box, Button, ButtonBase, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, Stack, Tab, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, TextField, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useState } from 'react'
import { mealApi } from '../api/endpoints'
import type { DayMeals } from '../api/types'
import { useApp } from '../auth/AppContext'
import { localDate, longDay, mealCount, todayIso } from '../format'
import { MealsPage } from '../pages/MealsPage'
import { useNavigation } from '../shell/navigation'
import { gridTable, PageHead, Panel, SideCard, withSide } from '../shell/ui'
import { useMess } from '../useMess'
import { useMember } from './data'

const WEEKDAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat']
const MOST_MEALS = 10
const FIRST_DAYS = 7

/** A day can be changed until the cut-off time the evening before (the server checks this again). */
function canStillChange(date: string, cutoff: string) {
  const deadline = new Date(`${date}T${cutoff}`)
  deadline.setDate(deadline.getDate() - 1)
  return new Date() < deadline
}

/** The member's meals on a calendar; a co-host also enters everyone's meals here. */
export function MyMealsPage() {
  const { isCoHost } = useMess()
  const { place } = useNavigation()
  const { year, month } = useApp()
  const [tab, setTab] = useState(place.tab ?? 'mine')
  return (
    <>
      <PageHead title="My Meals" subtitle="Your daily meal count" />
      {isCoHost && (
        <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2.5, borderBottom: 1, borderColor: 'divider' }}>
          <Tab value="mine" label="My meals" />
          <Tab value="everyone" label="Everyone’s meals (co-host)" />
        </Tabs>
      )}
      {tab === 'everyone' && isCoHost ? <MealsPage key={`${year}-${month}`} /> : <Mine />}
    </>
  )
}

function Mine() {
  const { messId, year, month } = useApp()
  const { data, act } = useMember()
  const { mess, isCoHost } = useMess()
  const [view, setView] = useState<'list' | 'calendar'>('list')
  const [planning, setPlanning] = useState(false)
  const [picked, setPicked] = useState<DayMeals | null>(null)
  const [form, setForm] = useState(() => {
    // The first day that can still be changed: tomorrow, or the day after once the cut-off time has passed.
    const first = new Date()
    first.setDate(first.getDate() + 1)
    if (mess && !canStillChange(localDate(first.toISOString()), mess.mealCutoffTime)) first.setDate(first.getDate() + 1)
    const day = localDate(first.toISOString())
    return { from: day, to: day, count: '0' }
  })

  if (!mess) return null
  const me = data.board.members.find((m) => m.memberId === mess.myMemberId)
  const today = todayIso()
  const cutoff = mess.mealCutoffTime
  const open = data.board.status === 'Open'
  const eaten = (me?.days ?? []).filter((d) => d.date <= today)
  const count = Number(form.count)
  const countOk = form.count.trim() !== '' && count >= 0 && count <= MOST_MEALS && Number.isInteger(count * 2)

  const save = (from: string, to: string, meals: number) =>
    act(() => mealApi.set(messId!, { memberId: null, from, to, count: meals }), from === to ? `${mealCount(meals)} saved for ${from}.` : `${mealCount(meals)} a day saved, ${from} to ${to}.`)

  return (
    <>
      <Box sx={withSide}>
        <Panel
          title={view === 'list' ? 'Daily Meals' : 'Meal Calendar'}
          action={
            <ToggleButtonGroup exclusive size="small" value={view} onChange={(_, v) => v && setView(v)} aria-label="How to show the meals">
              <ToggleButton value="list">List</ToggleButton>
              <ToggleButton value="calendar">Calendar</ToggleButton>
            </ToggleButtonGroup>
          }
        >
          {!me ? (
            <Typography color="text.secondary" sx={{ py: 5, textAlign: 'center' }}>You did not live in the mess this month.</Typography>
          ) : view === 'list' ? (
            <MealList days={eaten} />
          ) : (
            <>
              <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(7, minmax(0,1fr))', gap: { xs: 0.5, sm: 1 } }}>
                {WEEKDAYS.map((d) => (
                  <Typography key={d} variant="caption" color="text.secondary" sx={{ textAlign: 'center', fontWeight: 700 }}>{d}</Typography>
                ))}
                {Array.from({ length: new Date(year, month, 0).getDate() }, (_, i) => {
                  const date = `${year}-${String(month).padStart(2, '0')}-${String(i + 1).padStart(2, '0')}`
                  const day = me.days.find((d) => d.date === date)
                  const editable = day !== undefined && open && (isCoHost || canStillChange(date, cutoff))
                  const future = date > today
                  return (
                    <ButtonBase
                      key={date}
                      disabled={!editable}
                      onClick={() => day && setPicked(day)}
                      aria-label={`${date}: ${!day ? 'not living here' : mealCount(day.count)}${editable ? ', change' : ''}`}
                      sx={{
                        gridColumnStart: i === 0 ? new Date(year, month - 1, 1).getDay() + 1 : undefined,
                        flexDirection: 'column',
                        py: { xs: 0.75, sm: 1.25 },
                        borderRadius: '10px',
                        border: date === today ? 2 : 1,
                        borderStyle: editable ? 'dashed' : 'solid',
                        borderColor: date === today || editable ? 'primary.main' : 'divider',
                        bgcolor: (t) => (day && !future && day.count > 0 ? alpha(t.palette.primary.main, 0.07 + Math.min(day.count, 4) * 0.05) : 'transparent'),
                        transition: 'transform .15s',
                        '&:hover': { transform: 'translateY(-2px)' },
                      }}
                    >
                      <Typography variant="caption" color="text.secondary">{i + 1}</Typography>
                      <Typography sx={{ fontWeight: day?.isCustom ? 800 : 400, fontSize: { xs: 15, sm: 19 }, lineHeight: 1.2, color: !day || (future && !day.isCustom) ? 'text.secondary' : 'text.primary' }}>
                        {!day ? '·' : future && !day.isCustom && day.count === 0 ? '–' : day.count}
                      </Typography>
                    </ButtonBase>
                  )
                })}
              </Box>
              <Typography variant="caption" color="text.secondary" component="div" sx={{ mt: 1.5 }}>
                Click a dashed day to change it. Bold = entered, light = the mess’s auto count. Days after today are plans and not counted yet.
              </Typography>
            </>
          )}
        </Panel>
        <SideCard tone="blue" icon={<CalendarIcon />} title="Future Dates">
          <Typography sx={{ mb: 2 }}>{open ? 'Meal count will be updated soon. Going away? Set it now.' : 'This month is closed.'}</Typography>
          {open && <Button variant="contained" onClick={() => setPlanning(true)}>Plan My Meals</Button>}
        </SideCard>
      </Box>
      <Dialog open={planning} onClose={() => setPlanning(false)} maxWidth="xs" fullWidth>
        <DialogTitle sx={{ fontWeight: 700 }}>Plan My Meals</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 0.5 }}>
            <Typography variant="body2" color="text.secondary">For example 0 meals while you are away. {isCoHost ? 'As a co-host you can change any day of an open month.' : `A day can be changed until ${cutoff.slice(0, 5)} the night before.`}</Typography>
            <TextField size="small" type="date" label="From" value={form.from} onChange={(e) => setForm({ ...form, from: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" type="date" label="To" value={form.to} onChange={(e) => setForm({ ...form, to: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size="small" type="number" label="Meals per day" value={form.count} onChange={(e) => setForm({ ...form, count: e.target.value })} error={!countOk} helperText={countOk ? 'Half meals like 1.5 are fine.' : 'Type 0 to 10, in steps of 0.5.'} slotProps={{ htmlInput: { min: 0, max: MOST_MEALS, step: 0.5 } }} />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPlanning(false)}>Cancel</Button>
          <Button
            variant="contained"
            disabled={!countOk || !form.from || !form.to}
            onClick={async () => {
              if (await save(form.from, form.to, count)) setPlanning(false)
            }}
          >
            Save
          </Button>
        </DialogActions>
      </Dialog>
      {picked && (
        <DayDialog
          day={picked}
          onClose={() => setPicked(null)}
          onSave={(meals) => {
            setPicked(null)
            void save(picked.date, picked.date, meals)
          }}
        />
      )}
    </>
  )
}

/** The days so far, newest first. */
function MealList({ days }: { days: DayMeals[] }) {
  const [all, setAll] = useState(false)
  const newest = [...days].reverse()
  const hasHalf = days.some((d) => !Number.isInteger(d.count))
  return (
    <>
      <TableContainer sx={gridTable}>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Date</TableCell>
              <TableCell>Meal Count</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {newest.length === 0 && (
              <TableRow>
                <TableCell colSpan={2} sx={{ textAlign: 'center', color: 'text.secondary', py: 4 }}>No meals counted yet.</TableCell>
              </TableRow>
            )}
            {(all ? newest : newest.slice(0, FIRST_DAYS)).map((d) => (
              <TableRow key={d.date} hover>
                <TableCell>{longDay(d.date)}</TableCell>
                <TableCell>{d.count}{!Number.isInteger(d.count) && ' (Half)'}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      <Stack direction="row" sx={{ alignItems: 'center', gap: 1, mt: 1.25, px: 0.5, flexWrap: 'wrap' }}>
        {hasHalf && (
          <>
            <InfoIcon color="primary" fontSize="small" />
            <Typography variant="body2">1.5 means a half meal is in it (e.g. dinner only).</Typography>
          </>
        )}
        <Box sx={{ flexGrow: 1 }} />
        {newest.length > FIRST_DAYS && <Button size="small" onClick={() => setAll(!all)}>{all ? 'Show less' : `Show all ${newest.length} days`}</Button>}
      </Stack>
    </>
  )
}

/** Minus, the count, plus: in half-meal steps. */
function DayDialog({ day, onClose, onSave }: { day: DayMeals; onClose: () => void; onSave: (count: number) => void }) {
  const [count, setCount] = useState(day.count)
  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 700 }}>{new Date(`${day.date}T00:00:00`).toLocaleDateString('en-GB', { weekday: 'long', day: 'numeric', month: 'long' })}</DialogTitle>
      <DialogContent>
        <Stack direction="row" sx={{ alignItems: 'center', justifyContent: 'center', gap: 3, py: 1 }}>
          <IconButton aria-label="Fewer meals" disabled={count <= 0} onClick={() => setCount(count - 0.5)} sx={{ border: 1, borderColor: 'divider' }}><RemoveIcon /></IconButton>
          <Box sx={{ textAlign: 'center', minWidth: 80 }}>
            <Typography sx={{ fontSize: 40, fontWeight: 800, lineHeight: 1.1 }} aria-live="polite">{count}</Typography>
            <Typography variant="caption" color="text.secondary">meals</Typography>
          </Box>
          <IconButton aria-label="More meals" disabled={count >= MOST_MEALS} onClick={() => setCount(count + 0.5)} sx={{ border: 1, borderColor: 'divider' }}><AddIcon /></IconButton>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={() => onSave(count)}>Save</Button>
      </DialogActions>
    </Dialog>
  )
}
