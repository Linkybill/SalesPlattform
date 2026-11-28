import type { TaskType } from './TaskGoalProfilesPage'
import './taskCategoryHelp.css'

// Keep these explanations aligned with SalesTaskPlanningService.CandidatesAsync.
const descriptions: Record<string, { meaning: string; selection: string }> = {
  'cold-call': {
    meaning: 'Einen Lead telefonisch erstmals ansprechen, für den noch kein letzter Kontakt dokumentiert ist. Auch weitere Anrufversuche können dazugehören, solange kein Kontakt erfasst wurde.',
    selection: 'Kategorie cold-call: Arbeitsvorgang lead-first-response, call-follow-up oder call-long-runner zu einem aktiven, zulässigen Lead. Phone muss gefüllt und LastContactAt leer sein. Es darf kein anderer offener Folgeschritt zum selben Lead vorliegen. Ein fehlender Kontakteintrag ist die technische Voraussetzung – kein Beweis, dass die Person noch nie kontaktiert wurde.',
  },
  'lead-reactivation-call': {
    meaning: 'Einen bereits kontaktierten Lead nach längerer Kontaktpause wieder anrufen und das Interesse erneut prüfen. Die Dauer der Kontaktpause wird über die Regeln des Mandanten festgelegt.',
    selection: 'Kategorie lead-reactivation-call: Arbeitsvorgang lead-reactivation aus Regel R-07. LastContactAt und Phone müssen gefüllt sein; ein anderer offener Folgeschritt darf nicht vorliegen. R-07 verwendet ContactInactiveDays als Inaktivitätsgrenze. Ein Lead ohne dokumentierten Kontakt gehört nicht in diese Anrufkategorie, auch wenn R-07 einen Reaktivierungsvorgang erzeugt hat.',
  },
  'renewal-conversation': {
    meaning: 'Die Verlängerung eines noch laufenden Vertrags rechtzeitig besprechen. Dazu zählen reguläre und als kritisch eingestufte Vertragsverlängerungen.',
    selection: 'Kategorie renewal-conversation: Vertragsvorgang aus Regel R-06, zu einem aktiven, nicht gelöschten und noch nicht abgelaufenen Vertrag. R-06 erzeugt Vorgänge innerhalb von ContractRenewalHorizonDays vor Vertragsende; ContractCriticalDays bestimmt die kritische Einstufung. Ohne anderen offenen Folgeschritt kann der Vorgang bereits vor seinem Fälligkeitsdatum verteilt werden.',
  },
  'follow-up': {
    meaning: 'Einen vorhandenen Vorgang weiterbearbeiten, zum Beispiel ein Angebot nachfassen oder einen weiteren Anruf erledigen. Ein lediglich zurückgestellter Vorgang wechselt dadurch nicht automatisch in diese Kategorie.',
    selection: 'Kategorie follow-up: Vorgang mit einem Vorgänger (PreviousWorkItemId) oder vom Typ offer-follow-up, call-follow-up beziehungsweise call-long-runner. RequiresApproval muss false sein. Bei Vorgängen ohne Vorgänger darf kein anderer offener Folgeschritt vorliegen. Die Zuordnung zu Verlängerung, Reaktivierung und Kaltakquise wird zuerst geprüft; passende Vorgänge bleiben in diesen Kategorien. Eine Telefonnummer ist für die allgemeine Wiedervorlage keine eigene Voraussetzung.',
  },
}

export function TaskCategoryDescription({ typeKey }: { typeKey: string }) {
  const description = descriptions[typeKey]
  if (!description) return null
  return <div className="task-category-description">
    <p>{description.meaning}</p>
    <details><summary>Technische Zuordnung</summary><p>{description.selection}</p></details>
  </div>
}

