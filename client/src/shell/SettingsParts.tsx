import DarkModeIcon from '@mui/icons-material/DarkMode'
import LightModeIcon from '@mui/icons-material/LightMode'
import { Box, ButtonBase, Card, List, ListItemButton, ListItemIcon, ListItemText, Stack, Typography } from '@mui/material'
import type { ReactNode } from 'react'
import { useThemeMode } from './themeMode'

export interface SettingsTab {
  id: string
  label: string
  icon: ReactNode
}

/** The settings card: its own small menu on the left, the chosen part on the right. */
export function SettingsFrame({ tabs, tab, onTab, children }: { tabs: SettingsTab[]; tab: string; onTab: (id: string) => void; children: ReactNode }) {
  return (
    <Card variant="outlined" sx={{ display: 'grid', gridTemplateColumns: { xs: 'minmax(0,1fr)', md: '230px minmax(0,1fr)' } }}>
      <List component="nav" aria-label="Settings" sx={{ p: 1.5, bgcolor: 'action.hover', display: { xs: 'flex', md: 'block' }, overflowX: 'auto' }}>
        {tabs.map((t) => (
          <ListItemButton
            key={t.id}
            selected={tab === t.id}
            onClick={() => onTab(t.id)}
            sx={{ borderRadius: '10px', mb: 0.5, flex: '0 0 auto', '&.Mui-selected': { color: 'primary.main', '& .MuiListItemIcon-root': { color: 'inherit' } } }}
          >
            <ListItemIcon sx={{ minWidth: 38 }}>{t.icon}</ListItemIcon>
            <ListItemText primary={t.label} slotProps={{ primary: { noWrap: true, sx: { fontWeight: tab === t.id ? 700 : 500 } } }} />
          </ListItemButton>
        ))}
      </List>
      <Box sx={{ p: { xs: 2, md: 3 }, minWidth: 0 }}>{children}</Box>
    </Card>
  )
}

export function SettingsSection({ title, text, children }: { title: string; text: string; children: ReactNode }) {
  return (
    <>
      <Typography variant="h6" component="h2" sx={{ fontWeight: 700 }}>{title}</Typography>
      <Typography variant="body2" color="text.secondary" sx={{ mb: 2.5 }}>{text}</Typography>
      {children}
    </>
  )
}

/** Light or dark, remembered on this device. */
export function ThemePicker() {
  const { mode, setMode } = useThemeMode()
  const choice = (value: 'light' | 'dark', label: string, icon: ReactNode) => (
    <ButtonBase
      onClick={() => setMode(value)}
      aria-pressed={mode === value}
      sx={{ flex: 1, maxWidth: 200, py: 3, borderRadius: '14px', border: 2, borderColor: mode === value ? 'secondary.main' : 'divider', bgcolor: mode === value ? 'action.selected' : 'transparent', display: 'flex', flexDirection: 'column', gap: 1, '&:hover': { borderColor: 'secondary.main' } }}
    >
      {icon}
      <Typography sx={{ fontWeight: 600 }}>{label}</Typography>
    </ButtonBase>
  )
  return (
    <Stack direction="row" spacing={1.5}>
      {choice('light', 'Light Mode', <LightModeIcon sx={{ fontSize: 44, color: '#e08a2b' }} />)}
      {choice('dark', 'Dark Mode', <DarkModeIcon sx={{ fontSize: 44, color: 'text.secondary' }} />)}
    </Stack>
  )
}
