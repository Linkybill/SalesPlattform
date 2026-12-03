# Integrationsarchitektur

## Abgleich 02.12.2026: Zeitraum-Neuverteilung im Sales-Backend

Rollenverwaltung, Obergrenzen und Zeitraumpriorität laufen im Sales-Backend. Der bestehende Fünf-Minuten-Verteilungsjob löst Rollen dynamisch auf und wendet einen Zeitraumstand pro Mitglied einmal an. API-Mutationen und Verteilung nutzen die bestehende tenantgebundene Planungssperre. SalesTaskPriorityState verhindert wiederholten Entzug bei unverändertem Zeitraumziel. Keine neue Integration oder Eskalationskomponente. Zuweisungshistorie mit vollständigen Herkunftssnapshots ist als Folgepunkt offen; siehe [Entscheidungen](05-offene-punkte-und-entscheidungen.md).

## Kontextabgleich 30.11.2026

App-eigene Jobs liegen im Sales-Backend; Shared liefert Scheduler, Worker und API, Daten liegen in der App-Datenbank. Jobinstanz/ConcurrencyGroup steuern CRM-Ausführung, nicht eine zusätzliche Importprotokollsperre. Verwaiste Protokolle werden anhand terminaler Jobzustände abgeschlossen; Unknown blockiert keinen neuen Lauf.

Status-/Zuständigkeitsabgleich und Aufgabenverteilung laufen fest alle fünf Minuten. Die Planungssperre schützt lokale Aufgabenmutationen. Crawl, Vollimport, Hookverarbeitung, Export und manueller Regelreset verwenden `crm-synchronization`. Kein neues Shared-Paket für diese Änderungen erforderlich.

## Bestandskunden-Zuständigkeitsabgleich

Migration `ReconcileCustomerOwnership` ergänzt `CustomerId`, `AssignmentOwnerId`,
`AssignmentIssue` an Zuweisungen und macht `MembershipId` nullable. Ein Vorgang
bleibt eindeutig; fehlendes Mapping erzeugt keinen Ersatzempfänger. Primäre
Mappings enthalten die beim Speichern gegen das aktive Tenant-Sales-Verzeichnis
verifizierte `MembershipId` und `role=primary`; weitere Mappings haben
`role=representative`. Rollenlose Alt-Mappings werden nicht automatisch aufgewertet.

`sales_ownership_reconciliation` hält pro Tenant Revision, bestätigte Revision
und letzten Prüfzeitpunkt. PostgreSQL-Trigger signalisieren Änderungen an
Kunden, Dealstatus/-bezug, Ziel-Kundenbezügen, CRM-Besitzerstatus und neuen
Zuweisungen atomar mit dem Import. Mappingänderungen signalisieren nach dem
Settings-Speichern. Keine Kopplung an interne Tabellen der Shared-Jobbibliothek.
Der registrierte minütliche Shared-Job überspringt aktuelle Zustände; offene
Revisionen und ein mindestens eine Stunde alter Prüfzeitpunkt lösen einen
Abgleich aus. Währenddessen eintreffende neuere Revisionen bleiben offen.
Settings-Ausfälle bestätigen keinen Auftrag; der nächste Lauf versucht erneut.

Abgleich nutzt den Planungslock und protokolliert alte/neue Mitgliedschaft,
CRM-Besitzer und Grund als `customer-ownership-assigned`-Vorgangsereignis.
Erledigte Zuweisungen, geschlossene Vorgänge und schon als erledigt importierte
CRM-Aufgaben bleiben unverändert. Die Erkennung erfolgt über den Kunden mit
mindestens einem nicht gelöschten `won`-Deal, auch bei weiteren offenen Deals.
Unstrukturierte Arbeitslistenvorgänge werden nicht nachträglich verteilt.
Ein neuer Verteilungslauf führt den Abgleich vor dem Commit aus.

## Mehrfaches CRM-Owner-Mapping

`crm.ownerMappings` bleibt eine Liste bestehender Einzelpaare. PUT nimmt optional
`crmOwnerIds` entgegen; das bisherige `crmOwnerId` bleibt kompatibel. Alle Besitzer
werden vor dem Schreiben geprüft. Speicherung ergänzt Paare, statt die erste
Zuordnung des Benutzers zu ersetzen. Schreib-/Löschvorgänge verwenden den
tenantgebundenen Planungslock. DELETE nimmt `crmOwnerId` als Queryparameter;
ohne diesen Parameter sind mehrdeutige Mehrfachlöschungen verboten.
`ResolveOwnerIdsAsync` liefert eine deduplizierte Menge aktiver Besitzer und
ersetzt den Einzelresolver in Arbeitslistenfilter und Vorgangsautorisierung.
Explizite Zuordnungen haben Vorrang; bei fehlenden Zuordnungen gilt nur ein
eindeutiger aktiver E-Mail-Treffer. Namensvorschläge erweitern keinen Zugriff.

## Fachmodellvertrag des Vertriebsassistenten

Chat und MCP nutzen `SalesChatDomain.Instructions` zusammen mit den jeweiligen
Workflows. Fachliche Begriffe, Datenherkunft, unterstützte Quellen, Profilkopien
und Vorrang der Zeitraumziele sind explizit beschrieben. Die Parameterbeschreibungen
der Regelwerkzeuge unterscheiden source und category; sales_rule_options liefert
zusätzlich sourceDetails/unsupported. Vorhandene Backendvalidierung bleibt maßgeblich.
Der Chat gibt nur bekannte Argument-/Versionsfehler der vier Regelaktionen
als `rule_validation` mit message/nextStep zurück. Andere Ausnahmen bleiben im
bestehenden Fehlerpfad. 4096 Ausgabetokens erlauben vollständige Funktionsargumente;
die maximale Werkzeugiterationenzahl bleibt sechs. Die gemeinsame Modellanleitung
fordert knappe deutsche Antworten, keine ungefragten technischen Formularlisten.

## Regelbezogene Zielmengen und wirksame Pläne

`TaskRuleGoals` löst historische Kategoriekeys auf Standardregelcodes auf.
Das vorhandene Feld `TaskType` in Profilpositionen und Ziel-JSON ist aus
Kompatibilitätsgründen weiterhin der API-/Speichername, enthält bei neuen
Zielen aber den stabilen Regelcode. In Aufgaben/Zuweisungen bleibt `TaskType`
die Kategorie; `RuleCode` bezeichnet dort separat die Herkunft. Keine weitere
Schemaänderung für Zielmengen erforderlich. `/api/task-goal-profiles/rules`
liefert tenantgebunden Codes, Titel und Beschreibungen ohne Filterdefinitionen.
Speichern validiert Regelreferenzen, Duplikate und Mengen serverseitig.

Der Verteilungslauf ermittelt zunächst persönliche und aktuell gültige
Zeitraumziele. Nur die gespeicherte Audience wird vom Zeitraum ersetzt.
Erst danach werden aktive Regeln mit verbleibender Tagesmenge materialisiert.
Ohne explizite Menge/Regelreferenz erzeugt MaterializeAsync keine Vorgänge.
Historische Tageszuweisungen werden über RuleCode bzw. den Bestandsfallback
gezählt, unabhängig von einem späteren Branchenwechsel. Bestehende Ziele
bleiben reserviert; mehrere passende Regeln werden nach Priorität behandelt.
Unzugewiesene höher priorisierte Regeln verdrängen keine zugewiesene Regel.
Explizite manuelle Einzelzuweisungen bleiben ein eigener bestätigter Weg.
Zeiträume sind einschließlich Start-/Enddatum in Europe/Berlin; Regeln selbst
enthalten keinen Kalender. Profilübernahme bleibt eine eigenständige Kopie.

## Regelherkunft persönlicher Aufgaben

`SalesTaskAssignment.RuleCode` speichert die bei automatischer oder manueller
Erstzuweisung verwendete Regel. Eigene Erzeugungsregeln liefern ihren
SourceRuleCode; Zuordnungsregeln liefern den tatsächlich zuerst passenden
Datenbankcode. Spätere Filteränderung, Kategorieänderung oder Übertragung an
eine andere Person berechnen diese Herkunft nicht neu. Regelumbenennungen
werden für die Anzeige über den gespeicherten Code aufgelöst.

