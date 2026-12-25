import { createContext, useContext } from 'react'
import type { ThemeMode } from './theme'

export const ThemeModeContext = createContext<{ mode: ThemeMode; setMode: (mode: ThemeMode) => void }>({ mode: 'light', setMode: () => {} })

/** Light or dark, and how to change it. */
export const useThemeMode = () => useContext(ThemeModeContext)
