import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { Avatar, Box, Button, ButtonBase, Card, Chip, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography } from '@mui/material'
import { alpha, useTheme, type Theme } from '@mui/material/styles'
import { PieChart } from '@mui/x-charts/PieChart'
import { useState, type ReactNode } from 'react'
import type { Trend } from '../compare'
import { taka } from '../format'
import { MonthButton } from './MonthButton'
import { OTHERS_COLOR, chartColors } from './theme'

// The building blocks of every page, so they all look the same.

export type Tone = 'blue' | 'green' | 'purple' | 'orange' | 'red'

const toneColor = { blue: 'primary', green: 'success', purple: 'info', orange: 'warning', red: 'error' } as const

const tinted = (theme: Theme, tone: Tone) => {
  const color = theme.palette[toneColor[tone]].main
  const strong = theme.palette.mode === 'light' ? 1 : 1.6
  return { color, soft: alpha(color, 0.07 * strong), tile: alpha(color, 0.13 * strong), line: alpha(color, 0.2) }
}

/** Page title with a line under it; the month and the page's buttons on the right. */
export function PageHead({ title, subtitle, children }: { title: string; subtitle: string; children?: ReactNode }) {
  return (
    <Stack direction="row" sx={{ flexWrap: 'wrap', gap: 2, alignItems: 'center', mb: 2.5 }}>
      <Box sx={{ flexGrow: 1, borderLeft: 5, borderColor: 'primary.main', borderRadius: '3px', pl: 2.5 }}>
        <Typography variant="h5" component="h1" sx={{ fontWeight: 800 }}>
          {title}
        </Typography>
        <Typography color="text.secondary">{subtitle}</Typography>
      </Box>
      <MonthButton />
      {children}
    </Stack>
  )
}

/** A white card around a table or chart, with an icon + title row. */
export function Panel({ title, icon, action, children, id }: { title?: string; icon?: ReactNode; action?: ReactNode; children: ReactNode; id?: string }) {
  return (
    <Card variant="outlined" id={id} sx={{ p: 2, height: '100%', minWidth: 0, scrollMarginTop: 90 }}>
      {title && (
        <Stack direction="row" sx={{ alignItems: 'center', gap: 1.25, mb: 1.25, px: 0.5, minHeight: 36, flexWrap: 'wrap' }}>
          {icon && <Box sx={{ color: 'primary.main', display: 'flex' }}>{icon}</Box>}
          <Typography variant="h6" component="h2" sx={{ fontWeight: 700, flexGrow: 1, fontSize: 18 }}>
            {title}
          </Typography>
          {action}
        </Stack>
      )}
      {children}
    </Card>
  )
}

export const cardGrid = (columns: number) => ({
  display: 'grid',
  gap: 2,
  mb: 2,
  gridTemplateColumns: { xs: 'minmax(0,1fr)', sm: 'repeat(2, minmax(0,1fr))', lg: `repeat(${columns}, minmax(0,1fr))` },
})

/** A number with a square icon, on a tinted card with a soft wave in the corner. With onClick it is a button that opens or filters something. */
export function NumberCard(props: {
  label: string
  value: ReactNode
  icon: ReactNode
  tone: Tone
  trend?: Trend
  hint?: string
  /** Past months and this one, oldest first, for the small wave in the corner. */
  history?: number[]
  selected?: boolean
  onClick?: () => void
}) {
  const theme = useTheme()
  const { color, soft, tile, line } = tinted(theme, props.tone)
  const body = (
    <>
      {props.history ? <Wave values={props.history} color={color} /> : <Swoosh color={color} />}
      <Box sx={{ width: 56, height: 56, borderRadius: '14px', display: 'grid', placeItems: 'center', flexShrink: 0, position: 'relative', color, bgcolor: tile, '& svg': { fontSize: 32 } }}>
        {props.icon}
      </Box>
      <Box sx={{ minWidth: 0, position: 'relative' }}>
        <Typography variant="body2" sx={{ fontWeight: 500 }}>
          {props.label}
        </Typography>
        <Typography sx={{ fontWeight: 800, fontSize: 24, lineHeight: 1.25, color: 'text.primary' }}>{props.value}</Typography>
        {props.trend && <TrendText trend={props.trend} />}
        {props.hint && (
          <Typography variant="caption" color="text.secondary" component="div">
            {props.hint}
          </Typography>
        )}
      </Box>
    </>
  )
  const look = {
    position: 'relative',
    overflow: 'hidden',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'flex-start',
    gap: 2,
    p: 2,
    minHeight: 116,
    width: '100%',
    textAlign: 'left',
    borderRadius: '18px',
    border: 1,
    borderColor: props.selected ? color : line,
    background: `linear-gradient(${soft}, ${soft}), ${theme.palette.background.paper}`,
    boxShadow: props.selected ? `0 0 0 1px ${color}` : undefined,
    transition: 'transform .18s, box-shadow .18s',
    '@media (prefers-reduced-motion: reduce)': { transition: 'none' },
  } as const

  if (!props.onClick) return <Box sx={look}>{body}</Box>
  return (
    <ButtonBase
      onClick={props.onClick}
      aria-pressed={props.selected}
      sx={{ ...look, '&:hover': { transform: 'translateY(-3px)', boxShadow: `0 8px 20px ${alpha(color, 0.2)}` }, '&.Mui-focusVisible': { outline: `2px solid ${color}`, outlineOffset: 2 } }}
    >
      {body}
    </ButtonBase>
  )
}