Altzuweisungen ohne RuleCode fallen auf eine eigene USR-Quellregel zurück,
ansonsten auf den Default zur gespeicherten historischen Kategorie. Unbekannte
Kategorien erhalten einen separaten Legacy-Schlüssel. Der persönliche
Overview-Endpunkt berechnet alle Zähler aus genau der zurückgegebenen Liste
(offen plus heute in Zoho erledigt). Keine erneute Auswertung aktueller Filter
für die Navigationszuordnung. Die additive EF-Migration ergänzt nur die
nullable Spalte; Bestandsdaten werden nicht umgeschrieben.

## Agentenwerkzeuge für Aufgabenregeln

`SalesRuleTools` erweitert die bestehende partielle `SalesOperationsTools`:

- `sales_rule_options`: Quellen, Feld-/Operatorenkatalog, Kategorien und
  echte Pipelines/Stufen; Suche und Seiten zu maximal 50 Einträgen.
- `sales_list_rules`: Suche nach gespeicherten Regeln, maximal 20 je Seite.
- `sales_get_rule`: vollständige Definition und aktuelle Version.
- `sales_preview_rule`: ungespeicherte Definition prüfen, maximal fünf
  Beispieltreffer mit Gründen. Keine Vorschau-Tokens im Modelloutput.
- `sales_prepare_rule`: vollständige neue/geänderte Regel nach Validierung
  und Vorschau als Speichervorschlag vorbereiten.
- `sales_prepare_rule_activation` und `sales_prepare_rule_deactivation`:
  getrennte, konkret versionierte Aktivierungs-/Deaktivierungsvorschläge.

Alle Werkzeuge verwenden `TaskRuleService` und die bestehenden Adminprüfungen.
Katalogzugriffe aus Tools verwenden ausdrücklich `initializeDefaults: false`;
auch ein leerer Mandant wird durch Lesewerkzeuge nicht verändert. Neue Regeln
benötigen eine ausdrückliche Bestätigung über die bestehende Karte bzw.
`sales_apply_change`. Das Modell bekommt weder Approval-Token noch Apply-Tool.
MCP-Clients erhalten den Vorschlag mit Token und müssen vor Apply zustimmen lassen.

`RuleChange` liegt im bestehenden zeitbegrenzten, geschützten Änderungsnachweis
und ist an Benutzer/Mandant gebunden. Neuanlagen tragen schon im Vorschlag
eine feste serverseitige ID; Replay wird unter dem Planungsschloss abgewiesen.
Änderungen verwenden Versionsprüfung und deaktivieren. Aktivierung enthält
zusätzlich den bestehenden Vorschau-Nachweis für die gespeicherte Definition.
Zwischenzeitliche Bearbeitung, andere Benutzer, Ablauf oder veränderte
Berechtigung verhindern die Übernahme. Bestätigungstexte zeigen Name,
Beschreibung, Quelle, Kategorie, Priorität, sämtliche Bedingungen und Wirkung.

Der MCP-Prompt `sales_task_rules` und die Agent-Instructions erläutern
Quellobjekte, UND/ODER, fehlende Kontaktwerte, Nachschlagen realer IDs und
getrennte Bestätigung. Toolaufrufe erhalten passende SignalR-Fortschrittstexte.
Keine zusätzlichen Modellanbieter, Vault-Schlüssel oder CRM-Schreibwege.

## Konfigurierbare Aufgabenregeln

Die Quelle `work-item` ergänzt die Erzeugungsregeln um die Zuordnung vorhandener
Arbeitsvorgänge. `TaskRuleDefaults` liefert vier aktive Defaults mit stabilen
mandantenbezogenen IDs, Codes `DEFAULT-*`, Name, Description und Configuration.
Initialisierung läuft unter dem bestehenden Planungsschloss beim Katalogzugriff
und vor der Verteilung. Nur fehlende Codes werden eingefügt; bestehende Werte
werden niemals durch Seeding zurückgesetzt. Es ist keine EF-Migration nötig.

Der Kategorie-Switch in `SalesTaskPlanningService` wurde durch gespeicherte
Prädikate ersetzt. Prioritäten 100/90/80/70 erhalten die bisherige Reihenfolge
Verlängerung/Reaktivierung/Kaltakquise/Wiedervorlage. Filter umfassen Zieltyp,
Vorgangstyp, Quellregel, Lead-Kontakt, Telefon, Vorgänger, anderen offenen
Folgeschritt und Freigabebedarf. Verfügbarkeit, reservierte Ziele, erledigte
CRM-Aufgaben, Fälligkeit und Branchenprüfung bleiben gemeinsame Bedingungen.
Die Vorschau nutzt dieselbe Kandidatenaufbereitung; Regelüberlappungen und
Quoten können die tatsächliche Zuweisung weiter begrenzen. Zuordnungsregeln
erzeugen keine WorkItems. Bereits zugewiesene Kategorien bleiben gespeichert.
Ein Wechsel zwischen Zuordnung und Erzeugung erfordert eine neue Regel.

`/api/task-rules` liest Katalog/Regeln und speichert Entwürfe; `/{id}/preview`,
`/{id}/activate` und `/{id}/deactivate` sind getrennte Aktionen. Gespeichert
wird in der vorhandenen `SalesRuleDefinition`, AutomationMode `task-rule-v1`,
mit `USR-`-Code und versioniertem JSON-Vertrag. Versionen plus derselbe
mandantenbezogene PostgreSQL-Advisory-Lock wie die Aufgabenverteilung verhindern
verlorene Änderungen und parallele Erzeugung. Kein zusätzlicher Schemawechsel.

Der feste Feld-/Operatorenkatalog wird als parametrisierte LINQ-Abfrage in
PostgreSQL ausgeführt, nie als frei eingegebenes SQL. Quellen sind Deals oder
Leads. Bei Deals werden Pipeline/Stufe am Deal und Branche/Kontakt am Kunden
geprüft; Aufgaben bleiben dem Deal zugeordnet. Leads haben eigene Kontakt-
und Telefonfelder sowie Kundenbranche als Fallback. Fehlende Werte erfüllen
keinen Ungleichheits- oder Altersfilter. Inaktive, gelöschte, terminale und
gesperrte Ziele werden unabhängig von ODER-Bedingungen ausgeschlossen.
Referenzierte Pipelines/Stufen müssen zum aktuellen Mandanten gehören.

Vorschau zählt Treffer und mögliche neue Vorgänge und zeigt maximal 20
Beispiele mit passenden Gruppennummern. ASP.NET Data Protection schützt den
Aktivierungsnachweis (zehn Minuten, Benutzer/Mandant/ID/Version/Hash).
Neustart oder eine andere Replik ohne gemeinsamen Data-Protection-Schlüssel
kann eine neue Vorschau erforderlich machen; ein ungültiger Nachweis aktiviert
keine Regel. Die bestehenden Deployment-Vorgaben für Data Protection gelten.

`sales-task-distribution` materialisiert aktive Regeln vor der Tagesverteilung.
Pro Regel/Lauf maximal 500 neue Vorgänge; weitere Treffer folgen später.
Überlappungen eigener Regeln: höhere Priorität, dann Regel-ID; selbst noch
nicht erzeugte Treffer einer höher priorisierten Regel bleiben für sie reserviert.
Stabile IDs und vorhandene Vorgänge verhindern erneute Erzeugung für dasselbe
Regel/Ziel-Paar, auch nach Abschluss. Das gilt auch nach Regelbearbeitung;
eine neue Kampagne benötigt eine neue Regel. Quellregel, Version, Filter und
Trefferdaten werden beim Erzeugen im WorkItemEvent protokolliert.

Nicht mehr passende, unzugewiesene Vorgänge werden aufgelöst. Bestehende
Zuweisungen bleiben bei Regeländerung/Deaktivierung erhalten; ungültig gewordene
oder gelöschte Ziele werden auch bei zugewiesenen Vorgängen aufgelöst.
Eigene Kategorien werden durch `custom-task:<category>` abgebildet und nutzen
die vorhandenen Branchen-/Tagesquoten und den Zuweisungsschutz pro Ziel.
Standardregeln laufen weiter. Der nächste bestehende CRM-Abgleich spiegelt
neue aktive Vorgänge gemäß seiner konfigurierten Schreibwege nach Zoho;
die Regelauswertung selbst macht keine CRM-Aufrufe.

## Vertriebsassistent und MCP

