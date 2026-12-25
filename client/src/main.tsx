import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import App from './App'
import { AppProvider } from './auth/AppContext'
import { AppTheme } from './shell/AppTheme'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <AppTheme>
      <BrowserRouter>
        <AppProvider>
          <App />
        </AppProvider>
      </BrowserRouter>
    </AppTheme>
  </StrictMode>,
)
