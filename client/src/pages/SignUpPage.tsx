import GroupsOutlinedIcon from '@mui/icons-material/GroupsOutlined'
import ManageAccountsOutlinedIcon from '@mui/icons-material/ManageAccountsOutlined'
import {
  Alert, Box, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Link, Stack, TextField,
  ToggleButton, ToggleButtonGroup, Typography,
} from '@mui/material'
import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link as RouterLink, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { ApiError } from '../api/client'
import { authApi, messApi } from '../api/endpoints'
import type { JoinPreview } from '../api/types'
import { useApp } from '../auth/AppContext'
import { AuthLayout } from '../components/AuthLayout'
import { FoundMess, JoinChoice, type JoinTarget } from '../components/JoinChoice'
import { PasswordField } from '../components/PasswordField'
import { ProfileFields } from '../components/ProfileFields'
import { emptyProfile, phonesValid, toProfileRequest } from '../components/profileForm'
import { DEFAULT_TERMS } from '../defaultTerms'
import { keepInvite } from '../invite'

type Role = 'manager' | 'member'

/** The chosen half of the Manager / Member switch is filled with the main colour. */
const SELECTED_SX = {
  '&.Mui-selected, &.Mui-selected:hover': { bgcolor: 'primary.main', color: 'primary.contrastText' },
}

/**
 * One-step registration: the mess, account and personal details in one form. A manager names a new
 * mess; a member comes with an invite link, types the mess code, or sends the manager a request. Everyone must agree to the
 * terms (the mess rules) before the account is made, then lands straight on the mess dashboard.
 */
export function SignUpPage() {
  const { signIn, selectMess } = useApp()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const { code: inviteCode } = useParams()
  const role: Role = inviteCode ? 'member' : params.get('role') === 'member' ? 'member' : 'manager'

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [profile, setProfile] = useState(emptyProfile)
  const [messName, setMessName] = useState('')
  const [invited, setInvited] = useState<JoinPreview | null>(null)
  const [inviteDead, setInviteDead] = useState(false)
  const [target, setTarget] = useState<JoinTarget | null>(null)
  const [agreed, setAgreed] = useState(false)
  const [termsOpen, setTermsOpen] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const changeRole = (value: Role) => {
    if (value === role) return
    setParams({ role: value }, { replace: true })
    setTarget(null)
    setAgreed(false) // the terms differ: default rules for a new mess, the mess's own rules for a member
  }

  const changeTarget = useCallback((next: JoinTarget | null) => {
    setTarget((now) => {
      if (now?.mess.messId !== next?.mess.messId) setAgreed(false) // other mess, other rules
      return next
    })
  }, [])

  // An invite link carries the mess code: show whose mess it is, or say that the link is old.
  useEffect(() => {
    if (!inviteCode) return
    let cancelled = false
    messApi
      .preview(inviteCode)
      .then((mess) => {
        if (cancelled) return
        setInvited(mess)
        setTarget({ mess, how: 'code', code: inviteCode })
      })
      .catch((e) => {
        if (cancelled) return
        if (e instanceof ApiError && e.status === 404) setInviteDead(true)
        else setError(e instanceof Error ? e.message : 'Could not open the invite link.')
      })
    return () => {
      cancelled = true
    }
  }, [inviteCode])

  const rules = target?.mess.currentRules
  const termsText = role === 'member' && rules ? rules.content : DEFAULT_TERMS
  const termsTitle = role === 'member' && target ? `${target.mess.name}: Terms and Conditions` : 'Terms and Conditions'
  const canSubmit = agreed && phonesValid(profile) && (role === 'manager' ? messName.trim() !== '' : target !== null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const result = await authApi.signUp({
        email,
        password,
        profile: toProfileRequest(profile),
        mode: role === 'manager' ? 'CreateMess' : target?.how === 'request' ? 'RequestMess' : 'JoinMess',
        messName: role === 'manager' ? messName : null,
        joinCode: target?.how === 'code' ? target.code : null,
        acceptedRulesVersion: role === 'member' ? (rules?.version ?? null) : null,
        requestMessId: target?.how === 'request' ? target.mess.messId : null,
        requestNote: target?.how === 'request' ? target.note.trim() || null : null,
      })
      selectMess(result.messId)
      signIn(result.token)
      navigate('/', { replace: true })
      window.scrollTo({ top: 0 })
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not create your account.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthLayout title={invited ? `Join ${invited.name}` : 'Create a new account'} subtitle="It’s quick and easy." maxWidth={720}>
      <Stack component="form" spacing={3} onSubmit={submit}>
        {invited && <FoundMess mess={invited} title="You are invited to" />}
        {inviteDead && <Alert severity="warning">This invite link no longer works. Ask your manager for the new one, or send a request here.</Alert>}
        {!inviteCode && <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            I am signing up as
          </Typography>
          {/* One segmented button: pick Manager or Member. */}
          <ToggleButtonGroup
            exclusive
            fullWidth
            color="primary"
            value={role}
            onChange={(_, value: Role | null) => value && changeRole(value)}
            aria-label="Sign up as"
            sx={{
              p: 0.5,
              gap: 0.5,
              borderRadius: '14px',
              bgcolor: 'action.hover',
              '& .MuiToggleButtonGroup-grouped': { border: 0, borderRadius: '11px !important', textTransform: 'none', fontWeight: 700, py: 1 },
            }}
          >
            <ToggleButton value="manager" sx={SELECTED_SX}>
              <ManageAccountsOutlinedIcon fontSize="small" sx={{ mr: 1 }} />
              Join as Manager
            </ToggleButton>
            <ToggleButton value="member" sx={SELECTED_SX}>
              <GroupsOutlinedIcon fontSize="small" sx={{ mr: 1 }} />
              Join as Member
            </ToggleButton>
          </ToggleButtonGroup>
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 1, textAlign: 'center' }}>
            {role === 'manager' ? 'You start a new mess and manage it.' : 'You join a mess that a manager already made.'}
          </Typography>
        </Box>}

        {!invited && (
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
              <JoinChoice key={String(inviteDead)} start={{ how: inviteDead ? 'request' : 'code' }} onChange={changeTarget} />
            )}
          </Box>
        )}

        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
            Account
          </Typography>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField fullWidth size="small" label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
            <PasswordField
              fullWidth
              size="small"
              label="Password"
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
        <Button
          type="submit"
          variant="contained"
          size="large"
          disabled={busy || !canSubmit}
          sx={{ alignSelf: 'center', minWidth: 220, fontSize: 16 }}
        >
          {role === 'manager' ? 'Sign up' : target?.how === 'request' ? 'Sign up and send request' : 'Sign up and join'}
        </Button>
        <Link component={RouterLink} to="/signin" onClick={() => target?.how === 'code' && keepInvite(target.code)} underline="hover" sx={{ alignSelf: 'center' }}>
          Already have an account?
        </Link>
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
