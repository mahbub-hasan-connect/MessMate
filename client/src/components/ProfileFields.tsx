import { Grid, TextField } from '@mui/material'
import { profileFields, type ProfileForm } from './profileForm'

/** The eight personal-detail inputs, used by sign-up, the first-profile page and "My profile". */
export function ProfileFields({ value, onChange }: { value: ProfileForm; onChange: (value: ProfileForm) => void }) {
  return (
    <Grid container spacing={2}>
      {profileFields.map((field) => (
        <Grid key={field.key} size={{ xs: 12, sm: 6 }}>
          <TextField
            fullWidth
            size="small"
            label={field.label}
            required={field.required}
            value={value[field.key]}
            placeholder={field.key.toLowerCase().includes('phone') ? '+8801XXXXXXXXX' : undefined}
            onChange={(e) => onChange({ ...value, [field.key]: e.target.value })}
          />
        </Grid>
      ))}
    </Grid>
  )
}
