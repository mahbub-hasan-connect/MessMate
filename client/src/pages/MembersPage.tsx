import {
  Alert, Button, Card, CardContent, Chip, LinearProgress, Stack, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

export function MembersPage() {
  const { messId } = useApp()
  const { mess, isManager } = useMess()
  const { data: members, error, reload } = useLoad(() => messApi.members(messId!), [messId])
  const { data: applications, reload: reloadApplications } = useLoad(
    () => (isManager ? messApi.applications(messId!) : Promise.resolve([])),
    [messId, isManager],
  )
  const [rent, setRent] = useState<Record<string, string>>({})
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const act = async (action: () => Promise<unknown>, success: string) => {
    setMessage(null)
    try {
      await action()
      setMessage({ type: 'success', text: success })
      await Promise.all([reload(), reloadApplications()])
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Failed.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!members) return <LinearProgress />

  return (
    <Stack spacing={3}>
      <Typography variant="h5" sx={{ fontWeight: 700 }}>
        Members
      </Typography>
      {isManager && mess?.joinCode && (
        <Alert severity="info">
          Join code: <b>{mess.joinCode}</b> — share it with new members so they can ask to join.
        </Alert>
      )}
      {message && <Alert severity={message.type}>{message.text}</Alert>}

      {isManager && applications && applications.length > 0 && (
        <Card variant="outlined">
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
              Join requests
            </Typography>
            <Table size="small">
              <TableBody>
                {applications.map((a) => (
                  <TableRow key={a.memberId}>
                    <TableCell>{a.profile?.fullName ?? '(no profile)'}</TableCell>
                    <TableCell>{a.profile?.phone}</TableCell>
                    <TableCell>{a.profile?.institution}</TableCell>
                    <TableCell>
                      <Chip size="small" label={a.status} />
                    </TableCell>
                    <TableCell align="right">
                      {a.status === 'Pending' && (
                        <Button size="small" onClick={() => act(() => messApi.approve(messId!, a.memberId), 'Approved. Activate when they move in.')}>
                          Approve
                        </Button>
                      )}
                      {a.status === 'Approved' && (
                        <Button size="small" onClick={() => act(() => messApi.activate(messId!, a.memberId), 'Member is now active.')}>
                          Moved in (activate)
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Name</TableCell>
              <TableCell>Role</TableCell>
              <TableCell>Room</TableCell>
              <TableCell>Joined</TableCell>
              {isManager && <TableCell>Monthly rent (৳)</TableCell>}
            </TableRow>
          </TableHead>
          <TableBody>
            {members.map((m) => (
              <TableRow key={m.memberId}>
                <TableCell>{m.fullName}</TableCell>
                <TableCell>{m.role}</TableCell>
                <TableCell>{m.roomNumber ?? '—'}</TableCell>
                <TableCell>{m.joinedAtUtc?.slice(0, 10)}</TableCell>
                {isManager && (
                  <TableCell>
                    <Stack direction="row" spacing={1}>
                      <TextField
                        size="small"
                        type="number"
                        value={rent[m.memberId] ?? ''}
                        placeholder="e.g. 3500"
                        onChange={(e) => setRent({ ...rent, [m.memberId]: e.target.value })}
                        sx={{ width: 120 }}
                      />
                      <Button
                        size="small"
                        disabled={!rent[m.memberId]}
                        onClick={() => act(() => messApi.setRent(messId!, m.memberId, Number(rent[m.memberId])), `Rent saved for ${m.fullName}.`)}
                      >
                        Set
                      </Button>
                    </Stack>
                  </TableCell>
                )}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </Card>
    </Stack>
  )
}
