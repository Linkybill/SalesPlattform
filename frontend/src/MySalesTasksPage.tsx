import { useEffect, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import './teams.css'
import './mySalesTasks.css'
import { safeCrmUrl } from './ReportEvidence'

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
  targetName?: string | null
  targetType?: string | null
  customerName?: string | null
  phone?: string | null
  email?: string | null
  ownerName?: string | null
  dueAt?: string | null
  description?: string | null
  status?: string | null
}
type Rule = { code: string; title: string; description: string | null; count: number }

export function MySalesTasksPage() {
  const { authorizedFetch, activeTenantId, user } = useApplicationContext()
  const [tasks, setTasks] = useState<Task[] | null>(null)
  const [rules, setRules] = useState<Rule[]>([])
  const [error, setError] = useState(false)
  const [refresh, setRefresh] = useState(0)
  const [selectedRule, setSelectedRule] = useState<string | null>(null)
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(0)
  useEffect(() => { setPage(0) }, [search, selectedRule, activeTenantId])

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

  const visibleTasks = tasks?.filter(task => (selectedRule === null || task.ruleCode === selectedRule)
    && [task.title, task.targetName, task.customerName, task.ownerName, task.phone, task.email, task.description]
      .some(value => value?.toLocaleLowerCase('de').includes(search.trim().toLocaleLowerCase('de')))) ?? []
  const currentPage = Math.min(page, Math.max(0, Math.ceil(visibleTasks.length / 25) - 1))
  const date = (value: string) => new Date(value).toLocaleString('de-DE', { dateStyle: 'medium', timeStyle: 'short' })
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
            <label className="my-tasks-search">Aufgaben suchen
              <input type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder="Aufgabe, Kunde, Kontakt oder Zuständiger" />
            </label>
            <p role="status">{visibleTasks.length} {visibleTasks.length === 1 ? 'Aufgabe' : 'Aufgaben'}</p>
            {visibleTasks.length === 0
              ? <p>{selectedRule === null ? 'Keine offenen oder heute in Zoho erledigten Aufgaben.' : 'Keine Aufgaben für diese Regel.'}</p>
              : <div className="my-task-cards">{visibleTasks.slice(currentPage * 25, (currentPage + 1) * 25).map(task => {
                const taskUrl = safeCrmUrl(task.crmTaskUrl)
                const targetUrl = safeCrmUrl(task.crmUrl)
                const done = Boolean(task.crmCompletedAt) || task.status === 'completed'
                const overdue = !done && task.dueAt && new Date(task.dueAt).getTime() < Date.now()
                return <article className="my-task-card" key={task.id}>
                  <header><h3>{task.title || 'CRM-Aufgabe ohne Titel'}</h3><span>{done ? 'Erledigt' : task.crmStatus || 'Offen'}{task.isRepresentation && ' · Vertretung'}</span></header>
                  <p className="my-task-source">{task.ruleCode === 'crm:unruled' ? 'Aus dem CRM übernommen · ohne Regelbezug' : `Aufgabenfilter: ${rules.find(rule => rule.code === task.ruleCode)?.title ?? task.ruleCode}`}</p>
                  <dl>
                    <div><dt>Kunde / Bezug</dt><dd>{task.customerName || task.targetName || 'Kein zugehöriger Datensatz verfügbar'}</dd></div>
                    {task.targetName && task.targetName !== task.customerName && task.customerName && <div><dt>Kontakt / Vorgang</dt><dd>{task.targetName}</dd></div>}
                    <div className={overdue ? 'my-task-overdue' : undefined}><dt>Fällig</dt><dd>{task.dueAt ? <time dateTime={task.dueAt}>{date(task.dueAt)}{overdue && ' · Überfällig'}</time> : 'Keine Fälligkeit hinterlegt'}</dd></div>
                    <div><dt>CRM-Verantwortlicher</dt><dd>{task.ownerName || 'Nicht hinterlegt'}</dd></div>
                    {task.phone && <div><dt>Telefon</dt><dd>{task.phone}</dd></div>}
                    {task.email && <div><dt>E-Mail</dt><dd>{task.email}</dd></div>}
                  </dl>
                  {task.description && <p className="my-task-description">{task.description}</p>}
                  <div className="my-task-actions">
                    {taskUrl && <a className="primary-button" href={taskUrl} target="_blank" rel="noopener noreferrer">Aufgabe im CRM öffnen ↗</a>}
                    {targetUrl && targetUrl !== taskUrl && <a className="secondary-button" href={targetUrl} target="_blank" rel="noopener noreferrer">Zugehörigen Datensatz öffnen ↗</a>}
                    {!taskUrl && <span>Für diese Aufgabe wurde kein CRM-Link übermittelt.</span>}
                  </div>
                </article>
              })}</div>}
            {visibleTasks.length > 25 && <div className="my-task-pagination">
              <button type="button" className="secondary-button" disabled={currentPage === 0} onClick={() => setPage(currentPage - 1)}>Zurück</button>
              <span>Seite {currentPage + 1} von {Math.ceil(visibleTasks.length / 25)}</span>
              <button type="button" className="secondary-button" disabled={(currentPage + 1) * 25 >= visibleTasks.length} onClick={() => setPage(currentPage + 1)}>Weiter</button>
            </div>}
          </section>
        </div>}
    </section>
  </main>
}
