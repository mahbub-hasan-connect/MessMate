// A tiny signal between the pages where the manager changes something and the places that show the
// result: the notification bell, the dashboard and the bill boards.
import { useEffect } from 'react'

const EVENT = 'messmate:approvals-changed'

/** Call after approving, rejecting or recording something, so everything that depends on it updates at once. */
export const approvalsChanged = () => window.dispatchEvent(new Event(EVENT))

/** Runs listener whenever approvalsChanged() is called; returns the unsubscribe function. */
export const onApprovalsChanged = (listener: () => void) => {
  window.addEventListener(EVENT, listener)
  return () => window.removeEventListener(EVENT, listener)
}

/** Reloads a section's data whenever another section calls approvalsChanged(). */
export function useReloadOnChange(reload: () => Promise<void>) {
  useEffect(() => onApprovalsChanged(() => void reload()), [reload])
}
