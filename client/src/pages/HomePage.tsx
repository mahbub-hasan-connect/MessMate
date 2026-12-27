import ArrowForwardIcon from '@mui/icons-material/ArrowForward'
import HomeWorkIcon from '@mui/icons-material/HomeWorkOutlined'
import ReceiptIcon from '@mui/icons-material/ReceiptLongOutlined'
import RestaurantIcon from '@mui/icons-material/RestaurantOutlined'
import { Box, Button, Card, Stack, Table, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import type { ReactNode } from 'react'
import { Link as RouterLink } from 'react-router-dom'
import { ModeSwitch } from '../components/AuthLayout'
import { SiteFooter } from '../components/SiteFooter'
import { taka } from '../format'
import { Backdrop } from '../shell/ui'

/** A made-up month, worked out the way the app does it. */
const SAMPLE_BAZAR = 12000
const SAMPLE_MEMBERS = [
  { name: 'Rakib', meals: 58, deposit: 4000 },
  { name: 'Tanvir', meals: 46.5, deposit: 2500 },
  { name: 'Sajid', meals: 52, deposit: 3500 },
  { name: 'Nayeem', meals: 43.5, deposit: 2500 },
]
const SAMPLE_MEALS = SAMPLE_MEMBERS.reduce((sum, m) => sum + m.meals, 0)
const SAMPLE_RATE = SAMPLE_BAZAR / SAMPLE_MEALS

const FIXES = [
  { icon: <RestaurantIcon />, problem: 'Meal counts turn into arguments', fix: 'Members set their own meals, half meals too, and everyone sees the same count.' },
  { icon: <ReceiptIcon />, problem: 'Bazar memos get lost', fix: 'Each memo is saved with its items and prices. It counts once the manager approves it.' },
  { icon: <HomeWorkIcon />, problem: 'Rent gets mixed with meal money', fix: 'Rent and bills have their own account, so each member sees what is paid and what is due.' },
]

const STARTS = [
  { title: 'You run the mess', steps: ['Create your account and name the mess.', 'Send the invite link to your members.', 'Add meals, bazar and deposits as they happen.'] },
  { title: 'You live in the mess', steps: ['Open the invite link, or type the mess code.', 'No code? Send your manager a request.', 'See your meals, balance and rent any time.'] },
]

const WIDTH = { width: '100%', maxWidth: 1160, mx: 'auto', px: { xs: 2, md: 3 } } as const
const HEADING = { fontWeight: 800, fontSize: { xs: 26, md: 34 }, lineHeight: 1.2, textWrap: 'balance' } as const

/** What a visitor sees first: what MessMate is for, what it solves, and the way in. */
export function HomePage() {
  return (
    <Box sx={{ position: 'relative', minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
      <Backdrop />
      <Box component="header" sx={{ ...WIDTH, position: 'relative', display: 'flex', alignItems: 'center', gap: { xs: 0.5, sm: 1.5 }, py: 1.5 }}>
        <Typography sx={{ fontWeight: 800, fontSize: 24, flexGrow: 1 }}>MessMate</Typography>
        <ModeSwitch />
        <Button component={RouterLink} to="/signin" variant="outlined">Log in</Button>
      </Box>

      <Box component="main" sx={{ position: 'relative', flexGrow: 1 }}>
        <Box sx={{ ...WIDTH, display: 'grid', gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'minmax(0,1.1fr) minmax(0,1fr)' }, gap: { xs: 5, md: 8 }, alignItems: 'center', pt: { xs: 4, md: 8 }, pb: { xs: 7, md: 11 } }}>
          <Box>
            <Typography component="h1" sx={{ fontWeight: 800, fontSize: { xs: 36, sm: 44, md: 54 }, lineHeight: 1.08, letterSpacing: '-0.02em', textWrap: 'balance' }}>
              Your mess accounts, settled without the khata
            </Typography>
            <Typography sx={{ color: 'text.secondary', mt: 2.5, maxWidth: 500, fontSize: { xs: 17, md: 19 }, lineHeight: 1.55 }}>
              MessMate is for bachelor messes and shared flats. It keeps meals, bazar, deposits and rent in one place, and works out the meal rate and everyone’s balance for you.
            </Typography>
            <StartButton sx={{ mt: 4 }} />
          </Box>
          <SampleMonth />
        </Box>

        <Box component="section" sx={{ bgcolor: (t) => (t.palette.mode === 'light' ? '#0d1b55' : '#16213a'), color: '#fff', py: { xs: 6, md: 9 } }}>
          <Box sx={WIDTH}>
            <Typography component="h2" sx={{ ...HEADING, maxWidth: 640 }}>One khata, one tired manager, hours of sums every month end</Typography>
            <Box sx={{ display: 'grid', gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'repeat(3, minmax(0,1fr))' }, gap: { xs: 4, md: 5 }, mt: { xs: 4, md: 5 } }}>
              {FIXES.map((f) => (
                <Box key={f.problem}>
                  <Box sx={{ color: '#8fb8ff', display: 'flex', mb: 1.5, '& svg': { fontSize: 34 } }}>{f.icon}</Box>
                  <Typography component="h3" sx={{ fontWeight: 700, fontSize: 20, lineHeight: 1.3 }}>{f.problem}</Typography>
                  <Typography sx={{ mt: 1, color: '#c9d6f5', lineHeight: 1.6 }}>{f.fix}</Typography>
                </Box>
              ))}
            </Box>
          </Box>
        </Box>

        <Box component="section" sx={{ ...WIDTH, py: { xs: 6, md: 9 } }}>
          <Typography component="h2" sx={HEADING}>Start in a few minutes</Typography>
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: 'minmax(0,1fr)', md: 'repeat(2, minmax(0,1fr))' }, gap: 2.5, mt: 3.5 }}>
            {STARTS.map((s) => (
              <Card key={s.title} variant="outlined" sx={{ p: { xs: 2.5, md: 3.5 } }}>
                <Typography component="h3" sx={{ fontWeight: 700, fontSize: 20, mb: 2 }}>{s.title}</Typography>
                <Stack component="ol" spacing={1.75} sx={{ m: 0, p: 0, listStyle: 'none' }}>
                  {s.steps.map((step, i) => <Step key={step} number={i + 1}>{step}</Step>)}
                </Stack>
              </Card>
            ))}
          </Box>
          <Box sx={{ textAlign: 'center', mt: 5 }}>
            <StartButton />
          </Box>
        </Box>
      </Box>
      <SiteFooter />
    </Box>
  )
}

