import { Alert, Box, Button, Card, CardContent, Link, Stack, TextField, Typography } from '@mui/material'
import { useState, type FormEvent } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { authApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'

export function SignInPage() {
  const { signIn } = useApp()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      signIn((await authApi.login(email, password)).token)
      navigate('/', { replace: true })
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not sign in.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', bgcolor: 'grey.100', p: 2 }}>
      <Card sx={{ width: 380 }}>
        <CardContent>
          <Typography variant="h5" sx={{ fontWeight: 700 }}>
            Sign in to MessMate
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            New here? <Link component={RouterLink} to="/signup?mode=create">Create a mess</Link> or{' '}
            <Link component={RouterLink} to="/signup?mode=join">join one</Link>.
          </Typography>
          <Stack component="form" spacing={2} onSubmit={submit}>
            <TextField label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoFocus />
            <TextField label="Password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} required />
            {error && <Alert severity="error">{error}</Alert>}
            <Button type="submit" variant="contained" disabled={busy}>
              Sign in
            </Button>
            <Button component={RouterLink} to="/" size="small">
              Back to home
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}
