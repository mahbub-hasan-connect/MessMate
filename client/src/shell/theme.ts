import { createTheme } from '@mui/material'

export type ThemeMode = 'light' | 'dark'

const MODE_KEY = 'messmate.theme'

export const savedMode = (): ThemeMode => (localStorage.getItem(MODE_KEY) === 'dark' ? 'dark' : 'light')
export const saveMode = (mode: ThemeMode) => localStorage.setItem(MODE_KEY, mode)

/**
 * Colours of the six bazar categories, in a fixed order, and of the top items. Neighbours stay apart
 * for colour-blind readers; every chart also names its colours in a legend.
 */
export const chartColors = (mode: ThemeMode) =>
  mode === 'light'
    ? ['#2f7df6', '#f0932b', '#12946a', '#7c4ddb', '#a8810f', '#d9467f']
    : ['#4f8ff0', '#c9812a', '#2a9d74', '#9673e8', '#a08a2a', '#d65a8c']

export const OTHERS_COLOR = '#8f9ab8'

/** The look of the whole app: soft blue paper, clear blue buttons, navy text. */
export const createAppTheme = (mode: ThemeMode) => {
  const light = mode === 'light'
  return createTheme({
    palette: {
      mode,
      primary: { main: light ? '#1766e0' : '#7fb0ff', contrastText: light ? '#ffffff' : '#0a1733' },
      secondary: { main: light ? '#1766e0' : '#7fb0ff', contrastText: light ? '#ffffff' : '#0a1733' },
      success: { main: light ? '#0b8250' : '#56d39a' },
      warning: { main: light ? '#b85c00' : '#ffb066' },
      error: { main: light ? '#c8303f' : '#ff8d97' },
      info: { main: light ? '#6a3fd6' : '#b59bff' },
      background: light ? { default: '#eef4ff', paper: '#ffffff' } : { default: '#0d1528', paper: '#16213a' },
      text: light ? { primary: '#0d1b55', secondary: '#4d5a85' } : { primary: '#eaf0ff', secondary: '#a9b6d8' },
      divider: light ? '#d9e4fa' : '#2a3859',
    },
    shape: { borderRadius: 12 },
    typography: {
      fontFamily: '"Segoe UI", Inter, Roboto, "Helvetica Neue", Arial, sans-serif',
      button: { textTransform: 'none', fontWeight: 600 },
    },
    components: {
      MuiCard: { styleOverrides: { root: { borderRadius: 18, boxShadow: light ? '0 2px 10px rgba(35,85,190,.07)' : 'none' } } },
      MuiTableCell: { styleOverrides: { head: { fontWeight: 700, backgroundColor: light ? '#eaf1ff' : '#1e2c4b' } } },
      MuiTableContainer: { styleOverrides: { root: { borderRadius: 10 } } },
    },
  })
}
