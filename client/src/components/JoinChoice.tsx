import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import HomeWorkIcon from '@mui/icons-material/HomeWorkOutlined'
import KeyIcon from '@mui/icons-material/VpnKeyOutlined'
import SendIcon from '@mui/icons-material/SendOutlined'
import { Alert, Box, Button, ButtonBase, Stack, TextField, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'
import { useEffect, useState, type ReactNode } from 'react'
import { messApi } from '../api/endpoints'
import type { JoinPreview } from '../api/types'

const JOIN_CODE_LENGTH = 8

/** The mess someone is about to join, and how: a code lets them in at once, a request waits for the manager. */
export type JoinTarget = { mess: JoinPreview; how: 'code'; code: string } | { mess: JoinPreview; how: 'request'; note: string }

/** "I have a code" or "Send a request", used on sign-up and by a signed-in person without a mess. */
export function JoinChoice({ start, onChange }: { start: { how: 'code' | 'request'; code?: string; contact?: string }; onChange: (target: JoinTarget | null) => void }) {
  const [how, setHow] = useState(start.how)
  const pick = (value: 'code' | 'request') => {
    if (value === how) return
    setHow(value)
    onChange(null)
  }
  return (
    <Stack spacing={2}>
      <Box role="radiogroup" aria-label="How do you want to join?" sx={{ display: 'grid', gap: 1.5, gridTemplateColumns: { xs: 'minmax(0,1fr)', sm: 'repeat(2, minmax(0,1fr))' } }}>
        <Option icon={<KeyIcon />} title="I have a code" text="You join at once" on={how === 'code'} onClick={() => pick('code')} />
        <Option icon={<SendIcon />} title="Send a request" text="The manager lets you in" on={how === 'request'} onClick={() => pick('request')} />
      </Box>
      {how === 'code' ? <ByCode start={start.code ?? ''} onChange={onChange} /> : <ByRequest start={start.contact ?? ''} onChange={onChange} />}
    </Stack>
  )
}

function Option({ icon, title, text, on, onClick }: { icon: ReactNode; title: string; text: string; on: boolean; onClick: () => void }) {
  return (
    <ButtonBase
      role="radio"
      aria-checked={on}
      onClick={onClick}
      sx={{
        display: 'flex', justifyContent: 'flex-start', gap: 1.5, p: 1.5, borderRadius: '14px', textAlign: 'left',
        border: 1, borderColor: on ? 'primary.main' : 'divider', boxShadow: (t) => (on ? `0 0 0 1px ${t.palette.primary.main}` : 'none'),
        bgcolor: (t) => (on ? alpha(t.palette.primary.main, 0.08) : undefined),
        '&.Mui-focusVisible': { outline: '2px solid', outlineColor: 'primary.main', outlineOffset: 2 },
      }}
    >
      <Box sx={{ width: 42, height: 42, flexShrink: 0, borderRadius: '12px', display: 'grid', placeItems: 'center', color: on ? 'primary.contrastText' : 'primary.main', bgcolor: (t) => (on ? t.palette.primary.main : alpha(t.palette.primary.main, 0.12)) }}>{icon}</Box>
      <Box>
        <Typography sx={{ fontWeight: 700 }}>{title}</Typography>
        <Typography variant="body2" color="text.secondary">{text}</Typography>
      </Box>
    </ButtonBase>
  )
}

/** The mess that was found. Shows its name and manager, so nobody joins the wrong one. */
export function FoundMess({ mess, title }: { mess: JoinPreview; title: string }) {
  return (
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.75, p: 1.75, borderRadius: '14px', bgcolor: (t) => alpha(t.palette.success.main, 0.1), border: 1, borderColor: (t) => alpha(t.palette.success.main, 0.35) }}>
      <HomeWorkIcon color="success" sx={{ fontSize: 34 }} />
      <Box sx={{ flexGrow: 1, minWidth: 0 }}>
        <Typography variant="body2" color="text.secondary">{title}</Typography>
        <Typography sx={{ fontWeight: 800, fontSize: 18, lineHeight: 1.3 }}>{mess.name}</Typography>
        <Typography variant="body2" color="text.secondary">Manager: {mess.managerName}</Typography>
      </Box>
      <CheckCircleIcon color="success" />
    </Box>
  )
}

