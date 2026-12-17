import type { useApplicationContext } from '@hammer2fall/identity-platform-react'

// Session polling and token rotation do not change the data's user scope.
export function salesUserKey(user: ReturnType<typeof useApplicationContext>['user']): string | null {
  return user ? JSON.stringify([user.email, user.username, user.displayName, [...(user.roles ?? [])].sort()]) : null
}
