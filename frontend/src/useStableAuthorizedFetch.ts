import { useCallback, useLayoutEffect, useRef } from 'react'

type AuthorizedFetch = (path: string, options?: RequestInit) => Promise<Response>

// Keep effects stable across session refreshes, but always use the current auth client.
export function useStableAuthorizedFetch(fetcher: AuthorizedFetch): AuthorizedFetch {
  const current = useRef(fetcher)
  useLayoutEffect(() => { current.current = fetcher }, [fetcher])
  return useCallback((path: string, options?: RequestInit) => current.current(path, options), [])
}