Sales hostet einen zustandslosen MCP-Endpunkt unter `/api/strategy/mcp`.
Externe Clients verbinden sich über die mandantenbezogene Sales-URL mit
einem gültigen Sales-Bearer-Zugang. Die Prüfung verwendet den aktiven
Mandanten und die Sales-Rollen. Die drei Analysewerkzeuge heißen
`sales_call_priorities`, `sales_renewal_risks` und `sales_explain_priority`.
Sie verwenden die sichtbare Arbeitsliste und eigene Zuweisungen. Die
Vertragsdaten werden ausschließlich für bereits sichtbare Vorgänge ergänzt.
Die Liste liefert die Auswertungszeit, Gründe und verfügbare CRM-Links.
Verlängerungsrisiken sind regelbasierte Hinweise.

Der Microsoft Agent Framework-Agent in Sales bindet dieselben Werkzeuge
direkt im App-Prozess ein. Das Modell wird über `IChatClient` angebunden.
Der Startadapter unterstützt die offizielle OpenAI-API sowie einen
OpenAI-kompatiblen Chat-Completions-Endpunkt mit Tool-Aufrufen. Dessen
vertrauenswürdige HTTPS-Adresse wird serverseitig als
`SalesAi__CompatibleEndpoint` gesetzt. Ein Adapter für einen anderen
nativen Anbieter kann später `ISalesChatModelFactory` implementieren.

Für den Anbieter **Ollama (lokal)** verbindet sich ausschließlich das
Sales-Backend mit dem internen Dienst `sales-ollama`. Auf `ax42-1` leitet
das Gateway freigegebene Chat-Completions über den UNIX-Socket des Hosts
an den Loopback-Dienst weiter. Der ClusterIP-Dienst verlangt einen
Sales-spezifischen Bearer-Schlüssel. Der Schlüssel liegt als Betreiber-Secret
im Plattform-Scope `platformApp` und im Gateway-Secret in Kubernetes.
Eine NetworkPolicy ergänzt die Zugriffskontrolle. Die Ressourcen stehen
unter `deploy/ollama/`. Der Betreiber kann `SalesAi__OllamaEndpoint`
und `SalesAi__OllamaModel` setzen. Der Standard ist
`qwen3.6:35b-a3b-q4_K_M`. Im Tenant-Portal wählt der Mandant außerdem
zwischen `gemma4:26b` und `gpt-oss:20b`. Aufmaß hat auf `ax42-2`
einen separaten Ollama-Dienst.

Unter **Mandanteneinstellungen → Vertriebsassistent** werden Aktivierung,
Anbieter und Modell-ID gesetzt. Betreiber hinterlegen die getrennten
Anbieterschlüssel in der geschützten Backend-Konfiguration als
`SalesAi__OpenAiKey` und `SalesAi__CompatibleKey`. Abrechnung und
Schlüsselpflicht gelten für diese externen Anbieter. Die lokale Ollama-
Variante sendet Modellanfragen an die konfigurierte interne Infrastruktur.
Im Mandantenportal erscheint unter **SalesPlattform → AppSettings →
Vertriebsassistent** das standardmäßig ausgeschaltete Häkchen
**KI-Feature aktivieren**. Der Sales-Chat und der MCP-Endpunkt sind nur
für aktivierte Mandanten verfügbar. OpenAI kann den Betreiberschlüssel
`sales.ai.openaikey` aus dem Plattform-Vault lesen. Gesendete Fragen,
der begrenzte Gesprächsverlauf und Tool-Ergebnisse erreichen den
gewählten Anbieter.

Einfache Fragen nach dem nächsten Anruf beantwortet der Chat direkt aus der
sichtbaren Anrufpriorisierung. Bei modellgestützten Analysen erhält das Modell
pro Tool-Aufruf standardmäßig drei und höchstens fünf Anruf- oder
Verlängerungssignale.

Der Browser verwendet SignalR unter `/api/strategy/hub`. Der App-Router
unterstützt den Zugriff per Long Polling. Einzelne Polls laufen höchstens
15 Sekunden, während der Hub eine Ollama-Antwort bis zu drei Minuten
verarbeitet. Modellstatus, tatsächlich aufgerufene Sales-Werkzeuge und
öffentliche Antwortfragmente gehen nur an den anfragenden Client.
Der Chat blendet interne Reasoning-Inhalte aus. Bei Abbruch beendet
der Browser die Verbindung und das Backend bricht die Modellanfrage ab.
Der bisherige HTTP-Endpunkt bleibt für bestehende API-Aufrufer erhalten.

Die MCP-Prompts `sales_tasks`, `sales_assignment` und `sales_daily_plan`
beschreiben dieselben Fachabläufe wie die Chat-Skills. Der Chat kann eigene
Aufgaben abfragen. Mandantenadministratoren können zusätzlich Teams und
aktive Benutzer suchen, fremde und unzugewiesene Aufgaben abfragen,
Aufgaben zuweisen und ein Tagesprofil für heute vorbereiten. Die
Namenssuche `sales_find_users` verwendet die registrierten Vor- und
Nachnamen im Identitätsverzeichnis. `sales_list_user_tasks` löst eine
Person per Name oder Mitgliedschafts-ID auf und listet ihre Aufgaben.
Bei mehreren Treffern liefert es die Personen zur Auswahl.
`sales_list_tasks` mit `onlyUnassigned` liefert verteilbare Aufgaben ohne
Zuweisung. IDs bleiben für die Kombination der Werkzeuge intern.
Die Zuweisung ändert die Sales-Zuständigkeit. CRM bleibt für Bearbeitung
und Erledigungsstatus führend. Das Tagesprofil gilt für alle bei der
Erfassung berechtigten Sales-Benutzer und nutzt die vorhandene
Zeitraumplanung samt Branchenfiltern und Stückzahlen.

Der Sales-Chat liefert Änderungsvorschläge für eine ausdrückliche
Bestätigung durch den Benutzer. Der Agent erhält das Bestätigungs-Token
und das Ausführungswerkzeug nicht. Externe MCP-Clients verwenden dafür
`sales_apply_change` nach Zustimmung zu genau diesem Vorschlag.
Vorschläge sind zehn Minuten gültig und an Benutzer und Mandant gebunden.
Bei der Bestätigung werden die Berechtigung und der fachliche Zustand
erneut geprüft. Der lokale Test `tests/SalesStrategy/SalesStrategy.Checks.csproj`
verwendet ein synthetisches Modell und einen echten MCP-Client.

## App-eigene Jobsteuerung (26.11.2026)

`crm-webhook-processing` verarbeitet wartende Hook-Ereignisse.
`crm-subscription-maintenance` registriert und erneuert die Hooks.
Der Vollimport verwendet eine eigene Jobgruppe, sodass er die
Hook-Verarbeitung nicht durch seine Laufzeit blockiert. Die Definitionen
stehen in `backend/Program.cs`. `AddApplicationJobs<SalesPlattformDbContext>`
stellt den Scheduler und Worker im App-Backend bereit. Die gemeinsame
Jobs-Oberfläche nutzt `/api/app-jobs`. Ein manueller Hook-Neuaufbau wird
bei Sales angefordert. Technische Platzierungsübergaben laufen über das
Installationsprotokoll. Historische Aussagen zum kombinierten Hook-Job
beschreiben den Stand vor der Trennung.

## Hook-Importprüfung 26.11.2026

Abgleich mit Zoho V8: https://www.zoho.com/crm/developer/docs/api/v8/notifications/enable.html
und https://www.zoho.com/crm/developer/docs/api/v8/get-users.html.
Benutzer-Hooks registrieren `users.all`; eingehende `users`-Callbacks werden
zur kanonischen Users-Subscription zugeordnet. Benutzer-Einzelimporte verwenden
`/users/{id}` und die Antwortliste `users`;
normale Module weiterhin ihre API-Namen und `data`. Fehlerbereinigung verwirft
ungespeicherte CRM-Entitäten, behält aber die geladenen Hook-Ereignisse im
ChangeTracker, damit spätere Ereignisse ihren Status zuverlässig speichern.
Für Antonios Mandanten wird die kombinierte Hook-Wartung/Verarbeitung auf alle
fünf Minuten (weiterhin maximal 100 Ereignisse pro Lauf, höchstens fünf Versuche).
Bestehende gültige Channels bleiben erhalten; Erneuerung weiterhin 36 Stunden
vor Ablauf. Der freigegebene Manifest-Default bleibt wegen des gebundenen
Releasevertrags unverändert. Generierte Subform-/MxN-Hooks bleiben Signale;
ihre Parent-Daten kommen über den regulären Crawl, kein erfundenes Parent-Mapping.
Nach nicht bestätigtem DELETE darf ein Channel nur ersetzt werden, wenn ein
erfolgreicher GET seine Abwesenheit bestätigt; fehlerhafte oder mehrdeutige
Antworten bleiben blockierend. Bereits bei Zoho entfernte abgelaufene Channels
verhindern so keine erneute Registrierung mehr.
453 synthetische Checks bestanden, einschließlich echtem Adapter-HTTP-Pfad mit
Fake-Transport und Persistenz nach einem vorangehenden Ereignisfehler.

