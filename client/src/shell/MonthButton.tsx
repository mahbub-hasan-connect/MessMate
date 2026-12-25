import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import { Box, IconButton, Paper, Typography } from '@mui/material'
import { useApp } from '../auth/AppContext'
import { longDay, monthLabel, todayIso } from '../format'

/** The month everything on screen is about, with arrows to the months before and after. */
export function MonthButton() {
  const { year, month, setMonth } = useApp()
  const today = new Date()
  const running = today.getFullYear() === year && today.getMonth() + 1 === month
  const full = running ? longDay(todayIso()) : monthLabel(year, month)
  const shift = (by: number) => {
    const date = new Date(year, month - 1 + by, 1)
    setMonth(date.getFullYear(), date.getMonth() + 1)
  }
  return (
    <Paper variant="outlined" sx={{ display: 'flex', alignItems: 'center', borderRadius: '14px', flexShrink: 0 }}>
      <IconButton size="small" aria-label="Previous month" onClick={() => shift(-1)}>
        <ChevronLeftIcon />
      </IconButton>
      <Typography variant="body2" sx={{ fontWeight: 600, textAlign: 'center', minWidth: { xs: 64, sm: 112 } }}>
        <Box component="span" sx={{ display: { xs: 'none', sm: 'inline' } }}>
          {full}
        </Box>
        <Box component="span" sx={{ display: { sm: 'none' } }}>
          {new Date(year, month - 1).toLocaleString('en-US', { month: 'short', year: '2-digit' })}
        </Box>
      </Typography>
      <IconButton size="small" aria-label="Next month" onClick={() => shift(1)}>
        <ChevronRightIcon />
      </IconButton>
    </Paper>
  )
}
