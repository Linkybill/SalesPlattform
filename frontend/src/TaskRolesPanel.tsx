import { useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { useStableAuthorizedFetch } from './useStableAuthorizedFetch'

export type TaskRole = { id: string; name: string; revision: string; employees: number; profiles: number; periods?: number }

export function TaskRolesPanel({ roles, onChanged }: { roles: TaskRole[]; onChanged: () => Promise<void> }) {
  const { authorizedFetch: contextFetch } = useApplicationContext()
  const authorizedFetch = useStableAuthorizedFetch(contextFetch)
  const [draft, setDraft] = useState<{ id?: string; name: string; revision?: string } | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  async function save(remove?: TaskRole) {
    if (busy || (!remove && !draft)) return
    setBusy(true); setError('')
    try {
      const id = remove?.id ?? draft?.id
      const response = await authorizedFetch(`/api/sales-tasks/roles${id ? `/${id}` : ''}`, {
        method: remove ? 'DELETE' : id ? 'PUT' : 'POST', headers: { 'Content-Type': 'application/json' },
        ...(remove ? {} : { body: JSON.stringify(draft) }),
      })
      if (!response.ok) {
        const body = await response.json().catch(() => null) as { message?: string } | null
        throw new Error(body?.message ?? 'Die Rolle konnte nicht gespeichert werden.')
      }
      setDraft(null); await onChanged()
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Speichern fehlgeschlagen.') }
    finally { setBusy(false) }
  }
  return <section className="sales-panel">
    <div className="teams-heading"><h2>Aufgabenrollen</h2><button className="primary-button" disabled={busy || !!draft} onClick={() => { setError(''); setDraft({ name: '' }) }}>Rolle anlegen</button></div>
    <p>Definiere hier deine Rollen. Mitarbeiter und Profile wählen aus dieser zentralen Liste. Umbenennen erhält alle Zuordnungen.</p>
    {error && <p role="alert" className="teams-error">{error}</p>}
    {draft && <form className="team-fields" onSubmit={event => { event.preventDefault(); void save() }}>
      <label htmlFor="task-role-name">Rollenname</label>
      <input id="task-role-name" autoFocus required maxLength={100} disabled={busy} value={draft.name} onChange={event => setDraft({ ...draft, name: event.target.value })} />
      <button className="primary-button" type="submit" disabled={busy || !draft.name.trim()}>Rolle speichern</button>
      <button className="secondary-button" type="button" disabled={busy} onClick={() => setDraft(null)}>Abbrechen</button>
    </form>}
    {!roles.length ? <p>Noch keine Aufgabenrollen angelegt.</p> : <div className="teams-table-scroll"><table className="teams-table">
      <thead><tr><th>Rolle</th><th>Mitarbeiter</th><th>Profile</th><th>Zeitraumziele</th><th>Aktionen</th></tr></thead>
      <tbody>{roles.map(role => <tr key={role.id}><th scope="row">{role.name}</th><td>{role.employees}</td><td>{role.profiles}</td><td>{role.periods ?? 0}</td><td>
        <button className="secondary-button" disabled={busy || !!draft} onClick={() => { setError(''); setDraft(role) }}>Umbenennen</button>
        <button className="secondary-button" disabled={busy || !!draft || role.employees > 0 || role.profiles > 0 || (role.periods ?? 0) > 0} onClick={() => void save(role)}>Löschen</button>
      </td></tr>)}</tbody>
    </table></div>}
    <p>Verwendete Rollen können erst nach Entfernen ihrer Zuordnungen gelöscht werden.</p>
  </section>
}
