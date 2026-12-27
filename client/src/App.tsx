import { Alert, Box, Button, CircularProgress, Stack } from '@mui/material'
import { useEffect, useState } from 'react'
import { matchPath, Navigate, Route, Routes, useNavigate } from 'react-router-dom'
import { ApiError } from './api/client'
import { messApi, profileApi } from './api/endpoints'
import type { MyJoinRequest } from './api/types'
import { useApp } from './auth/AppContext'
import { RulesGate } from './components/RulesGate'
import { keepInvite, keptInvite } from './invite'
import { HomePage } from './pages/HomePage'
import { ManagerHome } from './pages/ManagerHome'
import { MemberHome } from './pages/MemberHome'
import { JoinWaitingPage } from './pages/JoinWaitingPage'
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
  const { isSignedIn, selectMess } = useApp()
  const navigate = useNavigate()
  // Someone who is already logged in opened an invite link: show the mess picker with its code.
  const [openedInvite] = useState(() => (isSignedIn ? matchPath('/join/:code', window.location.pathname)?.params.code : undefined))

  useEffect(() => {
    if (!openedInvite) return
    keepInvite(openedInvite)
    selectMess(null)
    navigate('/', { replace: true })
  }, [openedInvite, selectMess, navigate])

  if (!isSignedIn) {
    return (
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/signin" element={<SignInPage />} />
        <Route path="/signup" element={<SignUpPage />} />
        <Route path="/join/:code" element={<SignUpPage />} />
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

  const [waiting, setWaiting] = useState<MyJoinRequest | null>(null)
  const isPending = waiting?.status === 'Pending'

  useEffect(() => {
    if (checkedMesses || messId || !hasProfile) return
    Promise.all([messApi.mine(), messApi.myRequest()])
      .then(([messes, request]) => {
        setCheckedMesses(true)
        if (keptInvite()) return // came with an invite link: the mess picker has it filled in
        const active = messes.filter((m) => m.myStatus === 'Active')
        const stillPending = isPending && request?.status === 'Pending'
        // A request keeps someone on the waiting page, unless they already live in a mess.
        if (request && (active.length === 0 || stillPending)) return setWaiting(request)
        setWaiting(null)
        if (active.length === 1) selectMess(active[0].messId)
      })
      .catch(() => setCheckedMesses(true))
  }, [checkedMesses, messId, hasProfile, selectMess, isPending])

  if (hasProfile === null) return <Loading />
  if (!hasProfile) return <ProfilePage onDone={() => setHasProfile(true)} />
  if (!messId && waiting) return <JoinWaitingPage request={waiting} onLeave={() => setWaiting(null)} onCheck={() => setCheckedMesses(false)} />
  if (!messId) return checkedMesses ? <MessPickerPage onRequested={setWaiting} /> : <Loading />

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
