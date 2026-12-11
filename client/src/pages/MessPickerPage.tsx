import {
  Alert, Box, Button, Card, CardContent, Chip, Divider, List, ListItemButton, ListItemText, Stack, TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useLoad } from '../useLoad'

/** Choose one of your messes, create a new one, or ask to join one with a join code. */
export function MessPickerPage() {
  const { selectMess, signOut } = useApp()
  const { data: messes, reload } = useLoad(() => messApi.mine(), [])
  const [name, setName] = useState('')
  const [joinCode, setJoinCode] = useState('')
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  const run = async (action: () => Promise<unknown>, success: string) => {
    setMessage(null)
    try {
      await action()
      setMessage({ type: 'success', text: success })
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Failed.' })
    }
  }

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', bgcolor: 'grey.100', p: 2 }}>
      <Card sx={{ width: 460 }}>
        <CardContent>
          <Typography variant="h5" sx={{ fontWeight: 700, mb: 1 }}>
            Your messes
          </Typography>
          {messes?.length === 0 && <Typography color="text.secondary">You are not in any mess yet.</Typography>}
          <List>
            {messes?.map((mess) => (
              <ListItemButton key={mess.messId} disabled={mess.myStatus !== 'Active'} onClick={() => selectMess(mess.messId)}>
                <ListItemText primary={mess.name} secondary={mess.myRole} />
                <Chip size="small" label={mess.myStatus} color={mess.myStatus === 'Active' ? 'success' : 'default'} />
              </ListItemButton>
            ))}
          </List>
          <Divider sx={{ my: 2 }} />
          <Stack spacing={2}>
            <Stack direction="row" spacing={1}>
              <TextField size="small" fullWidth label="New mess name" value={name} onChange={(e) => setName(e.target.value)} />
              <Button variant="contained" disabled={!name} onClick={() => run(() => messApi.create(name), 'Mess created. You are its Manager.')}>
                Create
              </Button>
            </Stack>
            <Stack direction="row" spacing={1}>
              <TextField size="small" fullWidth label="Join code" value={joinCode} onChange={(e) => setJoinCode(e.target.value.toUpperCase())} />
              <Button
                variant="outlined"
                disabled={!joinCode}
                onClick={() => run(() => messApi.join(joinCode), 'Request sent. The Manager must approve and activate you.')}
              >
                Join
              </Button>
            </Stack>
            {message && <Alert severity={message.type}>{message.text}</Alert>}
            <Button size="small" onClick={signOut}>
              Sign out
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}
