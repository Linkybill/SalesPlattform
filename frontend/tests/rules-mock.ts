const rules: Record<string, unknown>[] = []
if (location.search.includes('defaults')) rules.push({ id: 'rule-1', code: 'DEFAULT-FOLLOW-UP', displayName: 'Wiedervorlage bearbeiten', description: 'Bestehende Folgeschritte ohne Freigabe zuordnen.' + ' Eine lange fachliche Beschreibung muss vollständig umbrechen und die Aktionen sichtbar lassen.'.repeat(12),
  version: 1, enabled: false, configuration: { source: 'work-item', scope: 'acquisition', priority: 70,
    groups: [[{ field: 'previousStep', operator: 'eq', value: 'true' }, { field: 'requiresApproval', operator: 'eq', value: 'false' }]] } })
const context = {
  activeTenantId: 'tenant', activeTenant: { isTenantAdmin: !location.search.includes('reader') }, user: { email: 'admin@example.test' },
  authorizedFetch: async (url: string, init?: RequestInit) => {
    if (location.search.includes('failure')) return Response.json({ message: 'Testfehler' }, { status: 503 })
    if (!init?.method) return Response.json({ rules, types: [{ key: 'follow-up', name: 'Wiedervorlage bearbeiten' }, { key: 'cold-call', name: 'Kaltakquise-Anruf' }],
      pipelines: [{ id: 'pipeline-1', name: 'Bestandskunden' }], stages: [{ id: 'stage-1', pipelineId: 'pipeline-1', name: 'Nachfassen' }] })
    const body = init.body ? JSON.parse(init.body as string) : {}
    if (url.endsWith('/preview')) return Response.json({ matches: 1, available: 1, evaluatedAt: new Date().toISOString(), previewToken: 'test-proof', explanation: 'Ein passender Datensatz.',
      examples: [{ id: 'deal-1', name: 'Beispielkunde', pipeline: 'Bestandskunden', stage: 'Nachfassen', industry: 'Handel', status: 'open', lastContactAt: null, phone: null, matchingGroups: [1] }] })
    if (url.endsWith('/activate') || url.endsWith('/deactivate')) {
      if (location.search.includes('conflict')) return Response.json({ message: 'Bitte die gespeicherte Regel erneut in der Vorschau prüfen.' }, { status: 409 })
      const rule = rules[0]; rule.enabled = url.endsWith('/activate'); rule.version = Number(rule.version) + 1
      return Response.json(rule)
    }
    const rule = { ...body, id: body.id ?? 'rule-1', version: (body.version ?? 0) + 1, enabled: false }
    rules.splice(0, rules.length, rule)
    return Response.json(rule)
  },
}
export const useApplicationContext = () => context
