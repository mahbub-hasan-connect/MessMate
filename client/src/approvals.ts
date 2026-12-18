// A tiny signal between the pages where the manager approves things and the notification bell.

const EVENT = 'messmate:approvals-changed'

/** Call after approving or rejecting something, so the bell updates at once. */
export const approvalsChanged = () => window.dispatchEvent(new Event(EVENT))

/** Runs listener whenever approvalsChanged() is called; returns the unsubscribe function. */
export const onApprovalsChanged = (listener: () => void) => {
  window.addEventListener(EVENT, listener)
  return () => window.removeEventListener(EVENT, listener)
}