Der Aufgabenabgleich vergleicht die in jsonb gespeicherte ausgehende Projektion
als typisierten Feldwertsatz, nicht mehr als JSON-Text. PostgreSQL verändert
Formatierung und Schlüsselreihenfolge; der Textvergleich verursachte in jedem
Hooklauf unnötige PUTs für unveränderte Aufgaben und konnte damit weitere Hooks
erzeugen. 45 Task-Payload-/Projektionsprüfungen decken Gleichheit nach Umordnung,
Änderungen in allen sechs Feldern und ungültige Altwerte ab.
Quelle: https://www.postgresql.org/docs/17/datatype-json.html.

Die CRM-Fälligkeit wird nur beim Anlegen eines Tasks gesetzt. Spätere
Fälligkeiten und Wiedervorlagen sind lokale Sales-Daten. Ein gespeichertes
`DueDate` aus älteren Projektionen wird beim Abgleich ignoriert.
Beim Zurückstellen behält der Sales-Vorgang seine ID und damit Zuweisung
und vorhandenen CRM-Link. Die Verschiebung erzeugt kein neues CRM-Task.

## Architekturentscheidung

Das fachliche Domainmodell der SalesPlattform ist unabhängig vom jeweiligen
CRM-Anbieter. Alle persistenten Vertriebsdaten werden in der eigenen
tenant-isolierten Datenbank als kanonisches Modell gespeichert. Ein CRM-Adapter
liest die Daten aus dem jeweiligen Quellsystem, normalisiert sie und befüllt
das Domainmodell.

Zoho CRM ist der erste Adapter. Weitere Anbieter wie Pipedrive werden später
über eigene Adapter angeschlossen, ohne das Domainmodell oder die Regelengine
auf einen Anbieter zuzuschneiden.

```text
Zoho CRM ───────┐
Pipedrive ──────┼─> Anbieter-Adapter ─> Normalisierung/Mapping
weiteres CRM ───┘                              │
                                              v
                                  kanonisches Domainmodell
                                              │
                              gemeinsame Fachschicht
                         Regeln, CRM-Tasks, KPIs, Ansichten
```

Die Reports werden im Frontend als unabhängige Komponenten in einem direkt
bearbeitbaren Seitenbaum komponiert. Das Dashboard lädt eine tenantisolierte
Report-Projektion und rendert den gespeicherten Baum mit Grid, Tabs, Akkordeon,
Überschriften, Texten und Reports. Der Baum wird intern als JSON über die
Sales-API gespeichert, aber nicht als rohe Mandantenportal-Einstellung
angeboten. Er ist keine CRM-Integration und wird nicht in
`IdentityPlatform.Shared` als CRM-Fachlichkeit modelliert. `Shared` liefert
dafür nur die generische Tenant-, Settings- und Autorisierungsinfrastruktur.

## Schichten

```text
Web/API
  -> Application: Sync-Aufträge, Mapping, Upsert, Regeln
  -> Domain: Kunde, Lead, Deal, Pipeline, Aktivität, Termin, Ziel
  -> Ports: CRM lesen, Metadaten lesen, optional CRM schreiben
  -> Adapter: Zoho, später Pipedrive, ...
  -> Infrastruktur: PostgreSQL, Rohdaten, Sync-Status
```

### Domain

Das Domainmodell verwendet keine Zoho- oder Pipedrive-spezifischen Klassen und
Feldnamen. Fachliche Objekte sind beispielsweise:

- `Customer` / Kunde bzw. Organisation,
- `Lead`,
- `Deal` / Verkaufschance,
- `Product` / Produktkategorie,
- `Pipeline` und `PipelineStage`,
- `Activity` / Anruf, Mail oder Aufgabe,
- `Appointment` / Termin,
- `Owner` / Mitarbeiter,
- `DealStageHistory`, Ziele, Snapshots und Wiedervorlagen.

Die Regelengine und KPI-Berechnung arbeiten ausschließlich auf diesen
kanonischen Objekten. Sie dürfen keine Zoho-JSON-Strukturen kennen.

### Adapter

Jeder Anbieter erhält eine eigene Implementierung, zum Beispiel:

```text
Integrations/
├── Abstractions/
│   ├── ICrmAdapter.cs
│   ├── ICrmMetadataProvider.cs
│   ├── ICrmReader.cs
│   └── ICrmWriter.cs
├── Zoho/
│   ├── ZohoCrmAdapter.cs
│   ├── ZohoTokenService.cs
│   ├── ZohoMetadataProvider.cs
│   └── ZohoRecordReader.cs
└── Pipedrive/             # später
    └── PipedriveAdapter.cs
```

Lesen und Schreiben werden getrennt modelliert. Die CRM-Stammdaten bleiben
read-only führend in Zoho; der Zoho-Adapter bietet zusätzlich ausschließlich
die explizite Anlage der spiegelnden CRM-Tasks für lokale Arbeitsvorgänge an.
Weitere Schreibfähigkeiten dürfen nur als eigene, freigegebene Capability
hinzukommen.

### Normalisierung und Mapping

Der Adapter übersetzt Anbieter-Datensätze in interne DTOs. Eine separate
Mapping-Schicht wandelt diese DTOs in Domainobjekte um. Dadurch bleiben
Anbieterbesonderheiten außerhalb des Domainmodells.

Beispiel:

```text
Zoho Deals.Stage          -> Deal.StageId
Zoho Deals.Amount         -> Deal.Amount
Zoho Deals.Account_Name   -> Deal.CustomerId
Pipedrive deals.status    -> Deal.StageId
Pipedrive org_id          -> Deal.CustomerId
```

Die tatsächlichen Feldnamen werden je CRM-Organisation aus Metadaten und
Konfiguration ermittelt; sie werden nicht blind aus Bezeichnungen wie
`produkt` oder `vertragsende` abgeleitet.

## Persistenz

Die Datenbank wird in drei Bereiche gegliedert:

### Kanonische Fachdaten

```text
customers
leads
deals
products
pipelines
pipeline_stages
activities
appointments
owners
deal_stage_history
```

Diese Tabellen sind die einzige Datenquelle für Regelengine, KPIs und
Frontend. Jede Entität bleibt tenant-isoliert.

### Integrationsdaten

```text
integration_connections
zoho_schema_cache
integration_entity_links
integration_sync_runs
integration_sync_cursors
integration_raw_records
integration_errors
integration_api_usage_events
```

- `integration_connections`: Anbieter und Metadaten der Mandantenverbindung,
  keine Secretwerte oder verschlüsselten Tokens; die liegen in Vault.
- `zoho_schema_cache`: tenantisolierter Snapshot der für den verbundenen
  Zoho-Account verfügbaren Module, Felddefinitionen, Layouts,
  Pipeline-/Stufendefinitionen und Related-List-Metadaten. Dieser Snapshot wird
  ausschließlich durch den zeitlich konfigurierbaren und manuell startbaren
  Job `zoho-schema-cache`
  aktualisiert. Full- und Incremental-Sync sowie die Metadaten-API lesen nur
  den lokalen Snapshot und rufen Zoho-Settings nicht selbst auf. Ein
  fehlgeschlagener Refresh ersetzt den bisherigen Snapshot nicht.
- `integration_entity_links`: Zuordnung `(Provider, Connection, EntityType,
  ExternalId)` zu einer kanonischen Entität; dadurch können Zoho- und
  Pipedrive-IDs koexistieren. `SourceDeletedAt` hält ein Quell-Delete
  historisch fest. Eine optionale `WorkItemId` verknüpft eine von der
  SalesPlattform erzeugte CRM-Task mit genau einer lokalen
  Arbeitsvorgangsinstanz.