function ByCode({ start, onChange }: { start: string; onChange: (target: JoinTarget | null) => void }) {
  const [code, setCode] = useState(start)
  const [mess, setMess] = useState<JoinPreview | null>(null)
  const [error, setError] = useState<string | null>(null)

  // Look the mess up as soon as a whole code is typed.
  useEffect(() => {
    if (code.length !== JOIN_CODE_LENGTH) return
    let cancelled = false
    messApi
      .preview(code)
      .then((found) => {
        if (cancelled) return
        setMess(found)
        onChange({ mess: found, how: 'code', code })
      })
      .catch((e) => !cancelled && setError(e instanceof Error ? e.message : 'No mess has this code.'))
    return () => {
      cancelled = true
    }
  }, [code, onChange])

  return (
    <Stack spacing={1.5}>
      <TextField
        size="small"
        label="Mess code"
        value={code}
        onChange={(e) => {
          setCode(e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, JOIN_CODE_LENGTH))
          setMess(null)
          setError(null)
          onChange(null)
        }}
        helperText="The 8 letters and numbers from your manager."
        slotProps={{ htmlInput: { autoCapitalize: 'characters', autoComplete: 'off', spellCheck: false, style: { letterSpacing: 3, fontWeight: 700 } } }}
        sx={{ maxWidth: 300 }}
      />
      {error && <Alert severity="warning">{error}</Alert>}
      {mess && <FoundMess mess={mess} title="You are joining" />}
    </Stack>
  )
}

function ByRequest({ start, onChange }: { start: string; onChange: (target: JoinTarget | null) => void }) {
  const [contact, setContact] = useState(start)
  const [found, setFound] = useState<JoinPreview[]>([])
  const [mess, setMess] = useState<JoinPreview | null>(null)
  const [note, setNote] = useState('')
  const [error, setError] = useState<string | null>(null)

  const choose = (m: JoinPreview) => {
    setMess(m)
    onChange({ mess: m, how: 'request', note })
  }
  const find = async () => {
    setError(null)
    try {
      const messes = await messApi.findByManager(contact.trim())
      setFound(messes)
      if (messes.length === 1) choose(messes[0])
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not look for the mess.')
    }
  }

  return (
    <Stack spacing={1.5}>
      <Stack direction={{ xs: 'column', sm: 'row' }} sx={{ gap: 1, alignItems: { sm: 'flex-start' } }}>
        <TextField
          fullWidth
          size="small"
          label="Manager’s phone number or email"
          value={contact}
          onChange={(e) => {
            setContact(e.target.value)
            setFound([])
            setMess(null)
            setError(null)
            onChange(null)
          }}
          onKeyDown={(e) => {
            if (e.key !== 'Enter') return
            e.preventDefault() // Enter looks for the mess, it does not send the form
            if (contact.trim()) void find()
          }}
          helperText="We find the mess by its manager, so you cannot pick the wrong one."
        />
        <Button variant={mess ? 'outlined' : 'contained'} disabled={!contact.trim()} onClick={find} sx={{ flexShrink: 0, height: 40 }}>Find mess</Button>
      </Stack>
      {error && <Alert severity="warning">{error}</Alert>}
      {found.length > 1 && !mess && found.map((m) => <Button key={m.messId} variant="outlined" onClick={() => choose(m)}>{m.name}</Button>)}
      {mess && (
        <>
          <FoundMess mess={mess} title="Your request goes to" />
          <TextField
            size="small"
            label="Message to the manager (optional)"
            placeholder="e.g. I am Nayeem’s classmate, moving in on 1 January"
            value={note}
            onChange={(e) => {
              const text = e.target.value.slice(0, 200)
              setNote(text)
              onChange({ mess, how: 'request', note: text })
            }}
            multiline
            minRows={2}
          />
        </>
      )}
    </Stack>
  )
}
