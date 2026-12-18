import { Box, Card, CardContent, Link, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import HomeWorkRoundedIcon from '@mui/icons-material/HomeWorkRounded'
import { BRAND_BLUE, BRAND_BUTTON_GRADIENT, BRAND_GRADIENT, BRAND_INK } from '../brand'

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
 * Frame for the sign-up page: the light gradient, the MessMate logo and name (back to log in) and one white
 * card with a title and a short line under it.
 */
export function AuthLayout({ title, subtitle, maxWidth, children }: { title: string; subtitle?: string; maxWidth: number; children: ReactNode }) {
  return (
    <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, p: 2, display: 'flex', flexDirection: 'column', alignItems: 'center' }}>
      <Link component={RouterLink} to="/" underline="none" sx={{ mt: 3, mb: 2, display: 'flex', alignItems: 'center', gap: 1.25 }}>
        <Box sx={{ width: 40, height: 40, borderRadius: 2.5, display: 'grid', placeItems: 'center', color: 'common.white', background: BRAND_BUTTON_GRADIENT }}>
          <HomeWorkRoundedIcon fontSize="small" />
        </Box>
        <Typography variant="h4" sx={{ fontWeight: 800, letterSpacing: -0.5, color: BRAND_INK }}>
          Mess<Box component="span" sx={{ color: BRAND_BLUE }}>Mate</Box>
        </Typography>
      </Link>
      <Card sx={{ width: '100%', maxWidth, borderRadius: 4, border: '1px solid rgba(29, 111, 216, 0.12)', boxShadow: '0 20px 50px rgba(15, 42, 74, 0.12)' }}>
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
