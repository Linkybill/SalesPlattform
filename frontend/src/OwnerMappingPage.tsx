import { useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import './ownerMappings.css'

type Person = { id: string; email: string; firstName?: string; lastName?: string }
type Owner = { id: string; displayName: string; email: string | null; isActive: boolean }
type Mapping = { platformUserEmail: string; crmOwnerId: string; crmOwnerName: string; crmOwnerEmail: string | null; role?: string | null; membershipId?: string | null }
type Mappings = { crmOwners: Owner[]; mappings: Mapping[] }
type Suggestion = { crmOwnerId: string; ambiguous: boolean; candidates: { membershipId: string; reason: string }[] }
type Draft = { email: string; owners: string[]; role: string; previous?: Mapping }
const sameEmail = (a: string, b: string) => a.toLowerCase() === b.toLowerCase()
const name = (p: Person) => [p.firstName, p.lastName].filter(Boolean).join(' ') || p.email

export function OwnerMappingPage() {
  const { activeTenantId, activeTenant } = useApplicationContext()
  return activeTenant?.isTenantAdmin ? <MappingOverview key={activeTenantId} />
    : <main className="sales-page"><h1>Keine Berechtigung</h1><p>Diese Seite ist für Tenant-Administratoren verfügbar.</p></main>
}

function MappingOverview() {
  const { authorizedFetch } = useApplicationContext()
  const [data, setData] = useState<Mappings>({ crmOwners: [], mappings: [] })
  const [people, setPeople] = useState<Person[]>([])
  const [suggestions, setSuggestions] = useState<Suggestion[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [warning, setWarning] = useState('')
  const [notice, setNotice] = useState('')
  const [refresh, setRefresh] = useState(0)
  const [draft, setDraft] = useState<Draft | null>(null)
  const [personSearch, setPersonSearch] = useState('')
  const [ownerSearch, setOwnerSearch] = useState('')
  const [tableSearch, setTableSearch] = useState('')
  const [dialogError, setDialogError] = useState('')
  const dialog = useRef<HTMLDialogElement>(null)
  const mounted = useRef(true)
  useEffect(() => { mounted.current = true; return () => { mounted.current = false } }, [])

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true); setError(''); setWarning('')
    void (async () => {
      const results = await Promise.allSettled(['/api/owner-mappings', '/api/owner-mappings/users', '/api/owner-mappings/suggestions']
        .map(async url => {
          const response = await authorizedFetch(url, { signal: controller.signal })
          if (!response.ok) throw new Error()
          return response.json()
        }))
      if (controller.signal.aborted) return
      if (results[0].status === 'fulfilled') setData(results[0].value as Mappings)
      if (results[1].status === 'fulfilled') setPeople(results[1].value as Person[])
      if (results[0].status === 'rejected' || results[1].status === 'rejected') setError('Benutzer oder Zuordnungen konnten nicht geladen werden. Bitte erneut laden.')
      if (results[2].status === 'fulfilled') setSuggestions(results[2].value as Suggestion[])
      else { setSuggestions([]); setWarning('Vorschläge sind derzeit nicht verfügbar. Die Benutzerauswahl funktioniert weiterhin.') }
      setLoading(false)
    })()
    return () => controller.abort()
  }, [authorizedFetch, refresh])

  const isOpen = draft !== null
  useEffect(() => {
    if (!isOpen) return
    const opener = document.activeElement as HTMLElement | null
    dialog.current?.showModal()
    return () => { dialog.current?.close(); opener?.focus() }
  }, [isOpen])

  const open = (email = '', ownerId?: string, previous?: Mapping) => {
    setPersonSearch(''); setOwnerSearch(''); setDialogError(''); setNotice('')
    setDraft({ email, owners: ownerId ? [ownerId] : [], role: 'primary', previous })
  }
  async function write(url: string, init: RequestInit): Promise<Mappings> {
    const response = await authorizedFetch(url, init)
    const payload = await response.json() as Mappings & { message?: string }
    if (!response.ok) throw new Error(payload.message || 'Die Änderung konnte nicht gespeichert werden.')
    return payload
  }
  async function save() {
    if (!draft || busy) return
    setBusy(true); setDialogError('')
    try {
      const updated = await write('/api/owner-mappings', { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({
        platformUserEmail: draft.email, crmOwnerIds: draft.owners, role: draft.role,
        previousPlatformUserEmail: draft.previous?.platformUserEmail, previousCrmOwnerId: draft.previous?.crmOwnerId,
      }) })
      if (!mounted.current) return
      setData(updated); setDraft(null); setNotice('Zuordnung gespeichert.'); setRefresh(x => x + 1)
    } catch (e) { if (mounted.current) setDialogError(e instanceof Error ? e.message : 'Speichern fehlgeschlagen.') }
    finally { if (mounted.current) setBusy(false) }
  }
  async function remove(mapping: Mapping) {
    if (busy) return
    setBusy(true); setError(''); setNotice('')
    try {
      const updated = await write(`/api/owner-mappings/${encodeURIComponent(mapping.platformUserEmail)}?crmOwnerId=${mapping.crmOwnerId}`, { method: 'DELETE' })
      if (!mounted.current) return
      setData(updated); setNotice('Zuordnung gelöscht.'); setRefresh(x => x + 1)
    } catch (e) { if (mounted.current) setError(e instanceof Error ? e.message : 'Löschen fehlgeschlagen.') }
    finally { if (mounted.current) setBusy(false) }
  }

  const unmatchedPeople = people.filter(p => !data.mappings.some(m => sameEmail(m.platformUserEmail, p.email)))
  const unmatchedOwners = data.crmOwners.filter(o => o.isActive && !data.mappings.some(m => m.crmOwnerId === o.id))
  const selectedPerson = people.find(p => draft && sameEmail(p.email, draft.email))
  const suggestionFor = (ownerId: string) => suggestions.find(s => s.crmOwnerId === ownerId)?.candidates.find(c => c.membershipId === selectedPerson?.id)
  const existingFor = (ownerId: string) => data.mappings.find(m => draft && m.crmOwnerId === ownerId
    && !(draft.previous && sameEmail(draft.previous.platformUserEmail, m.platformUserEmail) && draft.previous.crmOwnerId === m.crmOwnerId))
  const visibleOwners = data.crmOwners.filter(o => `${o.displayName} ${o.email || ''}`.toLowerCase().includes(ownerSearch.toLowerCase()))
    .sort((a, b) => Number(!!suggestionFor(b.id)) - Number(!!suggestionFor(a.id)) || a.displayName.localeCompare(b.displayName))
  const conflicts = new Set(data.mappings.filter(m => data.mappings.filter(other => other.crmOwnerId === m.crmOwnerId).length > 1).map(m => m.crmOwnerId))

  return <main className="sales-page mapping-overview">
    <header className="mapping-heading"><div><h1>CRM-Benutzerzuordnung</h1><p>Plattformbenutzer und CRM-Benutzer verbinden.</p></div>
      <button className="secondary-button" disabled={busy || loading} onClick={() => setRefresh(x => x + 1)}>Aktualisieren</button></header>
    {error && <p role="alert" className="message error-message">{error}</p>}
    {warning && <p role="status">{warning}</p>}
    {notice && <p role="status" className="message success-message">{notice}</p>}
    {conflicts.size > 0 && <p role="alert" className="message error-message">{conflicts.size} CRM-Benutzer sind mehrfach zugeordnet. Bitte die markierten Zuordnungen bearbeiten oder überzählige löschen. Jeder CRM-Benutzer darf nur einem Plattformbenutzer gehören.</p>}
    {loading && <p role="status">Benutzer und Zuordnungen werden geladen …</p>}
    <div className="mapping-columns">
      <section className="sales-card mapping-unmatched" aria-labelledby="unmatched-platform-title">
        <h2 id="unmatched-platform-title">Plattformbenutzer ohne Zuordnung <span>({unmatchedPeople.length})</span></h2>
        <ul>{unmatchedPeople.map(p => <li key={p.id}><div><strong>{name(p)}</strong><small>{p.email}</small></div>
          <button className="secondary-button" disabled={busy || loading || !!error} onClick={() => open(p.email)}>Zuordnen</button></li>)}</ul>
        {!loading && !error && unmatchedPeople.length === 0 && <p>Alle Plattformbenutzer sind zugeordnet.</p>}
      </section>
      <section className="sales-card mapping-unmatched" aria-labelledby="unmatched-crm-title">
        <h2 id="unmatched-crm-title">CRM-Benutzer ohne Zuordnung <span>({unmatchedOwners.length})</span></h2>
        <ul>{unmatchedOwners.map(o => <li key={o.id}><div><strong>{o.displayName}</strong><small>{o.email}</small></div>
          <button className="secondary-button" disabled={busy || loading || !!error} onClick={() => open('', o.id)}>Zuordnen</button></li>)}</ul>
        {!loading && !error && unmatchedOwners.length === 0 && <p>Alle aktiven CRM-Benutzer sind zugeordnet.</p>}
      </section>
    </div>
    <section className="sales-card mapping-existing" aria-labelledby="existing-title">
      <div className="mapping-heading"><h2 id="existing-title">Bestehende Zuständigkeiten ({data.mappings.length})</h2>
        <button className="primary-button" disabled={loading || busy || !!error} onClick={() => open()}>Neue Zuordnung</button></div>
      <label className="mapping-search">Zuordnungen suchen<input type="search" value={tableSearch} onChange={e => setTableSearch(e.target.value)} placeholder="Plattform- oder CRM-Benutzer" /></label>
      <div className="mapping-table-scroll"><table><thead><tr><th>Plattformbenutzer</th><th>CRM-Benutzer</th><th>Zuständigkeit</th><th>Aktionen</th></tr></thead>
        <tbody>{data.mappings.filter(m => `${m.platformUserEmail} ${m.crmOwnerName} ${m.crmOwnerEmail} ${name(people.find(p => sameEmail(p.email, m.platformUserEmail)) || { id: '', email: m.platformUserEmail })}`.toLowerCase().includes(tableSearch.toLowerCase())).map(m =>
          <tr key={`${m.platformUserEmail}:${m.crmOwnerId}`}><td><strong>{name(people.find(p => sameEmail(p.email, m.platformUserEmail)) || { id: '', email: m.platformUserEmail })}</strong><small>{m.platformUserEmail}</small></td>
            <td><strong>{m.crmOwnerName}</strong><small>{m.crmOwnerEmail}</small></td>
            <td>{conflicts.has(m.crmOwnerId) && <strong>Konflikt: mehrfach zugeordnet</strong>}{m.membershipId ? 'Erhält Aufgaben' : 'Benutzerzuordnung vervollständigen'}{!m.membershipId && <small>Zuordnung bitte bearbeiten und speichern.</small>}</td>
            <td><div className="mapping-actions"><button className="secondary-button" disabled={busy || loading} onClick={() => open(m.platformUserEmail, m.crmOwnerId, m)}>Bearbeiten</button>
              <button className="ghost-button" disabled={busy || loading} onClick={() => void remove(m)}>Löschen</button></div></td></tr>)}</tbody></table></div>
      {!loading && data.mappings.length === 0 && <p>Noch keine Zuständigkeiten angelegt.</p>}
    </section>
    {draft && <dialog ref={dialog} className="mapping-dialog" aria-labelledby="mapping-dialog-title" onCancel={e => { e.preventDefault(); if (!busy) setDraft(null) }}>
      <div className="mapping-heading"><h2 id="mapping-dialog-title">{draft.previous ? 'Zuordnung bearbeiten' : 'Neue Zuordnung'}</h2><button className="secondary-button" disabled={busy} onClick={() => setDraft(null)}>Schließen</button></div>
      {dialogError && <p role="alert" className="message error-message">{dialogError}</p>}
      <div className="mapping-columns">
        <section><h3>1. Plattformbenutzer</h3><label className="mapping-search">Plattformbenutzer suchen<input type="search" value={personSearch} onChange={e => setPersonSearch(e.target.value)} /></label>
          <div className="mapping-options">{people.filter(p => `${name(p)} ${p.email}`.toLowerCase().includes(personSearch.toLowerCase())).map(p =>
            <label key={p.id} className={sameEmail(p.email, draft.email) ? 'selected' : ''}><input type="radio" name="platform-person" value={p.email} checked={sameEmail(p.email, draft.email)} disabled={busy}
              onChange={() => setDraft({ ...draft, email: p.email, owners: draft.owners.filter(id => !existingFor(id)) })} />
              <span><strong>{name(p)}</strong><small>{p.email}</small></span></label>)}</div></section>
        <section><h3>2. CRM-Benutzer {draft.previous ? '' : '(mehrere möglich)'}</h3><label className="mapping-search">CRM-Benutzer suchen<input type="search" value={ownerSearch} onChange={e => setOwnerSearch(e.target.value)} /></label>
          <div className="mapping-options">{visibleOwners.map(o => {
            const suggestion = suggestionFor(o.id)
            return <label key={o.id} className={draft.owners.includes(o.id) ? 'selected' : ''}><input type={draft.previous ? 'radio' : 'checkbox'} name="crm-person" value={o.id}
              checked={draft.owners.includes(o.id)} disabled={busy || !o.isActive || !!existingFor(o.id)}
              onChange={e => setDraft({ ...draft, owners: draft.previous ? [o.id] : e.target.checked ? [...draft.owners, o.id] : draft.owners.filter(id => id !== o.id) })} />
              <span><strong>{o.displayName}</strong><small>{o.email}</small>{existingFor(o.id) && <small>Bereits zugeordnet an {existingFor(o.id)!.platformUserEmail}</small>}{!o.isActive && <small>Inaktiv</small>}
                {suggestion && <small className="mapping-suggestion">Vorschlag: {suggestion.reason}{suggestions.find(s => s.crmOwnerId === o.id)?.ambiguous ? ' · Mehrere passende Plattformbenutzer' : ''}</small>}</span></label>
          })}</div></section>
      </div>
      <div className="mapping-save"><p>Der ausgewählte Plattformbenutzer erhält die Bestandskundenaufgaben dieser CRM-Benutzer.</p>
        <p>Jeder CRM-Benutzer kann nur einem Plattformbenutzer zugeordnet sein. Zum Wechseln die bestehende Zuordnung bearbeiten.</p>
        <button className="primary-button" disabled={busy || !selectedPerson || draft.owners.length === 0 || draft.owners.some(id => !!existingFor(id) || !data.crmOwners.find(o => o.id === id)?.isActive)} onClick={() => void save()}>{busy ? 'Wird gespeichert …' : 'Speichern'}</button></div>
    </dialog>}
  </main>
}
