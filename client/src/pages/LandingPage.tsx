import GroupAddIcon from '@mui/icons-material/GroupAdd'
import HomeWorkIcon from '@mui/icons-material/HomeWork'
import { Box, Button, Card, CardContent, Container, Grid, Stack, Typography } from '@mui/material'
import { Link as RouterLink } from 'react-router-dom'

const features = [
  { title: 'Meals & meal rate', text: 'Daily meal counts for everyone, a live meal rate and each member’s balance.' },
  { title: 'Bazar with item names', text: 'Bazar memos with item suggestions, so “Rice” is always one item in the charts.' },
  { title: 'Rent & bills', text: 'Flat rent, gas, electricity and cook bills split equally or with custom amounts, with paid / due per member.' },
  { title: 'Private by default', text: 'Members see the shared meal account only. Personal details, rent and bills stay between each member and the manager.' },
]

/** First screen for visitors: what MessMate is, and two ways in. */
export function LandingPage() {
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <Box sx={{ bgcolor: 'primary.main', color: 'primary.contrastText', py: { xs: 6, md: 10 } }}>
        <Container maxWidth="md">
          <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center', mb: 6 }}>
            <Typography variant="h5" sx={{ fontWeight: 800 }}>
              MessMate
            </Typography>
            <Button component={RouterLink} to="/signin" color="inherit" variant="outlined">
              Sign in
            </Button>
          </Stack>
          <Typography variant="h3" sx={{ fontWeight: 800, mb: 2 }}>
            Run your mess without the notebook.
          </Typography>
          <Typography variant="h6" sx={{ fontWeight: 400, opacity: 0.9, mb: 4, maxWidth: 640 }}>
            MessMate keeps a shared mess’s meals, bazar, deposits, rent and bills in one place, and settles every member’s
            balance at the end of the month.
          </Typography>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <Button component={RouterLink} to="/signup?mode=create" size="large"
              variant="contained"
              startIcon={<HomeWorkIcon />}
              sx={{ bgcolor: 'common.white', color: 'primary.main', '&:hover': { bgcolor: 'grey.100' } }}
            >
              Create a mess
            </Button>
            <Button
              component={RouterLink}
              to="/signup?mode=join"
              size="large"
              variant="outlined"
              color="inherit"
              startIcon={<GroupAddIcon />}
            >
              Join a mess
            </Button>
          </Stack>
        </Container>
      </Box>
      <Container maxWidth="md" sx={{ py: 6 }}>
        <Grid container spacing={2}>
          {features.map((f) => (
            <Grid key={f.title} size={{ xs: 12, sm: 6 }}>
              <Card variant="outlined" sx={{ height: '100%' }}>
                <CardContent>
                  <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                    {f.title}
                  </Typography>
                  <Typography variant="body2" color="text.secondary">
                    {f.text}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
        <Typography variant="body2" color="text.secondary" sx={{ mt: 4, textAlign: 'center' }}>
          The manager creates the mess and shares its join code. Members join with the code and accept the mess rules.
        </Typography>
      </Container>
    </Box>
  )
}
