import { Box, Card, CardContent, Link, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import { BRAND_BLUE, BRAND_GRADIENT } from '../brand'

const YEAR = new Date().getFullYear()

/** The small footer under the sign-in and sign-up cards. */
export function AuthFooter() {
  return (
    <Typography variant="caption" component="footer" sx={{ display: 'block', textAlign: 'center', color: 'text.secondary', py: 2 }}>
      © {YEAR} MessMate · Developed by Md. Mahbub Hasan
    </Typography>
  )
}

/**
 * Frame for the sign-up page: the light gradient, the MessMate name (back to sign in) and one white card
 * with a title and a short line under it, like a social network's "Create a new account" card.
 */
export function AuthLayout({ title, subtitle, maxWidth, children }: { title: string; subtitle?: string; maxWidth: number; children: ReactNode }) {
  return (
    <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, p: 2, display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
      <Link component={RouterLink} to="/" underline="none" sx={{ color: BRAND_BLUE, mt: 3, mb: 2 }}>
        <Typography variant="h4" sx={{ fontWeight: 800, letterSpacing: -0.5 }}>
          MessMate
        </Typography>
      </Link>
      <Card sx={{ width: '100%', maxWidth, borderRadius: 3, boxShadow: '0 12px 40px rgba(29, 111, 216, 0.15)' }}>
        <Box sx={{ px: { xs: 2, sm: 3 }, pt: 2.5, pb: 1.5, borderBottom: 1, borderColor: 'divider' }}>
          <Typography variant="h5" sx={{ fontWeight: 800 }}>
            {title}
          </Typography>
          {subtitle && (
            <Typography variant="body2" color="text.secondary">
              {subtitle}
            </Typography>
          )}
        </Box>
        <CardContent sx={{ p: { xs: 2, sm: 3 } }}>{children}</CardContent>
      </Card>
      <AuthFooter />
    </Box>
  )
}
