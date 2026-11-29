import { useEffect, useRef, useState } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'

type Preview = { revision: string; previewToken: string; additionalRulesToDeactivate: string[];
  rules: { code: string; displayName: string; enabled: boolean; caseExplanation: string }[] }

export function TaskRuleDefaultsRestore({ disabled, onRestored }: { disabled: boolean; onRestored: () => void }) {
  const { authorizedFetch } = useApplicationContext()
  const [preview, setPreview] = useState<Preview | null>(null)
  const [confirmed, setConfirmed] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const request = useRef<AbortController | null>(null)
  useEffect(() => () => request.current?.abort(), [])
  async function run(apply: boolean) {
    const controller = new AbortController(); request.current?.abort(); request.current = controller
    setBusy(true); setError(''); setNotice('')
    try {
      const response = await authorizedFetch(`/api/task-rules/defaults/${apply ? 'restore' : 'preview'}`, {
        method: apply ? 'POST' : 'GET', signal: controller.signal,
        ...(apply ? { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ previewToken: preview?.previewToken }) } : {}) })
      const data = await response.json()
      if (!response.ok) throw new Error(data.message ?? 'Wiederherstellung konnte nicht ausgeführt werden.')
      if (controller.signal.aborted) return
      if (apply) { setPreview(null); setConfirmed(false); setNotice(`${data.changed} Regeln geändert. Der nächste Aufgabenabgleich verwendet die wiederhergestellten Regeln.`); onRestored() }
      else { setPreview(data); setConfirmed(false) }
    } catch (reason) {
      if (!controller.signal.aborted) { setError(reason instanceof Error ? reason.message : 'Wiederherstellung fehlgeschlagen.'); setConfirmed(false) }
    } finally { if (!controller.signal.aborted) setBusy(false) }
  }
  return <section className="sales-panel" aria-label="Regeln wiederherstellen">
    <h2>Defaults wiederherstellen</h2>
    <p>Stellt die Regeln aus dem mitgelieferten Regelstand wieder her. Erst nach deiner Bestätigung werden die gespeicherten Regeln ersetzt.</p>
    <button type="button" className="secondary-button" disabled={disabled || busy} onClick={() => void run(false)}>Wiederherstellung prüfen</button>
    {preview && <div>
      <p>Stand {preview.revision}: {preview.rules.length} Regeln, davon {preview.rules.filter(r => r.enabled).length} aktiv.</p>
      <details><summary>Regeln und korrigierte Aufgabenfälle anzeigen</summary>
        <ul>{preview.rules.map(rule => <li key={rule.code}><strong>{rule.displayName}</strong> · {rule.enabled ? 'aktiv' : 'inaktiv'}<p>{rule.caseExplanation}</p></li>)}</ul>
      </details>
      {preview.additionalRulesToDeactivate.length > 0 && <p>Zusätzlich deaktiviert: {preview.additionalRulesToDeactivate.join(', ')}.</p>}
      <p>Änderungen an diesen Regeln werden überschrieben. Weitere Regeln werden deaktiviert. Aufgaben und ihre Historie werden hier nicht gelöscht; der nächste Aufgabenabgleich kann Aufgaben schließen oder neu erstellen.</p>
      <label><input type="checkbox" checked={confirmed} disabled={busy} onChange={event => setConfirmed(event.target.checked)} /> Ich möchte den angezeigten Regelstand wiederherstellen.</label>
      <div className="teams-actions">
        <button type="button" className="primary-button" disabled={disabled || busy || !confirmed} onClick={() => void run(true)}>Defaults jetzt wiederherstellen</button>
        <button type="button" className="secondary-button" disabled={busy} onClick={() => { setPreview(null); setConfirmed(false) }}>Abbrechen</button>
      </div>
    </div>}
    {busy && <p role="status">Regelstand wird verarbeitet …</p>}
    {error && <p role="alert">{error}</p>}
    {notice && <p role="status">{notice}</p>}
  </section>
}
