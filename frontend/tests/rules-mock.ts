const rules: Record<string, unknown>[] = []
if (location.search.includes('defaults')) rules.push({ id: 'rule-1', code: 'DEFAULT-FOLLOW-UP', displayName: 'Wiedervorlage bearbeiten', description: 'Bestehende Folgeschritte ohne Freigabe zuordnen.' + ' Eine lange fachliche Beschreibung muss vollständig umbrechen und die Aktionen sichtbar lassen.'.repeat(12),
  version: 1, enabled: false, configuration: { source: 'work-item', scope: 'acquisition', priority: 70,
    groups: [[{ field: 'previousStep', operator: 'eq', value: 'true' }, { field: 'requiresApproval', operator: 'eq', value: 'false' }]] } })
const queryCase = location.search.includes('query-case')
if (queryCase) rules.push({ id: 'query-case', displayName: 'Vertragsfall', version: 1, enabled: false,
  configuration: { source: 'customer', scope: 'customer', priority: 50, schemaVersion: 2,
    bindings: [{ alias: 'contracts', source: 'contract', from: 'target', foreignKey: 'customerId', reverse: true, quantifier: 'any' }],
    groups: [[{ entity: 'contracts', field: 'endAt', operator: 'present', value: '' }]], deduplicationFields: [] } })
const graphCatalog = queryCase ? { sources: [
  { key: 'customer', name: 'Kunden', fields: [{ key: 'id', name: 'Datensatz-ID', kind: 'id', operators: ['present'] }] },
  { key: 'contract', name: 'Verträge', fields: [{ key: 'endAt', name: 'Vertragsende', kind: 'date', operators: ['present', 'withinDays'] }] }],
  links: [{ from: 'customer', to: 'contract', foreignKey: 'customerId', reverse: true }] } : {}
const context = {
  activeTenantId: 'tenant', activeTenant: { isTenantAdmin: !location.search.includes('reader') }, user: { email: 'admin@example.test' },
  authorizedFetch: async (url: string, init?: RequestInit) => {
    if (url.endsWith('/defaults/preview')) return Response.json({ revision: 'test-artifact', previewToken: 'restore-proof',
      additionalRulesToDeactivate: ['Zusätzliche Regel'], rules: [{ code: 'query-case', displayName: 'Vertragsfall', enabled: true, caseExplanation: 'Verknüpftes Vertragsende definiert den Fall.' }] })
    if (url.endsWith('/defaults/restore')) {
      const body = JSON.parse(init?.body as string)
      if (body.previewToken !== 'restore-proof') return Response.json({ message: 'Vorschau fehlt' }, { status: 409 })
      const state = window as unknown as { restoreCalls?: number }; state.restoreCalls = (state.restoreCalls ?? 0) + 1
      return Response.json({ changed: 2, revision: 'test-artifact' })
    }
    if (location.search.includes('failure')) return Response.json({ message: 'Testfehler' }, { status: 503 })
    if (!init?.method) return Response.json({ ...graphCatalog, rules, types: [{ key: 'follow-up', name: 'Wiedervorlage bearbeiten' }, { key: 'cold-call', name: 'Kaltakquise-Anruf' }],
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
