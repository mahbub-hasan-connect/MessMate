import ArrowBackIcon from '@mui/icons-material/ArrowBack'
import DarkModeIcon from '@mui/icons-material/DarkMode'
import LightModeIcon from '@mui/icons-material/LightMode'
import { Box, Button, Card, CardContent, Stack, Switch, Typography } from '@mui/material'
import { useEffect, type ReactNode } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import { useApp } from '../auth/AppContext'
import { Backdrop } from '../shell/ui'
import { useThemeMode } from '../shell/themeMode'
import { SiteFooter } from './SiteFooter'

/** The blue page behind log in, sign up and choosing a mess, with the light / dark switch on top and, for visitors, the way back home. */
export function AuthFrame({ children }: { children: ReactNode }) {
  const { isSignedIn } = useApp()
  // The home page is long: without this, its scroll position stays when a visitor opens log in.
  useEffect(() => {
    window.scrollTo({ top: 0 })
  }, [])

  return (
    <Box sx={{ position: 'relative', minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
      <Backdrop />
      <Box component="header" sx={{ position: 'relative', display: 'flex', alignItems: 'center', px: { xs: 1.5, md: 3 }, pt: 1.5 }}>
        {!isSignedIn && <Button component={RouterLink} to="/" startIcon={<ArrowBackIcon />}>Home</Button>}
        <Box sx={{ flexGrow: 1 }} />
        <ModeSwitch />
      </Box>
      <Box component="main" sx={{ position: 'relative', flexGrow: 1, display: 'flex', flexDirection: 'column', alignItems: 'center', px: 2, pb: 4 }}>
        {children}
      </Box>
      <SiteFooter />
    </Box>
  )
}

/** Light or dark, as an icon and a switch. */
export function ModeSwitch() {
  const { mode, setMode } = useThemeMode()
  return (
    <Stack direction="row" sx={{ alignItems: 'center' }}>
      {mode === 'light' ? <LightModeIcon fontSize="small" sx={{ color: '#e09a2b' }} /> : <DarkModeIcon fontSize="small" color="primary" />}
      <Switch checked={mode === 'dark'} onChange={(e) => setMode(e.target.checked ? 'dark' : 'light')} slotProps={{ input: { 'aria-label': 'Dark mode' } }} />
    </Stack>
  )
}

/** The app's name with its line, as in the sidebar. */
export function AuthName({ size }: { size: number | object }) {
  return (
    <>
      <Typography sx={{ fontWeight: 800, fontSize: size, lineHeight: 1.1 }}>MessMate</Typography>
      <Typography variant="body2" color="text.secondary">Eat • Share • Manage</Typography>
    </>
  )
}

/** The app's name above one white card with a title: sign up, first profile, choosing a mess. */
export function AuthLayout({ title, subtitle, maxWidth, children }: { title: string; subtitle?: string; maxWidth: number; children: ReactNode }) {
  return (
    <AuthFrame>
      <Box sx={{ textAlign: 'center', mb: 2.5 }}>
        <AuthName size={34} />
      </Box>
      <Card variant="outlined" sx={{ width: '100%', maxWidth, borderRadius: '18px' }}>
        <CardContent sx={{ p: { xs: 2, sm: 3 } }}>
          <Box sx={{ borderLeft: 5, borderColor: 'primary.main', borderRadius: '3px', pl: 2, mb: 3 }}>
            <Typography variant="h5" component="h1" sx={{ fontWeight: 800 }}>
              {title}
            </Typography>
            {subtitle && <Typography color="text.secondary">{subtitle}</Typography>}
          </Box>
          {children}
        </CardContent>
      </Card>
    </AuthFrame>
  )
}
