import VisibilityIcon from '@mui/icons-material/VisibilityOutlined'
import VisibilityOffIcon from '@mui/icons-material/VisibilityOffOutlined'
import { IconButton, InputAdornment, TextField, type TextFieldProps } from '@mui/material'
import { useState, type ReactNode } from 'react'

type PasswordFieldProps = Omit<TextFieldProps, 'type' | 'slotProps'> & {
  /** For a field that has a placeholder but no label. */
  ariaLabel?: string
  startIcon?: ReactNode
}

/** A password box with an eye button that shows what is typed. */
export function PasswordField({ ariaLabel, startIcon, sx, ...props }: PasswordFieldProps) {
  const [shown, setShown] = useState(false)
  return (
    <TextField
      {...props}
      type={shown ? 'text' : 'password'}
      // Edge draws its own eye in password boxes; one is enough.
      sx={[{ '& input::-ms-reveal': { display: 'none' } }, ...(Array.isArray(sx) ? sx : [sx])]}
      slotProps={{
        htmlInput: { 'aria-label': ariaLabel, autoCapitalize: 'none', spellCheck: false },
        input: {
          startAdornment: startIcon && <InputAdornment position="start">{startIcon}</InputAdornment>,
          endAdornment: (
            <InputAdornment position="end">
              <IconButton
                edge="end"
                size="small"
                aria-label={shown ? 'Hide password' : 'Show password'}
                onMouseDown={(e) => e.preventDefault()} // keeps the cursor in the box
                onClick={() => setShown((now) => !now)}
              >
                {shown ? <VisibilityOffIcon fontSize="small" /> : <VisibilityIcon fontSize="small" />}
              </IconButton>
            </InputAdornment>
          ),
        },
      }}
    />
  )
}
