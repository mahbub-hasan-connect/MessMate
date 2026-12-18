import { Avatar, type SxProps, type Theme } from '@mui/material'
import { useEffect, useState } from 'react'
import { onPhotoChanged } from '../photos'

/** "Md. Mahbub Hasan" → "MH": first letters of the first and last name. */
function initials(name: string) {
  const parts = name.trim().split(/\s+/).filter((p) => /[A-Za-z0-9]/.test(p.replace(/\./g, '')) && !p.endsWith('.'))
  const words = parts.length > 0 ? parts : name.trim().split(/\s+/)
  const first = words[0]?.[0] ?? '?'
  const last = words.length > 1 ? words[words.length - 1][0] : ''
  return (first + last).toUpperCase()
}

/**
 * A round avatar that shows a private photo (loaded with the sign-in token) or, without one, the initials.
 * `load` returns the photo, or null when there is none. With `mine`, it reloads after photoChanged().
 */
export function PhotoAvatar({
  name,
  load,
  mine = false,
  sx,
}: {
  name: string
  load: () => Promise<Blob | null>
  mine?: boolean
  sx?: SxProps<Theme>
}) {
  const [url, setUrl] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  useEffect(() => (mine ? onPhotoChanged(() => setVersion((v) => v + 1)) : undefined), [mine])

  useEffect(() => {
    let objectUrl: string | null = null
    let cancelled = false
    load()
      .then((blob) => {
        if (cancelled) return
        objectUrl = blob ? URL.createObjectURL(blob) : null
        setUrl(objectUrl)
      })
      .catch(() => !cancelled && setUrl(null))
    return () => {
      cancelled = true
      if (objectUrl) URL.revokeObjectURL(objectUrl)
    }
    // load is a new function on each render; the version and name decide when to fetch again.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [version, name])

  return (
    <Avatar src={url ?? undefined} alt={name} sx={sx}>
      {initials(name)}
    </Avatar>
  )
}
