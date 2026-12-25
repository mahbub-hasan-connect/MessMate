import { Alert, Button, Card, CardContent, Chip, LinearProgress, Paper, Stack, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import { localDate } from '../format'
import { useMess } from '../useMess'

/** The mess rules: read-only for members; the manager can edit and publish a new version. */
export function RulesSection() {
  const { mess, isManager, reload } = useMess()
  const [draft, setDraft] = useState<string | null>(null)
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)

  if (!mess) return <LinearProgress />
  const rules = mess.currentRules

  const publish = async () => {
    if (draft === null) return
    setMessage(null)
    try {
      const published = await messApi.publishRules(mess.messId, draft)
      setDraft(null)
      setMessage({ type: 'success', text: `Rules version ${published.version} published. Every member will be asked to accept it.` })
      await reload()
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Could not publish the rules.' })
    }
  }

  return (
    <Stack spacing={2}>
      {message && <Alert severity={message.type}>{message.text}</Alert>}
      <Card variant="outlined">
        <CardContent>
          {rules && (
            <Stack direction="row" spacing={1} sx={{ mb: 2 }}>
              <Chip size="small" label={`Version ${rules.version}`} />
              <Chip size="small" variant="outlined" label={`Since ${localDate(rules.effectiveFromUtc)}`} />
              {!isManager && mess.hasAcceptedCurrentRules && <Chip size="small" color="success" label="You accepted these rules" />}
            </Stack>
          )}
          {draft !== null ? (
            <Stack spacing={2}>
              <TextField multiline minRows={12} fullWidth value={draft} onChange={(e) => setDraft(e.target.value)} label="Mess rules" />
              <Typography variant="body2" color="text.secondary">
                Publishing makes a new version. Members must read and accept it the next time they open MessMate.
              </Typography>
              <Stack direction="row" spacing={1}>
                <Button variant="contained" disabled={!draft.trim()} onClick={publish}>
                  Publish new version
                </Button>
                <Button onClick={() => setDraft(null)}>Cancel</Button>
              </Stack>
            </Stack>
          ) : (
            <>
              {rules ? (
                <Paper variant="outlined" sx={{ p: 2, whiteSpace: 'pre-wrap', bgcolor: 'action.hover' }}>
                  <Typography variant="body2">{rules.content}</Typography>
                </Paper>
              ) : (
                <Typography color="text.secondary">This mess has no rules yet.</Typography>
              )}
              {isManager && (
                <Button variant="outlined" sx={{ mt: 2 }} onClick={() => setDraft(rules?.content ?? '')}>
                  Edit rules
                </Button>
              )}
            </>
          )}
        </CardContent>
      </Card>
    </Stack>
  )
}
