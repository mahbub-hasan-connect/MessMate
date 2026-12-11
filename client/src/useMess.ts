import { messApi } from './api/endpoints'
import { useApp } from './auth/AppContext'
import { useLoad } from './useLoad'

/** Details of the selected mess, including whether the signed-in user is its Manager. */
export function useMess() {
  const { messId } = useApp()
  const { data, reload } = useLoad(() => messApi.details(messId!), [messId])
  return { mess: data, isManager: data?.myRole === 'Manager', reload }
}
