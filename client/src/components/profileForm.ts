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
