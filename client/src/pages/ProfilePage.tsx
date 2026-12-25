import { Alert, Button } from '@mui/material'
import { useState, type FormEvent } from 'react'
import { profileApi } from '../api/endpoints'
import { AuthLayout } from '../components/AuthLayout'
import { ProfileFields } from '../components/ProfileFields'
import { emptyProfile, phonesValid, toProfileRequest } from '../components/profileForm'

/** Shown once after sign-up: the Manager sees this profile when reviewing a join request. */
export function ProfilePage({ onDone }: { onDone: () => void }) {
  const [form, setForm] = useState(emptyProfile)
  const [error, setError] = useState<string | null>(null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setError(null)
    try {
      await profileApi.submit(toProfileRequest(form))
      onDone()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save profile.')
    }
  }

  return (
    <AuthLayout title="Your profile" subtitle="Your mess Manager sees this when you ask to join." maxWidth={720}>
      <form onSubmit={submit}>
        <ProfileFields value={form} onChange={setForm} />
        {error && <Alert severity="error" sx={{ mt: 2 }}>{error}</Alert>}
        <Button type="submit" variant="contained" disabled={!phonesValid(form)} sx={{ mt: 2 }}>
          Save profile
        </Button>
      </form>
    </AuthLayout>
  )
}
