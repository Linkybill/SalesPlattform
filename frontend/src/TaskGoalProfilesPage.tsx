import { useCallback, useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { IndustrySelection } from './IndustrySelection'
import { SalesTaskPlansPanel } from './SalesTaskPlansPanel'
import './teams.css'
import './taskGoalProfiles.css'

export type TaskType = { key: string; name: string; description?: string }
export type Goal = { taskType: string; dailyTarget: number }
export type Profile = { id: string; name: string; revision: string; items: Goal[]; industries: string[] }
type Draft = Omit<Profile, 'id' | 'revision'> & { id?: string; revision?: string }

export function TaskGoalProfilesPage() {
  const { authorizedFetch, activeTenant, activeTenantId, user } = useApplicationContext()
  const canManage = activeTenant?.isTenantAdmin === true
  const [profiles, setProfiles] = useState<Profile[]>([])
  const [types, setTypes] = useState<TaskType[]>([])
  const [industries, setIndustries] = useState<string[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [filter, setFilter] = useState('')
  const [draft, setDraft] = useState<Draft | null>(null)
  const [saving, setSaving] = useState(false)
  const [formError, setFormError] = useState('')
  const request = useRef<AbortController | null>(null)

  const load = useCallback(async () => {
    request.current?.abort()
    const controller = new AbortController()
    request.current = controller
    setLoading(true)
    setError('')
    try {
      const responses = await Promise.all([
        authorizedFetch('/api/task-goal-profiles', { signal: controller.signal }),
        authorizedFetch('/api/task-goal-profiles/rules', { signal: controller.signal }),
        authorizedFetch('/api/task-goal-profiles/industries', { signal: controller.signal }),
      ])
      if (responses.some(r => !r.ok)) throw new Error()
      const [list, catalog, industryOptions] = await Promise.all(responses.map(r => r.json())) as [Profile[], TaskType[], string[]]
      if (!controller.signal.aborted) { setProfiles(list); setTypes(catalog); setIndustries(industryOptions) }
    } catch {
      if (!controller.signal.aborted) setError('Die Verteilregeln konnten nicht geladen werden. Bitte erneut versuchen.')
    } finally { if (!controller.signal.aborted) setLoading(false) }
  }, [authorizedFetch])

  useEffect(() => {
    if (activeTenantId && user) void load()
    return () => request.current?.abort()
  }, [activeTenantId, user, load])

  function edit(profile?: Profile) {
    setNotice('')
    setFormError('')
    setDraft(profile ? { id: profile.id, revision: profile.revision, name: profile.name, industries: profile.industries,
      items: profile.items.filter(i => i.dailyTarget > 0 && types.some(t => t.key === i.taskType)) } : {
      name: '', industries: [], items: [],
    })
  }

  function changeGoal(taskType: string, dailyTarget: number) {
    setDraft(current => current && ({ ...current, items: current.items.map(item => item.taskType === taskType ? { ...item, dailyTarget } : item) }))
  }

  async function save(event: React.FormEvent) {
    event.preventDefault()
    if (!draft || saving || !canManage) return
    setSaving(true)
    setFormError('')
    try {
      const response = await authorizedFetch(draft.id ? `/api/task-goal-profiles/${draft.id}` : '/api/task-goal-profiles', {
        method: draft.id ? 'PUT' : 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ ...draft, revision: draft.revision ?? null }),
      })
      if (!response.ok) {
        const payload = await response.json().catch(() => null) as { message?: string } | null
        throw new Error(payload?.message ?? 'Die Verteilregel konnte nicht gespeichert werden.')
      }
      const saved = await response.json() as Profile
      setProfiles(current => [...current.filter(p => p.id !== saved.id), saved].sort((a, b) => a.name.localeCompare(b.name, 'de')))
      setDraft(null)
      setNotice(`Verteilregel „${saved.name}“ gespeichert.`)
    } catch (reason) { setFormError(reason instanceof Error ? reason.message : 'Die Verteilregel konnte nicht gespeichert werden.') }
    finally { setSaving(false) }
  }

  if (!activeTenantId || !user) return <main className="sales-page"><p>Bitte anmelden und einen Mandanten auswählen.</p></main>
  const visible = profiles.filter(p => p.name.toLocaleLowerCase('de').includes(filter.toLocaleLowerCase('de')))
  const typeName = (key: string) => types.find(t => t.key === key)?.name ?? key

  return <main className="sales-page teams-page goal-profiles-page">
    <section className="sales-panel">
      <div className="teams-heading"><div><p className="sales-eyebrow">VERTRIEBSORGANISATION</p><h1>Verteilregeln</h1>
        <p>Eine Verteilregel ordnet Aufgabenfilter einer Aufgabenanzahl pro Tag zu. Die Aufgaben entstehen bereits vorher durch aktive Filter. Aktive Zeitraumziele haben Vorrang vor Mitarbeiterzielen. Bestandskundenaufgaben werden unabhängig davon direkt über das CRM-Mapping zugewiesen; frühere Bestandskundenmengen werden nicht mehr angewendet.</p></div>
        {canManage && !draft && <button type="button" className="primary-button" disabled={loading || !!error || !types.length} onClick={() => edit()}>Verteilregel anlegen</button>}
      </div>
      {!canManage && <p>Verteilregeln werden von der Mandantenadministration gepflegt.</p>}
      {canManage && <p>Eigene Auswahl nach Pipeline oder Stufe konfigurierst du im Navigationspunkt „Aufgabenfilter“.</p>}
      {notice && <p role="status">{notice}</p>}
    </section>

    {draft && canManage && <section className="sales-panel" aria-labelledby="goal-editor-title">
      <h2 id="goal-editor-title">{draft.id ? 'Verteilregel bearbeiten' : 'Neue Verteilregel'}</h2>
      <form onSubmit={event => void save(event)}>
        <fieldset className="team-fields" disabled={saving}>
          <label htmlFor="goal-name">Name der Verteilregel</label>
          <input id="goal-name" autoFocus required maxLength={200} value={draft.name} onChange={e => setDraft({ ...draft, name: e.target.value })} placeholder="Zum Beispiel Junior" />
          <IndustrySelection options={industries} selected={draft.industries} onChange={value => setDraft({ ...draft, industries: value })} />
          <p>Füge Aufgabenfilter hinzu und lege die Anzahl pro Tag fest. Die Verteilung erzeugt keine Aufgaben. Inaktive Filter werden übersprungen.</p>
          <label htmlFor="distribution-filter">Aufgabenfilter hinzufügen</label>
          <select id="distribution-filter" value="" onChange={e => { if (e.target.value) setDraft({ ...draft, items: [...draft.items, { taskType: e.target.value, dailyTarget: 1 }] }) }}>
            <option value="">Filter auswählen …</option>
            {types.filter(t => !draft.items.some(i => i.taskType === t.key)).map(t => <option key={t.key} value={t.key}>{t.name}</option>)}
          </select>
          <div className="teams-table-scroll"><table className="teams-table goal-editor-table">
            <thead><tr><th>Aufgabenfilter</th><th>Anzahl pro Tag</th><th>Aktion</th></tr></thead>
            <tbody>{draft.items.map(item => <tr key={item.taskType}>
              <th scope="row">{typeName(item.taskType)}<p>{types.find(t => t.key === item.taskType)?.description}</p></th>
              <td><input type="number" required step={1} min={0} max={10000}
                aria-label={`${typeName(item.taskType)}: Anzahl pro Tag`}
                value={Number.isNaN(item.dailyTarget) ? '' : item.dailyTarget}
                onChange={e => changeGoal(item.taskType, e.target.valueAsNumber)} /></td>
              <td><button type="button" className="secondary-button" aria-label={`${typeName(item.taskType)} entfernen`} onClick={() => setDraft({ ...draft, items: draft.items.filter(i => i.taskType !== item.taskType) })}>Entfernen</button></td>
            </tr>)}</tbody></table></div>
        </fieldset>
        {formError && <p role="alert" className="teams-error">{formError}</p>}
        <div className="teams-actions">
          <button type="submit" className="primary-button" disabled={saving || !draft.name.trim() || !draft.items.some(i => i.dailyTarget > 0)}>{saving ? 'Wird gespeichert …' : 'Verteilregel speichern'}</button>
          <button type="button" className="secondary-button" disabled={saving} onClick={() => setDraft(null)}>Abbrechen</button>
        </div>
      </form>
    </section>}

    <section className="sales-panel" aria-labelledby="goal-list-title">
      <div className="teams-heading"><h2 id="goal-list-title">Verteilregeln im Überblick</h2>
        <button type="button" className="secondary-button" disabled={loading || !!draft} onClick={() => void load()}>Neu laden</button></div>
      <label htmlFor="goal-search">Verteilregeln suchen</label>
      <input id="goal-search" type="search" value={filter} onChange={e => setFilter(e.target.value)} />
      {loading ? <p role="status">Verteilregeln werden geladen …</p> : error ? <p role="alert" className="teams-error">{error}</p>
        : profiles.length === 0 ? <p>Noch keine Verteilregeln erfasst.</p> : visible.length === 0 ? <p>Keine Verteilregeln zur Suche gefunden.</p>
        : <div className="teams-table-scroll"><table className="teams-table"><thead><tr><th>Verteilregel</th><th>Filter und Aufgabenanzahl</th><th>Branchen</th>{canManage && <th>Aktionen</th>}</tr></thead>
          <tbody>{visible.map(p => <tr key={p.id}><th scope="row">{p.name}</th>
            <td><ul>{p.items.filter(i => types.some(t => t.key === i.taskType)).map(i => <li key={i.taskType}>{typeName(i.taskType)}: <strong>{i.dailyTarget}</strong> / Tag</li>)}</ul></td>
            <td>{p.industries.length ? p.industries.join(', ') : 'Alle'}</td>
            {canManage && <td><button type="button" className="secondary-button" disabled={!!draft} aria-label={`Verteilregel ${p.name} bearbeiten`} onClick={() => edit(p)}>Bearbeiten</button></td>}
          </tr>)}</tbody></table></div>}
    </section>
    {!loading && !error && <section className="sales-panel"><h2>Welche Aufgaben erzeugen die Filter?</h2>
      {types.map(rule => <details key={rule.key}><summary>{rule.name}</summary><p>{rule.description || 'Keine Beschreibung hinterlegt.'}</p></details>)}
      <p>Der Aufgabenfilter erzeugt passende Aufgaben aus CRM-Daten. Die Verteilregel legt die Anzahl pro Filter fest. Persönliche Mitarbeiterziele gelten dauerhaft; ein aktiver Zeitraum ersetzt sie für seine Zielgruppe. Bereits heute zugewiesene Aufgaben zählen weiter gegen die Tagesmenge.</p>
    </section>}
    {canManage && !loading && !error && types.length > 0 &&
      <SalesTaskPlansPanel profiles={profiles.map(p => ({ ...p, items: p.items.filter(i => types.some(t => t.key === i.taskType)) }))} types={types} industries={industries} />}
  </main>
}
