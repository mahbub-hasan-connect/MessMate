import { Alert, Box, Button, Card, CardContent, Stack, Tab, Tabs, TextField, Typography } from '@mui/material'
import { useState, type FormEvent } from 'react'
import { authApi } from '../api/endpoints'
import { useApp } from '../auth/AppContext'

export function AuthPage() {
  const { signIn } = useApp()
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const result = mode === 'login' ? await authApi.login(email, password) : await authApi.register(email, password)
      signIn(result.token)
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
            MessMate
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
            Meals, bazar and month-end accounts for your mess.
          </Typography>
          <Tabs value={mode} onChange={(_, value) => setMode(value)} sx={{ mb: 2 }}>
            <Tab value="login" label="Sign in" />
            <Tab value="register" label="Create account" />
          </Tabs>
          <Stack component="form" spacing={2} onSubmit={submit}>
            <TextField label="Email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
            <TextField
              label="Password"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              helperText={mode === 'register' ? 'At least 8 characters, with upper case, lower case and a digit.' : undefined}
              required
            />
            {error && <Alert severity="error">{error}</Alert>}
            <Button type="submit" variant="contained" disabled={busy}>
              {mode === 'login' ? 'Sign in' : 'Create account'}
            </Button>
          </Stack>
        </CardContent>
      </Card>
    </Box>
  )
}
