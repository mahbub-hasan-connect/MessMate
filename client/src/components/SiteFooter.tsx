import { Box, Link, Typography } from '@mui/material'

const YEAR = new Date().getFullYear()

/** Copyright on the left, the developer on the right. */
export function SiteFooter() {
  return (
    <Box component="footer" sx={{ position: 'relative', borderTop: 1, borderColor: 'divider' }}>
      <Box sx={{ maxWidth: 1160, mx: 'auto', px: { xs: 2, md: 3 }, py: 2, fontSize: { xs: 13, sm: 14 }, color: 'text.secondary', display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', columnGap: 2, rowGap: 0.5 }}>
        <Typography sx={{ fontSize: 'inherit' }}>
          © {YEAR} MessMate
        </Typography>
        <Typography sx={{ fontSize: 'inherit' }}>
          Developed by{' '}
          <Link href="https://github.com/mahbub-hasan-connect" target="_blank" rel="noopener noreferrer" underline="hover" sx={{ fontWeight: 600 }}>
            Mahbub Hasan
          </Link>
        </Typography>
      </Box>
    </Box>
  )
}
