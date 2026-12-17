import {
  Alert, Box, Button, Card, CardContent, Checkbox, Divider, FormControlLabel, Link, Paper, Stack, Tab, Tabs, TextField, Typography,
} from '@mui/material'
import { useEffect, useState, type FormEvent } from 'react'
import { Link as RouterLink, useNavigate, useSearchParams } from 'react-router-dom'
import { authApi, messApi } from '../api/endpoints'
import type { JoinPreview } from '../api/types'
import { useApp } from '../auth/AppContext'
import { ProfileFields } from '../components/ProfileFields'
import { emptyProfile, toProfileRequest } from '../components/profileForm'

const JOIN_CODE_LENGTH = 8

/**
 * One-step registration: account, personal details and the mess, all in one form. Creating
 * makes you the mess's manager; joining with a code makes you a member after you accept the
 * mess rules. Either way you land straight on the mess dashboard.
 */
export function SignUpPage() {
  const { signIn, selectMess } = useApp()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const mode = params.get('mode') === 'join' ? 'join' : 'create'

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [profile, setProfile] = useState(emptyProfile)
  const [messName, setMessName] = useState('')
  const [joinCode, setJoinCode] = useState('')
  const [preview, setPreview] = useState<JoinPreview | null>(null)
  const [previewError, setPreviewError] = useState<string | null>(null)
  const [agreed, setAgreed] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const changeJoinCode = (value: string) => {
    setJoinCode(value.toUpperCase().replace(/\s/g, '').slice(0, JOIN_CODE_LENGTH))
    setPreview(null)
    setPreviewError(null)
    setAgreed(false)
  }

  // Look the mess up as soon as a whole code is typed, to show its name and rules.
  useEffect(() => {
    if (mode !== 'join' || joinCode.length !== JOIN_CODE_LENGTH) return
    let cancelled = false
    messApi
      .preview(joinCode)
      .then((p) => !cancelled && setPreview(p))
      .catch((e) => !cancelled && setPreviewError(e instanceof Error ? e.message : 'No mess has this code.'))
    return () => {
      cancelled = true
    }
  }, [joinCode, mode])

  const rules = preview?.currentRules
  const canSubmit = mode === 'create' ? messName.trim() !== '' : preview !== null && (!rules || agreed)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const result = await authApi.signUp({
        email,
        password,
        profile: toProfileRequest(profile),
        mode: mode === 'create' ? 'CreateMess' : 'JoinMess',
        messName: mode === 'create' ? messName : null,
        joinCode: mode === 'join' ? joinCode : null,
        acceptedRulesVersion: mode === 'join' ? (rules?.version ?? null) : null,
      })
      selectMess(result.messId)
      signIn(result.token)
      navigate('/', { replace: true })
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not create your account.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'grey.100', p: 2, display: 'flex', justifyContent: 'center' }}>
      <Card sx={{ width: '100%', maxWidth: 720, my: 4, alignSelf: 'flex-start' }}>
        <CardContent component="form" onSubmit={submit}>
          <Typography variant="h5" sx={{ fontWeight: 700 }}>
            Create your MessMate account
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Already have one? <Link component={RouterLink} to="/signin">Sign in</Link>
          </Typography>

          <Tabs value={mode} onChange={(_, value) => setParams({ mode: value }, { replace: true })} sx={{ mb: 3 }}>
            <Tab value="create" label="Create a mess (manager)" />
            <Tab value="join" label="Join a mess (member)" />
          </Tabs>

          <Stack spacing={3}>
            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                1. Account
              </Typography>
              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField fullWidth size="small" label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
                <TextField
                  fullWidth
                  size="small"
                  label="Password"
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  helperText="At least 8 characters, with upper case, lower case and a digit."
                  required
                />
              </Stack>
            </Box>

            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                2. Your details
              </Typography>
              <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
                Only you and your mess manager can see these.
              </Typography>
              <ProfileFields value={profile} onChange={setProfile} />
            </Box>

            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                3. {mode === 'create' ? 'Your mess' : 'Mess to join'}
              </Typography>
              {mode === 'create' ? (
                <TextField
                  fullWidth
                  size="small"
                  label="Mess name"
                  value={messName}
                  onChange={(e) => setMessName(e.target.value)}
                  helperText="You become its manager. Default resident rules are added; you can change them later."
                  required
                />
              ) : (
                <Stack spacing={2}>
                  <TextField
                    size="small"
                    label="Join code"
                    value={joinCode}
                    onChange={(e) => changeJoinCode(e.target.value)}
                    helperText="Ask your mess manager for the 8-character code."
                    required
                    sx={{ maxWidth: 260 }}
                  />
                  {previewError && <Alert severity="warning">{previewError}</Alert>}
                  {preview && (
                    <>
                      <Alert severity="success">
                        You are joining <b>{preview.name}</b>.
                      </Alert>
                      {rules ? (
                        <>
                          <Typography variant="subtitle2">Mess rules (version {rules.version}) — please read before you agree</Typography>
                          <Paper variant="outlined" sx={{ p: 2, maxHeight: 280, overflowY: 'auto', whiteSpace: 'pre-wrap', bgcolor: 'grey.50' }}>
                            <Typography variant="body2">{rules.content}</Typography>
                          </Paper>
                          <FormControlLabel
                            control={<Checkbox checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />}
                            label="I have read the mess rules and I agree to follow them."
                          />
                        </>
                      ) : (
                        <Typography variant="body2" color="text.secondary">This mess has not published any rules.</Typography>
                      )}
                    </>
                  )}
                </Stack>
              )}
            </Box>

            <Divider />
            {error && <Alert severity="error">{error}</Alert>}
            <Stack direction="row" spacing={2}>
              <Button type="submit" variant="contained" size="large" disabled={busy || !canSubmit}>
                {mode === 'create' ? 'Create account and mess' : 'Create account and join'}
              </Button>
              <Button component={RouterLink} to="/">
                Cancel
              </Button>
            </Stack>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}
