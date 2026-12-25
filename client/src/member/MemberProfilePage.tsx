import EditIcon from '@mui/icons-material/Edit'
import InfoIcon from '@mui/icons-material/Info'
import { Alert, Avatar, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import { Fragment, useState } from 'react'
import { profileApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { MyDocuments } from '../components/DocumentList'
import { ProfileFields } from '../components/ProfileFields'
import { fromProfile, phonesValid, profileFields, toProfileRequest, type ProfileForm } from '../components/profileForm'
import { ProfileView } from '../components/ProfileView'
import { localDate, longDate } from '../format'
import { InfoBar, PageHead, Panel } from '../shell/ui'
import { useMember } from './data'

/** The member's own details. A change is a request that the manager approves. */
export function MemberProfilePage({ role }: { role: string }) {
  const { messId } = useApp()
  const { data, act } = useMember()
  const { profile, pendingChange } = data.profile
  const [form, setForm] = useState<ProfileForm | null>(null)
  const [error, setError] = useState<string | null>(null)
  const details = profile ?? data.me

  const send = async () => {
    if (!form) return
    setError(null)
    try {
      await profileApi.requestChange(messId!, toProfileRequest(form))
    } catch (e) {
      // Stays in the dialog, so what was typed is not lost.
      setError(e instanceof Error ? e.message : 'Could not send the change.')
      return
    }
    setForm(null)
    await act(async () => {}, 'Change sent. Your old details stay until your manager approves it.')
  }

  return (
    <>
      <PageHead title="My Profile" subtitle="View and update your information" />
      <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'minmax(0,1fr) minmax(0,2fr)', lg: 'minmax(0,1.4fr) minmax(0,2.7fr) minmax(0,.95fr)' } }}>
        <Panel>
          <Box sx={{ height: '100%', minHeight: 220, display: 'grid', placeContent: 'center', justifyItems: 'center', textAlign: 'center' }}>
            <Avatar sx={{ width: 112, height: 112, fontSize: 52, fontWeight: 700, bgcolor: 'primary.main', color: 'primary.contrastText', mb: 1.5 }}>{details.fullName.trim()[0]?.toUpperCase()}</Avatar>
            <Typography sx={{ fontWeight: 800, fontSize: 23 }}>{details.fullName}</Typography>
            <Typography color="text.secondary">{role}</Typography>
          </Box>
        </Panel>
        <Panel title="Your Information">
          <Box component="dl" sx={{ m: 0, px: 0.5, display: 'grid', gridTemplateColumns: 'minmax(0,1fr) minmax(0,1.5fr)', rowGap: 1.4, columnGap: 1 }}>
            {profileFields.map((f) => (
              <Fragment key={f.key}>
                <Typography component="dt" color="text.secondary">{f.label}</Typography>
                <Typography component="dd" sx={{ m: 0, overflowWrap: 'anywhere' }}>: {details[f.key] || '—'}</Typography>
              </Fragment>
            ))}
          </Box>
        </Panel>
        <Panel>
          <Button fullWidth variant="outlined" size="large" startIcon={<EditIcon />} onClick={() => setForm(fromProfile(pendingChange?.requested ?? details))} sx={{ py: 1.75 }}>
            Request Update
          </Button>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1.5, textAlign: 'center' }}>
            {pendingChange ? 'One change is waiting. A new one replaces it.' : 'Your manager approves the change.'}
          </Typography>
        </Panel>
      </Box>
      {pendingChange && (
        <Alert severity="warning" variant="outlined" sx={{ mt: 2, borderRadius: '16px', bgcolor: 'background.paper' }}>
          Asked on {longDate(localDate(pendingChange.requestedAtUtc))}, waiting for your manager. Changed values are bold.
          <Box sx={{ mt: 1 }}>
            <ProfileView profile={pendingChange.requested} compare={profile} />
          </Box>
        </Alert>
      )}
      <Box sx={{ mt: 2 }}>
        <Panel title="My Documents">
          <MyDocuments />
        </Panel>
      </Box>
      <InfoBar icon={<InfoIcon />}>
        <Typography>Your profile is visible to mess manager for record keeping.</Typography>
      </InfoBar>
      <Dialog open={form !== null} onClose={() => setForm(null)} maxWidth="sm" fullWidth>
        <DialogTitle sx={{ fontWeight: 700 }}>Request Update</DialogTitle>
        <DialogContent>
          {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
          <Box sx={{ pt: 1 }}>{form && <ProfileFields value={form} onChange={setForm} />}</Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setForm(null)}>Cancel</Button>
          <Button variant="contained" disabled={!form || !phonesValid(form)} onClick={send}>Send for approval</Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
