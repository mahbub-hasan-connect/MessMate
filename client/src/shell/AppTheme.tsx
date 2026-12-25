import { CssBaseline, ThemeProvider } from '@mui/material'
import { useMemo, useState, type ReactNode } from 'react'
import { createAppTheme, saveMode, savedMode, type ThemeMode } from './theme'
import { ThemeModeContext } from './themeMode'

/** The app's colours (light or dark) around the whole app, remembered on this device. */
export function AppTheme({ children }: { children: ReactNode }) {
  const [mode, setMode] = useState<ThemeMode>(savedMode)
  const theme = useMemo(() => createAppTheme(mode), [mode])
  const value = useMemo(() => ({ mode, setMode: (next: ThemeMode) => { saveMode(next); setMode(next) } }), [mode])
  return (
    <ThemeModeContext.Provider value={value}>
      <ThemeProvider theme={theme}>
        <CssBaseline enableColorScheme />
        {children}
      </ThemeProvider>
    </ThemeModeContext.Provider>
  )
}
