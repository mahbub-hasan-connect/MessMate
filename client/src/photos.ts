// A tiny signal so the top bar avatar reloads after the user changes their photo.

const EVENT = 'messmate:photo-changed'

/** Call after uploading or removing the profile photo. */
export const photoChanged = () => window.dispatchEvent(new Event(EVENT))

/** Runs listener whenever photoChanged() is called; returns the unsubscribe function. */
export const onPhotoChanged = (listener: () => void) => {
  window.addEventListener(EVENT, listener)
  return () => window.removeEventListener(EVENT, listener)
}
