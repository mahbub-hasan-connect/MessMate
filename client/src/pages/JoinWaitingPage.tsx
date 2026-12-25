import CancelIcon from '@mui/icons-material/HighlightOff'
import HourglassIcon from '@mui/icons-material/HourglassTop'
import { Alert, Box, Button, Stack, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useEffect, useState } from 'react'
import { messApi } from '../api/endpoints'
import type { MyJoinRequest } from '../api/types'
import { useApp } from '../auth/AppContext'
import { AuthLayout } from '../components/AuthLayout'
import { whenLabel } from '../shell/notifications'
import { AskDialog, type Question } from '../shell/ui'

const CHECK_MS = 30_000

/** Shown after a join request, until the manager answers. Opens the mess by itself once approved. */
export function JoinWaitingPage({ request, onLeave, onCheck }: { request: MyJoinRequest; onLeave: () => void; onCheck: () => void }) {
  const { signOut } = useApp()
  const [question, setQuestion] = useState<Question | null>(null)
  const [error, setError] = useState<string | null>(null)
  const pending = request.status === 'Pending'

  useEffect(() => {
    if (!pending) return
    const timer = window.setInterval(onCheck, CHECK_MS)
    return () => window.clearInterval(timer)
  }, [pending, onCheck])

  const cancel = async () => {
    try {
      await messApi.cancelMyRequest()
      onLeave()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not cancel the request.')
    }
  }

  return (
    <AuthLayout title={pending ? 'Request sent' : 'Request not accepted'} subtitle={request.messName} maxWidth={520}>
      <Stack spacing={2.5} sx={{ textAlign: 'center', alignItems: 'center' }}>
        <Box sx={{ width: 88, height: 88, borderRadius: '50%', display: 'grid', placeItems: 'center', color: pending ? 'primary.main' : 'error.main', bgcolor: (t) => alpha(pending ? t.palette.primary.main : t.palette.error.main, 0.12), '& svg': { fontSize: 44 } }}>
          {pending ? <HourglassIcon /> : <CancelIcon />}
        </Box>
        <Box>
          <Typography sx={{ fontWeight: 700, fontSize: 18 }}>{pending ? `Waiting for ${request.managerName}` : `${request.managerName} did not accept your request`}</Typography>
          <Typography color="text.secondary" sx={{ mt: 0.5 }}>
            {pending ? 'Your mess opens here by itself once the manager approves. You can close this page and log in again later.' : 'Your account is kept. If this is a mistake, ask the manager for the invite link or the mess code.'}
          </Typography>
          {pending && <Typography variant="body2" color="text.secondary" sx={{ mt: 1.5 }}>Sent: {whenLabel(request.requestedAtUtc)}</Typography>}
        </Box>
        {error && <Alert severity="error">{error}</Alert>}
        <Stack direction="row" sx={{ gap: 1, flexWrap: 'wrap', justifyContent: 'center' }}>
          <Button variant="contained" onClick={onLeave}>{pending ? 'I have a code now' : 'Join another way'}</Button>
          {pending && (
            <Button color="error" onClick={() => setQuestion({ title: 'Cancel your request?', text: `${request.managerName} will no longer see it.`, button: 'Cancel request', onYes: () => void cancel() })}>Cancel request</Button>
          )}
        </Stack>
        <Button size="small" onClick={signOut}>Log out</Button>
      </Stack>
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </AuthLayout>
  )
}
