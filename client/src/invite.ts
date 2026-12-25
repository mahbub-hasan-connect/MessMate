// The invite link and the ready-made message a manager sends. The link carries the mess code.
const INVITE_KEY = 'messmate.invite'

export const inviteLink = (code: string) => `${window.location.origin}/join/${code}`

export const inviteMessage = (messName: string, code: string) =>
  `Join ${messName} on MessMate. Open this link and sign up:\n${inviteLink(code)}\n\nIf the link does not open, use this mess code: ${code}`

/** Remembers an opened invite while an existing user logs in. */
export const keepInvite = (code: string) => sessionStorage.setItem(INVITE_KEY, code)
export const keptInvite = () => sessionStorage.getItem(INVITE_KEY) ?? ''
export const dropInvite = () => sessionStorage.removeItem(INVITE_KEY)
