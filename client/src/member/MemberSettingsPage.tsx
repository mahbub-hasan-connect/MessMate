import InfoIcon from '@mui/icons-material/InfoOutlined'
import PaletteIcon from '@mui/icons-material/PaletteOutlined'
import { Stack, Typography } from '@mui/material'
import { useState } from 'react'
import { money } from '../format'
import { SettingsFrame, SettingsSection, ThemePicker, type SettingsTab } from '../shell/SettingsParts'
import { PageHead } from '../shell/ui'
import { useMess } from '../useMess'

const TABS: SettingsTab[] = [
  { id: 'appearance', label: 'Appearance', icon: <PaletteIcon /> },
  { id: 'mess', label: 'My mess', icon: <InfoIcon /> },
]

/** Light or dark, and the mess's settings to read (only the manager changes them). */
export function MemberSettingsPage() {
  const { mess, isCoHost } = useMess()
  const [tab, setTab] = useState('appearance')
  const facts = mess
    ? [
        ['Mess name', mess.name],
        ['My role', isCoHost ? 'Co-host' : 'Member'],
        ['Meal cut-off time', `${mess.mealCutoffTime.slice(0, 5)} the night before`],
        ['Rent reminder day', `Day ${mess.rentNoticeDay} of the month`],
        ['Low meal balance warning', `Below ${money(mess.lowBalanceThreshold)}`],
      ]
    : []
  return (
    <>
      <PageHead title="Settings" subtitle="Customize your MessMate experience." />
      <SettingsFrame tabs={TABS} tab={tab} onTab={setTab}>
        {tab === 'appearance' ? (
          <SettingsSection title="Theme Preference" text="Only on this device.">
            <ThemePicker />
          </SettingsSection>
        ) : (
          <SettingsSection title="My Mess" text="Your manager can change these.">
            <Stack>
              {facts.map(([label, value]) => (
                <Stack key={label} direction="row" sx={{ justifyContent: 'space-between', gap: 2, py: 1.5, borderBottom: 1, borderColor: 'divider' }}>
                  <Typography color="text.secondary">{label}</Typography>
                  <Typography sx={{ fontWeight: 700, textAlign: 'right' }}>{value}</Typography>
                </Stack>
              ))}
            </Stack>
          </SettingsSection>
        )}
      </SettingsFrame>
    </>
  )
}
