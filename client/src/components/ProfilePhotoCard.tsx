import PhotoCameraIcon from '@mui/icons-material/PhotoCamera'
import { Alert, Button, Card, CardContent, Stack, Typography } from '@mui/material'
import { useRef, useState, type ChangeEvent } from 'react'
import { filesApi } from '../api/endpoints'
import { photoChanged } from '../photos'
import { PhotoAvatar } from './PhotoAvatar'

/** Upload, change or remove my profile photo (JPG, PNG or WebP, at most 5 MB). No approval needed. */
export function ProfilePhotoCard({ name }: { name: string }) {
  const input = useRef<HTMLInputElement>(null)
  const [note, setNote] = useState<{ type: 'success' | 'error'; text: string } | null>(null)
  const [busy, setBusy] = useState(false)

  const run = async (action: () => Promise<unknown>, done: string) => {
    setBusy(true)
    setNote(null)
    try {
      await action()
      photoChanged()
      setNote({ type: 'success', text: done })
    } catch (e) {
      setNote({ type: 'error', text: e instanceof Error ? e.message : 'Could not save the photo.' })
    } finally {
      setBusy(false)
    }
  }

  const pick = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (file) void run(() => filesApi.setPhoto(file), 'Photo saved.')
  }

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2.5} sx={{ alignItems: { sm: 'center' } }}>
          <PhotoAvatar name={name} load={filesApi.myPhoto} mine sx={{ width: 88, height: 88, fontSize: 30, fontWeight: 700, bgcolor: 'primary.main' }} />
          <Stack spacing={1} sx={{ flex: 1 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
              Profile photo
            </Typography>
            <Typography variant="body2" color="text.secondary">
              JPG, PNG or WebP, up to 5 MB. Members of your mess see it next to your name.
            </Typography>
            <Stack direction="row" spacing={1}>
              <Button variant="contained" startIcon={<PhotoCameraIcon />} disabled={busy} onClick={() => input.current?.click()}>
                Upload photo
              </Button>
              <Button color="error" disabled={busy} onClick={() => run(filesApi.removePhoto, 'Photo removed.')}>
                Remove
              </Button>
            </Stack>
            <input ref={input} type="file" hidden accept="image/jpeg,image/png,image/webp" onChange={pick} />
          </Stack>
        </Stack>
        {note && (
          <Alert severity={note.type} sx={{ mt: 2 }} onClose={() => setNote(null)}>
            {note.text}
          </Alert>
        )}
      </CardContent>
    </Card>
  )
}