function TrendText({ trend }: { trend: Trend }) {
  const percent = Math.round(trend.percent)
  const good = trend.moreIs === 'good' ? percent > 0 : percent < 0
  return (
    <Typography variant="caption" color="text.secondary" component="div">
      <Box component="span" sx={{ fontWeight: 700, color: percent === 0 ? 'text.secondary' : good ? 'success.main' : 'error.main' }}>
        {percent === 0 ? '→ 0%' : `${percent > 0 ? '↑' : '↓'} ${Math.abs(percent)}%`}
      </Box>{' '}
      from {trend.against}
    </Typography>
  )
}

/** The plain wave in the corner of a card. */
function Swoosh({ color }: { color: string }) {
  return (
    <Box component="svg" viewBox="0 0 200 60" preserveAspectRatio="none" aria-hidden sx={{ position: 'absolute', right: 0, bottom: 0, width: '70%', height: 52, color }}>
      <path d="M0 60C50 58 80 45 115 26s55-18 85-14v48z" fill="currentColor" opacity=".10" />
      <path d="M60 60c40-4 70-14 95-24s35-8 45-6v30z" fill="currentColor" opacity=".08" />
    </Box>
  )
}

/** The small filled line in the corner of a card: real totals of the last months. */
function Wave({ values, color }: { values: number[]; color: string }) {
  const top = Math.max(...values)
  if (values.length < 2 || top <= 0) return null
  const points = values.map((v, i) => `${(i / (values.length - 1)) * 100},${38 - (v / top) * 32}`)
  return (
    <Box component="svg" viewBox="0 0 100 40" preserveAspectRatio="none" aria-hidden sx={{ position: 'absolute', right: 0, bottom: 0, width: '34%', height: 40, opacity: 0.5 }}>
      <path d={`M0,40 L${points.join(' L')} L100,40 Z`} fill={alpha(color, 0.22)} />
      <path d={`M${points.join(' L')}`} fill="none" stroke={color} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
    </Box>
  )
}

const AVATAR_COLORS = ['#1766e0', '#6a3fd6', '#0b7d7a', '#b0386f', '#0b8250', '#4a5bc4', '#a85b0a', '#1b7fa8']

/** A round initial, always the same colour for the same person. */
export function MemberAvatar({ id, name, size = 34, color }: { id: string; name: string; size?: number; color?: string }) {
  const index = [...id].reduce((sum, c) => sum + c.charCodeAt(0), 0) % AVATAR_COLORS.length
  return <Avatar sx={{ width: size, height: size, fontSize: size * 0.42, fontWeight: 700, bgcolor: color ?? AVATAR_COLORS[index], color: color ? 'primary.contrastText' : '#fff' }}>{name.trim()[0]?.toUpperCase()}</Avatar>
}

/** A soft pill: Paid, Due, Pending... */
export function Pill({ label, tone }: { label: string; tone: Tone | 'grey' }) {
  const theme = useTheme()
  const color = tone === 'grey' ? theme.palette.text.secondary : theme.palette[toneColor[tone]].main
  return <Chip size="small" label={label} sx={{ fontWeight: 700, color, bgcolor: alpha(color, 0.14) }} />
}

