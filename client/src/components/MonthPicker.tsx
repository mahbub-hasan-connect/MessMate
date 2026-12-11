import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'
import { IconButton, Stack, Typography } from '@mui/material'
import { useApp } from '../auth/AppContext'
import { monthLabel } from '../format'

export function MonthPicker() {
  const { year, month, setMonth } = useApp()

  const shift = (delta: number) => {
    const date = new Date(year, month - 1 + delta, 1)
    setMonth(date.getFullYear(), date.getMonth() + 1)
  }

  return (
    <Stack direction="row" sx={{ alignItems: 'center' }}>
      <IconButton color="inherit" onClick={() => shift(-1)} aria-label="Previous month">
        <ChevronLeftIcon />
      </IconButton>
      <Typography sx={{ minWidth: 130, textAlign: 'center' }}>{monthLabel(year, month)}</Typography>
      <IconButton color="inherit" onClick={() => shift(1)} aria-label="Next month">
        <ChevronRightIcon />
      </IconButton>
    </Stack>
  )
}
