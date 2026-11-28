import { useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import './teams.css'
import './taskRules.css'

type Condition = { field: string; operator: string; value: string; entity?: string }
type Configuration = { source: 'customer' | 'deal' | 'lead' | 'contract' | 'work-item'; scope: 'customer' | 'acquisition'; priority: number; groups: Condition[][]; deduplicationFields?: string[] }
type Rule = { id: string; displayName: string; description?: string; code?: string; version: number; enabled: boolean; configuration: Configuration }
type Catalog = { rules: Rule[]; pipelines: { id: string; name: string }[]; stages: { id: string; name: string; pipelineId: string }[] }
type Draft = Omit<Rule, 'id'> & { id?: string }
type Preview = { matches: number; available: number; evaluatedAt: string; previewToken: string; explanation: string;
  examples: { id: string; name: string; pipeline: string | null; stage: string | null; industry: string | null; status: string; lastContactAt: string | null; phone: string | null; matchingGroups: number[] }[] }
const fields = { pipeline: 'Pipeline', stage: 'Pipeline-Stufe', industry: 'Branche', status: 'Status', lastContact: 'Letzter Kontakt', phone: 'Telefonnummer', contractEnd: 'Vertragsende',
  targetType: 'Zieltyp', workType: 'Vorgangstyp', sourceRule: 'Quellregel', otherStep: 'Anderer offener Folgeschritt', previousStep: 'Vorgänger vorhanden', requiresApproval: 'Freigabe erforderlich' }
const workflowFields = ['targetType', 'workType', 'sourceRule', 'otherStep', 'previousStep', 'requiresApproval']
const booleanFields = ['otherStep', 'previousStep', 'requiresApproval']
const sourceName = (source: string) => source === 'work-item' ? 'Altdefinition – erzeugt keine Aufgaben' : source === 'contract' ? 'Verträge' : source === 'deal' ? 'Deals' : source === 'customer' ? 'Kunden' : 'Leads'
const operators: Record<string, { key: string; name: string }[]> = {
  text: [{ key: 'eq', name: 'ist' }, { key: 'neq', name: 'ist nicht' }],
  lastContact: [{ key: 'olderThan', name: 'vor mindestens … Tagen' }, { key: 'missing', name: 'nicht dokumentiert' }, { key: 'present', name: 'dokumentiert' }],
  phone: [{ key: 'present', name: 'vorhanden' }, { key: 'missing', name: 'fehlt' }],
  contractEnd: [{ key: 'withinDays', name: 'innerhalb der nächsten … Tage' }],
  otherStep: [{ key: 'eq', name: 'ist' }], previousStep: [{ key: 'eq', name: 'ist' }], requiresApproval: [{ key: 'eq', name: 'ist' }],
}
const newCondition = (): Condition => ({ entity: 'target', field: 'lastContact', operator: 'missing', value: '' })
const keyFields = { contractEnd: 'Vertragsende', lastContact: 'Letzter Kontakt', status: 'Status', pipeline: 'Pipeline', stage: 'Pipeline-Stufe' }
const keyOptions = (source: string) => Object.entries(keyFields).filter(([key]) => key === 'contractEnd' ? source === 'contract' : ['pipeline', 'stage'].includes(key) ? source === 'deal' : true)
const keyDescription = (config: Configuration) => ['Datensatz-ID', ...(config.deduplicationFields ?? []).map(key => keyFields[key as keyof typeof keyFields] ?? key)].join(' + ')

export function TaskRulesPage() {
  const { authorizedFetch, activeTenantId, activeTenant, user } = useApplicationContext()
  const [scope, setScope] = useState<'customer' | 'acquisition'>('customer')
  const [catalog, setCatalog] = useState<Catalog | null>(null)
  const [draft, setDraft] = useState<Draft | null>(null)
  const [dirty, setDirty] = useState(false)
  const [preview, setPreview] = useState<Preview | null>(null)
  const [accepted, setAccepted] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [reload, setReload] = useState(0)
  const canManage = activeTenant?.isTenantAdmin === true
  const editor = useRef<HTMLDialogElement>(null)
  const editorOpen = !!draft && !!catalog && canManage && !!activeTenantId && !!user

  useEffect(() => {
    if (!editorOpen) return
    const dialog = editor.current
    const opener = document.activeElement as HTMLElement | null
    dialog?.showModal()
    dialog?.querySelector<HTMLInputElement>('#rule-name')?.focus()
    return () => { dialog?.close(); opener?.focus() }
  }, [editorOpen])

  function closeEditor() {
    if (busy) return
    setDraft(null); setPreview(null); setError(''); setNotice('')
  }

  useEffect(() => {
    if (!activeTenantId || !user || !canManage) return
    const controller = new AbortController()
    setError('')
    void authorizedFetch('/api/task-rules', { signal: controller.signal }).then(async response => {
      if (!response.ok) throw new Error('Aufgabenfilter konnten nicht geladen werden.')
      const loaded = await response.json() as Catalog
      if (!controller.signal.aborted) setCatalog(loaded)
    }).catch(reason => { if (!controller.signal.aborted) setError(reason.message) })
    return () => controller.abort()
  }, [activeTenantId, user, canManage, authorizedFetch, reload])

  function edit(rule?: Rule) {
    const existing = rule && structuredClone(rule)
    if (existing?.configuration.source === 'work-item') existing.configuration = { ...existing.configuration, source: existing.configuration.scope === 'customer' ? 'customer' : 'lead', groups: [[newCondition()]] }
    setDraft(existing ?? { displayName: '', description: '', version: 0, enabled: false,
      configuration: { source: scope === 'customer' ? 'customer' : 'lead', scope, priority: 50,
        groups: [[newCondition()]] } })
    setDirty(!rule || rule.configuration.source === 'work-item'); setPreview(null); setAccepted(false); setError(''); setNotice(rule?.configuration.source === 'work-item' ? 'Die alte Definition bleibt bis zum Speichern erhalten. Bitte CRM-Bedingungen für die Aufgabenerzeugung festlegen; alte Vorgangstypen können nicht als Erzeugungsfilter übernommen werden.' : '')
  }
  function change(next: Draft) { setDraft(next); setDirty(true); setPreview(null); setAccepted(false); setNotice('') }
  function config(patch: Partial<Configuration>) { if (draft) change({ ...draft, configuration: { ...draft.configuration, ...patch } }) }
  function condition(group: number, index: number, value: Condition) {
    if (draft) config({ groups: draft.configuration.groups.map((g, gi) => gi === group ? g.map((c, ci) => ci === index ? value : c) : g) })
  }
  async function request<T>(path: string, method = 'POST', body?: unknown): Promise<T> {
    const response = await authorizedFetch(path, { method, headers: { 'Content-Type': 'application/json' }, body: body === undefined ? undefined : JSON.stringify(body) })
    if (!response.ok) {
      const result = await response.json().catch(() => null) as { message?: string } | null
      throw new Error(result?.message ?? `Die Aktion ist fehlgeschlagen (${response.status}).`)
    }
    return await response.json() as T
  }
  async function action(kind: 'save' | 'preview' | 'activate' | 'deactivate') {
    if (!draft) return
    setBusy(true); setError(''); setNotice('')
    try {
      if (kind === 'preview') {
        setPreview(null); setAccepted(false)
        setPreview(await request<Preview>(`/api/task-rules/${draft.id}/preview`))
        return
      }
      const saved = kind === 'save'
        ? await request<Rule>(draft.id ? `/api/task-rules/${draft.id}` : '/api/task-rules', draft.id ? 'PUT' : 'POST', draft)
        : await request<Rule>(`/api/task-rules/${draft.id}/${kind}`, 'POST', { version: draft.version, previewToken: preview?.previewToken })
      setDraft(saved); setDirty(false); setPreview(null); setAccepted(false)
      setCatalog(current => current && ({ ...current, rules: [...current.rules.filter(r => r.id !== saved.id), saved].sort((a, b) => a.displayName.localeCompare(b.displayName, 'de')) }))
      setNotice(kind === 'save' ? 'Als inaktiver Entwurf gespeichert. Bitte Vorschau prüfen und anschließend aktivieren.'
        : kind === 'activate' ? (saved.configuration.scope === 'customer' ? 'Filter aktiviert. Aufgaben werden über den CRM-Kundenbesitzer zugewiesen.' : 'Filter aktiviert. Aufgaben werden automatisch erzeugt; Verteilregeln bestimmen anschließend die Zuweisungsmengen.') : 'Filter deaktiviert. Bestehende Zuweisungen bleiben erhalten.')
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Die Aktion ist fehlgeschlagen.') }
    finally { setBusy(false) }
  }

  if (!activeTenantId || !user) return <main className="sales-page"><p>Bitte anmelden und einen Mandanten auswählen.</p></main>
  if (!canManage) return <main className="sales-page"><p>Aufgabenfilter werden von der Mandantenadministration verwaltet.</p></main>

  return <main className="sales-page teams-page task-rules-page">
    <section className="sales-panel">
      <div className="teams-heading"><div><h1>Aufgabenfilter</h1>
        <p>Bestimme, welche Kunden oder Kontakte eine Aufgabe benötigen und unter welchem Namen sie erscheint.</p></div>
        <button className="primary-button" disabled={!catalog || busy || !!draft} onClick={() => edit()}>Filter anlegen</button></div>
      <div className="teams-actions" aria-label="Filterbereich">
        <button className="secondary-button" aria-pressed={scope === 'customer'} onClick={() => setScope('customer')}>Bestandskunden ({catalog?.rules.filter(r => r.configuration.scope === 'customer').length ?? 0})</button>
        <button className="secondary-button" aria-pressed={scope === 'acquisition'} onClick={() => setScope('acquisition')}>Rest / Akquise ({catalog?.rules.filter(r => r.configuration.scope === 'acquisition').length ?? 0})</button>
      </div>
      <p>{scope === 'customer' ? 'Feste Voraussetzung: Der Kunde hat mindestens einen gewonnenen Deal. Aufgaben gehen direkt an den über CRM zugeordneten Verantwortlichen, unabhängig von Tageszielen.' : 'Feste Voraussetzung: Der Kunde hat keinen gewonnenen Deal oder es besteht noch kein Kundenbezug. Verteilung über Mitarbeiterziele; aktive Zeitraumziele haben Vorrang.'}</p>
      <p>Aktive Filter erzeugen Aufgaben unabhängig von Verteilregeln. Ihr Anzeigename erscheint unter „Meine Aufgaben“ mit der Anzahl. Unter „Verteilregeln“ wählst du Filter und Aufgabenmengen für die Akquise aus.</p>
      <details><summary>Erzeugung und Verteilung</summary>
        <p>Entwurf speichern → Vorschau prüfen → aktivieren. Jeder aktive Filter erzeugt automatisch passende Aufgaben, auch ohne Verteilregel. Filter enthalten weder Zeitplan noch Empfänger oder Tagesmenge. Verteilregeln legen anschließend die Anzahl je Filter fest; ihre Mitarbeiter- oder Zeitraumzuweisung bestimmt die Empfänger.</p>
        <p>Wähle die CRM-Datensätze zur Aufgabenerzeugung und kombiniere Filter auf Kunden, Leads und Deals desselben Kunden. UND-Bedingungen derselben Filterquelle treffen denselben Datensatz; zwischen Gruppen gilt ODER. Fehlende Werte erfüllen „ist nicht“ nicht.</p>
        <p>Jeder Aufgabenfall erzeugt höchstens eine Aufgabe, auch nach Erledigung. Die ausgewählten Felder bestimmen, wann ein neuer Fall entsteht, etwa bei einem neuen Vertragsende. Offene Aufgaben am selben Datensatz verhindern parallele Aufgaben. Alte Aufgaben bleiben erhalten.</p>
      </details>
      {error && <p role="alert" className="teams-error">{error}</p>}
      {notice && <p role="status">{notice}</p>}
    </section>
    {!catalog ? <section className="sales-panel"><p role="status">Filter werden geladen …</p>
      <button className="secondary-button" onClick={() => setReload(n => n + 1)}>Erneut laden</button></section>
      : <section className="sales-panel"><h2>Gespeicherte Filter</h2>
        {!catalog.rules.length ? <p>Noch keine eigenen Filter angelegt.</p> : <div className="teams-table-scroll"><table className="teams-table">
          <thead><tr><th>Filter</th><th>CRM-Datenquelle</th><th>Status</th><th>Aktion</th></tr></thead>
          <tbody>{catalog.rules.filter(rule => rule.configuration.scope === scope).map(rule => <tr key={rule.id}><th scope="row">{rule.displayName}</th>
            <td>{sourceName(rule.configuration.source)}
              {rule.code?.startsWith('DEFAULT-') && <p>Standardfilter · {rule.code}</p>}
              {rule.description && <p>{rule.description}</p>}
              {rule.configuration.source !== 'work-item' && <p>Aufgabenfall: {keyDescription(rule.configuration)}</p>}
              <details><summary>Gespeicherte Filterdefinition</summary><pre className="task-rule-definition">{JSON.stringify(rule.configuration, null, 2)}</pre></details></td>
            <td>{rule.enabled ? 'Aktiv' : 'Inaktiv / Entwurf'} · Version {rule.version}</td>
            <td><button className="secondary-button" disabled={busy || !!draft} onClick={() => edit(rule)}>{rule.configuration.source === 'work-item' ? 'Als CRM-Filter neu definieren' : 'Bearbeiten'}</button></td></tr>)}</tbody>
        </table></div>}
        <button className="secondary-button" disabled={busy || !!draft} onClick={() => setReload(n => n + 1)}>Neu laden</button>
      </section>}
    {draft && catalog && <dialog ref={editor} className="sales-panel task-rule-dialog" aria-labelledby="rule-editor-title"
      onCancel={event => { event.preventDefault(); closeEditor() }}>
      <div className="teams-heading"><h2 id="rule-editor-title">{draft.id ? 'Filter bearbeiten' : 'Neuer Filter'}</h2>
        <button type="button" className="secondary-button" disabled={busy} onClick={closeEditor}>Schließen</button></div>
      {error && <p role="alert" className="teams-error">{error}</p>}
      {notice && <p role="status">{notice}</p>}
      {draft.enabled && <p>Dieser Filter ist aktiv. Speichern einer Änderung deaktiviert sie bis zur erneuten Prüfung.</p>}
      <form onSubmit={event => { event.preventDefault(); void action('save') }}>
        <fieldset className="team-fields" disabled={busy}>
          <label htmlFor="rule-name">Anzeigename (displayName)</label>
          <input id="rule-name" autoFocus required maxLength={200} value={draft.displayName} onChange={e => change({ ...draft, displayName: e.target.value })} />
          <label htmlFor="rule-description">Fachliche Beschreibung</label>
          <textarea id="rule-description" maxLength={2000} rows={3} value={draft.description ?? ''} onChange={e => change({ ...draft, description: e.target.value })} />
          <label htmlFor="rule-scope">Filterbereich</label>
          <select id="rule-scope" value={draft.configuration.scope} onChange={e => config({ scope: e.target.value as Configuration['scope'] })}>
            <option value="customer">Bestandskunden</option><option value="acquisition">Rest / Akquise</option></select>
          <p>{draft.configuration.scope === 'customer' ? 'Fest: mindestens ein gewonnener Deal am Kunden. Direkte Zuweisung über CRM-Besitzer.' : 'Fest: kein gewonnener Deal am Kunden. Verteilung über wirksame Ziele.'} Diese Voraussetzung gilt zusätzlich zu allen Filtergruppen.</p>
          <label htmlFor="rule-source">Für welche CRM-Datensätze sollen Aufgaben entstehen?</label>
          <select id="rule-source" value={draft.configuration.source} onChange={e => config({ source: e.target.value as Configuration['source'], groups: [[newCondition()]], deduplicationFields: [] })}>
            <option value="customer">Kunde</option><option value="deal">Deals – mit Pipeline und Stufe</option><option value="lead">Leads – mit Telefonnummer</option>
            <option value="contract">Verträge – mit Vertragsende</option></select>
          <p>Für jeden passenden Datensatz entsteht eine Aufgabe. Zusätzliche Bedingungen können Daten des verknüpften Kunden, seiner Deals und Leads einbeziehen. Es muss vorher keine Aufgabe existieren.</p>
          <fieldset className="task-rule-case" aria-labelledby="generation-key-title">
            <legend id="generation-key-title">Was definiert einen neuen Aufgabenfall?</legend>
            <p>Die Datensatz-ID ist immer enthalten. Wähle zusätzliche Felder aus den oben gewählten CRM-Daten:</p>
            {keyOptions(draft.configuration.source).map(([key, label]) => <label key={key} className="task-rule-confirm">
              <input type="checkbox" aria-label={`${label} für den Aufgabenfall`} checked={(draft.configuration.deduplicationFields ?? []).includes(key)} onChange={e => config({
                deduplicationFields: e.target.checked ? [...(draft.configuration.deduplicationFields ?? []), key] : (draft.configuration.deduplicationFields ?? []).filter(field => field !== key),
              })} />{label}</label>)}
            <p><strong>Aufgabenfall: {keyDescription(draft.configuration)}</strong></p>
            <p>Für jede neue Kombination dieser Werte wird eine Aufgabe erstellt, sobald die Filterbedingungen erfüllt sind. Bereits bearbeitete Kombinationen werden nicht erneut angelegt. Ohne Zusatzfelder entsteht nur einmal eine Aufgabe je Datensatz. Eine noch offene Aufgabe verhindert eine parallele Aufgabe. Leere Feldwerte zählen als eigener Wert.</p>
          </fieldset>
          <h3>Filter</h3><p>Alle Bedingungen einer Gruppe müssen zutreffen (UND). Eine passende Gruppe genügt (ODER). Bedingungen derselben Quelle treffen denselben Datensatz.</p>
          {draft.configuration.groups.map((group, gi) => <fieldset key={gi} className="task-rule-group">
            <legend>{gi > 0 ? 'ODER · ' : ''}Gruppe {gi + 1} · alle Bedingungen</legend>
            {group.map((c, ci) => <div className="task-rule-condition" key={ci}>
              <span>{ci > 0 ? 'UND' : 'Wenn'}</span>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Datenquelle`} value={c.entity ?? 'target'} onChange={e => condition(gi, ci, { ...newCondition(), entity: e.target.value })}>
                <option value="target">{sourceName(draft.configuration.source)} (ausgewählte CRM-Daten)</option><option value="customer">Verknüpfter Kunde</option><option value="deal">Verknüpfter Deal</option><option value="lead">Verknüpfter Lead</option></select>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Feld`} value={c.field} onChange={e => {
                const field = e.target.value
                condition(gi, ci, { ...c, field, operator: (operators[field] ?? operators.text)[0].key, value: '' })
              }}>
                {Object.entries(fields).filter(([key]) => {
                  const entity = !c.entity || c.entity === 'target' ? draft.configuration.source : c.entity
                  if (key === 'contractEnd') return entity === 'contract'
                  return entity === 'work-item' ? !['pipeline', 'stage'].includes(key) : !workflowFields.includes(key)
                    && (entity === 'deal' ? key !== 'phone' : !['pipeline', 'stage'].includes(key) && (entity === 'lead' || key !== 'phone'))
                })
                  .map(([key, label]) => <option value={key} key={key}>{label}</option>)}
              </select>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Vergleich`} value={c.operator}
                onChange={e => condition(gi, ci, { ...c, operator: e.target.value, value: '' })}>
                {(operators[c.field] ?? operators.text).map(op => <option key={op.key} value={op.key}>{op.name}</option>)}
              </select>
              {booleanFields.includes(c.field) ? <select required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })}>
                <option value="">Bitte auswählen</option><option value="true">Ja</option><option value="false">Nein</option>
              </select> : !['present', 'missing'].includes(c.operator) && (['pipeline', 'stage'].includes(c.field)
                ? <select required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })}>
                  <option value="">Bitte auswählen</option>
                  {c.field === 'pipeline' ? catalog.pipelines.map(p => <option key={p.id} value={p.id}>{p.name}</option>)
                    : catalog.stages.map(s => <option key={s.id} value={s.id}>{catalog.pipelines.find(p => p.id === s.pipelineId)?.name} → {s.name}</option>)}
                </select>
                : <input required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} type={['olderThan', 'withinDays'].includes(c.operator) ? 'number' : 'text'}
                  min={1} max={36500} step={1} maxLength={200} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })} />)}
              <button type="button" className="secondary-button" disabled={group.length === 1}
                aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1} entfernen`}
                onClick={() => config({ groups: draft.configuration.groups.map((g, index) => gi === index ? g.filter((_, index) => ci !== index) : g) })}>Entfernen</button>
            </div>)}
            <div className="teams-actions"><button type="button" className="secondary-button" disabled={group.length >= 10 || draft.configuration.groups.flat().length >= 40}
              onClick={() => config({ groups: draft.configuration.groups.map((g, index) => gi === index ? [...g, newCondition()] : g) })}>UND-Bedingung hinzufügen</button>
              <button type="button" className="secondary-button" disabled={draft.configuration.groups.length === 1}
                onClick={() => config({ groups: draft.configuration.groups.filter((_, index) => index !== gi) })}>Gruppe entfernen</button></div>
          </fieldset>)}
          <button type="button" className="secondary-button" disabled={draft.configuration.groups.length >= 8 || draft.configuration.groups.flat().length >= 40}
            onClick={() => config({ groups: [...draft.configuration.groups, [newCondition()]] })}>ODER-Gruppe hinzufügen</button>
          <label htmlFor="rule-priority">Priorität (0 bis 100, höher zuerst)</label>
          <input id="rule-priority" required type="number" min={0} max={100} step={1} value={Number.isNaN(draft.configuration.priority) ? '' : draft.configuration.priority} onChange={e => config({ priority: e.target.valueAsNumber })} />
          <div className="teams-actions"><button type="submit" className="primary-button" disabled={!dirty}>Entwurf speichern</button>
            <button type="button" className="secondary-button" disabled={!draft.id || dirty} onClick={() => void action('preview')}>Vorschau prüfen</button>
            {draft.enabled && <button type="button" className="secondary-button" disabled={dirty} onClick={() => void action('deactivate')}>Filter deaktivieren</button>}
            <button type="button" className="secondary-button" onClick={closeEditor}>Schließen / Änderungen verwerfen</button></div>
        </fieldset>
      </form>
      {preview && <section className="task-rule-preview" aria-labelledby="rule-preview-title">
        <h3 id="rule-preview-title">Vorschau: {preview.matches} Treffer · {preview.available} mögliche neue Aufgaben</h3>
        <p>{preview.explanation}</p><p>Stand: {new Date(preview.evaluatedAt).toLocaleString('de-DE')} · maximal 20 Beispiele.</p>
        {!preview.examples.length ? <p>Keine CRM-Datensätze erfüllen diesen Filter.</p> : <div className="teams-table-scroll"><table className="teams-table">
          <thead><tr><th>Datensatz / Treffergrund</th><th>Pipeline / Stufe</th><th>Branche / Status</th><th>Letzter Kontakt</th><th>Telefon</th></tr></thead>
          <tbody>{preview.examples.map(row => <tr key={row.id}><th scope="row">{row.name}<p>Erfüllt Gruppe {row.matchingGroups.join(', ')} vollständig.</p></th><td>{row.pipeline ?? '–'} / {row.stage ?? '–'}</td>
            <td>{row.industry ?? '–'} / {row.status}</td><td>{row.lastContactAt ? new Date(row.lastContactAt).toLocaleDateString('de-DE') : 'Nicht dokumentiert'}</td>
            <td>{draft.configuration.source === 'lead' ? row.phone ? 'Vorhanden' : 'Fehlt' : 'Kein Telefonfeld am Deal'}</td></tr>)}</tbody>
        </table></div>}
        {!draft.enabled && <><label className="task-rule-confirm"><input type="checkbox" checked={accepted} disabled={busy} onChange={e => setAccepted(e.target.checked)} />
          Ich habe die Vorschau geprüft. Dieser Filter soll automatisch passende Aufgaben erzeugen.</label>
          <button type="button" className="primary-button" disabled={busy || !accepted || dirty} onClick={() => void action('activate')}>Filter aktivieren</button></>}
      </section>}
    </dialog>}
  </main>
}
