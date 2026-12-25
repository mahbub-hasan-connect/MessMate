import { Alert, Box, CircularProgress } from '@mui/material'

/** What shows until the first data is here: a spinner, or why it failed. */
export const fullPageState = (error: string | null) => (
  <Box sx={{ display: 'grid', placeItems: 'center', minHeight: '100vh', p: 3 }}>{error ? <Alert severity="error">{error}</Alert> : <CircularProgress />}</Box>
)
