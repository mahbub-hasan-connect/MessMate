import {
  Alert, Box, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, Divider, Link, Stack,
  TextField, Typography,
} from '@mui/material'
import { useState, type FormEvent } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { authApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'
import { AuthFooter } from '../components/AuthLayout'
import { BRAND_BLUE, BRAND_GRADIENT, BRAND_INK } from '../brand'

/**
 * The first screen, laid out like a social network's login: the app name and one line on the left,
 * and a simple card on the right with email, password, Log in, "Forgotten password?" and, under a line,
 * a green "Create new account" button that opens the sign-up form.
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
    <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, display: 'flex', flexDirection: 'column' }}>
      <Box
        sx={{
          flex: 1,
          display: 'flex',
          flexDirection: { xs: 'column', md: 'row' },
          alignItems: 'center',
          justifyContent: 'center',
          gap: { xs: 3, md: 10 },
          px: 2,
          py: { xs: 5, md: 0 },
        }}
      >
        <Box sx={{ maxWidth: 480, textAlign: { xs: 'center', md: 'left' } }}>
          <Typography variant="h2" sx={{ color: BRAND_BLUE, fontWeight: 800, letterSpacing: -1, fontSize: { xs: '2.6rem', md: '3.6rem' } }}>
            MessMate
          </Typography>
          <Typography variant="h5" sx={{ color: BRAND_INK, fontWeight: 400, mt: 1, lineHeight: 1.35, fontSize: { xs: '1.15rem', md: '1.6rem' } }}>
            Meals, bazar, rent and bills of your mess, settled in one place.
          </Typography>
        </Box>

        <Box sx={{ width: '100%', maxWidth: 400 }}>
          <Card sx={{ borderRadius: 3, boxShadow: '0 12px 40px rgba(29, 111, 216, 0.18)' }}>
            <CardContent sx={{ p: 2 }}>
              <Stack component="form" spacing={1.5} onSubmit={submit}>
                <TextField placeholder="Email address" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoFocus slotProps={{ htmlInput: { 'aria-label': 'Email' } }} />
                <TextField placeholder="Password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} required slotProps={{ htmlInput: { 'aria-label': 'Password' } }} />
                {error && <Alert severity="error">{error}</Alert>}
                <Button type="submit" variant="contained" size="large" disabled={busy} sx={{ fontWeight: 700, fontSize: 18, textTransform: 'none', py: 1.1 }}>
                  Log in
                </Button>
                <Link component="button" type="button" underline="hover" onClick={() => setForgotOpen(true)} sx={{ alignSelf: 'center', fontSize: 14 }}>
                  Forgotten password?
                </Link>
                <Divider />
                <Button
                  component={RouterLink}
                  to="/signup"
                  variant="contained"
                  size="large"
                  sx={{
                    alignSelf: 'center',
                    bgcolor: '#42b72a',
                    '&:hover': { bgcolor: '#36a420' },
                    fontWeight: 700,
                    textTransform: 'none',
                    px: 3,
                  }}
                >
                  Create new account
                </Button>
              </Stack>
            </CardContent>
          </Card>
        </Box>
      </Box>
      <AuthFooter />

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
    </Box>
  )
}
