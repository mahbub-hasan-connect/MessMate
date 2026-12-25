import { Alert, Button, Grid, TextField } from '@mui/material'
import { useState, type FormEvent } from 'react'
import { profileApi } from '../api/endpoints'
import type { ProfileRequest } from '../api/types'
import { AuthLayout } from '../components/AuthLayout'

const fields: { key: keyof ProfileRequest; label: string; required: boolean }[] = [
  { key: 'fullName', label: 'Full name', required: true },
  { key: 'phone', label: 'Phone', required: true },
  { key: 'homeAddress', label: 'Home address', required: true },
  { key: 'institution', label: 'Institution / office', required: false },
  { key: 'guardianName', label: 'Guardian name', required: true },
  { key: 'guardianPhone', label: 'Guardian phone', required: true },
  { key: 'emergencyContactName', label: 'Emergency contact name', required: true },
  { key: 'emergencyContactPhone', label: 'Emergency contact phone', required: true },
]

/** Shown once after sign-up: the Manager sees this profile when reviewing a join request. */
export function ProfilePage({ onDone }: { onDone: () => void }) {
  const [form, setForm] = useState<Record<string, string>>({})
  const [error, setError] = useState<string | null>(null)

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setError(null)
    try {
      await profileApi.submit({ ...(form as unknown as ProfileRequest), institution: form.institution || null })
      onDone()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not save profile.')
    }
  }

  return (
    <AuthLayout title="Your profile" subtitle="Your mess Manager sees this when you ask to join." maxWidth={720}>
      <form onSubmit={submit}>
        <Grid container spacing={2}>
          {fields.map((field) => (
            <Grid key={field.key} size={{ xs: 12, sm: 6 }}>
              <TextField
                fullWidth
                label={field.label}
                required={field.required}
                value={form[field.key] ?? ''}
                onChange={(e) => setForm({ ...form, [field.key]: e.target.value })}
              />
            </Grid>
          ))}
        </Grid>
        {error && <Alert severity="error" sx={{ mt: 2 }}>{error}</Alert>}
        <Button type="submit" variant="contained" sx={{ mt: 2 }}>
          Save profile
        </Button>
      </form>
    </AuthLayout>
  )
}
