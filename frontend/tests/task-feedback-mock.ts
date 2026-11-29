const tasks = [
  { id: 'imported', ruleCode: 'crm:unruled', title: 'Importierte Aufgabe', status: 'open', canGiveFeedback: true, description: 'Beschreibung', crmCompletedAt: null },
  { id: 'rule', ruleCode: 'FILTER', title: 'Regelaufgabe', status: 'open', canGiveFeedback: false },
  { id: 'other', ruleCode: 'crm:unruled', title: 'Vertretungsaufgabe', status: 'open', canGiveFeedback: false },
]
const requests: unknown[] = []
Object.assign(window, { feedbackRequests: requests })
let failOnce = location.search.includes('failure')
const context = {
  activeTenantId: 'tenant', user: { email: 'employee@example.test' },
  authorizedFetch: async (url: string, init?: RequestInit) => {
    if (init?.method === 'POST') {
      const body = JSON.parse(init.body as string)
      requests.push(body)
      if (failOnce) { failOnce = false; return Response.json({ message: 'Testfehler: Bitte erneut versuchen.' }, { status: 503 }) }
      const task = tasks.find(t => url.includes(`/${t.id}/`))!
      task.description = `${task.description}\n${body.text}`
      if (body.action === 'complete') { task.status = 'completed'; task.canGiveFeedback = false }
      return new Response(null, { status: 204 })
    }
    return Response.json({ tasks, rules: [{ code: 'crm:unruled', title: 'CRM-Aufgaben', count: 2 }, { code: 'FILTER', title: 'Filter', count: 1 }] })
  },
}
export const useApplicationContext = () => context