export interface Slice {
  name: string
  value: number
  color?: string
}

/**
 * A donut with its names and shares beside it. Pointing at or clicking a name (or a slice) shows that
 * amount in the middle.
 */
export function Donut({ slices, unit = taka, empty }: { slices: Slice[]; unit?: (v: number) => string; empty: string }) {
  const theme = useTheme()
  const [picked, setPicked] = useState<number | null>(null)
  const total = slices.reduce((sum, s) => sum + s.value, 0)
  if (total <= 0) return <Typography color="text.secondary" sx={{ py: 8, textAlign: 'center' }}>{empty}</Typography>
  const palette = chartColors(theme.palette.mode)
  const colorOf = (s: Slice, i: number) => s.color ?? (s.name === 'Others' ? OTHERS_COLOR : palette[i % palette.length])
  const shown = picked !== null ? slices[picked] : undefined
  const share = (v: number) => `${Math.round((v / total) * 100)}%`

  return (
    <Stack direction="row" sx={{ alignItems: 'center', gap: 2, flexWrap: 'wrap', justifyContent: 'center' }}>
      <Box sx={{ position: 'relative', width: 200, height: 200 }}>
        <PieChart
          width={200}
          height={200}
          margin={{ top: 4, right: 4, bottom: 4, left: 4 }}
          hideLegend
          onItemClick={(_, item) => setPicked(item.dataIndex === picked ? null : item.dataIndex)}
          highlightedItem={picked === null ? null : { seriesId: 'donut', dataIndex: picked }}
          onHighlightChange={(item) => item?.dataIndex !== undefined && setPicked(item.dataIndex)}
          series={[
            {
              id: 'donut',
              innerRadius: 62,
              outerRadius: 92,
              paddingAngle: 1.5,
              cornerRadius: 3,
              highlightScope: { fade: 'global', highlight: 'item' },
              valueFormatter: (v) => `${unit(v.value)} (${share(v.value)})`,
              data: slices.map((s, i) => ({ id: i, value: s.value, label: s.name, color: colorOf(s, i) })),
            },
          ]}
        />
        <Box sx={{ position: 'absolute', inset: 0, display: 'grid', placeContent: 'center', textAlign: 'center', pointerEvents: 'none', px: 6 }}>
          <Typography variant="caption" color="text.secondary" noWrap sx={{ maxWidth: 104 }}>
            {shown?.name ?? 'Total'}
          </Typography>
          <Typography sx={{ fontWeight: 800 }}>{unit(shown?.value ?? total)}</Typography>
        </Box>
      </Box>
      <Stack sx={{ flex: '1 1 150px', minWidth: 150 }}>
        {slices.map((s, i) => (
          <ButtonBase
            key={s.name}
            onClick={() => setPicked(i === picked ? null : i)}
            onMouseEnter={() => setPicked(i)}
            onMouseLeave={() => setPicked(null)}
            sx={{ display: 'flex', gap: 1.25, px: 1, py: 0.6, borderRadius: '10px', justifyContent: 'flex-start', bgcolor: picked === i ? 'action.hover' : undefined }}
          >
            <Box sx={{ width: 13, height: 13, borderRadius: '50%', bgcolor: colorOf(s, i), flexShrink: 0 }} />
            <Typography variant="body2" sx={{ flexGrow: 1, textAlign: 'left' }}>
              {s.name}
            </Typography>
            <Typography variant="body2" sx={{ fontWeight: 700 }}>
              {unit === taka ? share(s.value) : unit(s.value)}
            </Typography>
          </ButtonBase>
        ))}
      </Stack>
    </Stack>
  )
}

