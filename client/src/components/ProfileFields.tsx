import { Grid, TextField } from '@mui/material'
import { isPhoneField, phoneError, profileFields, type ProfileForm } from './profileForm'

/**
 * The eight personal-detail inputs, used by sign-up, the first-profile page and "My profile".
 * Phone numbers are checked while typing: 11 digits starting with 013–019.
 */
export function ProfileFields({ value, onChange }: { value: ProfileForm; onChange: (value: ProfileForm) => void }) {
  return (
    <Grid container spacing={2}>
      {profileFields.map((field) => {
        const phone = isPhoneField(field.key)
        const error = phone ? phoneError(value[field.key]) : null
        return (
          <Grid key={field.key} size={{ xs: 12, sm: 6 }}>
            <TextField
              fullWidth
              size="small"
              label={field.label}
              required={field.required}
              value={value[field.key]}
              placeholder={phone ? '01XXXXXXXXX' : undefined}
              error={error !== null}
              helperText={error ?? undefined}
              slotProps={phone ? { htmlInput: { inputMode: 'numeric' } } : undefined}
              onChange={(e) => onChange({ ...value, [field.key]: e.target.value })}
            />
          </Grid>
        )
      })}
    </Grid>
  )
}
