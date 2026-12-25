import { Alert, Box, Button, Card, CardContent, LinearProgress, Stack, Typography } from '@mui/material'
import { useState } from 'react'
import { profileApi } from '../api/endpoints'
import { approvalsChanged } from '../approvals'
import { useApp } from '../auth/AppContext'
import { MyDocuments } from '../components/DocumentList'
import { MessCodeCard } from '../components/MessCodeCard'
import { ProfileFields } from '../components/ProfileFields'
import { fromProfile, phonesValid, toProfileRequest, type ProfileForm } from '../components/profileForm'
import { ProfileView } from '../components/ProfileView'
import { localDate } from '../format'
import { Panel } from '../shell/ui'
import { useLoad } from '../useLoad'
import { useMess } from '../useMess'

/** View my details and ask for a change. A member's change waits for the manager; the manager's applies at once. */
export function MyProfileSection() {
  const { messId } = useApp()
  const { isManager } = useMess()
  const { data, error, reload } = useLoad(() => profileApi.mine(messId!), [messId])
  const [form, setForm] = useState<ProfileForm | null>(null)
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  if (error) return <Alert severity="error">{error}</Alert>
  if (!data) return <LinearProgress />

  const save = async () => {
    if (!form) return
    setMessage(null)
    try {
      const result = await profileApi.requestChange(messId!, toProfileRequest(form))
      setForm(null)
      setMessage({
        type: 'success',
        text: result.applied ? 'Profile updated.' : 'Change sent. Your manager will approve it; until then your old details stay.',
      })
      approvalsChanged()
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not save.' })
    }
  }

  return (
    <Stack spacing={2}>
      <MessCodeCard />
      {message && <Alert severity={message.type}>{message.text}</Alert>}
      {data.pendingChange && (
        <Alert severity="warning">
          You asked to change your details on {localDate(data.pendingChange.requestedAtUtc)}. Waiting for the manager’s approval
          (changed values in bold below). Sending another change replaces this one.
          <Box sx={{ mt: 1 }}>
            <ProfileView profile={data.pendingChange.requested} compare={data.profile} />
          </Box>
        </Alert>
      )}
      <Card variant="outlined">
        <CardContent>
          {form ? (
            <Stack spacing={2}>
              <ProfileFields value={form} onChange={setForm} />
              <Typography variant="body2" color="text.secondary">
                {isManager ? 'As the manager, your change is saved at once.' : 'Your manager must approve the change before it is saved.'}
              </Typography>
              <Stack direction="row" spacing={1}>
                <Button variant="contained" disabled={!phonesValid(form)} onClick={save}>
                  {isManager ? 'Save' : 'Send for approval'}
                </Button>
                <Button onClick={() => setForm(null)}>Cancel</Button>
              </Stack>
            </Stack>
          ) : data.profile ? (
            <Stack spacing={2}>
              <ProfileView profile={data.profile} />
              <Button variant="outlined" sx={{ alignSelf: 'flex-start' }} onClick={() => setForm(fromProfile(data.pendingChange?.requested ?? data.profile!))}>
                Update my details
              </Button>
            </Stack>
          ) : (
            <Typography color="text.secondary">No profile yet.</Typography>
          )}
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 2 }}>
            Only you and your mess manager can see these details.
          </Typography>
        </CardContent>
      </Card>
      <Panel title="My Documents">
        <MyDocuments />
      </Panel>
    </Stack>
  )
}
