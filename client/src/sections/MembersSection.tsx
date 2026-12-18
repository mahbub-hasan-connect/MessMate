import {
  Alert, Box, Button, Card, CardContent, Chip, Dialog, DialogActions, DialogContent, DialogTitle, Divider, Grid, LinearProgress,
  Stack, Switch, Table, TableBody, TableCell, TableHead, TableRow, Typography,
} from '@mui/material'
import { useState } from 'react'
import { filesApi, messApi, profileApi } from '../api/endpoints'
import type { Member } from '../api/types'
import { approvalsChanged } from '../approvals'
import { DocumentsCard } from '../components/DocumentsCard'
import { MessCodeCard } from '../components/MessCodeCard'
import { PhotoAvatar } from '../components/PhotoAvatar'
import { useApp } from '../auth/AppContext'
import { ProfileView } from '../components/ProfileView'
import { localDate } from '../format'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/**
 * The manager's member list: join code, co-hosts, each member's full registration details
 * (click a name), removing someone who left, and profile changes waiting for approval.
 */
export function MembersSection() {
  const { messId } = useApp()
  const { mess } = useMess()
  const { data: members, error, reload } = useLoad(() => messApi.members(messId!), [messId])
  const { data: changes, reload: reloadChanges } = useLoad(() => profileApi.pendingChanges(messId!), [messId])
  const [open, setOpen] = useState<Member | null>(null)
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const act = async (action: () => Promise<unknown>, success: string) => {
    setMessage(null)
    try {
      await action()
      setMessage({ type: 'success', text: success })
      approvalsChanged()
      await Promise.all([reload(), reloadChanges()])
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Failed.' })
    }
  }

  if (error) return <Alert severity="error">{error}</Alert>
  if (!members || !mess) return <LinearProgress />

  const nameOf = (memberId: string) => members.find((m) => m.memberId === memberId)?.fullName ?? 'A member'

  return (
    <Stack spacing={3}>
      <MessCodeCard />
      {message && <Alert severity={message.type}>{message.text}</Alert>}

      {changes && changes.length > 0 && (
        <Card id="profile-changes" variant="outlined" sx={{ borderColor: 'warning.main', scrollMarginTop: 80 }}>
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
              Profile changes waiting for you ({changes.length})
            </Typography>
            <Stack spacing={2} divider={<Divider />}>
              {changes.map((change) => (
                <Box key={change.requestId}>
                  <Typography sx={{ fontWeight: 600, mb: 1 }}>
                    {nameOf(change.memberId)} · asked on {localDate(change.requestedAtUtc)}
                  </Typography>
                  <Grid container spacing={2}>
                    <Grid size={{ xs: 12, md: 6 }}>
                      <Typography variant="overline">Now</Typography>
                      {change.current ? <ProfileView profile={change.current} /> : <Typography>—</Typography>}
                    </Grid>
                    <Grid size={{ xs: 12, md: 6 }}>
                      <Typography variant="overline">Requested (changes in bold)</Typography>
                      <ProfileView profile={change.requested} compare={change.current} />
                    </Grid>
                  </Grid>
                  <Stack direction="row" spacing={1} sx={{ mt: 1 }}>
                    <Button variant="contained" size="small" onClick={() => act(() => profileApi.decide(messId!, change.requestId, true), 'Profile change approved.')}>
                      Approve
                    </Button>
                    <Button color="error" size="small" onClick={() => act(() => profileApi.decide(messId!, change.requestId, false), 'Profile change rejected.')}>
                      Reject
                    </Button>
                  </Stack>
                </Box>
              ))}
            </Stack>
          </CardContent>
        </Card>
      )}

      <Card variant="outlined">
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Name</TableCell>
              <TableCell>Role</TableCell>
              <TableCell>Joined</TableCell>
              <TableCell title="Co-hosts can enter meals and bazar for everyone, nothing else">Co-host</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {members.map((m) => {
              const isManager = m.role === 'Manager'
              return (
                <TableRow key={m.memberId} hover>
                  <TableCell>
                    <Button size="small" onClick={() => setOpen(m)} sx={{ textTransform: 'none', fontWeight: 600 }}>
                      {m.fullName}
                    </Button>
                  </TableCell>
                  <TableCell>
                    <Chip size="small" label={isManager ? 'Manager' : m.isCoHost ? 'Co-host' : 'Member'} color={isManager ? 'primary' : m.isCoHost ? 'secondary' : 'default'} />
                  </TableCell>
                  <TableCell>{localDate(m.joinedAtUtc)}</TableCell>
                  <TableCell>
                    {!isManager && (
                      <Switch
                        checked={m.isCoHost}
                        slotProps={{ input: { 'aria-label': `Co-host: ${m.fullName}` } }}
                        onChange={(e) =>
                          act(
                            () => messApi.setCoHost(messId!, m.memberId, e.target.checked),
                            e.target.checked ? `${m.fullName} is now a co-host.` : `${m.fullName} is no longer a co-host.`,
                          )
                        }
                      />
                    )}
                  </TableCell>
                  <TableCell align="right">
                    {!isManager && (
                      <Button
                        size="small"
                        color="error"
                        onClick={() =>
                          window.confirm(`Mark ${m.fullName} as left the mess? Their past meals, deposits and bills stay in the records.`) &&
                          act(() => messApi.remove(messId!, m.memberId), `${m.fullName} has left the mess.`)
                        }
                      >
                        Remove
                      </Button>
                    )}
                  </TableCell>
                </TableRow>
              )
            })}
          </TableBody>
        </Table>
      </Card>
      <Typography variant="caption" color="text.secondary">
        Click a name to see everything that member registered with. Only you (the manager) can see these details.
      </Typography>

      {open && <MemberDialog member={open} onClose={() => setOpen(null)} />}
    </Stack>
  )
}

