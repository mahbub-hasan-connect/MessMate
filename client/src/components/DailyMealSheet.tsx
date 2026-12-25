import {
  Alert, Button, Card, CardContent, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField,
  Typography,
} from '@mui/material'
import { useState } from 'react'
import { mealApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { startDate } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/**
 * The daily entry sheet: pick a date and type every member's meal count by name, then save all.
 * The manager and co-hosts can edit every row; a normal member sees everyone but can only edit their own row.
 */
export function DailyMealSheet({ onSaved }: { onSaved: () => Promise<void> }) {
  const { year, month } = useApp()
  const [date, setDate] = useState(startDate(year, month))

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack direction="row" spacing={2} sx={{ alignItems: 'center', mb: 2 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, flexGrow: 1 }}>
            Daily entry
          </Typography>
          <TextField size="small" type="date" label="Date" value={date} onChange={(e) => e.target.value && setDate(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
        </Stack>
        {/* key: a new date starts with fresh inputs. */}
        <SheetForDate key={date} date={date} onSaved={onSaved} />
      </CardContent>
    </Card>
  )
}

function SheetForDate({ date, onSaved }: { date: string; onSaved: () => Promise<void> }) {
  const { messId } = useApp()
  const { mess, isManager, isCoHost } = useMess()
  const [y, m] = date.split('-').map(Number)
  const { data: board, error, reload } = useLoad(() => mealApi.board(messId!, y, m), [messId, y, m])
  const [drafts, setDrafts] = useState<Record<string, number>>({})
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!board || !mess) return <LinearProgress />

  // Members living in the mess on this date, with that day's current count.
  const rows = board.members
    .map((member) => ({ member, day: member.days.find((d) => d.date === date) }))
    .filter((r) => r.day !== undefined)
    .map((r) => ({ ...r, day: r.day! }))

  const canEdit = (memberId: string) => isManager || isCoHost || memberId === mess.myMemberId
  const changed = rows.filter((r) => canEdit(r.member.memberId) && drafts[r.member.memberId] !== undefined && drafts[r.member.memberId] !== r.day.count)

  const saveAll = async () => {
    setMessage(null)
    try {
      await mealApi.setDay(messId!, date, changed.map((r) => ({ memberId: r.member.memberId, count: drafts[r.member.memberId] })))
      setDrafts({})
      setMessage({ type: 'success', text: `Saved meals for ${changed.length} ${changed.length === 1 ? 'member' : 'members'}.` })
      await Promise.all([reload(), onSaved()])
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save meals.' })
    }
  }

  if (rows.length === 0) {
    return <Typography color="text.secondary">Nobody lived in the mess on this date.</Typography>
  }

  return (
    <>
      <Table size="small">
        <TableHead>
          <TableRow>
            <TableCell>Member</TableCell>
            <TableCell sx={{ width: 140 }}>Meals</TableCell>
            <TableCell>Now</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map(({ member, day }) => (
            <TableRow key={member.memberId}>
              <TableCell sx={{ fontWeight: member.memberId === mess.myMemberId ? 700 : undefined }}>{member.fullName}</TableCell>
              <TableCell>
                {canEdit(member.memberId) ? (
                  <TextField
                    size="small"
                    type="number"
                    value={drafts[member.memberId] ?? day.count}
                    onChange={(e) => setDrafts({ ...drafts, [member.memberId]: Number(e.target.value) })}
                    slotProps={{ htmlInput: { min: 0, max: 10, step: 0.5, 'aria-label': `Meals for ${member.fullName}` } }}
                    sx={{ width: 100 }}
                  />
                ) : (
                  day.count
                )}
              </TableCell>
              <TableCell sx={{ color: 'text.secondary' }}>
                {day.count} {day.isCustom ? '(entered)' : '(auto)'}
              </TableCell>
            </TableRow>
          ))}
          {/* The day's total, with what is being typed. */}
          <TableRow sx={{ '& td': { fontWeight: 700, borderTop: 2, borderColor: 'divider' } }}>
            <TableCell>Total</TableCell>
            <TableCell sx={{ pl: 3 }}>{rows.reduce((sum, r) => sum + (drafts[r.member.memberId] ?? r.day.count), 0)}</TableCell>
            <TableCell sx={{ color: 'text.secondary' }}>{rows.reduce((sum, r) => sum + r.day.count, 0)} saved</TableCell>
          </TableRow>
        </TableBody>
      </Table>
      <Stack direction="row" spacing={2} sx={{ mt: 2, alignItems: 'center' }}>
        <Button variant="contained" disabled={changed.length === 0} onClick={saveAll}>
          Save all
        </Button>
        {!isManager && !isCoHost && (
          <Typography variant="body2" color="text.secondary">
            You can change your own meals until the cut-off time the night before.
          </Typography>
        )}
      </Stack>
      {message && <Alert severity={message.type} sx={{ mt: 2 }}>{message.text}</Alert>}
    </>
  )
}