- `integration_sync_cursors`: letzter erfolgreicher Änderungsstand je Anbieter,
  Mandant und Entitätstyp.
- `integration_raw_records`: optionales `jsonb`-Original für Debugging,
  Reprocessing und Nachvollziehbarkeit.
- `integration_sync_runs` und `integration_errors`: Status, Zähler, Laufzeit
  und Fehler eines Imports.
- `integration_api_usage_events`: append-only Verbrauchsereignisse für jeden
  tatsächlichen ausgehenden CRM-HTTP-Versuch. Gespeichert werden Mandant,
  Verbindung, optionaler Joblauf (`RunId`), Herkunft (`Origin` = Job,
  Benutzeroberfläche oder System), auslösender Benutzer (`RequestedBy`),
  optionale Korrelation, normalisierter Endpoint, Kategorie, Status,
  Fehler-/Retry-Information, Dauer, betroffene Datensätze und die
  providerabhängige Kostenschätzung und Einheit. Externe Record-IDs werden nicht als
  Endpoint gespeichert. Ein UI-Aufruf hat bewusst keine `RunId`, wird aber über
  Herkunft, Benutzer und HTTP-Korrelation nachvollziehbar.

Die Verbrauchsschicht ist provider-neutral: Adapter melden ihre Versuche über
`ICrmApiUsageRecorder`; ein optionales `ICrmApiUsageCostModel` bewertet die
jeweiligen Einheiten des Providers. Der Zoho-Adapter liest zusätzlich den
Response-Header `X-API-CREDITS-REMAINING`, sofern Zoho ihn liefert. Die
mandantenbezogene 24-Stunden-Auswertung ist über `/api/integrations/usage`
verfügbar und wird auf der Importseite angezeigt. Die Zoho-Organisationszahl
im Anbieter-Dashboard bleibt für die Gesamtzahl maßgeblich, weil sie auch
andere Apps, Funktionen und manuelle Integrationen enthalten kann.

Ein HTTP-Middleware-Flush speichert auch Messungen aus normalen API-Requests;
die Full-, Incremental- und Schema-Cache-Jobs setzen zusätzlich ihre
Run-ID. Ein neuer Adapter muss daher nur seine echten HTTP-Versuche melden und
kann bei Bedarf ein eigenes Kostenmodell registrieren.

### Tagesverbrauch

`GET /api/integrations/usage/daily?days=30` liefert maximal 90 UTC-Kalendertage
inklusive heute. Tenant-Admin-Prüfung und tenantisolierte Read-only-DB-Factory
bleiben obligatorisch. Die Abfrage gruppiert bereits in PostgreSQL nach UTC-
Datum (`DateOnly`), Anbieter, Verbindung und Verbrauchseinheit; Einzelaufrufe
und Benutzerangaben werden dafür nicht geladen. Unterschiedliche Einheiten
werden nicht zusammenaddiert. Lücken im Kalender werden mit 0 aufgezeichneten
Requests/Einheiten gefüllt; daraus folgt keine garantierte Messvollständigkeit.
Der heutige Tag ist als unvollständig markiert.

