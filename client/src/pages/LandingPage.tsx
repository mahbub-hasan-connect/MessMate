import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import LockOutlinedIcon from '@mui/icons-material/LockOutlined'
import ReceiptLongOutlinedIcon from '@mui/icons-material/ReceiptLongOutlined'
import RestaurantOutlinedIcon from '@mui/icons-material/RestaurantOutlined'
import ShoppingBasketOutlinedIcon from '@mui/icons-material/ShoppingBasketOutlined'
import { Box, Button, Container, Grid, Stack, Typography } from '@mui/material'
import { Link as RouterLink } from 'react-router-dom'
import { BRAND_GRADIENT } from '../brand'

const features = [
  { icon: <RestaurantOutlinedIcon />, title: 'Meals & meal rate', text: 'Daily meal counts, a live meal rate and every member’s balance.' },
  { icon: <ShoppingBasketOutlinedIcon />, title: 'Bazar', text: 'Bazar memos with item suggestions, so one item is always one name.' },
  { icon: <ReceiptLongOutlinedIcon />, title: 'Rent & bills', text: 'Rent and bills split equally or with custom amounts, with paid / due.' },
  { icon: <LockOutlinedIcon />, title: 'Private', text: 'Personal details, rent and bills stay between a member and the manager.' },
]

const YEAR = new Date().getFullYear()

/** First screen for visitors: what MessMate is, and one button that leads to sign in / sign up. */
export function LandingPage() {
  return (
    <Box sx={{ minHeight: '100vh', background: BRAND_GRADIENT, color: 'common.white', display: 'flex', flexDirection: 'column' }}>
      <Container maxWidth="md" sx={{ pt: 4 }}>
        <Typography variant="h5" sx={{ fontWeight: 800, letterSpacing: 0.5 }}>
          MessMate
        </Typography>
      </Container>

      <Container maxWidth="md" sx={{ flex: 1, display: 'flex', flexDirection: 'column', justifyContent: 'center', py: { xs: 6, md: 8 } }}>
        <Typography variant="h2" sx={{ fontWeight: 800, mb: 2, fontSize: { xs: '2.4rem', md: '3.6rem' }, lineHeight: 1.1 }}>
          Run your mess
          <br />
          without the notebook.
        </Typography>
        <Typography variant="h6" sx={{ fontWeight: 400, opacity: 0.9, mb: 5, maxWidth: 600 }}>
          Meals, bazar, deposits, rent and bills in one place, with every member’s balance settled at the end of the month.
        </Typography>
        <Box>
          <Button
            component={RouterLink}
            to="/signup"
            size="large"
            variant="contained"
            endIcon={<ArrowForwardIcon />}
            sx={{
              bgcolor: 'common.white',
              color: '#1e3a8a',
              fontWeight: 700,
              px: 4,
              py: 1.5,
              borderRadius: 99,
              boxShadow: '0 10px 30px rgba(15, 23, 42, 0.3)',
              '&:hover': { bgcolor: 'grey.100' },
            }}
          >
            Get started
          </Button>
        </Box>

        <Grid container spacing={2} sx={{ mt: { xs: 6, md: 8 } }}>
          {features.map((f) => (
            <Grid key={f.title} size={{ xs: 12, sm: 6, md: 3 }}>
              <Box
                sx={{
                  height: '100%',
                  p: 2.5,
                  borderRadius: 3,
                  bgcolor: 'rgba(255, 255, 255, 0.12)',
                  border: '1px solid rgba(255, 255, 255, 0.25)',
                  backdropFilter: 'blur(8px)',
                }}
              >
                <Stack direction="row" spacing={1} sx={{ alignItems: 'center', mb: 1 }}>
                  {f.icon}
                  <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                    {f.title}
                  </Typography>
                </Stack>
                <Typography variant="body2" sx={{ opacity: 0.85 }}>
                  {f.text}
                </Typography>
              </Box>
            </Grid>
          ))}
        </Grid>
      </Container>

      <Box component="footer" sx={{ borderTop: '1px solid rgba(255, 255, 255, 0.2)', py: 3 }}>
        <Container maxWidth="md">
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} sx={{ justifyContent: 'space-between', opacity: 0.85 }}>
            <Typography variant="body2">Developed by M Hasan</Typography>
            <Typography variant="body2">© {YEAR} MessMate</Typography>
          </Stack>
        </Container>
      </Box>
    </Box>
  )
}
