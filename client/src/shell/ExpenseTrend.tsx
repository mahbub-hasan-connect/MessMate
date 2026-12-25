import { Box, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material'
import { useTheme } from '@mui/material/styles'
import { LineChart, lineClasses } from '@mui/x-charts/LineChart'
import { useState } from 'react'
import type { Dashboard } from '../api/types'
import { lastDayToShow, runningTotals } from '../compare'
import { taka } from '../format'
import { Panel } from './ui'

/** Approved bazar of this month (filled) against last month (dashed), as a running total or day by day. */
export function ExpenseTrend({ current, previous, tone }: { current: Dashboard; previous: Dashboard; tone: 'primary' | 'secondary' }) {
  const theme = useTheme()
  const [view, setView] = useState<'total' | 'day'>('total')
  const color = theme.palette[tone].main
  const days = (d: Dashboard) => new Date(d.year, d.month, 0).getDate()
  const length = Math.max(days(current), days(previous))
  const until = lastDayToShow(current.year, current.month)
  const values = (d: Dashboard, last: number) => {
    if (view === 'total') return runningTotals(d.dailyBazar, length, last)
    const byDay = new Map(d.dailyBazar.map((x) => [Number(x.date.slice(8)), x.amount]))
    return Array.from({ length }, (_, i) => (i + 1 <= last ? (byDay.get(i + 1) ?? 0) : null))
  }
  const hasLast = previous.totalBazar > 0
  const format = (v: number | null) => (v === null ? '–' : taka(v))

  return (
    <Panel
      title="Expense Trend"
      action={
        <ToggleButtonGroup size="small" exclusive value={view} onChange={(_, v) => v && setView(v)} aria-label="How to show spending">
          <ToggleButton value="total">Running total</ToggleButton>
          <ToggleButton value="day">Per day</ToggleButton>
        </ToggleButtonGroup>
      }
    >
      {current.totalBazar <= 0 && !hasLast ? (
        <Typography color="text.secondary" sx={{ py: 10, textAlign: 'center' }}>No approved bazar yet.</Typography>
      ) : (
        <Box>
          <LineChart
            height={260}
            margin={{ left: 0, right: 16, top: 8, bottom: 0 }}
            grid={{ horizontal: true }}
            xAxis={[{ data: Array.from({ length }, (_, i) => i + 1), scaleType: 'linear', min: 1, max: length, valueFormatter: (v: number, c) => (c.location === 'tooltip' ? `Day ${v}` : String(v)) }]}
            yAxis={[{ min: 0, width: 58, disableLine: true, disableTicks: true, valueFormatter: (v: number) => (v >= 1000 ? `${v / 1000}k` : String(v)) }]}
            series={[
              { id: 'current', label: 'This Month', data: values(current, until), color, area: true, curve: 'monotoneX', showMark: false, valueFormatter: format },
              ...(hasLast ? [{ id: 'previous', label: 'Last Month', data: values(previous, days(previous)), color: theme.palette.text.secondary, curve: 'monotoneX' as const, showMark: false, valueFormatter: format }] : []),
            ]}
            sx={{ [`& .${lineClasses.area}`]: { opacity: 0.16 }, '& [data-series="previous"]': { strokeDasharray: '6 5' } }}
          />
        </Box>
      )}
    </Panel>
  )
}
