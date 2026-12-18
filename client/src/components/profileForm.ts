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
  { key: 'institution', label: 'Institution / office', required: false },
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

/** Why a phone number is not accepted, or null when it is fine (or still empty). Same rule as the server. */
export const phoneError = (value: string): string | null => {
  const phone = value.replace(/[\s-]/g, '')
  if (phone === '') return null
  if (!/^\d+$/.test(phone) || phone.length !== 11) return 'Must be exactly 11 digits, e.g. 01712345678.'
  if (!MOBILE_PREFIXES.includes(phone.slice(0, 3))) return `Must start with ${MOBILE_PREFIXES.join(', ')}.`
  return null
}

/** True when every phone number in the form is valid. */
export const phonesValid = (form: ProfileForm) =>
  profileFields.filter((f) => isPhoneField(f.key)).every((f) => phoneError(form[f.key]) === null)