/** The tall tinted card beside a table: an icon, a headline, a line of text and maybe a button. */
export function SideCard({ tone, icon, title, children, art }: { tone: Tone; icon?: ReactNode; title: ReactNode; children?: ReactNode; art?: ReactNode }) {
  const { color, tile, line } = tinted(useTheme(), tone)
  return (
    <Box sx={{ position: 'relative', overflow: 'hidden', minHeight: 250, height: '100%', p: 3, pb: art ? 14 : 3, borderRadius: '18px', border: 1, borderColor: line, bgcolor: 'background.paper', backgroundImage: `linear-gradient(${tile}, ${tile})`, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', textAlign: 'center' }}>
      <Box component="svg" viewBox="0 0 160 90" aria-hidden sx={{ position: 'absolute', right: 0, bottom: 0, width: 170, color }}>
        <path d="M0 90c8-26 30-34 52-30 14-30 40-14 60-26 12-20 30-30 48-30v86z" fill="currentColor" opacity=".13" />
      </Box>
      <Box sx={{ color, display: 'flex', mb: 1.5, '& svg': { fontSize: 60 } }}>{icon ?? <CheckCircleIcon />}</Box>
      <Typography component="h2" sx={{ fontWeight: 800, fontSize: 21, lineHeight: 1.3 }}>{title}</Typography>
      <Box sx={{ position: 'relative', mt: 1 }}>{children}</Box>
      {art}
    </Box>
  )
}

/** Put on a TableContainer: the designs' table with thin lines all around. */
export const gridTable = {
  border: 1,
  borderColor: 'divider',
  borderRadius: '12px',
  '& .MuiTableCell-root': { py: 1.2, borderColor: 'divider', fontSize: 15 },
  '& .MuiTableCell-root:not(:last-child)': { borderRight: 1, borderRightColor: 'divider' },
  '& tbody tr:last-child .MuiTableCell-root': { borderBottom: 0 },
} as const

/** Table on the left, tinted card on the right. */
export const withSide = { display: 'grid', gap: 2, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,2.3fr) minmax(0,1fr)' }, alignItems: 'start' } as const

/** The wide tinted line at the bottom of a page. */
export function InfoBar({ icon, children }: { icon: ReactNode; children: ReactNode }) {
  const { tile, line } = tinted(useTheme(), 'blue')
  return (
    <Box sx={{ position: 'relative', overflow: 'hidden', display: 'flex', alignItems: 'center', gap: 2, mt: 2, px: 2.5, py: 1.75, borderRadius: '16px', border: 1, borderColor: line, bgcolor: tile }}>
      <Box sx={{ color: 'primary.main', display: 'flex' }}>{icon}</Box>
      {children}
    </Box>
  )
}

/** Soft blue waves behind the page. */
export function Backdrop() {
  return (
    <Box aria-hidden sx={{ position: 'absolute', inset: 0, overflow: 'hidden', pointerEvents: 'none', color: 'primary.main', opacity: (t) => (t.palette.mode === 'light' ? 1 : 0.5) }}>
      <Box component="svg" viewBox="0 0 900 260" preserveAspectRatio="none" sx={{ position: 'absolute', top: 0, right: 0, width: '75%', height: 270 }}>
        <path d="M150 260C330 250 380 160 470 90S700 10 760 0h140v200c-90-60-170-20-260 20s-300 50-490 40z" fill="currentColor" opacity=".07" />
        <path d="M420 230c120-20 150-110 260-130s150 20 220-40v150c-110-50-190 20-280 30s-140 0-200-10z" fill="currentColor" opacity=".06" />
      </Box>
      <Box component="svg" viewBox="0 0 700 220" preserveAspectRatio="none" sx={{ position: 'absolute', bottom: 0, right: 0, width: '55%', height: 220 }}>
        <path d="M0 220C120 120 220 90 330 120S560 60 700 20v200z" fill="currentColor" opacity=".05" />
      </Box>
    </Box>
  )
}

export interface Question {
  title: string
  text: string
  button: string
  /** Asks for a short text too, e.g. why a bazar is rejected. */
  reason?: string
  onYes: (reason: string) => void
}

/** "Are you sure?" in the app's own look. */
export function AskDialog({ question, onClose }: { question: Question | null; onClose: () => void }) {
  const [reason, setReason] = useState('')
  const close = () => {
    setReason('')
    onClose()
  }
  return (
    <Dialog open={question !== null} onClose={close} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 700 }}>{question?.title}</DialogTitle>
      <DialogContent>
        <Typography color="text.secondary">{question?.text}</Typography>
        {question?.reason && <TextField autoFocus fullWidth size="small" label={question.reason} value={reason} onChange={(e) => setReason(e.target.value)} sx={{ mt: 2 }} />}
      </DialogContent>
      <DialogActions>
        <Button onClick={close}>Cancel</Button>
        <Button
          variant="contained"
          color="error"
          disabled={Boolean(question?.reason) && !reason.trim()}
          onClick={() => {
            question?.onYes(reason.trim())
            close()
          }}
        >
          {question?.button}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
