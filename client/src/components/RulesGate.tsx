import { Alert, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Paper, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { useMess } from '../useMess'

/**
 * When the manager publishes new rules, every member must read and accept them once.
 * Until then this dialog stays open over the page.
 */
export function RulesGate() {
  const { signOut } = useApp()
  const { mess, isManager, reload } = useMess()
  const [agreed, setAgreed] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const rules = mess?.currentRules
  if (!mess || !rules || mess.hasAcceptedCurrentRules || isManager) return null

  const accept = async () => {
    setError(null)
    try {
      await messApi.acceptRules(mess.messId)
      await reload()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not accept the rules.')
    }
  }

  return (
    <Dialog open maxWidth="md" fullWidth>
      <DialogTitle>Mess rules have been updated (version {rules.version})</DialogTitle>
      <DialogContent>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Please read the rules of {mess.name} and accept them to continue.
        </Typography>
        <Paper variant="outlined" sx={{ p: 2, maxHeight: 360, overflowY: 'auto', whiteSpace: 'pre-wrap', bgcolor: 'action.hover' }}>
          <Typography variant="body2">{rules.content}</Typography>
        </Paper>
        <FormControlLabel
          sx={{ mt: 1 }}
          control={<Checkbox checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />}
          label="I have read the mess rules and I agree to follow them."
        />
        {error && <Alert severity="error">{error}</Alert>}
      </DialogContent>
      <DialogActions>
        <Button onClick={signOut}>Sign out</Button>
        <Button variant="contained" disabled={!agreed} onClick={accept}>
          Accept rules
        </Button>
      </DialogActions>
    </Dialog>
  )
}
