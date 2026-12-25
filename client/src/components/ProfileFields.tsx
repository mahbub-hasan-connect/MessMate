import { Grid, TextField } from '@mui/material'
import { useState } from 'react'
import type { ProfileRequest } from '../api/types'
import { isPhoneField, ownPhoneError, phoneError, phoneTypingError, profileFields, type ProfileForm } from './profileForm'

/**
 * The eight personal-detail inputs, used by sign-up, the first-profile page and "My profile".
 * Phone numbers (11 digits starting with 013–019): a wrong code or a 12th digit shows an error at once;
 * a number that is too short shows it only after leaving the box. The member's own number is refused for the contacts.
 */
export function ProfileFields({ value, onChange }: { value: ProfileForm; onChange: (value: ProfileForm) => void }) {
  const [left, setLeft] = useState<Partial<Record<keyof ProfileRequest, boolean>>>({})
  return (
    <Grid container spacing={2}>
      {profileFields.map((field) => {
        const phone = isPhoneField(field.key)
        const error = !phone ? null : ((left[field.key] ? phoneError(value[field.key]) : phoneTypingError(value[field.key])) ?? ownPhoneError(value, field.key))
        return (
          <Grid key={field.key} size={{ xs: 12, sm: 6 }}>
            <TextField
              fullWidth
              size="small"
              label={field.label}
              required={field.required}
              value={value[field.key]}
              placeholder={phone ? 'e.g. 01712345678' : undefined}
              error={error !== null}
              helperText={error ?? undefined}
              slotProps={phone ? { htmlInput: { inputMode: 'numeric', maxLength: 14 } } : undefined}
              onBlur={() => phone && setLeft({ ...left, [field.key]: true })}
              onChange={(e) => onChange({ ...value, [field.key]: e.target.value })}
            />
          </Grid>
        )
      })}
    </Grid>
  )
}
