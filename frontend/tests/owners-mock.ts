const mappings: Record<string, unknown>[] = []
if (location.search.includes('conflicts')) {
  for (const email of ['anna@example.test', 'anna2@example.test']) mappings.push({ platformUserEmail: email,
    crmOwnerId: 'crm-anna', crmOwnerName: 'Müller, Anna', crmOwnerEmail: 'crm@example.test', role: 'primary', membershipId: email })
}
const owners = [{ id: 'crm-anna', displayName: 'Müller, Anna', email: 'crm@example.test', isActive: true },
  { id: 'crm-bert', displayName: 'Bert Beispiel', email: 'bert@example.test', isActive: true }]
const context = {
  activeTenantId: 'tenant', activeTenant: { isTenantAdmin: !location.search.includes('reader') },
  user: { email: 'admin@example.test' }, error: null,
  authorizedFetch: async (url: string, init?: RequestInit) => {
    if (url.endsWith('/users')) return Response.json([
      { id: 'member-anna', email: 'anna@example.test', firstName: 'Anna', lastName: 'Müller' },
      { id: 'member-anna2', email: 'anna2@example.test', firstName: 'Anna', lastName: 'Müller' },
      { id: 'admin', email: 'admin@example.test', firstName: 'Admin', lastName: 'Test' }])
    if (url.endsWith('/ownership/issues')) return Response.json([])
    if (url.endsWith('/suggestions')) {
      if (location.search.includes('failure')) return new Response('', { status: 503 })
      return Response.json([{ crmOwnerId: 'crm-anna', name: 'Müller, Anna', email: 'crm@example.test', ambiguous: true,
        candidates: [{ membershipId: 'member-anna', name: 'Anna Müller', email: 'anna@example.test', reason: 'Vor- und Nachname stimmen nach Normalisierung überein' },
          { membershipId: 'member-anna2', name: 'Anna Müller', email: 'anna2@example.test', reason: 'Vor- und Nachname stimmen nach Normalisierung überein' }]
          .filter(c => !mappings.some(m => m.platformUserEmail === c.email && m.crmOwnerId === 'crm-anna')) }])
    }
    if (init?.method === 'PUT') {
      const body = JSON.parse(init.body as string)
      if (mappings.some(m => body.crmOwnerIds.includes(m.crmOwnerId) &&
        !(m.platformUserEmail === body.previousPlatformUserEmail && m.crmOwnerId === body.previousCrmOwnerId) && m.platformUserEmail !== body.platformUserEmail))
        return Response.json({ message: 'CRM-Benutzer ist bereits zugeordnet.' }, { status: 400 })
      if (body.previousPlatformUserEmail) {
        const index = mappings.findIndex(m => m.platformUserEmail === body.previousPlatformUserEmail && m.crmOwnerId === body.previousCrmOwnerId)
        if (index >= 0) mappings.splice(index, 1)
      }
      for (const id of body.crmOwnerIds as string[]) {
        const owner = owners.find(o => o.id === id)!
        const existing = mappings.find(m => m.platformUserEmail === body.platformUserEmail && m.crmOwnerId === id)
        if (body.role === 'primary') mappings.filter(m => m.crmOwnerId === id).forEach(m => m.role = 'representative')
        if (existing) { existing.role = body.role; existing.membershipId = 'verified-member' }
        else
          mappings.push({ platformUserEmail: body.platformUserEmail, platformUserSubject: body.platformUserSubject, crmOwnerId: id,
            crmOwnerName: owner.displayName, crmOwnerEmail: owner.email, updatedAt: new Date().toISOString(), role: body.role, membershipId: 'verified-member' })
      }
    }
    if (init?.method === 'DELETE') {
      const target = new URL(url, location.origin)
      const email = decodeURIComponent(target.pathname.split('/').at(-1)!)
      const index = mappings.findIndex(m => m.platformUserEmail === email && m.crmOwnerId === target.searchParams.get('crmOwnerId'))
      if (index >= 0) mappings.splice(index, 1)
    }
    return Response.json({ currentUser: { subject: 'admin-id', email: 'admin@example.test', displayName: 'Admin' }, crmOwners: owners, mappings })
  },
}
const log = () => {}
export const useApplicationContext = () => context
export const usePlatformLog = () => log
