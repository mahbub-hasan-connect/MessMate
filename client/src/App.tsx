import { Box, CircularProgress } from '@mui/material'
import { useEffect, useState } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { ApiError } from './api/client'
import { profileApi } from './api/endpoints'
import { useApp } from './auth/AppContext'
import { Layout } from './components/Layout'
import { AuthPage } from './pages/AuthPage'
import { BazarPage } from './pages/BazarPage'
import { BillsPage } from './pages/BillsPage'
import { DashboardPage } from './pages/DashboardPage'
import { DepositsPage } from './pages/DepositsPage'
import { MealsPage } from './pages/MealsPage'
import { MembersPage } from './pages/MembersPage'
import { MessPickerPage } from './pages/MessPickerPage'
import { ProfilePage } from './pages/ProfilePage'

/**
 * Decides which screen to show: sign in → fill profile (once) → choose a mess → the app.
 */
export default function App() {
  const { isSignedIn, messId, signOut } = useApp()
  const [hasProfile, setHasProfile] = useState<boolean | null>(null)

  useEffect(() => {
    if (!isSignedIn) return
    profileApi
      .get()
      .then(() => setHasProfile(true))
      .catch((e) => {
        if (e instanceof ApiError && e.status === 404) setHasProfile(false)
        else signOut() // expired or invalid token
      })
  }, [isSignedIn, signOut])

  if (!isSignedIn) return <AuthPage />
  if (hasProfile === null) {
    return (
      <Box sx={{ display: 'grid', placeItems: 'center', minHeight: '100vh' }}>
        <CircularProgress />
      </Box>
    )
  }
  if (!hasProfile) return <ProfilePage onDone={() => setHasProfile(true)} />
  if (!messId) return <MessPickerPage />

  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<DashboardPage />} />
        <Route path="meals" element={<MealsPage />} />
        <Route path="bazar" element={<BazarPage />} />
        <Route path="deposits" element={<DepositsPage />} />
        <Route path="bills" element={<BillsPage />} />
        <Route path="members" element={<MembersPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