Die Seite API-Verbrauch bietet dafür einen eigenständigen 7/30/90-Tage-Filter,
Auswahl der Datenreihe und der Kennzahl (geschätzte Einheiten, Requests, Fehler).
Balkenklicks zeigen Tageswerte; eine aufklappbare Tabelle enthält dieselben
Kalenderwerte. Der bisherige rollierende Stundenfilter gilt weiterhin für die
anderen Übersichten. Keine zusätzliche CRM-Abfrage, Migration oder Paketversion.
SQL-Übersetzung wird mit dem tatsächlich installierten Npgsql-Provider getestet;
die UTC-Datumsumwandlung folgt dessen
[Date-/Time-Übersetzungen](https://www.npgsql.org/efcore/mapping/translations.html).

### Fachliche Ableitungen

```text
rule_items / wiedervorlagen
daily_snapshots
targets
configuration
duplicate_candidates
merge_decisions
audit_log
```

Diese Tabellen werden aus dem kanonischen Modell berechnet und nicht direkt
aus Zoho- oder Pipedrive-JSON befüllt.

## Synchronisationsablauf

```text
1. Connection und Provider auswählen
2. Adapter authentifiziert sich
3. gecachtes Anbieter-Schema und Mapping laden; der Cache enthält auch
   Layouts, Pipelines/Stufen und Related Lists
4. Datensätze paginiert lesen
5. Rohdatensatz optional speichern
6. Anbieter-Datensatz normalisieren
7. External-Link auflösen oder anlegen
8. kanonische Entität idempotent upserten
9. Stage-Historie und Änderungen speichern
10. Sync-Cursor und Ergebnis protokollieren
11. Regeln/KPIs für betroffene Daten neu berechnen
12. aktive lokale Arbeitsvorgänge als CRM-Tasks spiegeln und ihre Remote-IDs
    verknüpfen
```

Das Zoho-Schema wird nicht implizit beim Hochfahren oder bei einem CRM-Sync
geladen. Nach einer neuen Zoho-Verbindung oder einer Änderung des Zoho-Schemas
startet ein berechtigter Benutzer den Job `Zoho-Schema cachen` bei Bedarf
manuell; regulär aktualisiert ihn der konfigurierbare Zeitplan.
Ohne vorhandenen Snapshot wird ein Full- oder Incremental-Sync mit einer
verständlichen Fehlermeldung beendet, damit kein Sync ungeplant die Zoho-
Metadaten-API und deren Tageskontingent verbraucht.

### Remote-IDs und Löschabgleich

Der Remote-Key bleibt über den gesamten Lebenszyklus erhalten. Normale
Upserts suchen zuerst den bestehenden Integrationslink und aktualisieren dann
die vorhandene kanonische Entität; ein Full-Crawl ist kein physischer
Neuaufbau. Zoho liefert inkrementelle Löschungen über den jeweiligen
`/<module>/deleted`-Endpunkt. Zusätzlich prüft ein erfolgreicher Full-Crawl
fehlende aktive IDs, damit auch bereits aus dem Delete-Fenster entfernte
Datensätze erkannt werden.

Lokale CRM-Stammdaten werden bei einem Quell-Delete historisch behalten, aber
inaktiv markiert. Offene Arbeitsvorgänge, die auf einen gelöschten Lead,
Kunden, Deal oder Termin zeigen, werden mit dem Grund
`target-deleted-in-crm` geschlossen und nicht automatisch ohne Ziel ersetzt.
Bei Leads schließt der Import alle dazugehörigen aktiven Sales-Aufgaben
direkt beim Quellabgleich, auch ohne Regelcode und bei geplanter oder
aufgeschobener Bearbeitung. Vorhandene Zuweisungsdaten bleiben als Historie
gespeichert. Die CRM-Spiegelung überspringt zusätzlich Aufgaben zu inaktiven
oder gelöschten Leads.
Eine gelöschte CRM-Task ist ein anderer Fall: Der verknüpfte lokale
Arbeitsvorgang wird geschlossen und als neue Instanz derselben
`WorkItemChainId` angelegt. Die neue Instanz wird über den Zoho-Adapter wieder
als CRM-Task angelegt und erhält deren neue Remote-ID. Alte Links bleiben mit
`SourceDeletedAt` für die Historie erhalten.

### Hintergrundjobs und Fortschritt

Die Regelbewertung nach dem CRM-Sync ist eine eigene Fortschrittsphase und wird
nicht erst beim Abschluss des Jobs sichtbar. Sie meldet Start, geprüfte
Regelziele, verbleibende Menge und das Persistieren der Regelergebnisse als
Live-Fortschritt und Job-Logs. Danach werden CRM-Task-Abgleich, Kennzahlen-
Snapshot und Benachrichtigungen ebenfalls als laufende Nachverarbeitung mit
eigenen Fortschrittsstufen gemeldet.

Ein Sync läuft nie innerhalb einer lang laufenden Browseranfrage. Die
SalesPlattform registriert `CrmFullImportJob` und `CrmIncrementalCrawlJob` über
das Shared-NuGet. Die Identity Platform verwaltet Definitionen, tenantbezogene
Cron-Konfiguration, dauerhafte RabbitMQ-Zustellung, jeden Run und seine Events.
Der Shared-Worker setzt beim Verarbeiten den Tenant-Kontext und ruft die
registrierte Implementierung aus dem DI-Scope auf.
Der Worker meldet während der Ausführung regelmäßig einen Heartbeat. Die
Platform bereinigt `queued`- oder `running`-Läufe ohne Heartbeat-Lease nach
90 Sekunden beim Auflisten, beim Start eines neuen Laufs und im Scheduler.
Damit kann ein abgestürzter Worker keinen neuen CRM-Sync dauerhaft blockieren;
fachliche Sync-Historie und Datensatzfehler bleiben weiterhin in der
tenantisolierten Sales-Datenbank.

Beide Eingangswege delegieren an `CrmSynchronizationService` bzw. an die
gemeinsame `ICrmBusinessChangeProcessor`-Fachschicht. Der Service
liest `crm.integration` aus der app-eigenen Tenant-Datenbank und wählt über
`CrmSynchronizationAdapterRegistry` genau einen `ICrmSynchronizationAdapter`.
Aktuell implementiert `ZohoSyncService` diese High-Level-Grenze. Paging,
Zoho-Module, Related-Lists, Mapping und OAuth liegen hinter dem Adapter; die
Jobs selbst enthalten keine Providerlogik. Der Adapter schreibt ausschließlich
über `ISalesCrmRepository` in das kanonische Modell. Danach wird unabhängig vom
Eingangsweg die Fachschicht aufgerufen. Sie führt die tenantbezogene Ableitung
der Anrufmarker, die gezielte oder vollständige Regelbewertung, die CRM-
Task-Spiegelung, Kennzahlen-Snapshots und den unmittelbaren Mailversand in
derselben Reihenfolge aus.

Webhooks verwenden zusätzlich die providerneutrale
`ICrmHookUpdateService`-Grenze. Der Platform-Job `CrmHookUpdateJob` dispatcht
an alle registrierten Anbieter-Services. Zoho kapselt darin ausschließlich
Registrierung, Erneuerung, Verifikation und das Lesen der gemeldeten Zoho-
Datensätze. Der Zoho-Payload wird über `ZohoCrmRecordMapper` in das kanonische
Modell übersetzt; danach konsumiert der Hook exakt dieselbe
`ICrmBusinessChangeProcessor`-Schicht wie Full- und Incremental-Crawl. Ein
späterer Pipedrive-Adapter liefert einen eigenen Mapper und eine eigene
Hook-Implementierung, muss aber keine Regel- oder UI-Logik kopieren. Ein
weiterer Anbieter registriert lediglich seinen eigenen
`ICrmHookUpdateService`; der gemeinsame Platform-Job übernimmt ihn automatisch.
Outbound-CRM-Tasks werden über `CrmAdapterRegistry` ebenfalls anhand des
Provider-Schlüssels aufgelöst; dadurch bleibt die Remote-ID-/Update-Logik
providerneutral.

Fachlicher Detailfortschritt wird weiterhin laufbezogen in
`integration_sync_runs`, `integration_sync_run_items` und
`integration_sync_errors` gespeichert. Modulstände und Fehler werden als
providerneutrale Jobdetails an die Platform gemeldet. Die gemeinsame React-
Library zeigt `/jobs` im App-Header, konfiguriert Zeitpläne und beobachtet Läufe
über den zentralen SignalR-Hub. Beim Öffnen eines Laufs erscheinen die
Ereignisse live; strukturierte Details können als JSON aufgeklappt werden.
Ein Lauf kann aus derselben Detailansicht abgebrochen werden. Die Abbruchkette
läuft von Platform API und Outbox über den Shared-Worker bis zum
`CancellationToken` des CRM-Adapters. Die früheren Zoho-spezifischen Queue-,
Worker- und SignalR-Komponenten existieren nicht mehr.

Jeder CRM-Lauf meldet zuerst seinen vollständigen Modulplan und danach den
aktuellen Modulstatus. Die Fortschrittswerte unterscheiden gelesene,
geschriebene und fehlgeschlagene Records; aus diesen Werten wird die
Restmenge je Modul berechnet. Der Abschluss übergibt die geschriebenen Records
zusätzlich als begrenzte strukturierte `writtenRecords`-Stichprobe in den
Plattformdetails. Sie enthält höchstens 100 Einträge und höchstens 128 KiB
Roh-JSON; ausgelassene Payloads und eine gekürzte Liste werden mit Zählern
ausgewiesen. Die vollständigen Rohdaten verbleiben tenantisoliert in
`integration_raw_records`, damit Jobmeldungen das HTTP-Request-Limit nicht
überschreiten.
Die Plattform ist für Transport, Speicherung und Live-Anzeige zuständig; die
SalesPlattform liefert fachliche Schritte, Zähler, Fehler und Payload-Details.

Der erste Lauf ist ein vollständiger Import. Danach laufen inkrementelle
Synchronisationen anhand des Änderungsstands des jeweiligen Anbieters. Jeder
Lauf muss wiederholbar sein: derselbe Datensatz darf bei einem Retry keine
Duplikate erzeugen.

E-Mails und Deal-Stage-Historie bleiben Related-List-Module desselben
CRM-Sync-Jobs. E-Mails werden beim Iterieren der geänderten bzw. vollständigen
Elternobjekte Accounts, Leads und Deals gelesen. Für die Related
Lists gelten vier parallele Leseoperationen und batchweise Writes; diese
Begrenzung schützt die Provider-API und die Tenant-Datenbank, während die
Elternbeziehungen erhalten bleiben. Ein separater E-Mail-Sync- oder
E-Mail-Versandjob ist fachlich nicht vorgesehen. Regelbenachrichtigungen werden
unmittelbar nach der Regelbewertung im selben Full- bzw. Incremental-Lauf
versendet; die Outbox dient nur der idempotenten Zustellung und dem Retry.

Auch die belastbaren Kennzahlen werden in diesem Lauf aktualisiert: Nach
Synchronisation und Regelbewertung wird der Tages-Snapshot für den aktuellen
Tenant neu berechnet. Dadurch gibt es für Mailversand und Kennzahlen keine
separaten Zeitpläne und keine unabhängigen Sales-Jobs.

Der Job `Zoho-Schema cachen` (`zoho-schema-cache`) ist zeitlich
konfigurierbar und läuft standardmäßig täglich um 01:00 Uhr in der Zeitzone
`Europe/Berlin`. Ein manueller Start ist weiterhin möglich.

### Zoho-Hooks als kostensparende Änderungserkennung

Zoho ist der erste Provider mit einer konkreten Subscription-Implementierung.
Die Tenant-App-Einstellung `crm.changeDetectionMode` steht standardmäßig auf
`hooks-plus-crawl`. Der Incremental-Crawl bleibt dabei als Sicherheitsnetz
aktiv; Hooks ersetzen ihn nicht vollständig. Mit `crawl-only` kann ein
Mandant die Hook-Verarbeitung abschalten.

Der technische Job `CRM-Hooks erneuern` (`crm-subscription-maintenance`) wird
mit `ScheduleMode.Configurable`, Cron `0 3 * * *` und Zeitzone `Europe/Berlin`
registriert: Standard einmal täglich um 03:00 Uhr. Tenant-Admins können
Aktivierung, Zeitplan und Zeitzone in der zentralen Jobverwaltung ändern;
manueller Start bleibt erlaubt. Er dispatcht an die registrierten
Hook-Update-Services für Subscription-Erneuerung und kontrollierte Übergaben.
Der Job `CRM-Hooks verarbeiten` (`crm-webhook-processing`) hat einen
pro Mandant einstellbaren Zeitplan mit minütlicher Vorgabe und verarbeitet die gespeicherten Ereignisse per Einzelabruf
und fachlicher Nachverarbeitung. Beide Hook-Jobs nutzen dieselbe
Exklusivgruppe `crm-hook-processing`. Der Vollimport läuft unabhängig.

Das Callback selbst schreibt nur ein verifiziertes Ereignis in
`integration_webhook_events`; die Verarbeitung lädt ausschließlich die von
Zoho gemeldeten Remote-IDs. Neue Queue-Payloads speichern nur Modul, Operation,
Channel und IDs, keinen Verification-Token oder weitere Callback-Felder. Die
Subscription hält nur den SHA-256-Hash. Alte Queue-Payloads können noch Tokens
enthalten; sie werden durch diese Änderung nicht rückwirkend bereinigt und
niemals in der Übersicht ausgegeben.

Unter CRM-Integration zeigt „Hooks und Ereignisse“ Tenant-Administratoren die
Basis-URL, vorhandene und fehlende Modul-Subscriptions, Gültigkeit und Prüfzeiten
sowie die paginierte Ereignisliste. `GET /api/integrations/zoho/hooks` prüft
Tenant-Admin-Zugriff zusätzlich zur Sales-Autorisierung und liest ausschließlich
über die tenantisolierte Read-only-DB-Factory. Modul-/Statusfilter und Pagination
(maximal 100 Einträge) begrenzen Antworten. Zähler beziehen sich auf alle
gespeicherten Ereignisse des Modulfilters, nicht nur auf die aktuelle Seite.
Die Anzeige ruft Zoho nicht auf und bestätigt keine öffentliche Erreichbarkeit.

Eingang und Dubletten werden über `ILogger` mit Ereignis-ID geloggt; Start,
Erfolg und Fehler des Imports über die bestehende Plattform-Jobhistorie mit
derselben ID. Keine Rohpayloads, Tokens oder beliebigen Provider-Fehlertexte
werden in der neuen API ausgegeben. Neue Verarbeitungsfehler werden auf sichere
Diagnosecodes reduziert. „Importiert“ bestätigt die kanonische Übernahme;
der Erfolg der nachfolgenden Fachverarbeitung ist separat im Joblauf zu prüfen.
Abgewiesene Aufrufe und ignorierte Dubletten sind keine neuen gespeicherten
Ereignisse. Zeitplan, Batchgröße (100) und Versuchslimit (5) bleiben unverändert.

Geplante Zoho-Wartungsläufe erneuern Subscriptions bei höchstens 36 Stunden
Restlaufzeit, damit der tägliche Standardlauf sie rechtzeitig berücksichtigt.
Manuelle Läufe bauen seit dem 20.09.2026 alle verfügbaren relevanten Modul-Hooks
mit neuen Channels/Tokens neu auf, auch bei langer Restlaufzeit. Die Schaltfläche
„Hooks aktualisieren“ startet nach Bestätigung denselben zentralen Job;
„Übersicht aktualisieren“ liest dagegen nur die lokale Übersicht.
Der Neuaufbau prüft die Providerbestätigung und speichert den neuen lokalen Stand
vor dem Löschen des alten Channels. Modulweise DB-Kontexte isolieren Fehler.
Bei unklarem DB-Commit keine Provider-Löschung; bei Cleanup-Fehler bleibt der
neue Stand bestehen. Warnungen/Channel-IDs im Jobprotokoll, keine Rohfehler/Tokens.
Es gibt keinen atomaren Wechsel über Provider/DB und keine automatische
Bereinigung verwaister Channels nach Abbruch. Details in
`02-datenmodell-und-zoho.md`, Abschnitt „Hooks wirklich aktualisieren“.
Eine geänderte `NotifyUrl` erzwingt ebenfalls eine Neuregistrierung, auch bei
noch langer Restlaufzeit. `appsettings.Deployment.json` setzt keinen globalen
`Zoho__WebhookUrl`-Wert mehr. Maßgeblich ist ausschließlich das Tenant-App-Setting
**Zoho Webhook-URL** (`zoho.webhookUrl`), damit jeder Kunde seinen eigenen
Frontend-Host verwenden kann. Leer/nicht gesetzt blockiert die Registrierung
sichtbar; ungültige Werte blockieren ebenfalls und werden nicht ersetzt.
`ZohoWebhookSettingsService` liest für Job und Übersicht
denselben aktuellen Wert direkt aus dem Tenant-App-Settings-Store (ohne Secrets,
OAuth-Aufrufe oder Schreibzugriffe). Änderungen benötigen kein Neuverbinden.
Die Registrierung ergänzt selbst `?tenant_id=<Tenant-GUID>`; nicht manuell in
der Basis-URL eintragen. Local benötigt ebenfalls eine öffentlich erreichbare URL
im Mandanten-Setting; localhost-Callbacks werden abgewiesen.

Das Sales-Manifest registriert ausschließlich diesen POST-Pfad unter `webhooks`
mit `componentKey: backend`. Die Plattform prüft Manifestfreigabe, aktiven Tenant,
aktive App und Tenant-App-Zuordnung, bevor sie den Callback mit frischer
Router-Trust-Assertion weiterleitet. Sales verlangt übereinstimmende Tenant-
Angaben in Query und vertrauenswürdigem Router-Header und prüft Channel, Modul,
Token und Subscription-Ablaufdatum in der Tenant-Datenbank. Andere API-Pfade
bleiben benutzerauthentifiziert. API und Application Router zuerst aktualisieren,
danach Sales; kein NuGet-/npm-Update nötig. Anschließend `CRM-Hooks erneuern`
einmal manuell starten. URL-/Routertests sind kein produktiver Callback-Nachweis.

Wartende Callback-Ereignisse werden ebenfalls in diesem Job verarbeitet und
folgen daher seinem konfigurierten Zeitplan. Der separate Incremental-Crawl
bleibt das unveränderte Sicherheitsnetz. Bei einem größeren Jobintervall muss
die begrenzte Laufzeit der Subscriptions berücksichtigt werden.

Für Sales relevante Zoho-Subscriptions sind:

| Zoho-Modul | Ereignisse | Reaktion in der SalesPlattform |
| --- | --- | --- |
| Users | all | Owner-/Vertreterauflösung und betroffene Zuständigkeiten neu bewerten |
| Leads | create, edit, delete | Lead-Regeln R-01 bis R-04 und R-09 gezielt bewerten |
| Accounts | create, edit, delete | Kundenpflege, Zuständigkeit, Cross-Selling und Account-Care neu bewerten |
| Deals | create, edit, delete | Deal-Inaktivität, Reaktivierung, Verträge und Cockpit-Kennzahlen aktualisieren |
| Products | create, edit, delete | Produktbeziehungen und produktbezogene Reports aktualisieren |
| Calls | create, edit, delete | Versuch/Gespräch anhand Dauer und Ergebnis neu berechnen; Lead-Regeln auswerten |
| Tasks | create, edit, delete | CRM-Task-Link und lokale Vorgangskette synchronisieren; bei Delete Nachfolger erzeugen |
| Events/Meetings/Appointments | create, edit, delete | Terminstatus, Verschiebungszähler und R-12 auswerten |
| Cases | create, edit, delete | Servicefall-Fristen und R-15 auswerten |
| Quotes | create, edit, delete | Angebots-Folgeaktion und R-16 auswerten |
| Sales_Orders | create, edit, delete | Lieferverzug und R-17 auswerten |
| Invoices | create, edit, delete | Überfälligkeit und R-18 auswerten |

Subscriptions werden nur für Module angelegt, die im lokalen Zoho-Schema-Cache
als verfügbar bekannt sind. Der Hook-Wartungslauf ruft daher keine Zoho-
Metadatenendpunkte auf. Kontakte werden weder synchronisiert noch als
Subscription registriert; ein eventuell veralteter Contacts-Webhook wird
verworfen. Für die Aktivierung sind die minimal nötigen Notifications-OAuth-
Berechtigungen `ZohoCRM.notifications.CREATE` und
`ZohoCRM.notifications.DELETE` (zusätzlich `ZohoCRM.notifications.READ` für
die manuelle Live-Prüfung der Registrierung) sowie eine von Zoho erreichbare
Callback-Adresse im Mandanten-Setting `zoho.webhookUrl` erforderlich. Seit der Scope-Korrektur vom 19.09.2026 wird
auf Benutzerauftrag `ZohoCRM.modules.READ` für modulübergreifendes Lesen
angefordert; die importierten Module bleiben unverändert. Zusätzlich bleiben
`ZohoCRM.modules.emails.READ`, Benutzer-/Organisations- und die gezielten
Settings-Leserechte erhalten. Für CRM-Aufgaben kommen nur
`ZohoCRM.modules.tasks.CREATE` und `ZohoCRM.modules.tasks.UPDATE` hinzu.
Nichtleere ältere Scope-Overrides werden um sämtliche benötigten Scopes ergänzt.
Der verworfene Scope `ZohoCRM.modules.DealHistory.READ` wird herausgefiltert;
kein `ZohoCRM.modules.ALL` und keine zusätzlichen CRM-Löschrechte.
Bestehende OAuth-Verbindungen müssen nach der Scope-Änderung einmal neu
autorisiert werden. Ein erfolgreicher Stage-History-Abruf ist separat live
nachzuweisen; lokale Scope-Vertragstests sind kein Zoho-Integrationstest.

### Exklusive Prozessgruppen

Jobs, die dieselben fachlichen Daten verändern und deshalb nicht parallel laufen
dürfen, deklarieren eine gemeinsame `ConcurrencyGroup`. Die Gruppe ist aktuell
mandantenbezogen und erlaubt genau einen aktiven oder eingeplanten Lauf. Der
CRM-Vollimport und der inkrementelle Crawl verwenden beide die Gruppe
`crm-synchronization`.

Die Identity Platform prüft die Gruppe beim manuellen Einplanen, im Scheduler
und unmittelbar vor dem Worker-Start unter derselben Datenbank-Sperre. Ein
konkurrierender manueller Lauf wird abgewiesen. Zeitgesteuerte Läufe bleiben
fällig und werden eingeplant, sobald die Gruppe frei ist; ein verwaister Lauf
wird zuerst über die bestehende Heartbeat-Prüfung bereinigt. Die zentrale
Job-UI zeigt den blockierenden Lauf an. Sales bleibt für fachlichen Fortschritt,
Logs, Datensätze und Fehler zuständig, besitzt aber keine zweite konkurrierende
Sperrlogik.

## Mandanten und Verbindungen

Eine CRM-Verbindung gehört immer zu einem Mandanten. Das Modell soll außerdem
mehr als eine Verbindung je Mandant zulassen, damit später beispielsweise
verschiedene CRM-Organisationen oder Anbieter parallel möglich sind.

```text
Tenant A -> Zoho Production
Tenant B -> Zoho Production
Tenant A -> später zusätzlich Pipedrive
```

Die Konfiguration folgt dem Application-Settings-Muster der Identity Platform:

- `crm.integration` liegt auf der Ebene `tenantApp` und wählt die allgemeine
  CRM-Integration des Mandanten. Aktuell sind `none` und `zoho` möglich.
- `zoho.datacenter`, `zoho.clientId` und `zoho.clientSecret` liegen ebenfalls
  auf `tenantApp`, werden im Tenant-Portal unter `AppSettings` nur bei Auswahl
  von `zoho` eingeblendet und provider-spezifisch gepflegt.
- `zoho.datacenter` und `zoho.clientId` sind normale Settings in der über das
  Plattform-Binding aufgelösten Tenant-Datenbank der Sales-App. Der
  Datacenter-Standard ist `eu`; die Client-ID muss passend zur Zoho-Anwendung
  eingetragen werden.
- `zoho.clientSecret` ist als `secret` definiert und wird ausschließlich im
  zentralen Vault unter dem Mandantenpfad gespeichert. Das Tenant Portal liest
  und schreibt diese Einstellung über seine Platform-API; der Secret-Wert wird
  nie in einer normalen Settings-Antwort zurückgegeben.
- Der OAuth-Codeaustausch und die Erneuerung von Zoho-Access-Tokens erfolgen in
  der SalesPlattform. Der OAuth-Refresh-Token wird nach erfolgreicher
  Autorisierung ebenfalls über den zentralen Vault tenantbezogen abgelegt. Es
  gibt dafür keinen app-eigenen `TokenProtectionKey`.
- Der zentrale Secret-Store adressiert Werte generisch nach App, Scope,
  Mandant, Setting-Key und gegebenenfalls Benutzer. Er führt keine
  Zoho-spezifischen Tokenaufrufe aus. Sales liest das Client-Secret transient
  über `IApplicationSettingsSecretStore` und die S2S-geschützte Platform API.
  Der Refresh-Token verwendet den Key `integration.zoho.default.refresh-token`
  im Scope `tenantApp`. Nur die Platform API greift auf Vault zu.

Das Frontend erhält niemals Zoho-Access- oder -Refresh-Tokens. Pipedrive und weitere
Adapter verwenden später dieselbe Trennung aus mandantenbezogener Konfiguration,
geheimer Credential-Ablage und provider-neutralem Domainmodell.

Der verbindliche App-Vertrag einschließlich Portal-Kommunikation,
Registrierung und Rollentrennung steht in
[`08-vault-und-service-kommunikation.md`](./08-vault-und-service-kommunikation.md).

## Rückschreiben

Rückschreiben ist ein separates, optionales Port-/Capability-Thema. Das
Domainmodell darf eine Wiedervorlage oder einen Besitzerwechsel fachlich
ändern, ohne zu unterstellen, dass jeder Anbieter diese Änderung unterstützt.

```text
Domainänderung
  -> optionaler ICrmWriter
  -> Anbieter-API, falls Capability und Freigabe vorhanden
  -> erneuter Sync zur Bestätigung
```

Besitzerwechsel, Statusänderungen und Dubletten-Merges bleiben an die im
Pflichtenheft beschriebenen menschlichen Freigaben gebunden.

## Konsequenz für die Umsetzung

Die Initialimport-Implementierung besteht aus:

1. provider-neutrale kanonische Tabellen und externe Identitäten,
2. Integrations- und Sync-Tabellen,
3. eine Adapter-Schnittstelle,
4. den read-only Zoho-Adapter,
5. dem vollständigen Initialimport für Owner, Accounts, Leads,
   Produkte, Pipelines, Stufen und Deals,
6. dem Import der Related-Lists für E-Mails und Deal-Stage-Historie,
7. dem Import von Calls, Tasks und Events/Terminen.

Der Import läuft als App-eigener Job im Sales-Backend. Die gemeinsame
Jobs-Seite liest Status und Fehler über die Sales-API. Modul- und
Datensatzdetails stammen aus der tenantisolierten Sales-Datenbank.

Die Zoho-Anbindung ist damit die erste Implementierung eines allgemeinen
Integrationsmusters und kein Sonderweg für die gesamte Anwendung.

## 03.12.2026: Fehlender Schema-Cache als verständlicher Jobfehler

CRM-Vollimport und inkrementeller Import melden einen fehlenden lokalen
Zoho-Schema-Cache als erwarteten Benutzerfehler. Das rote Fehlerfeld nennt die
Abhilfe: zuerst „Zoho-Schema cachen“ erfolgreich ausführen, dann den Import erneut
starten. Kein automatischer Schemaabruf. Shared 0.1.104 übernimmt dafür explizite
PlatformJobUserException-Meldungen; unerwartete Ausnahmen bleiben generisch.
Fehlgeschlagene Läufe zeigen keine zusätzliche grüne Fortschrittsmeldung mehr.
Bestehende historische Läufe werden nicht verändert. Noch kein Rolloutnachweis.
Geprüft: Sales-Backendbuild mit lokal gepacktem Shared 0.1.104 erfolgreich;
Shared-Jobtests: zwei bestanden, PostgreSQL-Test mangels Testdatenbank übersprungen.
Paket noch nicht veröffentlicht, Backend noch nicht ausgerollt.

## 03.12.2026: Datensatzkontext bei Hook-Fehlern

Benutzerwunsch: Hook-Warnungen sollen den betroffenen Datensatz samt Inhalt
nennen. Warnungszusammenfassung und Jobereignis enthalten nun Modul, konkrete
Datensatz-ID und Operation sowie verfügbare Titel-/Namens-/Terminzeitfelder.
Bei fehlgeschlagenem Abruf wird tenant-, provider-, verbindungs- und typgebunden
der letzte lokale Rohdatenstand gelesen und ausdrücklich als solcher bezeichnet.
Fehlen Inhalte, wird dies genannt; keine erfundenen Titel und keine Ausgabe
vollständiger Providerpayloads oder Hook-Tokens. Bei mehreren IDs wird die gerade
verarbeitete ID protokolliert. Historische Jobwarnungen bleiben unverändert.
Geprüft: Backend/Testprojekt kompiliert und sechs gezielte Diagnoseprüfungen
bestanden (Identifikation, Inhalte, Kennzeichnung lokaler Daten, fehlende/ungültige
Inhalte, Ausschluss nicht freigegebener Payloadfelder). Kein Deployment.
