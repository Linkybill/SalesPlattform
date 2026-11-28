import { useEffect, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import './teams.css'
import './mySalesTasks.css'

type Task = {
  ruleCode: string
  isRepresentation?: boolean
  id: string
  taskType: string
  title: string
  industry: string | null
  assignedOn: string
  crmUrl: string | null
  crmTaskUrl: string | null
  crmStatus: string | null
  crmCompletedAt: string | null
}
type Rule = { code: string; title: string; description: string | null; count: number }

export function MySalesTasksPage() {
  const { authorizedFetch, activeTenantId, user } = useApplicationContext()
  const [tasks, setTasks] = useState<Task[] | null>(null)
  const [rules, setRules] = useState<Rule[]>([])
  const [error, setError] = useState(false)
  const [refresh, setRefresh] = useState(0)
  const [selectedRule, setSelectedRule] = useState<string | null>(null)

  useEffect(() => {
    if (!activeTenantId || !user) return
    const update = () => {
      if (document.visibilityState === 'visible') setRefresh(value => value + 1)
    }
    const interval = window.setInterval(update, 60_000)
    window.addEventListener('focus', update)
    return () => {
      window.clearInterval(interval)
      window.removeEventListener('focus', update)
    }
  }, [activeTenantId, user])

  useEffect(() => {
    if (!activeTenantId || !user) return
    const controller = new AbortController()
    setError(false)
    void (async () => {
      try {
        const tasksResponse = await authorizedFetch('/api/sales-tasks/mine/overview', { signal: controller.signal })
        if (!tasksResponse.ok) throw new Error()
        const loaded = await tasksResponse.json() as { tasks: Task[]; rules: Rule[] }
        if (!controller.signal.aborted) {
          setTasks(loaded.tasks); setRules(loaded.rules)
          setSelectedRule(current => loaded.rules.some(rule => rule.code === current) ? current : null)
        }
      } catch {
        if (!controller.signal.aborted) setError(true)
      }
    })()
    return () => controller.abort()
  }, [activeTenantId, user, authorizedFetch, refresh])

  const visibleTasks = tasks?.filter(task => selectedRule === null || task.ruleCode === selectedRule) ?? []
  const selected = rules.find(rule => rule.code === selectedRule)
  const selectedName = selected?.title ?? 'Alle Aufgaben'

  return <main className="sales-page teams-page">
    <section className="sales-panel">
      <div className="teams-heading">
        <h1>Meine Aufgaben</h1>
        {activeTenantId && user && <button type="button" className="secondary-button" onClick={() => setRefresh(value => value + 1)}>Aktualisieren</button>}
      </div>
      {!activeTenantId || !user ? <p>Bitte anmelden und einen Mandanten auswählen.</p>
        : error ? <p className="teams-error" role="alert">Deine Aufgaben konnten nicht geladen werden.</p>
        : tasks === null ? <p role="status">Aufgaben werden geladen …</p>
        : <div className="my-tasks-browser">
          <nav className="my-tasks-navigation" aria-label="Aufgaben nach Regel">
            <button type="button" aria-current={selectedRule === null ? 'true' : undefined}
              onClick={() => setSelectedRule(null)}>Alle Aufgaben ({tasks.length})</button>
            {rules.map(rule => <button key={rule.code} type="button"
              aria-current={selectedRule === rule.code ? 'true' : undefined}
              onClick={() => setSelectedRule(rule.code)}>
              {rule.title} ({rule.count})
            </button>)}
          </nav>
          <section className="my-tasks-results" aria-labelledby="my-tasks-category">
            <h2 id="my-tasks-category">{selectedName}</h2>
            {selected?.description && <p>{selected.description}</p>}
            <p role="status">{visibleTasks.length} {visibleTasks.length === 1 ? 'Aufgabe' : 'Aufgaben'}</p>
            {visibleTasks.length === 0
              ? <p>{selectedRule === null ? 'Keine offenen oder heute in Zoho erledigten Aufgaben.' : 'Keine Aufgaben für diese Regel.'}</p>
              : <div className="teams-table-scroll"><table className="teams-table">
          <thead><tr><th>Aufgabe</th><th>Regel</th><th>Branche</th><th>Zugewiesen am</th><th>Zoho-Status</th><th>Aktion</th></tr></thead>
          <tbody>{visibleTasks.map(task => <tr key={task.id}>
            <th scope="row">{task.title}{task.isRepresentation && <small> · Vertretung</small>}</th>
            <td>{rules.find(rule => rule.code === task.ruleCode)?.title ?? 'Meine alten Aufgaben'}</td>
            <td>{task.industry || '–'}</td>
            <td><time dateTime={task.assignedOn}>{task.assignedOn.split('-').reverse().join('.')}</time></td>
            <td>{task.crmCompletedAt ? 'Erledigt' : task.crmStatus || '–'}</td>
            <td>{task.crmTaskUrl ? <a href={task.crmTaskUrl} target="_blank" rel="noreferrer">CRM-Aufgabe öffnen</a>
              : task.crmUrl ? <a href={task.crmUrl} target="_blank" rel="noreferrer">CRM-Datensatz öffnen</a>
                : '–'}</td>
          </tr>)}</tbody>
        </table></div>}
          </section>
        </div>}
    </section>
  </main>
}
