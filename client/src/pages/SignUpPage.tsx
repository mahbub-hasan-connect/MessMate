import GroupsOutlinedIcon from '@mui/icons-material/GroupsOutlined'
import ManageAccountsOutlinedIcon from '@mui/icons-material/ManageAccountsOutlined'
import {
  Alert, Box, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Link, Stack, TextField,
  Typography,
} from '@mui/material'
import { useEffect, useState, type FormEvent } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { authApi, messApi } from '../api/endpoints'
import type { JoinPreview } from '../api/types'
import { useApp } from '../auth/AppContext'
import { AuthLayout } from '../components/AuthLayout'
import { ProfileFields } from '../components/ProfileFields'
import { emptyProfile, toProfileRequest } from '../components/profileForm'
import { DEFAULT_TERMS } from '../defaultTerms'

const JOIN_CODE_LENGTH = 8

type Role = 'manager' | 'member'

/**
 * One-step registration: account, personal details and the mess, all in one form. A manager
 * names a new mess; a member types the code the manager gave them. Everyone must agree to the
 * terms (the mess rules) before the account is made, then lands straight on the mess dashboard.
 */
export function SignUpPage() {
  const { signIn, selectMess } = useApp()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const role: Role = params.get('role') === 'member' ? 'member' : 'manager'

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [profile, setProfile] = useState(emptyProfile)
  const [messName, setMessName] = useState('')
  const [joinCode, setJoinCode] = useState('')
  const [preview, setPreview] = useState<JoinPreview | null>(null)
  const [previewError, setPreviewError] = useState<string | null>(null)
  const [agreed, setAgreed] = useState(false)
  const [termsOpen, setTermsOpen] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const changeRole = (value: Role) => {
    if (value === role) return
    setParams({ role: value }, { replace: true })
    setAgreed(false) // the terms differ: default rules for a new mess, the mess's own rules for a member
  }

  const changeJoinCode = (value: string) => {
    setJoinCode(value.toUpperCase().replace(/\s/g, '').slice(0, JOIN_CODE_LENGTH))
    setPreview(null)
    setPreviewError(null)
    setAgreed(false)
  }

  // Look the mess up as soon as a whole code is typed, to show its name and its rules as the terms.
  useEffect(() => {
    if (role !== 'member' || joinCode.length !== JOIN_CODE_LENGTH) return
    let cancelled = false
    messApi
      .preview(joinCode)
      .then((p) => !cancelled && setPreview(p))
      .catch((e) => !cancelled && setPreviewError(e instanceof Error ? e.message : 'No mess has this code.'))
    return () => {
      cancelled = true
    }
  }, [joinCode, role])

  const rules = preview?.currentRules
  const termsText = role === 'member' && rules ? rules.content : DEFAULT_TERMS
  const termsTitle = role === 'member' && preview ? `${preview.name}: Terms and Conditions` : 'Terms and Conditions'
  const canSubmit = agreed && (role === 'manager' ? messName.trim() !== '' : preview !== null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const result = await authApi.signUp({
        email,
        password,
        profile: toProfileRequest(profile),
        mode: role === 'manager' ? 'CreateMess' : 'JoinMess',
        messName: role === 'manager' ? messName : null,
        joinCode: role === 'member' ? joinCode : null,
        acceptedRulesVersion: role === 'member' ? (rules?.version ?? null) : null,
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
    <AuthLayout tab="signup" maxWidth={720}>
      <Stack component="form" spacing={3} onSubmit={submit}>
        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            I am signing up as
          </Typography>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            {(
              [
                { value: 'manager', label: 'Join as Manager', hint: 'I start a new mess', icon: <ManageAccountsOutlinedIcon /> },
                { value: 'member', label: 'Join as Member', hint: 'I have a mess code', icon: <GroupsOutlinedIcon /> },
              ] as const
            ).map((option) => (
              <Button
                key={option.value}
                fullWidth
                size="large"
                variant={role === option.value ? 'contained' : 'outlined'}
                startIcon={option.icon}
                onClick={() => changeRole(option.value)}
                aria-pressed={role === option.value}
                sx={{ py: 1.25, borderRadius: 2, textTransform: 'none', flexDirection: 'column', alignItems: 'center' }}
              >
                <Typography sx={{ fontWeight: 700 }}>{option.label}</Typography>
                <Typography variant="caption" sx={{ opacity: 0.8 }}>
                  {option.hint}
                </Typography>
              </Button>
            ))}
          </Stack>
        </Box>

        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            Account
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
            Your details
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
            Only you and your mess manager can see these.
          </Typography>
          <ProfileFields value={profile} onChange={setProfile} />
        </Box>

        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            Your mess
          </Typography>
          {role === 'manager' ? (
            <TextField
              fullWidth
              size="small"
              label="Mess name"
              value={messName}
              onChange={(e) => setMessName(e.target.value)}
              helperText="You become its manager. You can change the mess rules later."
              required
            />
          ) : (
            <Stack spacing={1.5}>
              <TextField
                size="small"
                label="Mess code"
                value={joinCode}
                onChange={(e) => changeJoinCode(e.target.value)}
                helperText="Your manager gives you this 8-character code."
                required
                sx={{ maxWidth: 260 }}
              />
              {previewError && <Alert severity="warning">{previewError}</Alert>}
              {preview && (
                <Alert severity="success">
                  You are joining <b>{preview.name}</b>.
                </Alert>
              )}
            </Stack>
          )}
        </Box>

        <FormControlLabel
          control={<Checkbox checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />}
          label={
            <Typography variant="body2">
              I agree to the{' '}
              <Link
                component="button"
                type="button"
                variant="body2"
                onClick={(e) => {
                  e.preventDefault()
                  setTermsOpen(true)
                }}
                sx={{ verticalAlign: 'baseline' }}
              >
                Terms and Conditions
              </Link>
              .
            </Typography>
          }
        />

        {error && <Alert severity="error">{error}</Alert>}
        <Button type="submit" variant="contained" size="large" disabled={busy || !canSubmit}>
          Sign up
        </Button>
      </Stack>

      <Dialog open={termsOpen} onClose={() => setTermsOpen(false)} maxWidth="md" fullWidth scroll="paper">
        <DialogTitle>{termsTitle}</DialogTitle>
        <DialogContent dividers>
          <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>
            {termsText}
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setTermsOpen(false)}>Close</Button>
          <Button
            variant="contained"
            onClick={() => {
              setAgreed(true)
              setTermsOpen(false)
            }}
          >
            I agree
          </Button>
        </DialogActions>
      </Dialog>
    </AuthLayout>
  )
}
