import LockOutlineRoundedIcon from '@mui/icons-material/LockOutlined'
import MailOutlineRoundedIcon from '@mui/icons-material/MailOutlineRounded'
import {
  Alert, Box, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, Divider, InputAdornment,
  Link, Stack, TextField, Typography,
} from '@mui/material'
import { useState, type FormEvent } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { authApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { AuthFrame, AuthName } from '../components/AuthLayout'

/** Softly filled inputs with a blue icon. */
const INPUT_SX = { '& .MuiOutlinedInput-root': { bgcolor: 'action.hover' }, '& .MuiInputAdornment-root': { color: 'primary.main' } }

/**
 * The first screen, a simple login in the members' blue look: the app name and one line on the left,
 * and a white card on the right with email, password, Log in, "Forgotten password?" (centred) and,
 * under a line, an outlined "Create new account" button that opens the sign-up form.
 */
export function SignInPage() {
  const { signIn } = useApp()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [forgotOpen, setForgotOpen] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      signIn((await authApi.login(email, password)).token)
      navigate('/', { replace: true })
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not log in.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthFrame>
      <Box sx={{ flexGrow: 1, width: '100%', maxWidth: 1000, display: 'grid', gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'minmax(0,1.15fr) minmax(0,1fr)' }, gap: { xs: 3, md: 8 }, alignContent: { xs: 'start', sm: 'center' }, alignItems: 'center', justifyItems: { xs: 'center', md: 'stretch' }, py: 3 }}>
        <Box sx={{ textAlign: { xs: 'center', md: 'left' } }}>
          <AuthName size={{ xs: 38, md: 56 }} />
          <Typography sx={{ mt: 2, maxWidth: 440, fontSize: { xs: 17, md: 21 }, lineHeight: 1.45 }}>
            Meals, bazar, rent and bills of your mess, settled in one place.
          </Typography>
        </Box>
        <Card variant="outlined" sx={{ width: '100%', maxWidth: 420, borderRadius: '18px', justifySelf: { md: 'end' } }}>
          <CardContent sx={{ p: 3 }}>
            <Stack component="form" spacing={2} onSubmit={submit}>
              <Box sx={{ borderLeft: 5, borderColor: 'primary.main', borderRadius: '3px', pl: 2, mb: 1 }}>
                <Typography variant="h5" component="h1" sx={{ fontWeight: 800 }}>Log in</Typography>
                <Typography color="text.secondary">Open your mess account</Typography>
              </Box>
              <TextField
                placeholder="Email address"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                required
                autoFocus
                sx={INPUT_SX}
                slotProps={{
                  htmlInput: { 'aria-label': 'Email' },
                  input: { startAdornment: <InputAdornment position="start"><MailOutlineRoundedIcon fontSize="small" /></InputAdornment> },
                }}
              />
              <TextField
                placeholder="Password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
                sx={INPUT_SX}
                slotProps={{
                  htmlInput: { 'aria-label': 'Password' },
                  input: { startAdornment: <InputAdornment position="start"><LockOutlineRoundedIcon fontSize="small" /></InputAdornment> },
                }}
              />
              {error && <Alert severity="error">{error}</Alert>}
              <Button
                type="submit"
                variant="contained"
                size="large"
                disabled={busy}
                sx={{ py: 1.25, fontSize: 16 }}
              >
                Log in
              </Button>
              <Link component="button" type="button" underline="hover" onClick={() => setForgotOpen(true)} sx={{ alignSelf: 'center', fontSize: 14 }}>
                Forgotten password?
              </Link>
              <Divider />
              <Button
                component={RouterLink}
                to="/signup"
                variant="outlined"
                size="large"
              >
                Create new account
              </Button>
            </Stack>
          </CardContent>
        </Card>
      </Box>

      <Dialog open={forgotOpen} onClose={() => setForgotOpen(false)} maxWidth="xs" fullWidth>
        <DialogTitle>Forgotten password?</DialogTitle>
        <DialogContent>
          <Typography variant="body2">
            Resetting a password by email is not available yet. Please contact the app’s developer or your mess manager to get
            back into your account.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setForgotOpen(false)}>OK</Button>
        </DialogActions>
      </Dialog>
    </AuthFrame>
  )
}
