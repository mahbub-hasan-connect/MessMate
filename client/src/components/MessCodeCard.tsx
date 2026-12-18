import ContentCopyIcon from '@mui/icons-material/ContentCopy'
import RefreshIcon from '@mui/icons-material/Refresh'
import VpnKeyOutlinedIcon from '@mui/icons-material/VpnKeyOutlined'
import { Alert, Box, Button, Card, CardContent, Stack, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useMess } from '../useMess'

/**
 * The mess code new members type when they sign up ("Join as Member"). Manager only: shows the code
 * big, with Copy and "New code" (the old code stops working).
 */
export function MessCodeCard() {
  const { messId } = useApp()
  const { mess, isManager, reload } = useMess()
  const [note, setNote] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  if (!isManager || !mess?.joinCode) return null
  const code = mess.joinCode

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(code)
      setNote({ type: 'success', text: 'Mess code copied.' })
    } catch {
      setNote({ type: 'error', text: 'Could not copy. Select the code and copy it by hand.' })
    }
  }

  const renew = async () => {
    if (!window.confirm('Make a new mess code? The old code stops working.')) return
    try {
      await messApi.regenerateJoinCode(messId!)
      await reload()
      setNote({ type: 'success', text: 'New mess code made.' })
    } catch (e) {
      setNote({ type: 'error', text: e instanceof Error ? e.message : 'Could not make a new code.' })
    }
  }

  return (
    <Card variant="outlined" sx={{ borderColor: 'primary.light', bgcolor: 'rgba(29, 111, 216, 0.04)' }}>
      <CardContent>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} sx={{ alignItems: { sm: 'center' } }}>
          <Box sx={{ flex: 1 }}>
            <Stack direction="row" spacing={1} sx={{ alignItems: 'center', color: 'primary.main' }}>
              <VpnKeyOutlinedIcon fontSize="small" />
              <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>
                Mess code
              </Typography>
            </Stack>
            <Typography variant="h4" sx={{ fontWeight: 800, letterSpacing: 4, fontFamily: 'monospace', my: 0.5 }}>
              {code}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              Share it with new members. They choose “Join as Member” on sign-up and type this code.
            </Typography>
          </Box>
          <Stack direction="row" spacing={1}>
            <Button variant="contained" startIcon={<ContentCopyIcon />} onClick={copy}>
              Copy
            </Button>
            <Button variant="outlined" startIcon={<RefreshIcon />} onClick={renew}>
              New code
            </Button>
          </Stack>
        </Stack>
        {note && (
          <Alert severity={note.type} sx={{ mt: 1.5 }} onClose={() => setNote(null)}>
            {note.text}
          </Alert>
        )}
      </CardContent>
    </Card>
  )
}
