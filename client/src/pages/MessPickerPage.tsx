import { Alert, Button, Checkbox, Chip, Divider, FormControlLabel, List, ListItemButton, ListItemText, Paper, Stack, TextField, Typography } from '@mui/material'
import { useEffect, useState } from 'react'
import { messApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { AuthLayout } from '../components/AuthLayout'
import { JoinChoice, type JoinTarget } from '../components/JoinChoice'
import type { MyJoinRequest } from '../api/types'
import { dropInvite, keptInvite } from '../invite'
import { useLoad } from '../useLoad'

/** Only shown when you are in several messes (or none): open one, join one, or start one. */
export function MessPickerPage({ onRequested }: { onRequested: (request: MyJoinRequest) => void }) {
  const { selectMess, signOut } = useApp()
  const { data: messes } = useLoad(() => messApi.mine(), [])
  const [invite] = useState(keptInvite)
  const [name, setName] = useState('')
  const [target, setTarget] = useState<JoinTarget | null>(null)
  const [agreed, setAgreed] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(dropInvite, []) // used once: the code is in the form now

  const run = async (action: () => Promise<void>) => {
    setError(null)
    try {
      await action()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed.')
    }
  }
  const rules = target?.mess.currentRules
  const join = () =>
    run(async () => {
      if (!target) return
      if (target.how === 'code') {
        await messApi.join(target.code, rules?.version ?? null)
        selectMess(target.mess.messId)
      } else {
        onRequested(await messApi.requestToJoin(target.mess.messId, target.note.trim() || null, rules?.version ?? null))
      }
    })

  return (
    <AuthLayout title="Your messes" subtitle="Open a mess, join one or start a new one" maxWidth={620}>
      {messes && messes.length > 0 && (
        <List>
          {messes.map((mess) => (
            <ListItemButton key={mess.messId} disabled={mess.myStatus !== 'Active'} onClick={() => selectMess(mess.messId)} sx={{ border: 1, borderColor: 'divider', borderRadius: '12px', mb: 1 }}>
              <ListItemText primary={mess.name} secondary={mess.myRole} />
              <Chip size="small" label={mess.myStatus} color={mess.myStatus === 'Active' ? 'success' : 'default'} />
            </ListItemButton>
          ))}
        </List>
      )}
      <Stack spacing={2}>
        <Typography sx={{ fontWeight: 700 }}>Join a mess</Typography>
        <JoinChoice start={{ how: 'code', code: invite }} onChange={setTarget} />
        {target && (
          <>
            {rules && (
              <>
                <Paper variant="outlined" sx={{ p: 2, maxHeight: 200, overflowY: 'auto', whiteSpace: 'pre-wrap', bgcolor: 'action.hover' }}>
                  <Typography variant="body2">{rules.content}</Typography>
                </Paper>
                <FormControlLabel control={<Checkbox checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />} label="I have read the mess rules and I agree to follow them." />
              </>
            )}
            <Button variant="contained" size="large" disabled={Boolean(rules) && !agreed} onClick={join}>
              {target.how === 'code' ? `Join ${target.mess.name}` : 'Send request'}
            </Button>
          </>
        )}
        {error && <Alert severity="error">{error}</Alert>}
        <Divider />
        <Typography sx={{ fontWeight: 700 }}>Start a new mess</Typography>
        <Stack direction="row" spacing={1}>
          <TextField size="small" fullWidth label="New mess name" value={name} onChange={(e) => setName(e.target.value)} />
          <Button variant="outlined" disabled={!name} onClick={() => run(async () => selectMess((await messApi.create(name)).messId))}>Create</Button>
        </Stack>
        <Button size="small" onClick={signOut}>Log out</Button>
      </Stack>
    </AuthLayout>
  )
}
