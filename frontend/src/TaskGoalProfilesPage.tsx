import { useCallback, useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { IndustrySelection } from './IndustrySelection'
import { SalesTaskPlansPanel } from './SalesTaskPlansPanel'
import { useStableAuthorizedFetch } from './useStableAuthorizedFetch'
import { TaskCreationPreviewMenu } from './TaskCreationPreviewMenu'
import { TaskRolesPanel, type TaskRole } from './TaskRolesPanel'
import './teams.css'
import './taskGoalProfiles.css'

export type TaskType = { key: string; name: string; description?: string }
export type Goal = { taskType: string; dailyTarget: number }
export type Profile = { role?: string | null; roleId?: string | null; id: string; name: string; revision: string; items: Goal[]; industries: string[] }
type Draft = Omit<Profile, 'id' | 'revision'> & { id?: string; revision?: string }
type ReferenceIssue = { kind: 'profile' | 'employee' | 'period'; id: string; name: string; code: string; reason: string }

export function TaskGoalProfilesPage() {
  const { authorizedFetch: contextFetch, activeTenant, activeTenantId, user } = useApplicationContext()
  const authorizedFetch = useStableAuthorizedFetch(contextFetch)
  const userKey = user ? user.email ?? user.username ?? user.displayName : null
  const canManage = activeTenant?.isTenantAdmin === true
  const [roles, setRoles] = useState<TaskRole[]>([])
  const [profiles, setProfiles] = useState<Profile[]>([])
  const [types, setTypes] = useState<TaskType[]>([])
  const [industries, setIndustries] = useState<string[]>([])
  const [loading, setLoading] = useState(true)
  const [hasLoaded, setHasLoaded] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [filter, setFilter] = useState('')
  const [draft, setDraft] = useState<Draft | null>(null)
  const [saving, setSaving] = useState(false)
  const [formError, setFormError] = useState('')
  const [issues, setIssues] = useState<ReferenceIssue[]>([])
  const [cleaning, setCleaning] = useState(false)
  const [plansVersion, setPlansVersion] = useState(0)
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
        authorizedFetch('/api/sales-tasks/roles', { signal: controller.signal }),
      ])
      if (responses.some(r => !r.ok)) throw new Error()
      const [list, catalog, industryOptions, roleList] = await Promise.all(responses.map(r => r.json())) as [Profile[], TaskType[], string[], TaskRole[]]
      const issueResponse = canManage ? await authorizedFetch('/api/task-goal-profiles/reference-issues', { signal: controller.signal }) : null
      if (issueResponse && !issueResponse.ok) throw new Error()
      const loadedIssues = issueResponse ? await issueResponse.json() as ReferenceIssue[] : []
      if (!controller.signal.aborted) { setProfiles(list); setRoles(roleList); setTypes(catalog); setIndustries(industryOptions); setIssues(loadedIssues); setHasLoaded(true) }
    } catch {
      if (!controller.signal.aborted) setError('Die Verteilregeln konnten nicht geladen werden. Bitte erneut versuchen.')
    } finally { if (!controller.signal.aborted) setLoading(false) }
  }, [authorizedFetch, canManage])

  useEffect(() => {
    setDraft(null); setProfiles([]); setRoles([]); setTypes([]); setIssues([]); setHasLoaded(false); setNotice('')
    if (activeTenantId && userKey !== null) void load()
    return () => request.current?.abort()
  }, [activeTenantId, userKey, load])

  function edit(profile?: Profile) {
    setNotice('')
    setFormError('')
    setDraft(profile ? { id: profile.id, revision: profile.revision, name: profile.name, role: profile.role, roleId: profile.roleId, industries: profile.industries,
      items: profile.items.map(i => ({ taskType: i.taskType, dailyTarget: i.dailyTarget })) } : {
      name: '', roleId: '', industries: [], items: [],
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
        body: JSON.stringify({ name: draft.name, roleId: draft.roleId || null, industries: draft.industries, revision: draft.revision ?? null,
          items: draft.items.map(item => ({ taskType: item.taskType, dailyTarget: item.dailyTarget })) }),
      })
      if (!response.ok) {
        const payload = await response.json().catch(() => null) as { message?: string } | null
        throw new Error(payload?.message ?? 'Die Verteilregel konnte nicht gespeichert werden.')
      }
      const saved = await response.json() as Profile
      setProfiles(current => [...current.filter(p => p.id !== saved.id), saved].sort((a, b) => a.name.localeCompare(b.name, 'de')))
      setDraft(null)
      setNotice(`Verteilregel „${saved.name}“ gespeichert.`)
      await load()
    } catch (reason) { setFormError(reason instanceof Error ? reason.message : 'Die Verteilregel konnte nicht gespeichert werden.') }
    finally { setSaving(false) }
  }

  async function cleanMissingReferences() {
    setCleaning(true); setNotice(''); setError('')
    try {
      const response = await authorizedFetch('/api/task-goal-profiles/remove-missing-references', { method: 'POST' })
      if (!response.ok) throw new Error('Die fehlenden Filterverweise konnten nicht entfernt werden.')
      const result = await response.json() as { removed: number }
      setNotice(`${result.removed} fehlende Filterverweise entfernt. Bestehende Aufgaben bleiben erhalten.`)
      setPlansVersion(v => v + 1); await load()
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Bereinigung fehlgeschlagen.') }
    finally { setCleaning(false) }
  }

  if (!activeTenantId || !user) return <main className="sales-page"><p>Bitte anmelden und einen Mandanten auswählen.</p></main>
  const visible = profiles.filter(p => p.name.toLocaleLowerCase('de').includes(filter.toLocaleLowerCase('de')))
  const typeName = (key: string) => types.find(t => t.key === key)?.name ?? key

  return <main className="sales-page teams-page goal-profiles-page">
    <section className="sales-panel">
      <p>Die Obergrenze je Filter gilt für neue Zuweisungen pro Tag und gleichzeitig offene Aufgaben einschließlich der Vortage. Mehrere passende Profile mit demselben Filter teilen die niedrigste Grenze. Branchen aus diesen Profilen gelten gemeinsam.</p>
      <div className="teams-heading"><div><p className="sales-eyebrow">VERTRIEBSORGANISATION</p><h1>Verteilregeln</h1>
        <p>Eine Verteilregel ordnet Aufgabenfilter einer Obergrenze zu. Die Aufgaben entstehen bereits vorher durch aktive Filter. Aktive Zeitraumziele haben Vorrang vor Mitarbeiterzielen. Bestandskundenaufgaben werden unabhängig davon direkt über das CRM-Mapping zugewiesen; frühere Bestandskundenmengen werden nicht mehr angewendet.</p></div>
        {canManage && !draft && <button type="button" className="primary-button" disabled={loading || !!error || !types.length} onClick={() => edit()}>Verteilregel anlegen</button>}
      </div>
      {!canManage && <p>Verteilregeln werden von der Mandantenadministration gepflegt.</p>}
      {canManage && <p>Eigene Auswahl nach Pipeline oder Stufe konfigurierst du im Navigationspunkt „Aufgabenfilter“.</p>}
      {notice && <p role="status">{notice}</p>}
    </section>

    {canManage && !loading && !error && <TaskRolesPanel key={activeTenantId} roles={roles} onChanged={load} />}

    {canManage && !loading && !error && <section className="sales-panel" aria-labelledby="filter-reference-title">
      <h2 id="filter-reference-title">Filterverweise prüfen</h2>
      {!issues.length ? <p>Keine fehlenden oder ungeeigneten Filterverweise gefunden.</p> : <>
        <p>{issues.length} Filterverweise müssen korrigiert werden. Inaktive, aber vorhandene Filter gelten nicht als fehlend.</p>
        <ul>{issues.map(issue => <li key={`${issue.kind}:${issue.id}:${issue.code}`}>
          <strong>{issue.name}</strong> ({issue.kind === 'profile' ? 'Verteilregel' : issue.kind === 'employee' ? 'Mitarbeiterzuweisung' : 'Zeitraumzuweisung'}): {issue.code} – {issue.reason}
          {issue.kind === 'profile' && <button type="button" className="secondary-button" disabled={!!draft || cleaning} onClick={() => { const profile = profiles.find(p => p.id === issue.id); if (profile) edit(profile) }}>Korrigieren</button>}
        </li>)}</ul>
        <button type="button" className="secondary-button" disabled={!!draft || cleaning} onClick={() => void cleanMissingReferences()}>{cleaning ? 'Wird bereinigt …' : 'Fehlende Filterverweise entfernen'}</button>
        <p>Entfernt nur Verweise auf gelöschte oder nicht mehr vorhandene Filter, auch aus Mitarbeiter- und Zeitraumzuweisungen. Noch vorhandene, aber ungeeignete Filter müssen manuell korrigiert werden.</p>
      </>}
    </section>}

    {draft && canManage && <section className="sales-panel" aria-labelledby="goal-editor-title">
      <h2 id="goal-editor-title">{draft.id ? 'Verteilregel bearbeiten' : 'Neue Verteilregel'}</h2>
      <form onSubmit={event => void save(event)}>
        <fieldset className="team-fields" disabled={saving}>
          <label htmlFor="goal-name">Name der Verteilregel</label>
          <input id="goal-name" autoFocus required maxLength={200} value={draft.name} onChange={e => setDraft({ ...draft, name: e.target.value })} placeholder="Zum Beispiel Junior" />
          <label htmlFor="profile-role">Aufgabenrolle</label>
          <select id="profile-role" value={draft.roleId ?? ''} onChange={e => setDraft({ ...draft, roleId: e.target.value })}>
            <option value="">Keine Rolle (nur Vorlage)</option>
            {roles.map(role => <option key={role.id} value={role.id}>{role.name}</option>)}
          </select>
          <p>Für alle Mitarbeiter mit dieser Rolle gelten diese Obergrenzen. Neue Rollen legst du zentral unter „Aufgabenrollen“ an.</p>
          <IndustrySelection options={industries} selected={draft.industries} onChange={value => setDraft({ ...draft, industries: value })} />
          <p>Füge Aufgabenfilter hinzu und lege die Obergrenze fest. Die Verteilung erzeugt keine Aufgaben. Inaktive Filter werden übersprungen.</p>
          <label htmlFor="distribution-filter">Aufgabenfilter hinzufügen</label>
          <select id="distribution-filter" value="" onChange={e => { if (e.target.value) setDraft({ ...draft, items: [...draft.items, { taskType: e.target.value, dailyTarget: 1 }] }) }}>
            <option value="">Filter auswählen …</option>
            {types.filter(t => !draft.items.some(i => i.taskType === t.key)).map(t => <option key={t.key} value={t.key}>{t.name}</option>)}
          </select>
          <div className="goal-filter-list">
            {draft.items.map(item => <div className="goal-filter-row" key={item.taskType}>
              <div className="goal-filter-description"><div className="goal-filter-heading"><strong>{typeName(item.taskType)}</strong><TaskCreationPreviewMenu code={item.taskType} name={typeName(item.taskType)} /></div>
                {!types.some(t => t.key === item.taskType) && <p className="teams-error">Filter fehlt oder ist nicht mehr für die Verteilung geeignet. Bitte entfernen oder ersetzen.</p>}
                {types.find(t => t.key === item.taskType)?.description && <details><summary>Beschreibung</summary><p>{types.find(t => t.key === item.taskType)?.description}</p></details>}</div>
              <label className="goal-filter-quantity">Obergrenze<input type="number" required step={1} min={0} max={10000}
                aria-label={`${typeName(item.taskType)}: Obergrenze`}
                value={Number.isNaN(item.dailyTarget) ? '' : item.dailyTarget}
                onChange={e => changeGoal(item.taskType, e.target.valueAsNumber)} /></label>
              <button type="button" className="secondary-button" aria-label={`${typeName(item.taskType)} aus Verteilregel entfernen`} onClick={() => setDraft(current => current && ({ ...current, items: current.items.filter(i => i.taskType !== item.taskType) }))}>Aus Verteilregel entfernen</button>
            </div>)}
          </div>
          <p>Entfernen gilt nach „Verteilregel speichern“. Der Aufgabenfilter selbst bleibt erhalten.</p>
          {draft.items.length === 0 && <p role="status">Keine Aufgabenfilter zugeordnet. Diese Verteilregel erlaubt damit keine automatische Zuteilung.</p>}
        </fieldset>
        {formError && <p role="alert" className="teams-error">{formError}</p>}
        <div className="teams-actions">
          <button type="submit" className="primary-button" disabled={saving || !draft.name.trim()}>{saving ? 'Wird gespeichert …' : 'Verteilregel speichern'}</button>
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
        : <div className="teams-table-scroll"><table className="teams-table"><thead><tr><th>Verteilregel</th><th>Filter und Obergrenzen</th><th>Branchen</th>{canManage && <th>Aktionen</th>}</tr></thead>
          <tbody>{visible.map(p => <tr key={p.id}><th scope="row">{p.name}<div>Aufgabenrolle: {p.role || 'Keine (Vorlage)'}</div></th>
            <td><ul className="goal-summary-filters">{p.items.map(i => <li key={i.taskType}><span>{typeName(i.taskType)}: <strong>{i.dailyTarget}</strong> maximal{!types.some(t => t.key === i.taskType) && ' – Filter prüfen'}</span>{canManage && <TaskCreationPreviewMenu code={i.taskType} name={typeName(i.taskType)} />}</li>)}</ul></td>
            <td>{p.industries.length ? p.industries.join(', ') : 'Alle'}</td>
            {canManage && <td><button type="button" className="secondary-button" disabled={!!draft} aria-label={`Verteilregel ${p.name} bearbeiten`} onClick={() => edit(p)}>Bearbeiten</button></td>}
          </tr>)}</tbody></table></div>}
    </section>
    {canManage && hasLoaded &&
      <SalesTaskPlansPanel key={plansVersion} roles={roles} profiles={profiles} types={types} industries={industries} />}
  </main>
}
