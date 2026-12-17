import {
  Alert, Box, Button, Card, CardContent, Checkbox, Chip, Divider, FormControlLabel, List, ListItemButton, ListItemText, Paper, Stack,
  TextField, Typography,
} from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import type { JoinPreview } from '../api/types'
import { useApp } from '../auth/AppContext'
import { useLoad } from '../useLoad'

/** Only shown when you are in several messes (or none): open one, create one, or join one with a code. */
export function MessPickerPage() {
  const { selectMess, signOut } = useApp()
  const { data: messes } = useLoad(() => messApi.mine(), [])
  const [name, setName] = useState('')
  const [joinCode, setJoinCode] = useState('')
  const [preview, setPreview] = useState<JoinPreview | null>(null)
  const [agreed, setAgreed] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const run = async (action: () => Promise<void>) => {
    setError(null)
    try {
      await action()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.')
    }
  }

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', bgcolor: 'grey.100', p: 2 }}>
      <Card sx={{ width: 520 }}>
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
              <Button
                variant="contained"
                disabled={!name}
                onClick={() => run(async () => selectMess((await messApi.create(name)).messId))}
              >
                Create
              </Button>
            </Stack>
            <Stack direction="row" spacing={1}>
              <TextField
                size="small"
                fullWidth
                label="Join code"
                value={joinCode}
                onChange={(e) => {
                  setJoinCode(e.target.value.toUpperCase().trim())
                  setPreview(null)
                  setAgreed(false)
                }}
              />
              <Button variant="outlined" disabled={!joinCode} onClick={() => run(async () => setPreview(await messApi.preview(joinCode)))}>
                Find
              </Button>
            </Stack>
            {preview && (
              <Stack spacing={1}>
                <Alert severity="info">
                  Join <b>{preview.name}</b>
                  {preview.currentRules ? ' after reading its rules:' : '.'}
                </Alert>
                {preview.currentRules && (
                  <>
                    <Paper variant="outlined" sx={{ p: 2, maxHeight: 220, overflowY: 'auto', whiteSpace: 'pre-wrap', bgcolor: 'grey.50' }}>
                      <Typography variant="body2">{preview.currentRules.content}</Typography>
                    </Paper>
                    <FormControlLabel
                      control={<Checkbox checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />}
                      label="I have read the mess rules and I agree to follow them."
                    />
                  </>
                )}
                <Button
                  variant="contained"
                  disabled={preview.currentRules !== null && !agreed}
                  onClick={() =>
                    run(async () => {
                      await messApi.join(joinCode, preview.currentRules?.version ?? null)
                      selectMess(preview.messId)
                    })
                  }
                >
                  Join {preview.name}
                </Button>
              </Stack>
            )}
            {error && <Alert severity="error">{error}</Alert>}
            <Button size="small" onClick={signOut}>
              Sign out
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}
