import { Box, Button, ButtonBase, Dialog, DialogActions, DialogContent, DialogTitle, Divider, Stack, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import type { JoinRequest } from '../api/types'
import { useApp } from '../auth/AppContext'
import { ProfileView } from '../components/ProfileView'
import { whenLabel } from '../shell/notifications'
import { AskDialog, MemberAvatar, Panel, type Question } from '../shell/ui'
import { useManager } from './data'

/** People who asked to join. Nobody gets in, or sees anything of the mess, before the manager approves. */
export function JoinRequests() {
  const { messId } = useApp()
  const { data, act } = useManager()
  const [open, setOpen] = useState<JoinRequest | null>(null)
  const [question, setQuestion] = useState<Question | null>(null)
  if (data.requests.length === 0) return null

  const approve = (r: JoinRequest) => {
    setOpen(null)
    void act(() => messApi.decideJoinRequest(messId!, r.requestId, true), `${r.profile.fullName} is now in the mess.`)
  }
  const decline = (r: JoinRequest) =>
    setQuestion({
      title: `Decline ${r.profile.fullName}?`,
      text: 'They are told that the request was not accepted. You can still send them the invite link later.',
      button: 'Decline',
      onYes: () => {
        setOpen(null)
        void act(() => messApi.decideJoinRequest(messId!, r.requestId, false), `Request from ${r.profile.fullName} declined.`)
      },
    })

  return (
    <Box sx={{ mb: 2 }}>
      <Panel title={`Join requests (${data.requests.length})`}>
        <Typography variant="body2" color="text.secondary" sx={{ px: 0.5, mb: 1 }}>Check the name and phone number first. They can see nothing of the mess until you approve.</Typography>
        <Stack divider={<Divider />}>
          {data.requests.map((r) => (
            <Stack key={r.requestId} direction={{ xs: 'column', sm: 'row' }} sx={{ gap: 1.5, py: 1.25, alignItems: { sm: 'center' } }}>
              <ButtonBase onClick={() => setOpen(r)} aria-label={`Details of ${r.profile.fullName}`} sx={{ flexGrow: 1, minWidth: 0, display: 'flex', gap: 1.75, p: 0.75, borderRadius: '10px', justifyContent: 'flex-start', textAlign: 'left', alignItems: 'flex-start', '&:hover': { bgcolor: 'action.hover' } }}>
                <MemberAvatar id={r.requestId} name={r.profile.fullName} size={44} />
                <Box sx={{ minWidth: 0 }}>
                  <Typography sx={{ fontWeight: 700 }}>{r.profile.fullName}</Typography>
                  <Typography variant="body2" color="text.secondary">{[r.profile.phone, r.profile.institution].filter(Boolean).join(' · ')}</Typography>
                  {r.note && <Typography variant="body2" sx={{ mt: 0.5, overflowWrap: 'anywhere' }}>“{r.note}”</Typography>}
                  <Typography variant="caption" color="text.secondary">{whenLabel(r.requestedAtUtc)}</Typography>
                </Box>
              </ButtonBase>
              <Stack direction="row" sx={{ gap: 1, flexShrink: 0, pl: { xs: 8, sm: 0 } }}>
                <Button variant="contained" onClick={() => approve(r)}>Approve</Button>
                <Button color="error" onClick={() => decline(r)}>Decline</Button>
              </Stack>
            </Stack>
          ))}
        </Stack>
      </Panel>
      {open && (
        <Dialog open onClose={() => setOpen(null)} maxWidth="sm" fullWidth>
          <DialogTitle sx={{ fontWeight: 700 }}>{open.profile.fullName} wants to join</DialogTitle>
          <DialogContent>
            {open.note && <Typography sx={{ mb: 2 }}>“{open.note}”</Typography>}
            <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>{open.email}</Typography>
            <ProfileView profile={open.profile} />
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setOpen(null)}>Close</Button>
            <Button color="error" onClick={() => decline(open)}>Decline</Button>
            <Button variant="contained" onClick={() => approve(open)}>Approve</Button>
          </DialogActions>
        </Dialog>
      )}
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </Box>
  )
}
