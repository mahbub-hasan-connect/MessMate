import { Alert, Box, Button, CircularProgress, Stack } from '@mui/material'
import { useEffect, useState } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { ApiError } from './api/client'
import { messApi, profileApi } from './api/endpoints'
import { useApp } from './auth/AppContext'
import { RulesGate } from './components/RulesGate'
import { LandingPage } from './pages/LandingPage'
import { ManagerHome } from './pages/ManagerHome'
import { MemberHome } from './pages/MemberHome'
import { MessPickerPage } from './pages/MessPickerPage'
import { ProfilePage } from './pages/ProfilePage'
import { SignInPage } from './pages/SignInPage'
import { SignUpPage } from './pages/SignUpPage'
import { MessProvider, useMess } from './useMess'

const Loading = () => (
  <Box sx={{ display: 'grid', placeItems: 'center', minHeight: '100vh' }}>
    <CircularProgress />
  </Box>
)

/**
 * Decides which screen to show. Visitors: home page, sign in, sign up. Signed in: straight to
 * the mess (the mess chosen at sign-up, or your only mess); the mess picker only appears when
 * you are in several messes or none.
 */
export default function App() {
  const { isSignedIn } = useApp()

  if (!isSignedIn) {
    return (
      <Routes>
        <Route path="/" element={<LandingPage />} />
        <Route path="/signin" element={<SignInPage />} />
        <Route path="/signup" element={<SignUpPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    )
  }

  return <SignedIn />
}

function SignedIn() {
  const { messId, selectMess, signOut } = useApp()
  const [hasProfile, setHasProfile] = useState<boolean | null>(null)
  // Right after sign-in, a user with exactly one mess goes straight into it. This happens once,
  // so "Switch mess" still shows the picker (to create or join another mess).
  const [checkedMesses, setCheckedMesses] = useState(messId !== null)

  useEffect(() => {
    profileApi
      .get()
      .then(() => setHasProfile(true))
      .catch((e) => {
        if (e instanceof ApiError && e.status === 404) setHasProfile(false)
        else signOut() // expired or invalid token
      })
  }, [signOut])

  useEffect(() => {
    if (checkedMesses || messId || !hasProfile) return
    messApi
      .mine()
      .then((messes) => {
        const active = messes.filter((m) => m.myStatus === 'Active')
        if (active.length === 1) selectMess(active[0].messId)
      })
      .finally(() => setCheckedMesses(true))
  }, [checkedMesses, messId, hasProfile, selectMess])

  if (hasProfile === null) return <Loading />
  if (!hasProfile) return <ProfilePage onDone={() => setHasProfile(true)} />
  if (!messId) return checkedMesses ? <MessPickerPage /> : <Loading />

  return (
    <MessProvider key={messId}>
      <Home />
    </MessProvider>
  )
}

function Home() {
  const { mess, isManager, error } = useMess()
  const { selectMess } = useApp()

  if (error) {
    return (
      <Stack sx={{ p: 4, maxWidth: 560, mx: 'auto' }} spacing={2}>
        <Alert severity="error">{error}</Alert>
        <Button variant="contained" onClick={() => selectMess(null)}>
          Choose another mess
        </Button>
      </Stack>
    )
  }
  if (!mess) return <Loading />

  return (
    <>
      <RulesGate />
      {isManager ? <ManagerHome /> : <MemberHome />}
    </>
  )
}
