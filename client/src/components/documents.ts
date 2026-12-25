import type { DocumentKind } from '../api/types'

export const documentNames: Record<DocumentKind, string> = {
  Nid: 'NID card',
  BirthCertificate: 'Birth certificate',
  JobIdCard: 'Job ID card',
  StudentIdCard: 'Student ID card',
}

/** What the file picker offers; the API checks the file itself. */
export const DOCUMENT_TYPES = ['image/jpeg', 'image/png', 'application/pdf']

const MAX_BYTES = 5 * 1024 * 1024

/** Why a file cannot be uploaded, or null when it looks fine. Same rules as the API. */
export const documentProblem = (file: File) => {
  if (!DOCUMENT_TYPES.includes(file.type)) return 'Choose a JPG, PNG or PDF file.'
  if (file.size > MAX_BYTES) return 'The file is too big. The limit is 5 MB.'
  return null
}
