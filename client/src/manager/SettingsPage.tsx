import DownloadIcon from '@mui/icons-material/DownloadOutlined'
import GavelIcon from '@mui/icons-material/GavelOutlined'
import PaletteIcon from '@mui/icons-material/PaletteOutlined'
import SettingsIcon from '@mui/icons-material/SettingsOutlined'
import ShieldIcon from '@mui/icons-material/ShieldOutlined'
import { Box, Button, InputAdornment, Stack, TextField, Typography } from '@mui/material'
import { useState } from 'react'
import { messApi } from '../api/endpoints'
import type { MessDetails } from '../api/types'
import { useApp } from '../auth/AppContext'
import { InviteCard } from '../components/InviteCard'
import { monthLabel } from '../format'
import { RulesSection } from '../sections/RulesSection'
import { useMess } from '../useMess'
import { useManager } from './data'
import { downloadCsv, monthRows, type Report } from './exportCsv'
import { useNavigation } from '../shell/navigation'
import { SettingsFrame, SettingsSection, ThemePicker, type SettingsTab } from '../shell/SettingsParts'
import { PageHead } from '../shell/ui'

const TABS: SettingsTab[] = [
  { id: 'general', label: 'General', icon: <SettingsIcon /> },
  { id: 'appearance', label: 'Appearance', icon: <PaletteIcon /> },
  { id: 'security', label: 'Security', icon: <ShieldIcon /> },
  { id: 'terms', label: 'Mess terms', icon: <GavelIcon /> },
  { id: 'export', label: 'Backup & Export', icon: <DownloadIcon /> },
]

export function SettingsPage() {
  const { place } = useNavigation()
  const { mess } = useMess()
  const [tab, setTab] = useState(place.tab ?? 'general')
  return (
    <>
      <PageHead title="Settings" subtitle="Customize your MessMate experience." />
      <SettingsFrame tabs={TABS} tab={tab} onTab={setTab}>
          {tab === 'general' && mess && <General mess={mess} />}
          {tab === 'appearance' && <SettingsSection title="Theme Preference" text="Only on this device."><ThemePicker /></SettingsSection>}
          {tab === 'security' && (
            <SettingsSection title="Joining the mess" text="Anyone with the link or the code joins at once. Make a new one if it went to the wrong person.">
              <InviteCard />
            </SettingsSection>
          )}
          {tab === 'terms' && (
            <SettingsSection title="Mess Terms" text="What new members agree to when they join.">
              <RulesSection />
            </SettingsSection>
          )}
          {tab === 'export' && <Export />}
      </SettingsFrame>
    </>
  )
}

function General({ mess }: { mess: MessDetails }) {
  const { messId } = useApp()
  const { reload } = useMess()
  const { act } = useManager()
  const [cutoff, setCutoff] = useState(mess.mealCutoffTime.slice(0, 5))
  const [rentDay, setRentDay] = useState(String(mess.rentNoticeDay))
  const [lowBalance, setLowBalance] = useState(String(mess.lowBalanceThreshold))
  const day = Number(rentDay)
  const dayOk = Number.isInteger(day) && day >= 1 && day <= 28
  const lowOk = lowBalance.trim() !== '' && Number(lowBalance) >= 0

  const save = () =>
    act(async () => {
      await messApi.updateSettings(messId!, {
        mealCutoffTime: `${cutoff}:00`,
        rentNoticeDay: day,
        lowBalanceThreshold: Number(lowBalance),
        // Changed on Daily meals, so it is sent back as it is.
        autoMealsPerDay: mess.autoMealsPerDay,
      })
      await reload()
    }, 'Settings saved.')

  return (
    <SettingsSection title="General Settings" text="Mess details and preferences">
      <Box sx={{ display: 'grid', gap: 4, gridTemplateColumns: { xs: 'minmax(0,1fr)', lg: 'minmax(0,1.2fr) minmax(0,1fr)' } }}>
        <Stack spacing={2.5}>
          <TextField label="Mess Name" value={mess.name} disabled helperText="The name cannot be changed yet." />
          <TextField type="time" label="Meal cut-off time" value={cutoff} onChange={(e) => setCutoff(e.target.value)} helperText="Members can change a day’s meals until this time the night before." slotProps={{ inputLabel: { shrink: true } }} />
          <TextField type="number" label="Rent reminder day" value={rentDay} onChange={(e) => setRentDay(e.target.value)} error={!dayOk} helperText={dayOk ? 'From this day of the month you see who has not paid rent & bills.' : 'Choose a day from 1 to 28.'} slotProps={{ htmlInput: { min: 1, max: 28 } }} />
          <TextField type="number" label="Low meal balance" value={lowBalance} onChange={(e) => setLowBalance(e.target.value)} error={!lowOk} helperText={lowOk ? 'You get a warning when a member’s meal balance is below this.' : 'Type 0 or more.'} slotProps={{ htmlInput: { min: 0 }, input: { startAdornment: <InputAdornment position="start">৳</InputAdornment> } }} />
        </Stack>
        <Box>
          <Typography sx={{ fontWeight: 700, mb: 1.5 }}>Theme Preference</Typography>
          <ThemePicker />
        </Box>
      </Box>
      <Stack direction="row" sx={{ justifyContent: 'flex-end', mt: 3 }}>
        <Button variant="contained" color="secondary" size="large" disabled={!cutoff || !dayOk || !lowOk} onClick={save}>
          Save Changes
        </Button>
      </Stack>
    </SettingsSection>
  )
}

function Export() {
  const { data } = useManager()
  const reports: { id: Report; label: string; text: string }[] = [
    { id: 'members', label: 'Meal balances', text: 'Meals, deposit, expense and balance of every member' },
    { id: 'bazar', label: 'Bazar', text: 'Every item bought, with buyer, price and status' },
    { id: 'bills', label: 'Rent & bills', text: 'Every member’s share, payments and due' },
  ]
  return (
    <SettingsSection title="Backup & Export" text={`Download ${monthLabel(data.year, data.month)} as CSV files. They open in Excel.`}>
      <Stack spacing={1.5}>
        {reports.map((r) => (
          <Stack key={r.id} direction="row" sx={{ alignItems: 'center', gap: 2, p: 2, border: 1, borderColor: 'divider', borderRadius: '14px' }}>
            <Box sx={{ flexGrow: 1 }}>
              <Typography sx={{ fontWeight: 700 }}>{r.label}</Typography>
              <Typography variant="body2" color="text.secondary">{r.text}</Typography>
            </Box>
            <Button variant="outlined" startIcon={<DownloadIcon />} onClick={() => downloadCsv(`messmate-${r.id}-${data.year}-${String(data.month).padStart(2, '0')}.csv`, monthRows(data, r.id))}>
              Download
            </Button>
          </Stack>
        ))}
      </Stack>
    </SettingsSection>
  )
}
