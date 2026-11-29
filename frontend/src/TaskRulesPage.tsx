import { useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { TaskRuleDefaultsRestore } from './TaskRuleDefaultsRestore'
import './teams.css'
import './taskRules.css'
import { safeCrmUrl } from './ReportEvidence'

type Condition = { field: string; operator: string; value: string; entity?: string }
type Binding = { alias: string; source: string; from: string; foreignKey: string; reverse: boolean; quantifier: 'any' | 'none' }
type SourceField = { key: string; name: string; kind: string; operators: string[]; canDefineCase?: boolean }
type Source = { key: string; name: string; fields: SourceField[] }
type Link = { from: string; to: string; foreignKey: string; reverse: boolean }
type Configuration = { source: string; scope: 'customer' | 'acquisition'; priority: number; groups: Condition[][]; deduplicationFields?: string[]; schemaVersion?: number; bindings?: Binding[]; dueField?: string | null; dueOffsetDays?: number; requiresApproval?: boolean }
type Rule = { id: string; displayName: string; description?: string; code?: string; version: number; enabled: boolean; configuration: Configuration }
type Catalog = { sources?: Source[]; links?: Link[]; rules: Rule[]; pipelines: { id: string; name: string }[]; stages: { id: string; name: string; pipelineId: string }[] }
type Draft = Omit<Rule, 'id'> & { id?: string }
type Preview = { matches: number; available: number; evaluatedAt: string; previewToken: string; explanation: string;
  examples: { id: string; name: string; pipeline: string | null; stage: string | null; industry: string | null; status: string; lastContactAt: string | null; phone: string | null; matchingGroups: number[]; canCreate?: boolean; creationStatus?: string; externalUrl?: string | null }[] }
const fields = { pipeline: 'Pipeline', stage: 'Pipeline-Stufe', industry: 'Branche', status: 'Status', lastContact: 'Letzter Kontakt', phone: 'Telefonnummer', contractEnd: 'Vertragsende',
  targetType: 'Zieltyp', workType: 'Vorgangstyp', sourceRule: 'Quellregel', otherStep: 'Anderer offener Folgeschritt', previousStep: 'Vorgänger vorhanden', requiresApproval: 'Freigabe erforderlich' }
const workflowFields = ['targetType', 'workType', 'sourceRule', 'otherStep', 'previousStep', 'requiresApproval']
const booleanFields = ['otherStep', 'previousStep', 'requiresApproval']
const sourceName = (source: string) => source === 'work-item' ? 'Altdefinition – erzeugt keine Aufgaben' : source === 'contract' ? 'Verträge' : source === 'deal' ? 'Deals' : source === 'customer' ? 'Kunden' : source === 'lead' ? 'Leads' : source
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
  const [filterType, setFilterType] = useState<Configuration['scope']>('customer')
  const [bindingFrom, setBindingFrom] = useState('target')
  const [bindingLink, setBindingLink] = useState('')
  const [catalog, setCatalog] = useState<Catalog | null>(null)
  const [draft, setDraft] = useState<Draft | null>(null)
  const [dirty, setDirty] = useState(false)
  const [preview, setPreview] = useState<Preview | null>(null)
  const [accepted, setAccepted] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [reload, setReload] = useState(0)
  const [listRule, setListRule] = useState<Rule | null>(null)
  const [listPreview, setListPreview] = useState<Preview | null>(null)
  const [previewLoading, setPreviewLoading] = useState(false)
  const [previewError, setPreviewError] = useState('')
  const previewRequest = useRef<AbortController | null>(null)
  const previewPanel = useRef<HTMLElement>(null)
  useEffect(() => {
    previewRequest.current?.abort(); setListRule(null); setListPreview(null); setPreviewLoading(false)
    return () => previewRequest.current?.abort()
  }, [activeTenantId, user, reload])

  async function showMatches(rule: Rule) {
    previewRequest.current?.abort()
    const controller = new AbortController(); previewRequest.current = controller
    setListRule(rule); setListPreview(null); setPreviewError(''); setPreviewLoading(true)
    try {
      const response = await authorizedFetch(`/api/task-rules/${rule.id}/preview`, { method: 'POST', signal: controller.signal })
      if (!response.ok) throw new Error(`Vorschau konnte nicht geladen werden (${response.status}).`)
      const result = await response.json() as Preview
      if (!controller.signal.aborted) setListPreview(result)
    } catch (reason) {
      if (!controller.signal.aborted) setPreviewError(reason instanceof Error ? reason.message : 'Vorschau fehlgeschlagen.')
    } finally { if (!controller.signal.aborted) setPreviewLoading(false) }
  }
  useEffect(() => { if (listRule) previewPanel.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }) }, [listRule])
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

  const sourceLabel = (key: string) => catalog?.sources?.find(s => s.key === key)?.name ?? sourceName(key)
  const boundSources = draft ? [{ alias: 'target', source: draft.configuration.source }, ...(draft.configuration.bindings ?? [])] : []
  const sourceFor = (alias: string) => boundSources.find(b => b.alias === alias)?.source
  const availableFields = (alias = 'target') => catalog?.sources?.find(s => s.key === sourceFor(alias))?.fields ?? []
  const positiveCaseSource = (alias: string): boolean => {
    if (alias === 'target') return true
    const binding = draft?.configuration.bindings?.find(b => b.alias === alias)
    return !!binding && binding.quantifier === 'any' && positiveCaseSource(binding.from)
  }
  const usesCaseSource = (alias: string): boolean =>
    (draft?.configuration.deduplicationFields ?? []).some(key => key.startsWith(`${alias}.`)) ||
    (draft?.configuration.bindings ?? []).some(b => b.from === alias && usesCaseSource(b.alias))
  const caseOptions = boundSources.filter(b => positiveCaseSource(b.alias)).flatMap(b =>
    availableFields(b.alias).filter(f => f.canDefineCase !== false).map(f =>
      [b.alias === 'target' ? f.key : `${b.alias}.${f.key}`,
        `${sourceLabel(b.source)} · ${b.alias === 'target' ? 'Aufgabenquelle' : b.alias}: ${f.name}`]))
  const operatorLabel = (key: string) => (({ eq: 'ist', neq: 'ist nicht', gt: 'größer / später als', gte: 'mindestens / ab', lt: 'kleiner / früher als', lte: 'höchstens / bis', contains: 'enthält', olderThan: 'vor mindestens … Tagen', withinDays: 'innerhalb der nächsten … Tage', afterDays: 'in mehr als … Tagen', present: 'vorhanden', missing: 'fehlt' } as Record<string, string>)[key] ?? key)
  const graphEditor = !!catalog?.sources?.length && draft?.configuration.schemaVersion === 2
  function upgrade(configuration: Configuration): Configuration {
    if (!catalog?.sources?.length || configuration.schemaVersion === 2) return configuration
    const bindings: Binding[] = []
    const groups = structuredClone(configuration.groups)
    for (const alias of [...new Set(groups.flat().map(c => c.entity ?? 'target'))].filter(a => a !== 'target')) {
      if (alias === 'customer' && configuration.source === 'customer') {
        groups.flat().filter(c => c.entity === alias).forEach(c => { c.entity = 'target' }); continue
      }
      if (configuration.source === 'customer') bindings.push({ alias, source: alias, from: 'target', foreignKey: 'customerId', reverse: true, quantifier: 'any' })
      else {
        if (!bindings.some(b => b.alias === 'relatedCustomer')) bindings.push({ alias: 'relatedCustomer', source: 'customer', from: 'target', foreignKey: 'customerId', reverse: false, quantifier: 'any' })
        if (alias === 'customer') groups.flat().filter(c => c.entity === alias).forEach(c => { c.entity = 'relatedCustomer' })
        else bindings.push({ alias, source: alias, from: 'relatedCustomer', foreignKey: 'customerId', reverse: true, quantifier: 'any' })
      }
    }
    return { ...configuration, schemaVersion: 2, groups, bindings }
  }
  function edit(rule?: Rule) {
    const existing = rule && structuredClone(rule)
    if (existing?.configuration.source === 'work-item') existing.configuration = { ...existing.configuration, source: existing.configuration.scope === 'customer' ? 'customer' : 'lead', groups: [[newCondition()]] }
    if (existing) existing.configuration = upgrade(existing.configuration)
    setBindingFrom('target'); setBindingLink('')
    setDraft(existing ?? { displayName: '', description: '', version: 0, enabled: false,
      configuration: { schemaVersion: catalog?.sources?.length ? 2 : 1, bindings: [], source: filterType === 'customer' ? 'customer' : 'lead', scope: filterType, priority: 50,
        groups: [[newCondition()]] } })
    setDirty(!rule || rule.configuration.source === 'work-item' || existing?.configuration.schemaVersion !== rule.configuration.schemaVersion); setPreview(null); setAccepted(false); setError(''); setNotice(rule?.configuration.source === 'work-item' ? 'Die alte Definition bleibt bis zum Speichern erhalten. Bitte CRM-Bedingungen für die Aufgabenerzeugung festlegen; alte Vorgangstypen können nicht als Erzeugungsfilter übernommen werden.' : '')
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
  async function action(kind: 'save' | 'preview' | 'activate' | 'deactivate' | 'delete') {
    if (!draft) return
    setBusy(true); setError(''); setNotice('')
    try {
      if (kind === 'delete') {
        const result = await request<{ removedReferences: number }>(`/api/task-rules/${draft.id}/delete`, 'POST', { version: draft.version })
        setCatalog(current => current && ({ ...current, rules: current.rules.filter(r => r.id !== draft.id) }))
        setDraft(null); setListRule(null); setListPreview(null); setPreview(null)
        setNotice(`Filter entfernt. ${result.removedReferences} Verweise aus Verteilregeln und Zuweisungen bereinigt. Bestehende Aufgaben behalten ihre Herkunft.`)
        return
      }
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
      <nav className="teams-actions" aria-label="Filterarten">
        <button type="button" className="secondary-button" aria-pressed={filterType === 'customer'} onClick={() => setFilterType('customer')}>Bestandskunden · {catalog?.rules.filter(rule => rule.configuration.scope === 'customer').length ?? 0} Filter</button>
        <button type="button" className="secondary-button" aria-pressed={filterType === 'acquisition'} onClick={() => setFilterType('acquisition')}>Nichtbestandskunden · {catalog?.rules.filter(rule => rule.configuration.scope === 'acquisition').length ?? 0} Filter</button>
      </nav>
      <p>{filterType === 'customer' ? 'Diese Filter erfassen Bestandskunden: Am Kunden gibt es mindestens einen gewonnenen Deal.' : 'Diese Filter erfassen Nichtbestandskunden: Es gibt keinen gewonnenen Deal am zugehörigen Kunden.'} Die Zahl zählt gespeicherte Filter, nicht Aufgaben oder Treffer.</p>
      <p>Aktive Filter erzeugen Aufgaben unabhängig von Verteilregeln. Ihr Anzeigename erscheint unter „Meine Aufgaben“ mit der Anzahl. Unter „Verteilregeln“ wählst du Filter und Aufgabenmengen für die Akquise aus.</p>
      <details><summary>Erzeugung und Verteilung</summary>
        <p>Entwurf speichern → Vorschau prüfen → aktivieren. Jeder aktive Filter erzeugt automatisch passende Aufgaben, auch ohne Verteilregel. Filter enthalten weder Zeitplan noch Empfänger oder Tagesmenge. Verteilregeln legen anschließend die Anzahl je Filter fest; ihre Mitarbeiter- oder Zeitraumzuweisung bestimmt die Empfänger.</p>
        <p>Wähle die CRM-Datensätze zur Aufgabenerzeugung und kombiniere Filter auf Kunden, Leads und Deals desselben Kunden. UND-Bedingungen derselben Filterquelle treffen denselben Datensatz; zwischen Gruppen gilt ODER. Fehlende Werte erfüllen „ist nicht“ nicht.</p>
        <p>Jeder Aufgabenfall erzeugt höchstens eine Aufgabe, auch nach Erledigung. Die ausgewählten Felder bestimmen, wann ein neuer Fall entsteht, etwa bei einem neuen Vertragsende. Unterschiedliche Regeln dürfen gleichzeitig Aufgaben am selben Datensatz erzeugen. Alte Aufgaben bleiben erhalten.</p>
      </details>
      {error && <p role="alert" className="teams-error">{error}</p>}
      {notice && <p role="status">{notice}</p>}
    </section>
    <TaskRuleDefaultsRestore key={activeTenantId} disabled={busy || !!draft} onRestored={() => { setListRule(null); setListPreview(null); setReload(n => n + 1) }} />
    {!catalog ? <section className="sales-panel"><p role="status">Filter werden geladen …</p>
      <button className="secondary-button" onClick={() => setReload(n => n + 1)}>Erneut laden</button></section>
      : <section className="sales-panel"><h2>Filter für {filterType === 'customer' ? 'Bestandskunden' : 'Nichtbestandskunden'}</h2>
        {!catalog.rules.some(rule => rule.configuration.scope === filterType) ? <p>Für diese Filterart sind noch keine Filter angelegt.</p> : <div className="teams-table-scroll"><table className="teams-table">
          <thead><tr><th>Filter</th><th>CRM-Datenquelle</th><th>Status</th><th>Aktion</th></tr></thead>
          <tbody>{catalog.rules.filter(rule => rule.configuration.scope === filterType).map(rule => <tr key={rule.id}><th scope="row">{rule.displayName}</th>
            <td>{sourceLabel(rule.configuration.source)}
              {rule.description && <p>{rule.description}</p>}
              {rule.configuration.source !== 'work-item' && <p>Aufgabenfall: {keyDescription(rule.configuration)}</p>}
              <details><summary>Gespeicherte Filterdefinition</summary><pre className="task-rule-definition">{JSON.stringify(rule.configuration, null, 2)}</pre></details></td>
            <td>{rule.enabled ? 'Aktiv' : 'Inaktiv / Entwurf'} · Version {rule.version}</td>
            <td><button className="secondary-button" disabled={busy || !!draft} onClick={() => edit(rule)}>{rule.configuration.source === 'work-item' ? 'Als CRM-Filter neu definieren' : 'Bearbeiten'}</button>
              <button type="button" className="secondary-button" disabled={busy || !!draft} onClick={() => void showMatches(rule)}>Treffer-Vorschau</button></td></tr>)}</tbody>
        </table></div>}
        <button className="secondary-button" disabled={busy || !!draft} onClick={() => setReload(n => n + 1)}>Neu laden</button>
        {listRule && <section ref={previewPanel} className="task-rule-preview" aria-label={`Treffer für ${listRule.displayName}`} aria-busy={previewLoading}>
          <div className="teams-heading"><h3>Treffer: {listRule.displayName}</h3>
            <button type="button" className="secondary-button" onClick={() => { previewRequest.current?.abort(); setListRule(null); setListPreview(null) }}>Schließen</button></div>
          <p>Gespeicherte Version {listRule.version}. Diese Vorschau erstellt keine Aufgaben.</p>
          {!listRule.enabled && <p>Dieser Filter ist inaktiv. Die Vorschau zeigt, was bei Aktivierung grundsätzlich möglich wäre.</p>}
          {previewLoading && <p role="status">Treffer und vorhandene Aufgabenfälle werden geprüft …</p>}
          {previewError && <p role="alert" className="teams-error">{previewError}</p>}
          {listPreview && <>
            <p role="status"><strong>{listPreview.matches}</strong> passende Datensätze · <strong>{listPreview.available}</strong> verfügbare neue Aufgabenfälle · <strong>{listPreview.matches - listPreview.available}</strong> bereits vorhanden / gesperrt</p>
            <p>Stand: {new Date(listPreview.evaluatedAt).toLocaleString('de-DE')}. Anzeige der ersten {listPreview.examples.length} von {listPreview.matches} Treffern.</p>
            <p>{listPreview.explanation}</p>
            {listPreview.matches === 0 ? <p>Keine Datensätze erfüllen die gespeicherten Bedingungen einschließlich der Bestand-/Akquisetrennung.</p>
              : <div className="teams-table-scroll"><table className="teams-table"><thead><tr><th>Datensatz</th><th>Passende Gruppen</th><th>Aufgabenerstellung</th><th>CRM</th></tr></thead>
                <tbody>{listPreview.examples.map(row => <tr key={row.id}>
                  <th scope="row">{row.name}<p>{[row.industry, row.status].filter(Boolean).join(' · ')}</p>{row.lastContactAt && <p>Letzter Kontakt: {new Date(row.lastContactAt).toLocaleDateString('de-DE')}</p>}</th>
                  <td>{row.matchingGroups.join(', ')}</td><td>{row.creationStatus ?? 'Verfügbarkeit siehe Gesamtanzahl'}</td>
                  <td>{safeCrmUrl(row.externalUrl ?? null) ? <a href={safeCrmUrl(row.externalUrl ?? null)!} target="_blank" rel="noopener noreferrer">Datensatz öffnen ↗</a> : 'Kein CRM-Link verfügbar'}</td>
                </tr>)}</tbody></table></div>}
          </>}
        </section>}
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
          <label htmlFor="rule-scope">Filterart</label>
          <select id="rule-scope" value={draft.configuration.scope} onChange={e => config({ scope: e.target.value as Configuration['scope'] })}>
            <option value="customer">Bestandskunden</option><option value="acquisition">Nichtbestandskunden</option>
          </select>
          <p>{draft.configuration.scope === 'customer' ? 'Mindestens ein gewonnener Deal am Kunden.' : 'Kein gewonnener Deal am Kunden.'} Diese Bedingung gilt gemeinsam mit den weiteren Filterbedingungen.</p>
          <label htmlFor="rule-source">Für welche CRM-Datensätze sollen Aufgaben entstehen?</label>
          <select id="rule-source" value={draft.configuration.source} onChange={e => config({ source: e.target.value, schemaVersion: catalog.sources?.length ? 2 : 1,
            groups: [[catalog.sources?.length ? { field: 'id', operator: 'present', value: '', entity: 'target' } : newCondition()]], bindings: [], deduplicationFields: [], dueField: null })}>
            {catalog.sources?.length ? catalog.sources.map(source => <option key={source.key} value={source.key}>{source.name}</option>) : <><option value="customer">Kunde</option><option value="deal">Deals – mit Pipeline und Stufe</option><option value="lead">Leads – mit Telefonnummer</option><option value="contract">Verträge – mit Vertragsende</option></>}
          </select>
          <p>Für jeden passenden Datensatz entsteht eine Aufgabe. Zusätzliche Bedingungen können alle über die ausgewählten Beziehungen verknüpften Quellen einbeziehen. Es muss vorher keine Aufgabe existieren.</p>
          <fieldset className="task-rule-case" aria-labelledby="generation-key-title">
            <legend id="generation-key-title">Was definiert einen neuen Aufgabenfall?</legend>
            <p>Die Datensatz-ID ist immer enthalten. Wähle fallbestimmende Felder aus der Aufgabenquelle und allen positiv verknüpften Quellen:</p>
            {(graphEditor ? caseOptions : keyOptions(draft.configuration.source)).map(([key, label]) => <label key={key} className="task-rule-confirm">
              <input type="checkbox" aria-label={`${label} für den Aufgabenfall`} checked={(draft.configuration.deduplicationFields ?? []).includes(key)} onChange={e => config({
                deduplicationFields: e.target.checked ? [...(draft.configuration.deduplicationFields ?? []), key] : (draft.configuration.deduplicationFields ?? []).filter(field => field !== key),
              })} />{label}</label>)}
            <p><strong>Aufgabenfall: {keyDescription(draft.configuration)}</strong></p>
            <p>Für jede neue Kombination dieser Werte wird eine Aufgabe erstellt, sobald die Filterbedingungen erfüllt sind. Bereits bearbeitete Kombinationen werden nicht erneut angelegt. Ohne Zusatzfelder entsteht nur einmal eine Aufgabe je Datensatz. Je Regel und Aufgabenfall entsteht eine Aufgabe. Andere Regeln können gleichzeitig Aufgaben am selben Hauptdatensatz erzeugen. Bei verknüpften Quellen zählen die IDs und ausgewählten Werte aller passenden Datensätze samt Beziehungspfad als sortierte Menge. Nur Treffer vollständiger Filtergruppen zählen; die Reihenfolge ist egal. „Kein Treffer“-Quellen liefern keine Fallwerte. Ändert sich der Fall, wird die alte Aufgabe geschlossen. Ist die gesamte Filterbedingung nicht mehr erfüllt, wird sie auch bei unverändertem Schlüssel geschlossen. Leere Feldwerte zählen als eigener Wert.</p>
          </fieldset>
          {graphEditor && <fieldset>
            <legend>Quellen miteinander verknüpfen</legend>
            <p>Jede Beziehung bezieht sich auf denselben Datensatz ihres übergeordneten Alias. „Kein Treffer“ prüft, dass kein verknüpfter Datensatz die Bedingungen erfüllt.</p>
            {(draft.configuration.bindings ?? []).map(b => <div key={b.alias}>
              <strong>{b.alias}: {sourceLabel(sourceFor(b.from) ?? '')} → {sourceLabel(b.source)}</strong> · {b.foreignKey}
              <select aria-label={`Verknüpfung ${b.alias}`} value={b.quantifier} onChange={e => config({ bindings: draft.configuration.bindings!.map(item => item.alias === b.alias ? { ...item, quantifier: e.target.value as Binding['quantifier'] } : item) })}><option value="any">Mindestens ein Treffer</option><option value="none" disabled={usesCaseSource(b.alias)}>Kein Treffer</option></select>
              <button type="button" disabled={usesCaseSource(b.alias) || draft.configuration.bindings!.some(child => child.from === b.alias) || draft.configuration.groups.flat().some(c => c.entity === b.alias)} onClick={() => config({ bindings: draft.configuration.bindings!.filter(item => item.alias !== b.alias) })}>Entfernen</button>
            </div>)}
            <label>Ausgehend von <select value={bindingFrom} onChange={e => { setBindingFrom(e.target.value); setBindingLink('') }}>{boundSources.map(b => <option key={b.alias} value={b.alias}>{sourceLabel(b.source)} · {b.alias}</option>)}</select></label>
            <label>Beziehung <select value={bindingLink} onChange={e => setBindingLink(e.target.value)}><option value="">Beziehung auswählen</option>{catalog.links?.filter(l => l.from === sourceFor(bindingFrom)).map(l => <option key={`${l.to}:${l.foreignKey}:${l.reverse}`} value={`${l.to}:${l.foreignKey}:${l.reverse}`}>{sourceLabel(l.to)} · {l.foreignKey} {l.reverse ? '(zugehörige Datensätze)' : '(referenzierter Datensatz)'}</option>)}</select></label>
            <button type="button" disabled={!bindingLink || (draft.configuration.bindings?.length ?? 0) >= 16} onClick={() => {
              const link = catalog.links?.find(l => l.from === sourceFor(bindingFrom) && `${l.to}:${l.foreignKey}:${l.reverse}` === bindingLink)
              if (!link) return
              const alias = `quelle${Date.now()}`
              config({ bindings: [...(draft.configuration.bindings ?? []), { alias, source: link.to, from: bindingFrom, foreignKey: link.foreignKey, reverse: link.reverse, quantifier: 'any' }] }); setBindingLink('')
            }}>Quelle verknüpfen</button>
            <label>Fälligkeit <select value={draft.configuration.dueField ?? ''} onChange={e => config({ dueField: e.target.value || null })}><option value="">Bei Erstellung</option>{availableFields().filter(f => f.kind === 'date').map(f => <option key={f.key} value={f.key}>{f.name}</option>)}</select></label>
            {draft.configuration.dueField && <label>Tage nach dem Datum <input type="number" min={-36500} max={36500} value={draft.configuration.dueOffsetDays ?? 0} onChange={e => config({ dueOffsetDays: Number(e.target.value) })} /></label>}
            <label><input type="checkbox" checked={draft.configuration.requiresApproval ?? false} onChange={e => config({ requiresApproval: e.target.checked })} />Aufgabe erfordert fachliche Freigabe</label>
          </fieldset>}
          <h3>Filter</h3><p>Alle Bedingungen einer Gruppe müssen zutreffen (UND). Eine passende Gruppe genügt (ODER). Bedingungen derselben Quelle treffen denselben Datensatz.</p>
          {draft.configuration.groups.map((group, gi) => <fieldset key={gi} className="task-rule-group">
            <legend>{gi > 0 ? 'ODER · ' : ''}Gruppe {gi + 1} · alle Bedingungen</legend>
            {group.map((c, ci) => <div className="task-rule-condition" key={ci}>
              <span>{ci > 0 ? 'UND' : 'Wenn'}</span>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Datenquelle`} value={c.entity ?? 'target'} onChange={e => condition(gi, ci, { entity: e.target.value, field: graphEditor ? 'id' : 'lastContact', operator: 'present', value: '' })}>
                {graphEditor ? boundSources.map(b => <option key={b.alias} value={b.alias}>{sourceLabel(b.source)} · {b.alias === 'target' ? 'Aufgabenquelle' : b.alias}</option>) : <><option value="target">{sourceLabel(draft.configuration.source)}</option><option value="customer">Verknüpfter Kunde</option><option value="deal">Verknüpfter Deal</option><option value="lead">Verknüpfter Lead</option></>}
              </select>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Feld`} value={c.field} onChange={e => {
                const field = e.target.value
                condition(gi, ci, { ...c, field, operator: graphEditor ? availableFields(c.entity ?? 'target').find(f => f.key === field)!.operators[0] : (operators[field] ?? operators.text)[0].key, value: '' })
              }}>
                {graphEditor ? availableFields(c.entity ?? 'target').map(f => <option key={f.key} value={f.key}>{f.name}</option>) : Object.entries(fields).filter(([key]) => {
                  const entity = !c.entity || c.entity === 'target' ? draft.configuration.source : c.entity
                  if (key === 'contractEnd') return entity === 'contract'
                  return entity === 'work-item' ? !['pipeline', 'stage'].includes(key) : !workflowFields.includes(key)
                    && (entity === 'deal' ? key !== 'phone' : !['pipeline', 'stage'].includes(key) && (entity === 'lead' || key !== 'phone'))
                })
                  .map(([key, label]) => <option value={key} key={key}>{label}</option>)}
              </select>
              <select aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Vergleich`} value={c.operator}
                onChange={e => condition(gi, ci, { ...c, operator: e.target.value, value: '' })}>
                {(graphEditor ? (availableFields(c.entity ?? 'target').find(f => f.key === c.field)?.operators ?? []).map(key => ({ key, name: operatorLabel(key) })) : operators[c.field] ?? operators.text).map(op => <option key={op.key} value={op.key}>{op.name}</option>)}
              </select>
              {(graphEditor ? availableFields(c.entity ?? 'target').find(f => f.key === c.field)?.kind === 'boolean' && !['present', 'missing'].includes(c.operator) : booleanFields.includes(c.field)) ? <select required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })}>
                <option value="">Bitte auswählen</option><option value="true">Ja</option><option value="false">Nein</option>
              </select> : !['present', 'missing'].includes(c.operator) && (['pipeline', 'stage'].includes(c.field)
                ? <select required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })}>
                  <option value="">Bitte auswählen</option>
                  {c.field === 'pipeline' ? catalog.pipelines.map(p => <option key={p.id} value={p.id}>{p.name}</option>)
                    : catalog.stages.map(s => <option key={s.id} value={s.id}>{catalog.pipelines.find(p => p.id === s.pipelineId)?.name} → {s.name}</option>)}
                </select>
                : <input required aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1}: Wert`} type={['olderThan', 'withinDays', 'afterDays'].includes(c.operator) ? 'number' : 'text'}
                  min={0} max={36500} step={1} maxLength={200} value={c.value} onChange={e => condition(gi, ci, { ...c, value: e.target.value })} />)}
              <button type="button" className="secondary-button" disabled={group.length === 1}
                aria-label={`Gruppe ${gi + 1}, Bedingung ${ci + 1} entfernen`}
                onClick={() => config({ groups: draft.configuration.groups.map((g, index) => gi === index ? g.filter((_, index) => ci !== index) : g) })}>Entfernen</button>
            </div>)}
            <div className="teams-actions"><button type="button" className="secondary-button" disabled={group.length >= 10 || draft.configuration.groups.flat().length >= 40}
              onClick={() => config({ groups: draft.configuration.groups.map((g, index) => gi === index ? [...g, graphEditor ? { field: 'id', operator: 'present', value: '', entity: 'target' } : newCondition()] : g) })}>UND-Bedingung hinzufügen</button>
              <button type="button" className="secondary-button" disabled={draft.configuration.groups.length === 1}
                onClick={() => config({ groups: draft.configuration.groups.filter((_, index) => index !== gi) })}>Gruppe entfernen</button></div>
          </fieldset>)}
          <button type="button" className="secondary-button" disabled={draft.configuration.groups.length >= 8 || draft.configuration.groups.flat().length >= 40}
            onClick={() => config({ groups: [...draft.configuration.groups, [graphEditor ? { field: 'id', operator: 'present', value: '', entity: 'target' } : newCondition()]] })}>ODER-Gruppe hinzufügen</button>
          <label htmlFor="rule-priority">Priorität (0 bis 100, höher zuerst)</label>
          <input id="rule-priority" required type="number" min={0} max={100} step={1} value={Number.isNaN(draft.configuration.priority) ? '' : draft.configuration.priority} onChange={e => config({ priority: e.target.valueAsNumber })} />
          <div className="teams-actions"><button type="submit" className="primary-button" disabled={!dirty}>Entwurf speichern</button>
            <button type="button" className="secondary-button" disabled={!draft.id || dirty} onClick={() => void action('preview')}>Vorschau prüfen</button>
            {draft.enabled && <button type="button" className="secondary-button" disabled={dirty} onClick={() => void action('deactivate')}>Filter deaktivieren</button>}
            {draft.id && <button type="button" className="secondary-button" disabled={dirty} onClick={() => void action('delete')}>Filter entfernen und Verweise bereinigen</button>}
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