export function TaskCategoryHelp({ types }: { types: TaskType[] }) {
  if (!types.length) return null
  return <section className="sales-panel task-category-help" aria-labelledby="task-category-help-title">
    <h2 id="task-category-help-title">Was bedeuten die Aufgabenkategorien?</h2>
    <p>Die Kategorien bündeln passende Arbeitsvorgänge aus den importierten CRM-Daten.
      Ein Profil wie „Senior“ ist eine Vorlage für die gewünschte Anzahl pro Kategorie und Tag.</p>
    <p>Die folgenden Zuordnungen beschreiben die ausgelieferten Standardregeln. Gespeicherte Änderungen sind unter
      „Aufgabenregeln“ sichtbar. Eigene Aufgabenregeln können zusätzlich
      passende Deals oder Leads einer gewählten Kategorie zuordnen. Dort bestimmen die gespeicherten Filter
      die Auswahl; die Standardbedingungen dieser Kategorie werden nicht zusätzlich angewendet.</p>
    <div className="task-category-help-grid">
      {types.map(type => <article key={type.key}>
        <h3>{type.name}</h3>
        <TaskCategoryDescription typeKey={type.key} />
      </article>)}
    </div>
    <h3>Wie werden daraus meine Aufgaben?</h3>
    <p>Erst ein persönliches Ziel oder ein aktives Zeitraumziel verwendet die Vorlage für die Verteilung.
      Ein Zeitraumziel hat für die darin erfassten Personen Vorrang vor den persönlichen Zielen.
      „10 / Tag“ bedeutet bis zu zehn neue Zuweisungen dieser Kategorie pro Person und Tag;
      bereits heute zugewiesene Aufgaben mit passender Branche werden angerechnet.
      Mit „0 / Tag“ werden über dieses Ziel keine weiteren Aufgaben dieser Kategorie verteilt.
      Bestehende Zuweisungen bleiben erhalten.</p>
    <p>Die Verteilung läuft alle 15 Minuten und berücksichtigt den Branchenfilter sowie die verfügbaren Vorgänge.
      Gibt es zu wenig passende Vorgänge, bleibt die tatsächliche Zahl unter dem Tagesziel.
      Die Zahl bei „Meine Aufgaben“ zählt dagegen den sichtbaren Bestand: offene Aufgaben auch aus früheren Tagen
      und heute in Zoho erledigte Aufgaben. Sie kann deshalb vom Tagesziel abweichen.</p>
    <details>
      <summary>Gemeinsame technische Auswahl- und Verteilungsregeln</summary>
      <p>Ausgewertet werden Arbeitsvorgänge mit Status open, scheduled oder snoozed.
        Bereits in Zoho erledigte Vorgänge und Ziele mit einer bestehenden offenen Zuweisung werden ausgeschlossen.
        AvailableFrom und SnoozedUntil dürfen nicht in der Zukunft liegen. Ohne Vorgänger muss die Fälligkeit erreicht
        sein; Vertragsverlängerungen sind davon ausgenommen. Bei Folgeschritten mit Vorgänger steuern insbesondere
        AvailableFrom und SnoozedUntil die Verfügbarkeit, nicht allein DueAt.</p>
      <p>Leads müssen aktiv, nicht gelöscht und in einem zulässigen offenen Status sein. Gesperrte,
        disqualifizierte oder mit „kein Interesse“, „nicht erreichbar“ beziehungsweise „nicht kontaktieren“
        markierte Leads werden ausgeschlossen. Auch die anderen unterstützten Zielobjekte werden auf ihre
        Verfügbarkeit geprüft. Nicht jeder Vorgang aus „Arbeit“ passt deshalb in eine dieser vier Kategorien.</p>
      <p>Die Auswahl erfolgt nach PriorityScore absteigend, danach DueAt aufsteigend.
        Pro Zielobjekt wird am selben Planungstag höchstens eine neue automatische Zuweisung vergeben;
        eine bestehende offene Zuweisung blockiert auch an Folgetagen weitere Zuweisungen zum selben Ziel.
        Der Planungstag richtet sich nach Europe/Berlin.</p>
      <p>Der Branchenfilter verwendet beim Lead dessen Branche, ersatzweise die Branche seines Kunden.
        Bei Verträgen und anderen zugeordneten Objekten zählt die Kundenbranche.
        „Alle“ schließt auch Vorgänge ohne Branche ein; ein konkreter Branchenfilter nicht.
        Die Verteilung weist vorhandene Vorgänge zu und erzeugt keine zusätzlichen Leads oder Verträge,
        nur um ein Tagesziel zu füllen.</p>
    </details>
  </section>
}
