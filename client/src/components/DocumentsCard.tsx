import DeleteOutlineIcon from '@mui/icons-material/DeleteOutlined'
import DescriptionOutlinedIcon from '@mui/icons-material/DescriptionOutlined'
import UploadFileIcon from '@mui/icons-material/UploadFile'
import VisibilityOutlinedIcon from '@mui/icons-material/VisibilityOutlined'
import { Alert, Box, Button, Card, CardContent, Chip, Divider, LinearProgress, Stack, Typography } from '@mui/material'
import { Fragment, useRef, useState, type ChangeEvent } from 'react'
import { filesApi } from '../api/endpoints'
import { DOCUMENT_KINDS, type DocumentKind, type MemberDocument } from '../api/types'
import { documentLabel, fileSize, localDate, openBlob } from '../format'
import { useLoad } from '../useLoad'

/**
 * Identity documents. Without `view`, my own: upload / replace, view, delete. With `view` (the manager
 * looking at a member), read-only: which are uploaded, and View.
 */
export function DocumentsCard({
  view,
}: {
  view?: { list: () => Promise<MemberDocument[]>; open: (kind: DocumentKind) => Promise<Blob | null> }
}) {
  const own = view === undefined
  const { data, error, reload } = useLoad(() => (own ? filesApi.myDocuments() : view.list()), [own])
  const input = useRef<HTMLInputElement>(null)
  const [target, setTarget] = useState<DocumentKind | null>(null)
  const [note, setNote] = useState<{ type: 'success' | 'error'; text: string } | null>(null)
  const [busy, setBusy] = useState(false)

  const run = async (action: () => Promise<unknown>, done?: string) => {
    setBusy(true)
    setNote(null)
    try {
      await action()
      if (done) setNote({ type: 'success', text: done })
      await reload()
    } catch (e) {
      setNote({ type: 'error', text: e instanceof Error ? e.message : 'Something went wrong.' })
    } finally {
      setBusy(false)
    }
  }

  const show = (kind: DocumentKind) =>
    run(async () => {
      const blob = own ? await filesApi.myDocument(kind) : await view.open(kind)
      if (!blob) throw new Error('The file is not there. Please upload it again.')
      openBlob(blob)
    })

  const pick = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (file && target) void run(() => filesApi.uploadDocument(target, file), `${documentLabel(target)} uploaded.`)
  }

  const content = (
    <>
      {own && (
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1.5 }}>
          Upload a scan or photo of your NID, birth certificate or passport: JPG, PNG or PDF, up to 5 MB each.
          Only you and your mess manager can see them.
        </Typography>
      )}
      {error && <Alert severity="error">{error}</Alert>}
      {!data && !error && <LinearProgress />}
      {data && (
        <Stack divider={<Divider flexItem />}>
          {DOCUMENT_KINDS.map((kind) => {
            const doc = data.find((d) => d.kind === kind)
            return (
              <Fragment key={kind}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} sx={{ py: 1.25, alignItems: { sm: 'center' } }}>
                  <DescriptionOutlinedIcon color={doc ? 'primary' : 'disabled'} />
                  <Box sx={{ flex: 1, minWidth: 0 }}>
                    <Typography variant="body1" sx={{ fontWeight: 600 }}>
                      {documentLabel(kind)}
                    </Typography>
                    {doc ? (
                      <Typography variant="caption" color="text.secondary" noWrap component="div">
                        {doc.fileName} · {fileSize(doc.sizeBytes)} · uploaded {localDate(doc.uploadedAtUtc)}
                      </Typography>
                    ) : (
                      <Chip size="small" label="Not uploaded" variant="outlined" sx={{ mt: 0.5 }} />
                    )}
                  </Box>
                  <Stack direction="row" spacing={0.5}>
                    {doc && (
                      <Button size="small" startIcon={<VisibilityOutlinedIcon />} disabled={busy} onClick={() => show(kind)}>
                        View
                      </Button>
                    )}
                    {own && (
                      <Button
                        size="small"
                        variant={doc ? 'text' : 'outlined'}
                        startIcon={<UploadFileIcon />}
                        disabled={busy}
                        onClick={() => {
                          setTarget(kind)
                          input.current?.click()
                        }}
                      >
                        {doc ? 'Replace' : 'Upload'}
                      </Button>
                    )}
                    {own && doc && (
                      <Button
                        size="small"
                        color="error"
                        startIcon={<DeleteOutlineIcon />}
                        disabled={busy}
                        onClick={() =>
                          window.confirm(`Delete your ${documentLabel(kind)}?`) &&
                          run(() => filesApi.deleteDocument(kind), `${documentLabel(kind)} deleted.`)
                        }
                      >
                        Delete
                      </Button>
                    )}
                  </Stack>
                </Stack>
              </Fragment>
            )
          })}
        </Stack>
      )}
      {own && <input ref={input} type="file" hidden accept="image/jpeg,image/png,application/pdf" onChange={pick} />}
      {note && (
        <Alert severity={note.type} sx={{ mt: 1.5 }} onClose={() => setNote(null)}>
          {note.text}
        </Alert>
      )}
    </>
  )

  return own ? (
    <Card variant="outlined">
      <CardContent>
        <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 0.5 }}>
          Documents
        </Typography>
        {content}
      </CardContent>
    </Card>
  ) : (
    content
  )
}
