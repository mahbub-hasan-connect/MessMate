import HomeWorkRoundedIcon from '@mui/icons-material/HomeWorkRounded'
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
import { AuthFooter } from '../components/AuthLayout'
import { BRAND_BLUE, BRAND_BUTTON_GRADIENT, BRAND_GRADIENT, BRAND_INK } from '../brand'

/** Rounded, softly filled inputs for the login card. */
const INPUT_SX = { '& .MuiOutlinedInput-root': { borderRadius: 3, bgcolor: '#f5f9ff' }, '& .MuiInputAdornment-root': { color: BRAND_BLUE } }

/**
 * The first screen, a simple login in MessMate's own azure style: the app name and one line on the left,
 * and a glassy card on the right with email, password, Log in, "Forgotten password?" and, under
 * "New to MessMate?", an outlined "Create new account" button that opens the sign-up form.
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
    <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, display: 'flex', flexDirection: 'column', position: 'relative', overflow: 'hidden' }}>
      {/* Soft azure circles behind the content. */}
      <Box sx={{ position: 'absolute', width: 520, height: 520, borderRadius: '50%', top: -180, left: -160, background: 'radial-gradient(circle, rgba(14,165,233,0.18), transparent 70%)' }} />
      <Box sx={{ position: 'absolute', width: 460, height: 460, borderRadius: '50%', bottom: -160, right: -120, background: 'radial-gradient(circle, rgba(29,111,216,0.16), transparent 70%)' }} />

      <Box
        sx={{
          flex: 1,
          display: 'flex',
          flexDirection: { xs: 'column', md: 'row' },
          alignItems: 'center',
          justifyContent: 'center',
          gap: { xs: 4, md: 12 },
          px: 2,
          py: { xs: 5, md: 0 },
          position: 'relative',
        }}
      >
        <Box sx={{ maxWidth: 460, textAlign: { xs: 'center', md: 'left' } }}>
          <Stack direction="row" spacing={1.5} sx={{ alignItems: 'center', justifyContent: { xs: 'center', md: 'flex-start' } }}>
            <Box
              sx={{
                width: 52,
                height: 52,
                borderRadius: 3,
                display: 'grid',
                placeItems: 'center',
                color: 'common.white',
                background: BRAND_BUTTON_GRADIENT,
                boxShadow: '0 8px 20px rgba(29, 111, 216, 0.35)',
              }}
            >
              <HomeWorkRoundedIcon />
            </Box>
            <Typography variant="h3" sx={{ color: BRAND_INK, fontWeight: 800, letterSpacing: -0.5, fontSize: { xs: '2.2rem', md: '2.8rem' } }}>
              Mess<Box component="span" sx={{ color: BRAND_BLUE }}>Mate</Box>
            </Typography>
          </Stack>
          <Typography variant="h6" sx={{ color: BRAND_INK, opacity: 0.8, fontWeight: 400, mt: 2, lineHeight: 1.45, fontSize: { xs: '1.05rem', md: '1.3rem' } }}>
            Meals, bazar, rent and bills of your mess, settled in one place.
          </Typography>
        </Box>

        <Box sx={{ width: '100%', maxWidth: 380 }}>
          <Card
            sx={{
              borderRadius: 4,
              bgcolor: 'rgba(255, 255, 255, 0.85)',
              backdropFilter: 'blur(8px)',
              border: '1px solid rgba(29, 111, 216, 0.12)',
              boxShadow: '0 20px 50px rgba(15, 42, 74, 0.12)',
            }}
          >
            <CardContent sx={{ p: 3 }}>
              <Typography variant="h6" sx={{ fontWeight: 700, color: BRAND_INK }}>
                Welcome back
              </Typography>
              <Typography variant="body2" color="text.secondary" sx={{ mb: 2.5 }}>
                Log in to your mess.
              </Typography>
              <Stack component="form" spacing={2} onSubmit={submit}>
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
                  sx={{ borderRadius: 99, fontWeight: 700, textTransform: 'none', fontSize: 16, py: 1.2, background: BRAND_BUTTON_GRADIENT, boxShadow: '0 8px 20px rgba(29, 111, 216, 0.3)' }}
                >
                  Log in
                </Button>
                <Link component="button" type="button" underline="hover" onClick={() => setForgotOpen(true)} sx={{ alignSelf: 'flex-end', fontSize: 13, mt: '4px !important' }}>
                  Forgotten password?
                </Link>
                <Divider sx={{ color: 'text.secondary', fontSize: 13 }}>New to MessMate?</Divider>
                <Button
                  component={RouterLink}
                  to="/signup"
                  variant="outlined"
                  size="large"
                  sx={{ borderRadius: 99, fontWeight: 700, textTransform: 'none', borderWidth: 2, '&:hover': { borderWidth: 2 } }}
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
