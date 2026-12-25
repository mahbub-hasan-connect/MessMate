import DeleteIcon from '@mui/icons-material/DeleteOutlined'
import FileIcon from '@mui/icons-material/DescriptionOutlined'
import UploadIcon from '@mui/icons-material/UploadFile'
import ViewIcon from '@mui/icons-material/VisibilityOutlined'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Divider, LinearProgress, Stack, Typography } from '@mui/material'
import { useEffect, useRef, useState, type ChangeEvent, type ReactNode } from 'react'
import { documentApi } from '../api/endpoints'
import { DOCUMENT_KINDS, type DocumentKind, type MemberDocument } from '../api/types'
import { fileSize, localDate, longDate } from '../format'
import { AskDialog, Pill, type Question } from '../shell/ui'
import { useLoad } from '../useLoad'
import { DOCUMENT_TYPES, documentNames, documentProblem } from './documents'

/** My optional documents: upload, look at, replace and delete them. No approval needed. */
export function MyDocuments() {
  const { data, error, reload } = useLoad(() => documentApi.mine(), [])
  const picker = useRef<HTMLInputElement>(null)
  const kind = useRef<DocumentKind>('Nid')
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null)
  const [question, setQuestion] = useState<Question | null>(null)

  const run = async (action: () => Promise<unknown>, done: string) => {
    setBusy(true)
    setMessage(null)
    try {
      await action()
      await reload()
      setMessage({ type: 'success', text: done })
    } catch (e) {
      setMessage({ type: 'error', text: e instanceof Error ? e.message : 'Something went wrong.' })
    } finally {
      setBusy(false)
    }
  }

  const picked = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    const target = kind.current
    event.target.value = '' // so the same file can be chosen again
    if (!file) return
    const problem = documentProblem(file)
    if (problem) setMessage({ type: 'error', text: problem })
    else void run(() => documentApi.upload(target, file), `${documentNames[target]} uploaded.`)
  }

  return (
    <>
      <Typography variant="body2" color="text.secondary" sx={{ px: 0.5, mb: 1 }}>
        Optional. JPG, PNG or PDF, up to 5 MB each. Only you and your mess manager can see them.
      </Typography>
      {message && <Alert severity={message.type} onClose={() => setMessage(null)} sx={{ mb: 1 }}>{message.text}</Alert>}
      {busy && <LinearProgress />}
      <Rows
        documents={data}
        error={error}
        open={documentApi.myFile}
        actions={(k, document) => (
          <>
            <Button
              size="small"
              variant={document ? 'text' : 'outlined'}
              startIcon={<UploadIcon />}
              disabled={busy}
              aria-label={`${document ? 'Replace' : 'Upload'} ${documentNames[k]}`}
              onClick={() => {
                kind.current = k
                picker.current?.click()
              }}
            >
              {document ? 'Replace' : 'Upload'}
            </Button>
            {document && (
              <Button
                size="small"
                color="error"
                startIcon={<DeleteIcon />}
                disabled={busy}
                aria-label={`Delete ${documentNames[k]}`}
                onClick={() =>
                  setQuestion({
                    title: `Delete your ${documentNames[k]}?`,
                    text: 'The file is removed for you and your manager. You can upload it again later.',
                    button: 'Delete',
                    onYes: () => void run(() => documentApi.remove(k), `${documentNames[k]} deleted.`),
                  })
                }
              >
                Delete
              </Button>
            )}
          </>
        )}
      />
      <input ref={picker} type="file" hidden accept={DOCUMENT_TYPES.join(',')} onChange={picked} />
      <AskDialog question={question} onClose={() => setQuestion(null)} />
    </>
  )
}

/** A member's documents, to look at only (manager). */
export function MemberDocuments({ messId, memberId }: { messId: string; memberId: string }) {
  const { data, error } = useLoad(() => documentApi.ofMember(messId, memberId), [messId, memberId])
  return <Rows documents={data} error={error} open={(kind) => documentApi.memberFile(messId, memberId, kind)} />
}

function Rows({ documents, error, open, actions }: {
  documents: MemberDocument[] | null
  error: string | null
  open: (kind: DocumentKind) => Promise<Blob>
  actions?: (kind: DocumentKind, document?: MemberDocument) => ReactNode
}) {
  const [shown, setShown] = useState<MemberDocument | null>(null)
  if (error) return <Alert severity="error">{error}</Alert>
  if (!documents) return <LinearProgress />

  return (
    <>
      <Stack divider={<Divider flexItem />}>
        {DOCUMENT_KINDS.map((kind) => {
          const document = documents.find((d) => d.kind === kind)
          return (
            <Stack key={kind} direction="row" sx={{ flexWrap: 'wrap', alignItems: 'center', gap: 1.5, px: 0.5, py: 1.25 }}>
              <FileIcon color={document ? 'primary' : 'disabled'} />
              <Box sx={{ flex: '1 1 180px', minWidth: 0 }}>
                <Typography sx={{ fontWeight: 600 }}>{documentNames[kind]}</Typography>
                {document && (
                  <Typography variant="body2" color="text.secondary" noWrap title={document.fileName}>
                    {longDate(localDate(document.uploadedAtUtc))} · {fileSize(document.sizeBytes)} · {document.fileName}
                  </Typography>
                )}
              </Box>
              {!document && <Pill label="Not uploaded" tone="grey" />}
              <Stack direction="row" sx={{ gap: 0.5 }}>
                {document && (
                  <Button size="small" startIcon={<ViewIcon />} aria-label={`View ${documentNames[kind]}`} onClick={() => setShown(document)}>
                    View
                  </Button>
                )}
                {actions?.(kind, document)}
              </Stack>
            </Stack>
          )
        })}
      </Stack>
      {shown && <Viewer document={shown} open={open} onClose={() => setShown(null)} />}
    </>
  )
}

/** Shows a picture in the app. A PDF opens in its own tab, because phones cannot show one inside a page. */
function Viewer({ document, open, onClose }: { document: MemberDocument; open: (kind: DocumentKind) => Promise<Blob>; onClose: () => void }) {
  const { data: url, error } = useLoad(async () => URL.createObjectURL(await open(document.kind)), [document.kind])
  const name = documentNames[document.kind]
  const isPdf = document.contentType === 'application/pdf'

  useEffect(() => () => {
    if (url) URL.revokeObjectURL(url)
  }, [url])

  return (
    <Dialog open onClose={onClose} maxWidth="md" fullWidth>
      <DialogTitle sx={{ fontWeight: 700 }}>{name}</DialogTitle>
      <DialogContent>
        {error && <Alert severity="error">{error}</Alert>}
        {!url && !error && <LinearProgress />}
        {url && !isPdf && <Box component="img" src={url} alt={name} sx={{ display: 'block', maxWidth: '100%', maxHeight: '65vh', mx: 'auto', borderRadius: '8px' }} />}
        {url && isPdf && <Typography color="text.secondary">This document is a PDF: {document.fileName}</Typography>}
      </DialogContent>
      <DialogActions>
        {url && isPdf && <Button variant="contained" href={url} target="_blank" rel="noopener">Open PDF</Button>}
        {url && <Button href={url} download={document.fileName}>Download</Button>}
        <Button onClick={onClose}>Close</Button>
      </DialogActions>
    </Dialog>
  )
}
