import { useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { safeCrmUrl } from './ReportEvidence'
import { useStableAuthorizedFetch } from './useStableAuthorizedFetch'

type Preview = {
  matches: number; available: number; evaluatedAt: string; explanation: string
  examples: { id: string; name: string; creationStatus?: string; matchingGroups: number[]; externalUrl?: string | null }[]
}

export function TaskCreationPreviewMenu({ code, name }: { code: string; name: string }) {
  const { authorizedFetch: contextFetch, activeTenantId } = useApplicationContext()
  const authorizedFetch = useStableAuthorizedFetch(contextFetch)
  const [open, setOpen] = useState(false)
  const [preview, setPreview] = useState<Preview | null>(null)
  const [enabled, setEnabled] = useState<boolean | null>(null)
  const [error, setError] = useState('')
  const menu = useRef<HTMLDetailsElement>(null)
  const dialog = useRef<HTMLDialogElement>(null)
  useEffect(() => { setOpen(false) }, [activeTenantId])
  useEffect(() => {
    if (!open) return
    const controller = new AbortController()
    const opener = menu.current?.querySelector('summary')
    dialog.current?.showModal()
    setPreview(null); setEnabled(null); setError('')
    void (async () => {
      try {
        const catalogResponse = await authorizedFetch('/api/task-rules', { signal: controller.signal })
        if (!catalogResponse.ok) throw new Error('Aufgabenfilter konnte nicht geladen werden.')
        const catalog = await catalogResponse.json() as { rules: { id: string; code: string; enabled: boolean }[] }
        const rule = catalog.rules.find(r => r.code === code)
        if (!rule) throw new Error('Dieser Aufgabenfilter ist nicht mehr vorhanden.')
        const response = await authorizedFetch(`/api/task-rules/${rule.id}/preview`, { method: 'POST', signal: controller.signal })
        if (!response.ok) throw new Error(`Vorschau konnte nicht geladen werden (${response.status}).`)
        const result = await response.json() as Preview
        if (!controller.signal.aborted) { setPreview(result); setEnabled(rule.enabled) }
      } catch (reason) {
        if (!controller.signal.aborted) setError(reason instanceof Error ? reason.message : 'Vorschau fehlgeschlagen.')
      }
    })()
    return () => { controller.abort(); dialog.current?.close(); opener?.focus() }
  }, [open, code, authorizedFetch, activeTenantId])
  return <>
    <details className="goal-filter-menu" ref={menu}>
      <summary aria-label={`Aktionen für ${name}`}>⋯</summary>
      <button type="button" onClick={() => { if (menu.current) menu.current.open = false; setOpen(true) }}>Aufgabenerstellung Preview anzeigen</button>
    </details>
    {open && <dialog ref={dialog} className="goal-preview-dialog" aria-label={`Aufgabenerstellung: ${name}`} onCancel={event => { event.preventDefault(); setOpen(false) }}>
      <div className="teams-heading"><h2>Aufgabenerstellung: {name}</h2><button type="button" className="secondary-button" onClick={() => setOpen(false)}>Schließen</button></div>
      <p>Diese Vorschau erstellt keine Aufgaben und ändert keine Verteilregel.</p>
      {error ? <p role="alert" className="teams-error">{error}</p> : !preview ? <p role="status">Passende Datensätze und Aufgabenfälle werden geprüft …</p> : <>
        {enabled === false && <p>Der Filter ist inaktiv. Die Vorschau zeigt mögliche Aufgabenfälle bei Aktivierung.</p>}
        <p><strong>{preview.matches}</strong> Treffer · <strong>{preview.available}</strong> verfügbare neue Aufgabenfälle · <strong>{preview.matches - preview.available}</strong> bereits vorhanden / gesperrt</p>
        <p>{preview.explanation}</p>
        <p>Stand: {new Date(preview.evaluatedAt).toLocaleString('de-DE')}. {preview.examples.length} von {preview.matches} Treffern angezeigt.</p>
        {preview.examples.length === 0 ? <p>Keine passenden Datensätze.</p> : <ul className="goal-preview-examples">{preview.examples.map(row => <li key={row.id}>
          <strong>{row.name}</strong><p>Passende Gruppen: {row.matchingGroups.join(', ')}. {row.creationStatus}</p>
          {safeCrmUrl(row.externalUrl ?? null) && <a href={safeCrmUrl(row.externalUrl ?? null)!} target="_blank" rel="noopener noreferrer">Datensatz im CRM öffnen ↗</a>}
        </li>)}</ul>}
      </>}
    </dialog>}
  </>
}
