import { useSyncExternalStore } from 'react'
const testWindow = window as typeof window & { goalSessionVersion?: number; goalRequestCount?: number }
const subscribeSession = (listener: () => void) => {
  window.addEventListener('goal-session-refresh', listener)
  return () => window.removeEventListener('goal-session-refresh', listener)
}
const types = [
  { key: 'cold-call', name: 'Kaltakquise-Anruf' },
  { key: 'lead-reactivation-call', name: 'Lead-Reaktivierungsanruf' },
    { key: 'pipeline', name: 'Pipeline nachfassen' },
]
const profiles: Record<string, unknown>[] = []
const plans: Record<string, unknown>[] = []
let employeeRole = ''
const roles: { id: string; name: string; revision: string }[] = []
const context = {
  activeTenantId: 'synthetic', user: { email: 'admin@example.test' },
  activeTenant: { isTenantAdmin: !window.location.search.includes('readonly') },
  authorizedFetch: async (url: string, init?: RequestInit) => {
    testWindow.goalRequestCount = (testWindow.goalRequestCount ?? 0) + 1
    if (url.includes('/sales-tasks/roles')) {
      if (!init?.method) return Response.json(roles.map(role => ({ ...role, employees: employeeRole === role.id ? 1 : 0, profiles: profiles.filter(p => p.roleId === role.id).length })))
      const id = url.split('/').pop()
      if (init.method === 'DELETE') { const index = roles.findIndex(r => r.id === id); if (index >= 0) roles.splice(index, 1) }
      else {
        const body = JSON.parse(init.body as string)
        const existing = roles.find(r => r.id === id)
        if (existing) { existing.name = body.name; existing.revision = crypto.randomUUID() }
        else roles.push({ id: crypto.randomUUID(), name: body.name, revision: crypto.randomUUID() })
      }
      return new Response(null, { status: 204 })
    }
    if (url.endsWith('/reference-issues')) return Response.json([])
    if (url.endsWith('/types')) return Response.json(types)
    if (url.endsWith('/rules')) return Response.json([...types.map((type, index) => ({ ...type,
      key: ['DEFAULT-COLD-CALL', 'DEFAULT-REACTIVATION', 'USR-pipeline'][index],
      description: 'Erzeugt Aufgaben aus CRM-Daten.' })),
      { key: 'USR-retail', name: 'Kaltkontakte Handel', description: 'Eigene Regel für Handelskontakte.' }])
    if (window.location.search.includes('load-error')) return new Response('', { status: 503 })
    if (url.endsWith('/industries')) return Response.json(['Baugewerbe', 'Handel'])
    if (url.endsWith('/plans')) {
      const personal = plans.find(p => p.membershipId === 'employee')
      const effective = personal ? [{ plan: personal.id, configuration: personal.configuration, inherited: false }]
        : profiles.filter(p => p.roleId === employeeRole && employeeRole).map(p => ({ plan: p.id, configuration: { goals: p.items, industries: p.industries }, inherited: true }))
      return Response.json({ employees: [{ id: 'employee', email: 'employee@example.test', roleId: employeeRole, role: roles.find(r => r.id === employeeRole)?.name, effective }], plans })
    }
    if (url.endsWith('/role') && init?.method === 'PUT') { employeeRole = JSON.parse(init.body as string).roleId; return new Response(null, { status: 204 }) }
    if (url.endsWith('/employees/employee') && init?.method === 'DELETE') {
      const index = plans.findIndex(p => p.membershipId === 'employee')
      if (index >= 0) plans.splice(index, 1)
      return new Response(null, { status: 204 })
    }
    if (url.endsWith('/mine/overview')) return Response.json({ tasks: [
      { id: 'assignment', ruleCode: 'rule-a', taskType: 'cold-call', title: 'Testlead', industry: 'Baugewerbe', assignedOn: '2026-11-26',
        crmUrl: 'https://crm.example.test/lead/1', crmTaskUrl: 'https://crm.example.test/tasks/2', crmStatus: 'Completed', crmCompletedAt: '2026-11-26T12:00:00Z' },
      { id: 'assignment-2', ruleCode: 'rule-b', taskType: 'cold-call', title: 'Weiterer Lead', industry: 'Handel', assignedOn: '2026-11-26',
        crmUrl: null, crmTaskUrl: null, crmStatus: null, crmCompletedAt: null },
    ], rules: [
      { code: 'rule-a', title: 'Kaltkontakte Bau', description: 'Bauunternehmen telefonisch kontaktieren.', count: 1 },
      { code: 'rule-b', title: 'Kaltkontakte Handel', description: 'Handelsunternehmen kontaktieren.', count: 1 },
      { code: 'rule-empty', title: 'Weitere Kampagne', description: '', count: 0 },
    ] })
    if (url.endsWith('/mine')) return Response.json([{ id: 'assignment', taskType: 'cold-call', title: 'Testlead',
      industry: 'Baugewerbe', assignedOn: '2026-11-26', crmUrl: 'https://crm.example.test/lead/1',
      crmTaskUrl: 'https://crm.example.test/tasks/2', crmStatus: 'Completed', crmCompletedAt: '2026-11-26T12:00:00Z' }])
    if (init?.method === 'POST' || init?.method === 'PUT') {
      if (window.location.search.includes('conflict')) return Response.json({ message: 'Das Profil wurde inzwischen geändert.' }, { status: 409 })
      if (url.endsWith('/deactivate')) {
        const plan = plans.find(item => item.id === url.split('/').at(-2))
        if (!plan) return new Response('', { status: 404 })
        plan.deactivatedAt = new Date().toISOString()
        return Response.json(plan)
      }
      const body = JSON.parse(init.body as string)
      if (url.startsWith('/api/sales-tasks/')) {
        const membershipId = url.includes('/employees/') ? url.split('/').pop() : null
        const existingId = init.method === 'PUT' && membershipId === null ? url.split('/').pop() : undefined
        const plan = { id: existingId ?? crypto.randomUUID(), revision: crypto.randomUUID(), deactivatedAt: null,
          name: body.name, membershipId, startsOn: body.startsOn, endsOn: body.endsOn,
          configuration: { goals: body.goals, industries: body.industries }, roleIds: body.roleIds }
        const index = plans.findIndex(item => item.id === plan.id)
        if (index >= 0) plans.splice(index, 1, plan); else plans.push(plan)
        return Response.json(plan)
      }
      const id = init.method === 'PUT' ? url.split('/').pop()! : crypto.randomUUID()
      if (body.items.some((item: Record<string, unknown>) => 'sharePercent' in item || 'minutesPerTask' in item || 'priority' in item))
        return Response.json({ message: 'Hidden legacy planning fields must not be sent by the quantity editor.' }, { status: 400 })
      // The real read DTO includes historical fields, even though this editor only edits quantities.
      const profile = { ...body, id, revision: crypto.randomUUID(),
        items: body.items.map((item: Record<string, unknown>) => ({ ...item, sharePercent: 0, minutesPerTask: 0, priority: 0 })) }
      const index = profiles.findIndex(p => p.id === id)
      if (index >= 0) profiles.splice(index, 1, profile); else profiles.push(profile)
      return Response.json(profile)
    }
    return Response.json(profiles.map(p => ({ ...p, role: roles.find(r => r.id === p.roleId)?.name })))
  },
}
export const useApplicationContext = () => {
  const version = useSyncExternalStore(subscribeSession, () => testWindow.goalSessionVersion ?? 0)
  return version === 0 ? context : { ...context, user: { ...context.user, accessToken: `synthetic-token-${version}` },
    authorizedFetch: (url: string, init?: RequestInit) => context.authorizedFetch(url, init) }
}
