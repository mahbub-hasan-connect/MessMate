// Helpers for the personal-details form (kept apart from the component for fast refresh).
import type { ProfileRequest } from '../api/types'

export type ProfileForm = Record<keyof ProfileRequest, string>

export const emptyProfile = (): ProfileForm => ({
  fullName: '', phone: '', homeAddress: '', institution: '',
  guardianName: '', guardianPhone: '', emergencyContactName: '', emergencyContactPhone: '',
})

export const profileFields: { key: keyof ProfileRequest; label: string; required: boolean }[] = [
  { key: 'fullName', label: 'Full name', required: true },
  { key: 'phone', label: 'Phone', required: true },
  { key: 'homeAddress', label: 'Home address', required: true },
  { key: 'institution', label: 'Institution / office', required: true },
  { key: 'guardianName', label: 'Guardian name', required: true },
  { key: 'guardianPhone', label: 'Guardian phone', required: true },
  { key: 'emergencyContactName', label: 'Emergency contact name', required: true },
  { key: 'emergencyContactPhone', label: 'Emergency contact phone', required: true },
]

export const toProfileRequest = (form: ProfileForm): ProfileRequest => ({ ...form, institution: form.institution.trim() || null })

export const fromProfile = (profile: ProfileRequest): ProfileForm => ({ ...profile, institution: profile.institution ?? '' })

/** Bangladeshi mobile operator codes (013/017 GP, 014/019 Banglalink, 015 Teletalk, 016 Airtel, 018 Robi). */
export const MOBILE_PREFIXES = ['013', '014', '015', '016', '017', '018', '019']

/** True for the three phone-number inputs. */
export const isPhoneField = (key: keyof ProfileRequest) => key.toLowerCase().includes('phone')

const digitsOf = (value: string) => value.replace(/[\s-]/g, '')

/**
 * What is wrong with a phone number while it is still being typed, or null. Quiet while the number is
 * simply not finished yet; speaks up at once for a wrong operator code (e.g. 012), letters, or a 12th digit.
 */
export const phoneTypingError = (value: string): string | null => {
  const phone = digitsOf(value)
  if (phone === '') return null
  if (!/^\d+$/.test(phone)) return 'Please enter a valid phone number (digits only).'
  const start = phone.slice(0, 3)
  if (!MOBILE_PREFIXES.some((p) => p.startsWith(start))) return 'Please enter a valid phone number. It must start with 013–019.'
  if (phone.length > 11) return 'A phone number has 11 digits.'
  return null
}

/** Why a finished phone number is not accepted, or null when it is fine (or still empty). Same rule as the server. */
export const phoneError = (value: string): string | null => {
  const typing = phoneTypingError(value)
  if (typing) return typing
  const phone = digitsOf(value)
  if (phone !== '' && phone.length !== 11) return 'A phone number has 11 digits.'
  return null
}

/**
 * The guardian and emergency numbers must reach someone else, so the member's own number is refused there.
 * Those two may be the same as each other. Same rule as the server.
 */
export const ownPhoneError = (form: ProfileForm, key: keyof ProfileRequest): string | null =>
  (key === 'guardianPhone' || key === 'emergencyContactPhone') && digitsOf(form[key]).length === 11 && digitsOf(form[key]) === digitsOf(form.phone)
    ? 'This is your own number. Give another person’s number.'
    : null

/** True when every phone number in the form is valid. */
export const phonesValid = (form: ProfileForm) =>
  profileFields.filter((f) => isPhoneField(f.key)).every((f) => phoneError(form[f.key]) === null && ownPhoneError(form, f.key) === null)
