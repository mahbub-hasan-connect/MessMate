import { Box, Card, CardContent, Link, Tab, Tabs, ThemeProvider, Typography, createTheme, type Theme } from '@mui/material'
import type { ReactNode } from 'react'
import { Link as RouterLink, useNavigate } from 'react-router-dom'
import { BRAND_BLUE, BRAND_GRADIENT, BRAND_INK } from '../brand'

/** The app theme with the blue of the signed-out pages as its main colour. */
const blueTheme = (outer: Theme) => createTheme(outer, { palette: { primary: { main: BRAND_BLUE } } })

/**
 * Frame for the two account pages: the gradient background, the MessMate name (back to home)
 * and a card with "Sign in" and "Sign up" tabs on top.
 */
export function AuthLayout({ tab, maxWidth, children }: { tab: 'signin' | 'signup'; maxWidth: number; children: ReactNode }) {
  const navigate = useNavigate()
  return (
    <ThemeProvider theme={blueTheme}>
      <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, p: 2, display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
        <Link component={RouterLink} to="/" underline="none" sx={{ color: BRAND_INK, mt: 3, mb: 2 }}>
          <Typography variant="h5" sx={{ fontWeight: 800, letterSpacing: 0.5 }}>
            MessMate
          </Typography>
        </Link>
        <Card sx={{ width: '100%', maxWidth, mb: 4, borderRadius: 3, boxShadow: '0 12px 40px rgba(29, 111, 216, 0.15)' }}>
          <Tabs value={tab} onChange={(_, value) => navigate(`/${value}`)} variant="fullWidth" sx={{ borderBottom: 1, borderColor: 'divider' }}>
            <Tab value="signin" label="Sign in" />
            <Tab value="signup" label="Sign up" />
          </Tabs>
          <CardContent sx={{ p: { xs: 2, sm: 3 } }}>{children}</CardContent>
        </Card>
      </Box>
    </ThemeProvider>
  )
}