function MemberDialog({ member, onClose }: { member: Member; onClose: () => void }) {
  const { messId } = useApp()
  const { data, error } = useLoad(() => messApi.memberDetails(messId!, member.memberId), [messId, member.memberId])

  return (
    <Dialog open onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
        <PhotoAvatar
          name={member.fullName}
          load={() => filesApi.memberPhoto(messId!, member.memberId)}
          sx={{ width: 48, height: 48, bgcolor: 'primary.main', fontWeight: 700 }}
        />
        {member.fullName}
      </DialogTitle>
      <DialogContent>
        {error && <Alert severity="error">{error}</Alert>}
        {!data && !error && <LinearProgress />}
        {data && (
          <Stack spacing={2}>
            <Stack direction="row" spacing={1} sx={{ flexWrap: 'wrap', gap: 1 }}>
              <Chip size="small" label={data.role === 'Manager' ? 'Manager' : data.isCoHost ? 'Co-host' : 'Member'} />
              <Chip size="small" label={data.status} color={data.status === 'Active' ? 'success' : 'default'} />
              {data.joinedAtUtc && <Chip size="small" variant="outlined" label={`Joined ${localDate(data.joinedAtUtc)}`} />}
              {data.leftAtUtc && <Chip size="small" variant="outlined" label={`Left ${localDate(data.leftAtUtc)}`} />}
              <Chip size="small" variant="outlined" label={data.acceptedRulesVersion ? `Accepted rules v${data.acceptedRulesVersion}` : 'Rules not accepted'} />
            </Stack>
            {data.profile ? <ProfileView profile={data.profile} /> : <Typography color="text.secondary">No profile submitted.</Typography>}
            {data.status === 'Active' && (
              <Box>
                <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>
                  Documents
                </Typography>
                <DocumentsCard
                  view={{
                    list: () => filesApi.memberDocuments(messId!, member.memberId),
                    open: (kind) => filesApi.memberDocument(messId!, member.memberId, kind),
                  }}
                />
              </Box>
            )}
          </Stack>
        )}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
    </Dialog>
  )
}
