import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import LinkIcon from '@mui/icons-material/Link'
import RefreshIcon from '@mui/icons-material/Refresh'
import WhatsAppIcon from '@mui/icons-material/WhatsApp'
import { Alert, Box, Button, Card, Divider, Stack, Switch, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { inviteLink, inviteMessage } from '../invite'
import { AskDialog, type Question } from '../shell/ui'
import { useMess } from '../useMess'

/** How new people get in (manager only): the invite link, the mess code inside it, and whether requests are allowed. */
export function InviteCard({ plain }: { plain?: boolean }) {
  const { messId } = useApp()
  const { mess, isManager, reload } = useMess()
  const [note, setNote] = useState<{ type: 'success' | 'error'; text: string } | null>(null)
  const [question, setQuestion] = useState<Question | null>(null)

  if (!isManager || !mess?.joinCode) return null
  const code = mess.joinCode
  const message = inviteMessage(mess.name, code)

  const copy = async (text: string, done: string) => {
    try {
      await navigator.clipboard.writeText(text)
      setNote({ type: 'success', text: done })
    } catch {
      setNote({ type: 'error', text: 'Could not copy. Select the text and copy it by hand.' })
    }
  }
  const change = async (action: () => Promise<unknown>, done: string) => {
    try {
      await action()
      await reload()
      setNote({ type: 'success', text: done })
    } catch (e) {
      setNote({ type: 'error', text: e instanceof Error ? e.message : 'Something went wrong.' })
    }
  }

  const body = (
    <Stack spacing={2.25}>
      <Box>
        <Stack direction="row" sx={{ alignItems: 'center', gap: 1, color: 'primary.main', mb: 0.5 }}>
          <LinkIcon fontSize="small" />
          <Typography sx={{ fontWeight: 700 }}>Invite link</Typography>
        </Stack>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.25 }}>Whoever opens it and signs up joins the mess at once.</Typography>
        <Box sx={{ px: 1.75, py: 1.25, borderRadius: '12px', bgcolor: 'action.hover', fontWeight: 600, overflowWrap: 'anywhere', userSelect: 'all' }}>{inviteLink(code)}</Box>
        <Stack direction="row" sx={{ gap: 1, mt: 1.25, flexWrap: 'wrap' }}>
          <Button variant="contained" startIcon={<WhatsAppIcon />} href={`https://wa.me/?text=${encodeURIComponent(message)}`} target="_blank" rel="noreferrer">Send on WhatsApp</Button>
          <Button variant="outlined" startIcon={<ContentCopyIcon />} onClick={() => copy(message, 'Invitation copied, with the link and the code.')}>Copy invitation</Button>
        </Stack>
      </Box>
      <Divider />
      <Box>
        <Typography sx={{ fontWeight: 700 }}>Mess code</Typography>
        <Typography variant="body2" color="text.secondary">For someone who cannot open the link. They type it on sign-up.</Typography>
        <Stack direction="row" sx={{ alignItems: 'center', gap: 1, flexWrap: 'wrap', mt: 0.75 }}>
          <Typography component="span" sx={{ fontWeight: 800, fontSize: 26, letterSpacing: 4, fontFamily: 'monospace', mr: 1, userSelect: 'all' }}>{code}</Typography>
          <Button size="small" startIcon={<ContentCopyIcon />} onClick={() => copy(code, 'Mess code copied.')}>Copy</Button>
          <Button
            size="small"
            startIcon={<RefreshIcon />}
            onClick={() =>
              setQuestion({
                title: 'Make a new link and code?',
                text: 'The old link and the old code stop working. Members who already joined stay in the mess.',
                button: 'Make new ones',
                onYes: () => void change(() => messApi.regenerateJoinCode(messId!), 'New link and code made.'),
              })
            }
          >
            New link and code
          </Button>
        </Stack>
      </Box>
      <Divider />
      <Stack direction="row" component="label" sx={{ alignItems: 'center', gap: 2, cursor: 'pointer' }}>
        <Box sx={{ flexGrow: 1 }}>
          <Typography sx={{ fontWeight: 700 }}>Allow join requests</Typography>
          <Typography variant="body2" color="text.secondary">
            {mess.acceptsJoinRequests ? 'Someone who knows your phone number or email can ask to join. You approve each one.' : 'Off. People can join only with your link or code.'}
          </Typography>
        </Box>
        <Switch
          checked={mess.acceptsJoinRequests}
          onChange={(e) => change(() => messApi.allowJoinRequests(messId!, e.target.checked), e.target.checked ? 'Join requests are on.' : 'Join requests are off.')}
        />
      </Stack>
      {note && <Alert severity={note.type} onClose={() => setNote(null)}>{note.text}</Alert>}
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </Stack>
  )
  return plain ? body : <Card variant="outlined" sx={{ p: 2.5 }}>{body}</Card>
}