function StartButton({ sx }: { sx?: object }) {
  return (
    <Button component={RouterLink} to="/signin" variant="contained" size="large" endIcon={<ArrowForwardIcon />} sx={{ px: 3.5, py: 1.5, fontSize: 17, ...sx }}>
      Get started free
    </Button>
  )
}

function Step({ number, children }: { number: number; children: ReactNode }) {
  return (
    <Box component="li" sx={{ display: 'flex', gap: 1.75, alignItems: 'center' }}>
      <Box aria-hidden sx={{ width: 30, height: 30, flexShrink: 0, borderRadius: '50%', display: 'grid', placeItems: 'center', fontWeight: 700, fontSize: 14, color: 'primary.main', bgcolor: (t) => alpha(t.palette.primary.main, 0.12) }}>
        {number}
      </Box>
      <Typography>{children}</Typography>
    </Box>
  )
}

/** The month-end result: the sum the manager used to do by hand. */
function SampleMonth() {
  return (
    <Card variant="outlined" sx={{ boxShadow: '0 24px 60px rgba(20,60,150,.16)' }}>
      <Box sx={{ px: { xs: 1.25, sm: 3 }, py: { xs: 2, sm: 3 }, bgcolor: 'primary.main', color: 'primary.contrastText' }}>
        <Typography variant="body2">Meal rate this month</Typography>
        <Typography sx={{ fontWeight: 800, fontSize: 46, lineHeight: 1.15 }}>{taka(SAMPLE_RATE)}</Typography>
        <Typography variant="body2">
          {taka(SAMPLE_BAZAR)} bazar ÷ {SAMPLE_MEALS} meals
        </Typography>
      </Box>
      <Table sx={{ '& .MuiTableCell-root': { px: { xs: 1.25, sm: 3 }, py: 1.4, fontSize: { xs: 14, sm: 15 } }, '& tbody tr:last-child .MuiTableCell-root': { borderBottom: 0 } }}>
        <TableHead>
          <TableRow>
            <TableCell>Member</TableCell>
            <TableCell align="right">Meals</TableCell>
            <TableCell align="right">Month end</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {SAMPLE_MEMBERS.map((m) => {
            const balance = m.deposit - m.meals * SAMPLE_RATE
            return (
              <TableRow key={m.name}>
                <TableCell sx={{ fontWeight: 600 }}>{m.name}</TableCell>
                <TableCell align="right">{m.meals}</TableCell>
                <TableCell align="right" sx={{ fontWeight: 700, whiteSpace: 'nowrap', color: balance < 0 ? 'error.main' : 'success.main' }}>
                  {balance < 0 ? 'Pays' : 'Gets back'} {taka(Math.abs(balance))}
                </TableCell>
              </TableRow>
            )
          })}
        </TableBody>
      </Table>
      <Typography variant="caption" component="p" sx={{ color: 'text.secondary', m: 0, px: { xs: 1.25, sm: 3 }, py: 1.25, borderTop: 1, borderColor: 'divider' }}>
        An example month
      </Typography>
    </Card>
  )
}
