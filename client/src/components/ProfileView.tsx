import { Grid, Typography } from '@mui/material'
import type { ProfileRequest } from '../api/types'
import { profileFields } from './profileForm'

/** Read-only personal details. `compare` highlights values that differ (for change requests). */
export function ProfileView({ profile, compare }: { profile: ProfileRequest; compare?: ProfileRequest | null }) {
  return (
    <Grid container spacing={1.5}>
      {profileFields.map((field) => {
        const value = profile[field.key] ?? ''
        const changed = compare !== undefined && compare !== null && (compare[field.key] ?? '') !== value
        return (
          <Grid key={field.key} size={{ xs: 12, sm: 6 }}>
            <Typography variant="caption" color="text.secondary">
              {field.label}
            </Typography>
            <Typography sx={{ fontWeight: changed ? 700 : 400, color: changed ? 'warning.dark' : undefined }}>{value || '—'}</Typography>
          </Grid>
        )
      })}
    </Grid>
  )
}
