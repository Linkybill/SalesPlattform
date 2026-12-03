# Sales: Deployment- und Betriebsstand

## Übergabe 03.12.2026: Commit des aktuellen Gesamtstands

Alle aktuellen Sales-Änderungen samt Kontextpflege werden auf Benutzerauftrag
committet: Zoho-Schema-Cache-Jobfehler, begrenzte Hook-Datensatzdiagnosen und
Shared 0.1.104. Generation 51 ist bereits online; vollständiger Rolloutnachweis
steht im datierten Eintrag am Ende dieser Datei. Die älteren Aussagen „kein
Deployment“ gelten nur für ihre jeweiligen historischen Arbeitsstände.
Für diesen Commitauftrag git diff --check bestanden; kein erneuter Sales-Build,
kein erneuter Rollout und kein Push. Einladungs-/MFA-Abnahme bleibt offen und
wird im Identity-Platform-Kontext geführt.

## Übergabe 02.12.2026: Commit-/Pushstand, kein Deployment

Der gemeinsame Arbeitsstand umfasst zentrale Rollen, Obergrenzen, rollenbezogene Zeitraumziele mit Neuverteilung sowie die aktualisierten KI-Kontextdateien. Vollständige Zuweisungshistorie ist nur als offener Vorschlag dokumentiert; keine entsprechende Implementierung oder Migration vorhanden.

Vorliegende Validierung aus der Implementierung: Backendbuild, vollständige synthetische Suite mit 648 Prüfungen; danach erweiterte gezielte Suite mit 54 Rollen-/Kapazitäts-/Zeitraumprüfungen. Frontendbuild und nativer Chrome-Browsertest erfolgreich. CentralTaskRoles mit Up/Down in isoliertem PostgreSQL geprüft, PriorityPeriodRoles mit Vorwärtsmigration/Tenant-Fremdschlüssel/Löschschutz geprüft. EF ohne ausstehende Modelländerungen. Die bekannte ältere TaskGoalProfiles-Suite benötigt weiterhin angepasste Testdaten (fehlende explizite Regelanlage).

Für diesen Dokumentations-/Pushauftrag keine neuen Laufzeitprüfungen und kein Deployment. Bei Rollout Backend und Frontend einschließlich aller drei Rollenmigrationen ausrollen. Produktive Datenbank, CRM und tatsächlicher Rollout sind hier nicht verifiziert. Git-Push ist kein Deploymentnachweis.

## 01.12.2026: Rollenbezogene Zeitraumpriorität – lokal verifiziert

Migration `20261201150502_PriorityPeriodRoles` ergänzt Plan-Rollen-Verknüpfungen und je Mitarbeiter den angewandten Prioritätsstand. UI/API/KI-Werkzeuge unterstützen Rollenwahl; der Verteilungsjob gibt bei Prioritätswechsel offene verteilbare Filteraufgaben in den Pool zurück und verteilt neu. Unveränderte Revisionen werden nicht erneut entzogen. Bestehende Ziele ohne Rollen behalten ihren bisherigen Empfängerkreis bis zur Bearbeitung.

Prüfungen: Backendbuild; vollständige synthetische ZohoWebhook-Suite mit 648 Prüfungen; anschließend erweiterter Rollen-/Kapazitäts-/Zeitraumtest mit 54 Prüfungen einschließlich knapper Aufgaben und Empfängervorrang. Frontendbuild und nativer Chrome-Browsertest erfolgreich. Migration auf isoliertem PostgreSQL 17 ausgeführt, tenantgebundene Rollenreferenz und Löschschutz geprüft. EF: keine ausstehenden Modelländerungen. Testcontainer entfernt. Bekannte Frontend-Bundlegrößenwarnung.

Kein Deployment, keine produktiven Datenänderungen und keine Live-CRM-Aufrufe. Backend/Frontend inklusive aller bisher lokalen Rollenmigrationen ausrollen. Zeitraumänderungen wirken spätestens beim nächsten erfolgreichen Fünf-Minuten-Verteilungslauf.

## 01.12.2026: Verteilung mit Obergrenzen – lokal geprüft

Automatische Zuteilung begrenzt neue Tageszuweisungen und offenen Bestand je Mitarbeiter/Filter anhand des bisherigen DailyTarget. Profile werden nicht addiert, der niedrigste Wert gilt. Zähler unabhängig von Quellprofil/Plan; Branchenzugang bleibt erhalten. Oberfläche und KI-Werkzeugtexte bezeichnen Werte als Obergrenzen. Keine neue Migration für diese Logik; noch nicht ausgerollt.

Backendbuild und 627 synthetische ZohoWebhook-Prüfungen erfolgreich (darunter 10 gezielte Kapazitätsprüfungen für Tageswechsel, Abschluss, Altbestand, scheduled/snoozed, überlappende Profile, Null, Absenkung, Rollenwechsel und Dublettenschutz). Bestehende Rollentests an die neue Semantik angepasst. Frontend-Produktionsbuild mit bekannter Bundlegrößenwarnung und nativer Chrome-Browsertest erfolgreich. Kein Live-CRM-Zugriff, kein Deployment. Bei gemeinsamem Rollout des bisherigen lokalen Standes bleiben die beiden dokumentierten Rollenmigrationen erforderlich.

## 30.11.2026: Zentrale Rollenliste – lokal verifiziert

Migration 20261130224856_CentralTaskRoles folgt auf TaskAssignmentRoles. Sie führt vorhandene Freitextnamen mandantenweise zusammen, übernimmt Referenzen und ersetzt Namensfelder durch RoleId. Rückmigration stellt aktuelle Rollennamen wieder her. Zentrale Liste und Auswahlfelder im Frontend, serverseitige Administration, Duplikat-/Revisionsprüfung und Löschschutz umgesetzt.

Geprüft: Backend-/Frontendbuild, 616 synthetische Backendchecks, nativer Chrome-Browsertest einschließlich zentralem Anlegen, Zuweisen, Umbenennen mit erhaltenen Referenzen sowie persönlichem Override/Reset. Up/Down der Migration in isoliertem PostgreSQL 17 mit synthetischen Altdaten ausgeführt; Zusammenführung, Nullrolle, Tenant-Fremdschlüssel, Löschschutz und Namenserhalt geprüft. EF meldet keine ausstehenden Modelländerungen. Testcontainer entfernt. Bekannte Frontend-Bundlegrößenwarnung; Einschränkung der älteren TaskGoalProfiles-Suite siehe vorigen Eintrag.

Kein Deployment und keine Änderung produktiver Daten. Für Inbetriebnahme Backend/Frontend mit beiden Rollenmigrationen ausrollen.

## 30.11.2026: Aufgabenrollen – lokal umgesetzt, nicht ausgerollt

Backend, Frontend und Migration `20261130115248_TaskAssignmentRoles` ergänzen Aufgabenrollen an Mitarbeitern und Profilen, dynamische Mehrprofil-Vererbung sowie Rücksetzen persönlicher Ziele. Backendbuild, Frontend-Produktionsbuild (bekannte Bundlegrößenwarnung), 609 synthetische ZohoWebhook-Prüfungen einschließlich 14 neuer Rollenprüfungen und nativer Chrome-Browsertest für Profile/Rollen/Überschreibung/Reset/Zeitraumziele/Meine Aufgaben erfolgreich. EF meldet keine ausstehenden Modelländerungen.

Die separate ältere TaskGoalProfiles-Suite bricht bereits im bestehenden Setup beim Speichern eines Profils ohne angelegte Akquiseregeln ab (Program.cs:69); sie setzt die inzwischen entfernte automatische Defaultanlage voraus. Neue Rollenprüfungen verwenden explizite synthetische Regeln. Der Browsercheck wurde an die bereits bestehende Kartenansicht von Meine Aufgaben angepasst.

Keine Live-CRM-Aufrufe, keine PostgreSQL-Migrationsausführung und kein Deployment. Für Inbetriebnahme Sales-Backend und Frontend einschließlich der neuen Migration ausrollen. Bestehende persönliche Ziele behalten Vorrang; für Rollenvererbung diese ausdrücklich über „Rollenprofile verwenden“ zurücksetzen.

## Kontextabgleich 30.11.2026

Lokaler Gesamtstand: Jobinstanz-/Importprotokollkorrektur, Sales-geführter Regellebenszyklus, unabhängige Regeln je Ziel, abfrageweite Fallfelder, explizite Defaultwiederherstellung, bidirektionaler Feldabgleich nicht regelbasierter Aufgaben mit Rückmeldungen, Benutzerrefresh vor Export und manueller Regelreset. Neue Migrationen: `SyncTaskFeedback` und `RuleTaskReset`.

`customer-task-ownership` heißt „Aufgabenstatus und Zuständigkeiten abgleichen“ und läuft wie `sales-task-distribution` alle fünf Minuten. Crawl-Default bleibt 15 Minuten; `0 */4 * * *` ist die gewünschte, hier nicht gespeicherte/verifizierte Mandanteneinstellung.

Erneut bestanden: 595 synthetische ZohoWebhook-Prüfungen, 49 CRM-Payload-Prüfungen, TypeScript. Zusätzlicher Reports-Testlauf scheiterte beim Start mit fehlender Assembly IdentityPlatform.Shared 0.1.103; keine bestandene Reportprüfung behaupten. Keine PostgreSQL-Migrationsausführung, kein Deployment, keine Live-CRM-Änderung oder Regelwiederherstellung. Frühere Belege gelten für ihren jeweiligen Stand. Die ältere Aussage „Unknown bleibt ein Fehler“ ist überholt. Drei Kontextdateien mit gemischten UTF-8/Windows-1252-Bytes wurden auf UTF-8 normalisiert.

## Fehlende CRM-Links: unterbrochener Import blockiert Folgejobs (29.11.2026)

Live lesend geprueft: 1.130 Filteraufgaben ohne CRM-Verknuepfung; 3.329
CRM-Importaufgaben besitzen jeweils eine Verknuepfung mit HTTPS-Link.
Import a30fe006-c4d4-4ea1-b24a-03b0f85d1ef2 vom 28.11.2026, 21:00 MEZ
steht in integration_sync_runs noch auf running, sein app_job_runs-Eintrag
hingegen auf interrupted (beendet 21:00:12 MEZ). Folgeimporte scheitern vor
CRM-Uebertragung: PlatformJobLivenessClient behandelt Interrupted nicht als
terminalen Status. Lokal Statuszweig und bestehende Regression ergaenzt;
Unknown bleibt weiterhin ein Fehler. Kein Build/Testlauf, kein Deployment,
keine Live-Datenkorrektur und keine CRM-Schreibaufrufe. Nach Deployment kann
der naechste Import den bestaetigt beendeten Alt-Lauf regulaer bereinigen.

## Repository-Stand fuer Commit und Push (29.11.2026)

Der aktuelle Arbeitsstand umfasst Filtergraph und Standardfiltermigration,
Aufgabenherkunft/CRM-Import samt Indexkorrektur, Filterreferenzbereinigung,
KI-Kontext-/Laufzeitanpassungen sowie Aufgaben- und Verteilregeloberflaechen.
Die Vorschau der Aufgabenerstellung sitzt jetzt im Menue am Filtereintrag.
Details und fachliche Entscheidungen stehen in 00-projektkontext.md und
10-filtermodell-migration.md.

Dieser Eintrag ist kein Rolloutnachweis. Der Benutzer deployt selbst; der Agent
startet weder Deployment noch Build. Tests wurden nicht ausgefuehrt. Bisherige
Syntax-/Diffpruefungen ersetzen keine Integrationstests. Die unten dokumentierten
Live-Eingriffe und frueheren Beobachtungen gelten nur fuer ihren jeweiligen Stand.


## HTTP 500 beim CRM-Aufgabenimport nach Reset (29.11.2026)

Live-Logs 01:17:58 MEZ: CrmImportedTaskService.ReconcileAsync scheitert mit
PostgreSQL 23505 am Unique-Index auf TenantId/AssignedOn/TargetType/TargetId.
Mehrere verschiedene CRM-Aufgaben können dasselbe Ziel am selben Tag haben.
Der neue Importcode ist inzwischen im laufenden Backend angekommen; die alte
Eindeutigkeitsregel wurde bei seiner Einführung übersehen.

Lokaler Fix: partielle Eindeutigkeit für RuleScope IS DISTINCT FROM 'crm'.
Die Eindeutigkeit je TenantId/WorkItemId bleibt bestehen: weiterhin nur eine
Zuweisung je Aufgabe. Neue Migration AllowImportedTasksForSameTarget sowie
Modell/Snapshot angepasst; Regression für zwei CRM-Aufgaben am selben Ziel/Tag
und wiederholten Import ergänzt. Syntax geprüft, keine Builds/Tests ausgeführt.
Nicht deployed und keine Live-Schemaänderung durch den Agenten durchgeführt.
Nach Deployment genügt Arbeitsliste aktualisieren für die vorhandenen importierten
CRM-Task-Aktivitäten. Ein erneuter Vollimport behebt den Constraintfehler nicht.

## Lokaler Aufgabenreset ausgeführt (29.11.2026, ca. 01:04 MEZ)

Auf ausdrücklichen Benutzerauftrag ohne Betriebsstopp oder Backup direkt ausgeführt.
Ziel: sales_plattform_shared, Mandant 5ec8374a-29f5-40c9-973b-6dc02aa4bba6.
Vorher 2.522 lokale Aufgaben, gelöscht einschließlich 50 Zuweisungen und
1.033.663 verknüpften Regelauswertungen; 2.303 CRM-Verknüpfungen entkoppelt.
Das vorbereitete SQL wurde einmalig ohne die Prüfung der neuen Herkunftsspalten
verwendet, weil diese im aktuellen Live-Schema noch fehlen. Keine Migration,
kein Deployment, keine CRM-Schreib-/Löschaufrufe. Alle 3.344 importierten
CRM-Task-Aktivitäten bleiben erhalten.

SSH-Wartezeit endete nach 45 Sekunden; PostgreSQL führte die Transaktion weiter
und bestätigte sie anschließend. Ein späterer Abbruchversuch fand den Prozess
bereits nicht mehr. Kein Hilfsindex angelegt, kein zweiter Löschlauf durchgeführt.
Nachkontrolle um 01:04:21 MEZ: keine alten Zuweisungen/Verknüpfungen oder
verknüpften Regelauswertungen mehr. Ein laufender Generator hatte bereits
220 neue Aufgaben erzeugt, alle Erstellungszeit 01:04:02 MEZ:
211 DEFAULT-COLD-CALL, 9 DEFAULT-REACTIVATION. Deshalb ist die laufende Plattform
nach dem Reset nicht dauerhaft leer. Die Herkunfts-/Importneuerungen sind damit
nicht als deployed oder live funktionsgeprüft bestätigt.

## Sitzung und Entwurfssicherung: Generation 35 (28.11.2026)

Publikation `0ff6bac2-625a-48c5-8686-987164c6bef2`, Snapshot
`8d22f59c580da5635a297ba31e678c20b25d382d`.

- Backend: `sha256:2b6f4c35032990a0354006a8738e8a15cbcb8de62eea349aaa55d79f5e9fb9ef`
- Frontend: `sha256:c4e3c98f0b0d5a4e75afe37e1d4c0312e2e0fbc6aee1fa51bccf254146502e39`

Live verifiziert: beide neuen Pods bereit, keine Löschmarkierung, Image-Digests
entsprechen dem Beleg; Tabelle `sales_chat_drafts` vorhanden; öffentlicher
HTTPS-Einstieg liefert 200. Plattform-Server bleibt Revision 130; die gemeinsame
Frontend-Korrektur ist über das in Sales eingebundene npm-Paket ausgerollt.

React 0.1.74 veröffentlicht und eingebunden. Sichtbare Tabs prüfen regelmäßig
auf Token-Erneuerungsbedarf; lange Chat-Aufrufe fordern 240 Sekunden Restlaufzeit.
Keine Änderung an Keycloak-Token-/SSO-Laufzeiten oder Identitätsprüfungen.
Migration PersistSalesChatDrafts speichert unbestätigte Karten serverseitig je
Mandant/Benutzer; erneute Anmeldung lädt diese Karten. Freigabe bleibt zehn Minuten
gültig, kein automatisches Speichern. Beim Lesen werden Karten älter als 24 Stunden
entfernt. Vollständige Chatverläufe sind nicht Teil dieser Wiederherstellung.

Prüfungen: 167 gemeinsame React-Tests, Sales-Strategy-Checks mit PostgreSQL
(inklusive Wiederherstellung, fremder Benutzer, abgelaufener Freigabe und Entfernen
nach Bestätigung), Frontend-Build und lokaler Chrome-Test mit synthetischen Daten
(Wiederherstellung, keine automatische Änderung, abgelaufene Karte, Bestätigen,
Verwerfen). Kein automatisierter Live-Entra-Test; genauer terminaler Fehler der
gemeldeten Abmeldung weiterhin nicht belegt. Bereits zuvor verlorene Karten lassen
sich durch diese neue Tabelle nicht nachträglich rekonstruieren.

## Nachrichtenkontext und echter Qwen-Test: Generation 34 (28.11.2026)

Publikation `39c75a96-9ce7-4abc-9975-2dec81c963b6`, Snapshot
`e7b084e45e818e2bf3f5bc95d00a8183f3d907a1`.

- Backend: `sha256:373b0dfe96008e9de97706c57e0f3c5b0f80fa87bfe15249c54fa22ca830873b`
- Frontend: `sha256:11b6d0452f762e72c8e1a79de02a9a8077c1d612ac4c559ed115d2788acb5fbb`

Ursachenprüfung über den echten OpenAI-Adapter: Systemanweisung, vorherige
User-/Assistentennachrichten, aktueller Auftrag, Assistenten-Werkzeugaufrufe und
korrelierte Ergebnisse bleiben in jeder HTTP-Anfrage erhalten. Geprüft für normale
und SSE-Antworten über sieben Modellaufrufe inklusive Korrekturrunde.

Echter Qwen 3.6 35B auf dem angebundenen Ollama-Dienst reproduzierte bei
`context_length=4096` den gemeldeten Auftragsverlust nach dem Infoabruf. Der
versionierte Drop-in `deploy/ollama/60-sales-context.conf` wurde installiert,
systemd neu geladen und nur `ollama.service` neu gestartet. `/api/ps` bestätigt
32768 Kontexttokens. Keine Modellgewichte oder Tenant-Modellauswahl verändert.

Weitere Modellfehler (flache Filtergruppen, Speicherfrage ohne Karte) führten zu
konkreten JSON-Bindungshinweisen und einer einmaligen Abschlusskorrektur. Ollama-
Aufrufe verwenden Temperatur/Presence-Penalty 0. Der echte Nachtest bereitete eine
Karte vor: „Bestandskunden kontaktieren“, Quelle/Bereich customer, lastContact
olderThan 28, deduplicationFields lastContact. 0 Treffer im isolierten synthetischen
CRM-Datenbestand; keine produktive Regel gespeichert oder aktiviert.

PostgreSQL-/MCP-/HTTP-/SignalR-Prüfungen bestanden. Testcontainer und lokaler
SSH-Testtunnel beendet. Kein Plattform-/Shared-Paket-Rollout. Angemeldete
Browserautomation bleibt durch die frühere automatische Freigabeablehnung begrenzt;
der reale Modelltest verwendete ausdrücklich synthetische Daten über den Operatorzugang.
Beide neuen App-Pods mit den genannten Publikationsdigests bereit; öffentlicher
Einstieg nach dem Wechsel HTTP 200. Modellkontext von 32768 separat nachgewiesen.

## Unbekannte KI-Werkzeuge: Generation 33 (28.11.2026)

Publikation `91d14459-be29-4af1-b624-45f1a87ef5fd`, Snapshot
`fcf90dd1cafc93dd33235052eaa8253e92b56a55`. Server liefert bei unbekannten
Funktionsnamen gültige Werkzeuge und Auftragserhalt als Korrekturhinweis.
Keine Alias-Ausführung, kein zusätzliches Werkzeug mit Änderungsrechten.
Regression über SignalR mit synthetischem `tool_manager`-Aufruf prüft den Weg
bis zur Bestätigungskarte, ohne Speicherung. PostgreSQL-/MCP-/HTTP-/SignalR-
Integration bestanden. Kein Nachweis für das Verhalten jedes Live-Modells.

- Backend: `sha256:9bd5155927d4d5970780c3abf5ef6e93bb8f6be9b0d01d77bcba85d7d3fc2535`
- Frontend: `sha256:4e70015dcf9e0d864b89db4971e0de58c3c2c5cbefd0d170300be2d9b2bd9b4f`

Beide endgültigen Pods mit diesen Digests bereit; öffentlicher Einstieg HTTP 200.
Angemeldete Live-Browserautomation weiterhin durch frühere Freigabeablehnung begrenzt.

## Empfehlungen für Aufgabenfälle: Generation 32 (28.11.2026)

Publikation `a0c70542-d451-4cc3-97a9-99505a43d15e`, Snapshot
`f5a149a0e674a494a981df4bf57b4d6d189b28d4`. Wissensversion `2026-11-28.2`
empfiehlt Aufgabenfälle anhand Quelle und fachlichem Zweck; erläutert erste und
erneute Erstellung sowie nötige CRM-Aktualisierung. Bestehende Auswahl wird
bei anderen Änderungen erhalten. Keine Änderung der Erzeugungsengine.
PostgreSQL-/MCP-/HTTP-/SignalR- und synthetische Agentenprüfungen bestanden.

- Backend: `sha256:1167d32629980c67e33f897fa867a9dbe63af4a66a91f19e923e5e0e2e3c28d1`
- Frontend: `sha256:6583e6d39aac2c4bb1aafd7850072f608fd81eb0827eccfac25c2052e00c4895`

Beide neuen Pods mit diesen Digests bereit, öffentlicher Einstieg HTTP 200.
Keine Live-Modellabnahme; angemeldete Browserautomation bleibt wie zuvor blockiert.

## Agentenwissen auf Abruf: Generation 31 (28.11.2026)

Publikation `08101c5c-cddc-49df-8b4f-2f6407d860b3`, Working-Tree-Snapshot
`a658773ee37486d85b545333a9bb7417b9dc1fe4`, Plattformzustand **31 / Current**.
Neue Digests:

- Backend: `sha256:9edb1c5da4dcc4e5a58a7d350f04a073ca79d9da659e9d542175c406e44a34a7`
- Frontend: `sha256:747afdf95b8e29aed4a30c333cda03c499dd2eb0b97247ed7319deffec733159`

`sales_model_info` stellt thematische Anleitungen bereit; der Grundprompt
verweist darauf. Feldkatalog um Operatorbedeutungen, Werteformate und Beispiele
ergänzt. Build ohne Warnungen/Fehler und PostgreSQL-Integration für MCP, HTTP,
SignalR, Berechtigungen, Bestätigungen und synthetischen Agenten bestanden.
Keine Schemaänderung, keine Shared-Paketänderung, kein Plattform-Rollout.
Live-Modellinterpretation beliebiger Freitexte ist damit nicht nachgewiesen.
Beide endgültigen Pods sind bereit und laufen mit den oben genannten Digests;
öffentlicher Einstieg nach dem Instanzwechsel wieder HTTP 200. Kein angemeldeter
Live-Browsertest: die frühere automatische Freigabeablehnung bleibt bestehen.

## Aufgabenfälle: Generation 29 (28.11.2026)

Publikation `e7f1ffec-25d6-412f-9939-8c041c6b0fe1`, Working-Tree-Snapshot
`dc9f498eca0494b798f6dca3b7105daa7850bf9e`, Generation **29 / Current**.
Beide endgültigen Pods bereit, mit folgenden Digests:

- Backend: `sha256:fefb2e4061b5be9c54739169691af78e234d24984dee6dd6099a93e7bfb613a6`
- Frontend: `sha256:dfaa6107b132e8959391f88f59f6058ae4d04af5aa82036e37c2b3a56281ab64`

Migration `20261128204923_ConfigurableTaskGenerationKeys` live angewendet;
alle 211 bestehenden generierten Aufgaben besitzen den aus ihrem Erzeugungsereignis
übernommenen Feldstand. HTTP 200, Bundle `index-DU5KC6lE.js` enthält
„Was definiert einen neuen Aufgabenfall?“ und die konfigurierbaren Fallfelder.
App-eigene Reconciliation-Revision nach Rollout erneuert; keine Shared-Jobtabellen
bearbeitet. Kein Plattform-/Shared-Paket-Rollout.
Nach dem angeforderten Abgleich ist die Reconciliation-Revision vollständig
abgearbeitet; weiterhin genau 211 generierte Aufgaben, keine Duplikate durch
die Umstellung. DEFAULT-RENEWAL speichert live `["contractEnd"]` als Fallfelder,
andere bestehende Definitionen ihre unveränderte einmalige Datensatz-Basis.

Lokale Nachweise: 133 PostgreSQL-Prüfungen inklusive Altdatenmigration,
Wiederholungsfälle und Unique-Index; 1.152 historische Bedingungsvergleiche;
47 Profilprüfungen; KI/MCP/HTTP/SignalR-Prüfungen einschließlich Fallfeldspeicherung;
Browsertest für Auswahl, Speichern und Vorschauinvalidierung; Frontendbuild.
Angemeldete Live-Browserautomation bleibt durch die frühere automatische
Freigabeablehnung blockiert; keine behauptete visuelle Live-Abnahme.

## Aufgabenfilter / Verteilregeln: Generation 28 (28.11.2026)

Publikation `7ecf73f9-2a7c-4509-8c57-348af3a890be`, Working-Tree-Snapshot
`13d0d3e521128433d1b6c4571fe91e93b03bfc4b`, Generation **28 / Current**.
Die endgültigen Backend-/Frontendpods laufen bereit mit diesen Digests:

- Backend: `sha256:1fc2d1470fd818ea6836facfab7ea0f7d9743e000d43e0cf597df791771f5d0e`
- Frontend: `sha256:0899260bfb420cfe5d4090f619f4d5abb253473f1e8b9bba0a91ae32451d3230`

Öffentliche Seite HTTP 200; ausgeliefertes Bundle `index-BsbspVCU.js` enthält
Aufgabenfilter-Auswahl, Verteilregeln und CRM-Erzeugungseditor. Vorübergehendes
503 beim Instanzwechsel ist beendet. Keine Schemaänderung und kein Plattform-
oder Shared-Paket-Rollout. Fachliche Umstellung siehe Anfang von `00-projektkontext.md`.
Für die sofortige Umstellung wurde nach Bereitschaft der neuen Pods die app-eigene
Reconciliation-Revision für den vorhandenen Tenant erneuert, entsprechend
`CustomerOwnershipService.RequestAsync`; keine Shared-Jobtabellen bearbeitet.
Live-Datenbanknachweis um 21:37 Uhr Europe/Berlin: Kaltakquise/Reaktivierung
aktiv mit Quelle `lead`, Verlängerung aktiv mit `contract`, historische
Wiedervorlage inaktiv mit `work-item`. Reconciliation-Revision vollständig
abgearbeitet, Jobstatus `succeeded`; 211 Aufgaben mit Herkunft
`DEFAULT-COLD-CALL` erzeugt. Keine erfundene Aktivierung der alten Wiedervorlage.

Backend-/Frontendbuild, Typecheck, 116 PostgreSQL-Prüfungen, 1.152 historische
Bedingungsvergleiche, 47 Profilprüfungen, MCP/HTTP/SignalR/KI-Integration mit
Verteilregelbestätigung und Replay-Schutz, zwei lokale Browserabläufe sowie
16 Navigations-/URL-/Themetests bestanden. Bekannte Frontend-Bundlegrößenwarnung.
Die Grenze aus Generation 27 bleibt: automatisierter angemeldeter Live-Browserstart
wurde von der Freigabeprüfung blockiert; keine behauptete visuelle Live-Abnahme.

## Abschluss: Generation 27 live (28.11.2026)

Veröffentlichung `ac8c895d-dce9-4028-b792-d553adbe0d50`, Arbeitsstand
`a94b237e59a9981d8a9958dcfba5dd0e058e05df`, Generation **27 / Current**.
Kubernetes bestätigt beide endgültigen Pods als bereit:

- Backend: `sha256:1c0ca69204125f75fee893e4ca27b75da72a87b6263147f3721b75cf6c77a92f`
- Frontend: `sha256:21bc023a76ccb3ef354b0848723ad6e089aba3e0193a26559612cc109bec983f`

Die drei neuen Migrationen sind in `sales_plattform_shared` angewendet.
`customer-task-ownership` ist mit Minuten-Cron aktiviert; erfolgreiche Läufe
und auch ein erfolgreicher Verteilungslauf sind live in den Jobdaten nachgewiesen.
Die öffentliche Seite antwortet HTTP 200. Das ausgelieferte Bundle enthält
Regelbereich, kombinierte Filterquellen und Mappingübersicht; `rule-category`
ist nicht mehr enthalten. Vorübergehendes HTTP 503 während des Rollouts ist beendet.

Lokal bestanden: Backend-/Frontendbuild, Lint, 107 PostgreSQL-Prüfungen plus
1.152 Standardfiltervergleiche, 47 Profilprüfungen, HTTP/MCP/SignalR/KI-Integration
sowie Browsertests für Regeln, Mapping und Ziele/Meine Aufgaben. Nach der letzten
Ergänzung (Regelbereich auch bei manueller Erstzuweisung speichern) wurde die
Service-/HTTP-/KI-Integration erneut erfolgreich ausgeführt.

Grenze der Live-Abnahme: Ein automatisierter Live-Browserstart wurde von der
Freigabeprüfung mit „blocked by policy“ abgelehnt. Die angemeldeten Live-UI-Flows
wurden deshalb nicht visuell abgenommen. Das externe Entra-Login wurde nicht
durch lokale Keycloak-Passwortauthentifizierung ersetzt. Webseitenzugang liegt
auf ausdrücklichen Benutzerauftrag nur lokal per Windows-DPAPI verschlüsselt;
keine Credentials oder Tokens im Repository. Der technische Rollout und die
lokalen Browserprüfungen sind davon unabhängig bestätigt.

IdentityPlattform wurde separat auf Helm-Revision **130 / deployed** ausgerollt,
einschließlich Runtime-Inventurkorrektur und Namenssuche. Kein Shared-Paket geändert.
Publikationsbeleg im Plattformrepo unter
`artifacts/app-publications/sales-plattform/ac8c895d-dce9-4028-b792-d553adbe0d50/`.

## Konsolidierter Regel- und Zuordnungsstand (28.11.2026)

Implementiert und lokal geprüft: Regeln besitzen `displayName`, Beschreibung und
Definition; Regelcode ist die Kategorie und stabiler Filter unter „Meine Aufgaben“
mit Anzahl. Zusätzliche Kategorie-/Titelwahl entfällt. Bestandskunden und Rest /
Akquise sind separate Bereiche. Bestandskunde = Kunde mit mindestens einem nicht
gelöschten `won`-Deal, auch bei weiteren offenen Deals. Dieser Filter gilt außerhalb
aller ODER-Gruppen. Bestand wird unabhängig von Profilen erzeugt und explizit dem
über CRM-Kundenbesitzer eindeutig gemappten Plattformmitglied zugewiesen; Akquise
benutzt wirksame persönliche Ziele bzw. vorrangige aktive Zeitraumziele.

Aufgabenziel `customer`, `deal`, `lead`, `work-item` ist unabhängig von Filterquelle
`target`, `customer`, `deal`, `lead`. Verknüpfung über CustomerId; Bedingungen auf
dieselbe Quelle in einer UND-Gruppe müssen denselben Datensatz erfüllen. Vorschau,
Ausführung und KI-Werkzeuge nutzen dieselbe validierte Definition, kein freies SQL.
Alte gespeicherte Definitionen werden unter Tenant-Lock mit ihren bisherigen
Filtern in das neue Format überführt; Aktivstatus und individuelle Änderungen
bleiben erhalten. Historische Mengen für Bestandskunden werden nicht angewandt.

CRM-Mapping: Plattform links, CRM rechts, darunter Paartabelle; Neu/Bearbeiten/
Löschen sowie beide Listen ohne Zuordnung. Eindeutige verifizierte Zuordnung ist
der Aufgabenempfänger, keine zusätzliche Rollenbestätigung. Mehrere CRM-Benutzer
je Plattformbenutzer sind erlaubt; ein CRM-Benutzer nur einmal, auch bei Rennen.
Alte Konflikte werden angezeigt und bis zur Bereinigung nicht verteilt. Fehlende
Mitgliedschaft wird beim Bearbeiten/Speichern gegen die Plattform verifiziert.
Zuweisungen werden bei Änderungen und spätestens stündlich nachgeführt; abgeschlossene
Aufgaben bleiben historisch. Bei Wechsel der Kundenklasse werden offene explizite
Regelaufgaben des alten Bereichs aufgelöst. Schutz „ein Ziel pro Tag“ bleibt erhalten.

Prüfungen: 107 PostgreSQL-Regel-/Zuweisungsprüfungen plus 1.152 Vergleiche der alten
Standardbedingungen, 47 Profilprüfungen, HTTP-/MCP-/SignalR-/KI-Integration und
Browserabläufe für Regeln, Ziele/Meine Aufgaben und Benutzerzuordnung bestanden.
Backend-/Frontendbuild erfolgreich; bekannte Bundlegrößenwarnung. Neue Migration
`SeparateTaskRuleScopes` zusammen mit `TrackAssignmentRule` und
`ReconcileCustomerOwnership` ausrollen. Veröffentlichung und Live-Nachweis folgen
in einem eigenen Eintrag; ältere „offen“-Abschnitte unten sind Historie.


## Eindeutige CRM-Benutzerzuordnungen (28.11.2026, lokal)

Backend verhindert zweite Plattformzuordnung desselben CRM-Benutzers unabhängig
von der Rolle, auch bei konkurrierenden Aufrufen. Editor sperrt belegte CRM-Benutzer;
alte Konflikte sind sichtbar, bleiben für bewusste Bereinigung erhalten und
werden vom Aufgabenabgleich nicht verteilt. Wechsel ersetzt die bisherige
Zuordnung ohne Vertretungskopie. Backend-/Frontendbuild und PostgreSQL-/Browser-
Prüfungen bestanden. Keine neue Migration; Backend und Frontend ausrollen.
Noch kein Deployment in diesem Arbeitsschritt durchgeführt.

## Zuordnungen auf einen Blick (28.11.2026, lokal)

Neue kompakte Übersicht mit zwei Listen ohne Zuordnung und bestehender
Zuständigkeitstabelle. Editor im Dialog: Plattform links, CRM rechts; Neuanlage,
Vorschläge, Bearbeiten und Löschen. Backend unterstützt atomaren Paaraustausch
beim Bearbeiten, bestehende Daten bleiben bei Validierungsfehlern erhalten.
Backend-/Frontendbuild, Browserabläufe auf Desktop/Mobil und PostgreSQL-
Integration einschließlich Bearbeitung/Fehlererhalt bestanden. Für diesen Stand
Backend und Frontend neu ausrollen; noch kein Deployment durchgeführt.

## Eigenständige Zuordnungsseite mit Benutzerauswahl (28.11.2026, lokal)

Echte Plattformbenutzerauswahl, direkte Vorschlagsaktionen, Suche, Statusfilter
und Übersichtszähler implementiert. Hauptnavigation neben Teams. Generischen
Mapping-Editor aus dem Manifest entfernt, vorhandene Store-Werte bleiben bestehen.
Backend-/Frontendbuild und Browserprüfung inklusive Auswahl ohne E-Mail-Eingabe,
direkter Zuordnung, Suche, Mehrfachzuordnung, Rollenwechsel und Mobilansicht bestanden.
Backend/Frontend ausrollen und Manifest neu registrieren; kein Deployment in
diesem Arbeitsschritt durchgeführt.

## Bestandskunden-Zuweisungsabgleich (28.11.2026, lokal)

Implementiert: verifizierte Membership-ID und Rolle im Owner-Mapping,
persistierte Empfängerwechsel/ungeklärte Zuständigkeit, Vertreteranzeige,
atomare CRM-Änderungssignale und minütlicher Shared-Job mit stündlichem
Sicherheitsabgleich. Backend, Frontend und Migration
`20261128180459_ReconcileCustomerOwnership` gemeinsam ausrollen. Bisherige
Mappings bleiben lesbar, benötigen aber einmalige Rollen-/Mitgliedschaftsbestätigung
in „CRM-Benutzerzuordnung“. Fehlende Bestätigung hält Aufgaben zur Klärung zurück.
Noch kein Deployment durchgeführt. Die harte Trennung der Regelgenerierung
Bestandskunden/Akquise ist von diesem Zuweisungsabgleich nicht umgesetzt.

Geprüft: Backendbuild, Frontend-Typprüfung/Build; PostgreSQL-Regel-/Zuweisungstests
(92 Prüfungen plus 1.152 Kategorievergleichsfälle); echte Service-/HTTP-/MCP-Tests
für bestätigte primäre Zuordnung, Vertretersicht, fehlende Zuständigkeit,
unveränderte erledigte Aufgaben, Ereignissignal, stündlichen Wiederanlauf,
Idempotenz, Transaktionsrollback und Tenant-Isolation. Browserprüfung für
Mappingrollen, Mehrfachzuordnung, Entfernen, Mobilansicht und Adminschutz bestanden.
Frontend meldet weiterhin die bekannte Bundlegrößen-Warnung.

## Mehrfachzuordnungen für CRM-Vertretungen (28.11.2026, lokal)

Mehrfachauswahl, ergänzendes Speichern und paarweises Entfernen implementiert.
Arbeitsliste und einzelne Vorgangsaktionen berücksichtigen die gesamte gültige
CRM-Besitzermenge. PostgreSQL-Integration prüft Mehrfachspeicherung, Wiederholung,
Ergänzung, ungültige Auswahl, Löschung eines Paars, Verbot mehrdeutiger Alt-Löschung,
Adminrechte und Arbeitslistensicht einschließlich inaktiver/entfernter Besitzer.
Browserprüfung für Auswahl zweier Besitzer und Erhalt des zweiten beim Entfernen
des ersten bestanden. Backend-/Frontendbuild bestanden (bekannte Bundlewarnung).
Bestehendes Mappingformat bleibt gültig. Kein Deployment und keine produktiven
Zuordnungen geändert; Backend und Frontend gemeinsam aktualisieren.

## Namensvorschläge für CRM-Benutzerzuordnung (28.11.2026, lokal)

Adminroute/-menü, lesender Vorschlagsendpoint und Auswahl-/Speicheroberfläche
ergänzt. Backendbuild ohne Warnungen/Fehler und Frontendbuild (Bundlewarnung)
bestanden. SalesStrategy-Prüfungen enthalten vollständige Namen, Reihenfolge,
Akzente, E-Mail, doppelte Namen, konkurrierende CRM-Treffer, bereits zugeordnete
Benutzer und fehlende Nachnamen. OwnerMappingsBrowser prüft Mehrdeutigkeit,
Auswahl ohne Schreiben, explizites Speichern, Aktualisieren, Entfernen, mobile
Ansicht, Verzeichnisfehler und Adminanzeige. Bestanden mit synthetischen Daten;
keine Prüfung oder Änderung produktiver Benutzerzuordnungen. Backend und Frontend
müssen aktualisiert werden; kein Deployment in dieser Änderung.

## Quellenwechsel bestehender Regeln (28.11.2026, lokal)

Frontend- und Backendsperre zwischen Zuordnung und Erzeugung entfernt. Backend
erhält Zuweisungen und bereinigt alte unverteilte Erzeugungsvorgänge; Regelcode
bleibt erhalten. 76 PostgreSQL-Prüfungen plus 1.152 Kategorievergleiche bestanden,
einschließlich Wechsel in beide Richtungen und Bestandsschutz. Browserprüfung
für Quellenwechsel, Filter-/Vorschaureset und inaktives Speichern bestanden.
Frontendbuild bestanden mit bekannter Bundlewarnung. Backend und Frontend müssen
gemeinsam aktualisiert werden; kein Deployment in dieser Änderung.

## Modaler Regel-Editor (28.11.2026, lokal)

Inline-Editor durch nativen Dialog für Anlegen/Bearbeiten ersetzt. Browserprüfung
für showModal, Anfangsfokus, Escape, Fokusrückgabe, mobile Grenzen und bestehenden
Speicher-/Vorschau-/Aktivierungsablauf bestanden. Frontendbuild bestanden mit
bekannter Bundlewarnung. Frontend-Deployment erforderlich; nicht ausgeführt.

## Regelaktionen außerhalb des Bildschirms korrigiert (28.11.2026, lokal)

Regelseite: Grid-Mindestbreite und Tabellen-nowrap korrigiert, mobile Zeilen
gestapelt, Aktion „Bearbeiten“ statt „Öffnen“. Browser prüft lange Beschreibungen
und erreichbare Anlegen-/Bearbeiten-Schaltflächen bei 1440 und 390 px, einschließlich
Editor/Vorschau/Aktivierung. Bestanden; Frontendbuild mit bekannter Bundlewarnung.
Frontend-Deployment erforderlich, in dieser Änderung nicht ausgeführt.

## Fachmodell und technische Selbstkorrektur des Assistenten (28.11.2026, lokal)

Gemeinsames Fachmodell für Chat/MCP, Quellsemantik und Grenzen im Werkzeugkatalog,
4096 Ausgabetokens auch für strukturierte Aufrufe, präzise Regelvalidierung mit
begrenzter Fehlerrückgabe ans Modell. Optionale ruleId bei Neuanlage korrigiert.
PostgreSQL-/MCP-/SignalR-Integration mit synthetischem Modell prüft die Kette
Katalog lesen → fehlerhafte Definition → konkrete Validierungsantwort →
korrigierter Bestätigungsvorschlag für source/category/Filterfeld. Kein implizites
Speichern/Aktivieren. Alle vier MCP-Prompts liefern das gemeinsame Fachmodell.
72 Regelprüfungen plus 1.152 Kategorievergleiche bestanden. Kein Deployment und
keine Live-Abnahme des konfigurierten Modells; die Tests belegen den technischen
Vertrag, nicht die zuverlässige Befolgung der Anleitung durch das reale Modell.

## KI-Regelauftrag ohne Empfängerabfrage (28.11.2026, lokal)

Folgekorrektur: Quellen/Kategorien direkt im KI-Werkzeugschema beschrieben;
keine Rückdelegation von source/category/groups an den Benutzer. SalesStrategy-
Integration prüft die tatsächlich gebundenen Schema-Beschreibungen und die
Anleitung; bestanden. Weiterhin lokal, ohne Prüfung am produktiven Modell.

Chat-/MCP-Anweisungen und Regelwerkzeuge trennen die Regelanlage explizit von
Empfängerplanung; Priorität 0–100 statt erfundener Skala 1–5. Regeldatenmodell
hat weiterhin keine Team-/Personenzuweisung. SalesStrategy-Integration mit
synthetischem Modell bestanden, einschließlich Prüfung der tatsächlich an das
Modell übergebenen Anweisungen. Keine Live-Modellprüfung und kein Deployment.

## Regelanwendung über Mitarbeiter- und Zeitraumziele (28.11.2026, lokal)

Die automatische Anwendung ist auf aktive Regeln aus wirksamen Zuweisungen
begrenzt. Mengen werden je Regel gezählt; Profile und KI-Tagespläne können
beliebige vorhandene Regeln verwenden. Alte Kategorieziele bleiben kompatibel.
Backend und Frontend gemeinsam ausrollen; kein Deployment in dieser Änderung.
Die bereits vorgesehene Migration TrackAssignmentRule bleibt erforderlich;
die Zielumstellung benötigt keine weitere Migration.

Geprüft: Backendbuild ohne Warnungen/Fehler, Frontendbuild (bekannte Bundlewarnung),
47 Profilprüfungen, 72 PostgreSQL-Regelprüfungen plus 1.152 Kategorievergleiche.
Enthalten sind fehlende Zuweisungen, zukünftige/abgelaufene/deaktivierte Zeiträume,
Zielgruppenübersteuerung, Rückkehr zum persönlichen Profil, getrennte Mengen
für Regeln derselben Kategorie und wiederholte Läufe. Browserprüfung mit fünf
Regeln inklusive eigener Regel, Profilkopie und Regelfiltern bestanden.
KI-/MCP-Integration mit synthetischem Modell und PostgreSQL bestanden.

## Startseite mit Regeltiteln (28.11.2026, lokal)

Neue persönliche Overview-API, Regelfilter in „Meine Aufgaben“ und gespeicherte
Regelherkunft bei Erstzuweisung. Additive Migration
`20261128115356_TrackAssignmentRule` ergänzt `sales_task_assignments.RuleCode`;
Anwendung durch den bestehenden EF-Startup. Sales-Backend und -Frontend
gemeinsam ausrollen. Kein Deployment und keine Änderung produktiver Daten.
Frontendbuild und Browsertest bestanden, einschließlich zweier Regeln derselben
Kategorie, getrennter Filterung, Zähler, leerer Regel und Rückkehr zu allen Aufgaben.
58 PostgreSQL-Prüfungen einschließlich Migration, gespeicherter Regelherkunft,
Umbenennung, inaktiver/leerer/fehlender Regeln sowie Zählerpartition bestanden.
Die 1.152 Kategorievergleiche und der MCP-/Chat-Integrationstest einschließlich
Regelherkunft bei manueller Zuweisung bestanden ebenfalls. Testcontainer entfernt.

## Aufgabenregeln über KI und MCP (28.11.2026, lokal)

Sieben zusätzliche Werkzeuge und Prompt `sales_task_rules` sind im bestehenden
Chat/MCP registriert. Backend sowie Frontend mit neuem Beispieltext benötigen
einen Sales-Rollout; keine Migration, kein Shared-Paketupdate, keine neuen
Credentials. Es wurde nichts live angelegt, aktiviert oder deployt.

Bestanden: `tests/SalesStrategy` mit synthetischem Modell und echtem
MCP-/SignalR-Transport gegen isoliertes PostgreSQL. Geprüft sind Katalog ohne
Seiteneffekte, ungespeicherte Vorschau, Anlage/Bearbeitung, getrennte
Aktivierung/Deaktivierung, Mandantenadminprüfung, andere Benutzer, Replay,
veraltete Vorschläge und die Chat-Bestätigung samt verborgenem Approval-Token.
Die CI setzt dafür `SALES_CHAT_TEST_POSTGRES` auf ihren isolierten Testservice.
Zusätzlich bestanden die 52 Regel-/Defaultprüfungen, 1.152 Vergleiche der
Standardzuordnungen sowie der Frontendbuild. Bestehende Vite-Bundlewarnung.
Keine Live-Abnahme mit einem produktiven Modellanbieter.

## Standard-Zuordnungen als DB-Defaults (28.11.2026, lokal)

Die vier Kategorie-Zuordnungen werden beim ersten Regelkatalogzugriff bzw.
Verteilungslauf mandantenbezogen automatisch gespeichert. Titel, Beschreibung,
Priorität und Definition werden danach aus der DB gelesen. Seeding ergänzt
nur fehlende Regeln. Kein direkter Live-DB-Schreibzugriff, kein Deployment;
Sales-Backend und Frontend müssen gemeinsam aktualisiert werden.
Backendbuild, Frontendbuild, 48 bestehende Zielprofilprüfungen sowie der
Regel-Editor-Browsertest einschließlich Standardanzeige und Zuordnungsvorschau
bestanden. Die Standardprädikate wurden in 1.152 Kombinationen mit der
bisherigen Kategorie-Switchlogik verglichen; alle stimmen überein.
52 PostgreSQL-Prüfungen bestanden, darunter Default-Erstanlage, Wiederholung,
Ergänzung fehlender Regeln, Erhalt eigener Änderungen und Deaktivierungen sowie
tatsächliche Verteilung anhand bearbeiteter DB-Definitionen ohne doppelte
WorkItems. Sales-Chat-/MCP-Prüfungen ebenfalls erfolgreich. Testcontainer
anschließend entfernt; keine produktiven Daten verändert.

## Aufgabenregel-Editor (28.11.2026, lokal)

Neuer Navigationspunkt `/task-rules`, API `/api/task-rules`, Speicherung in der
bestehenden Regeltabelle. Auswertung im vorhandenen Verteilungsjob, keine
neue Migration und kein Shared-Paketupdate. Benötigt Sales-Backend und -Frontend
aus diesem Quellstand. Keine Regel wurde live angelegt oder aktiviert;
kein Deployment in dieser Umsetzung.

Prüfung mit isoliertem PostgreSQL auf Port 55441:
`dotnet run --project tests/TaskRules/TaskRules.csproj` (synthetische Daten).
Testdatenbank `sales_rules_test`, Benutzer postgres, ausschließlich synthetisches
Testpasswort `synthetic-rules-test`. Die CI stellt dafür einen eigenen
PostgreSQL-Service bereit. Browser: `node tests/TaskRulesBrowser.mjs` mit
synthetischer API, einschließlich UND/ODER, Entwurf, Vorschau, Bestätigung,
Aktivierung/Deaktivierung, Bearbeitung, Mobilansicht und Leseberechtigung.
Live-CRM, reale Mandantenregeln und der Online-Joblauf bleiben separat abzunehmen.

Lokal bestanden: 44 PostgreSQL-Prüfungen einschließlich echter SQL-Ausführung,
Mandantentrennung, Vorschau-Nachweisen, konkurrierender Bearbeitung,
Lebenszyklus, Tagesverteilung und priorisierter Stapelverarbeitung über 500
Treffer. Regel-Editor-Browsertest, bestehender Zielprofil-Browsertest und
Frontend-Produktionsbuild bestanden. Vite meldet weiterhin die bekannte
Bundle-Größenwarnung.
Zusätzlich bestanden: 48 bestehende Zielprofil-/Verteilungsprüfungen,
458 synthetische Zoho-Webhook-Prüfungen, Sales-Chat-/MCP-Prüfungen und zehn
Navigations-/Reporttests. Die isolierte PostgreSQL-Testinstanz wurde nach
Abschluss wieder entfernt.

## Deploymentbedarf zur Übergabe (28.11.2026)

„0 / Ausstehend“ in der Plattform-Runtime-Übersicht ist durch die bisherige
Namespace-Begrenzung der Plattform-Inventur erklärbar. Die lokale Korrektur
in IdentityPlattform braucht einen Plattform-API-Rollout; ein erneutes Sales-
oder Board-Automation-Deployment ist dafür nicht erforderlich. Der aktuelle
Live-Zustand wurde in dieser Übergabe nicht erneut geprüft.

Die separaten lokalen Sales-Änderungen an Vertriebschat, MCP und Aufgabenplanung
brauchen einen eigenen Rollout nach der Plattform, da die Namenssuche deren
neuen Mandantenmitglieder-Endpunkt verwendet. Commit/Push sind keine
Deploymentbestätigung. In dieser Übergabe wurde kein Deployment ausgeführt.

## App-eigene Jobs online bestätigt (26.11.2026)

Plattform-Revision **128** und Sales **Generation 14** wurden ausgerollt.
Backend und Frontend auf `ax42-1` waren mit den veröffentlichten Digests
bereit. Das Backend hat `20261126170000_AddApplicationJobs` per EF beim
Start angewendet. Die App-Datenbank enthält sechs übernommene
Zeitplan-Konfigurationen und **1.640 historische Läufe**.

Der appseitige Lauf von `crm-webhook-processing` war um **16:30 Uhr**
(Europe/Berlin) erfolgreich. Er meldete null verarbeitete und null
fehlgeschlagene Ereignisse. Der übernommene Zeitplan steht auf
`*/5 * * * *`. Unter **Jobs** können Tenant-Admins auf einen Minutentakt
`* * * * *` umstellen. Der Minutentakt ist der Startwert für neue
Mandanten ohne gespeicherten Zeitplan. Shared `0.1.103`, React `0.1.73`.

Die Sales-Frontend-Builds, 453 synthetische Zoho-Webhook-Checks,
50 Zielprofilprüfungen mit PostgreSQL und der Browsercheck für Zielprofile
und „Meine Aufgaben“ waren erfolgreich. Die folgenden lokalen Statusangaben
sind historische Zwischenstände.

## Zoho als führende Aufgabenoberfläche (lokal)

„Meine Aufgaben“ verlinkt vorhandene CRM-Aufgaben direkt und zeigt ihren
eingelesenen Status. Sales hat keine Eingabefelder zur Aufgabenbearbeitung.
Der CRM-Import speichert die Erledigung einer verknüpften Zuweisung über die
additive Migration `20261126141443_TrackCrmTaskCompletion`. Weitere Änderungen
am bereits erledigten CRM-Task verschieben den Erledigungszeitpunkt nicht.
Der Job `crm-webhook-processing` erhält den einstellbaren Standard
`* * * * *`. Die kompatible IdentityPlattform muss vor der App aktualisiert
werden, da sie die bisherige feste Zeitplanung in einen Tenant-Zeitplan überführt.

## Eigenständiger Fünf-Minuten-Hook-Import (lokal)

Live blockierten verwaiste Broker-Aufträge den vorhandenen Fünf-Minuten-Lauf
von `crm-subscription-maintenance`. Nach DB-Abgleich wurden 100 Aufträge ohne
Joblauf gesichert. Der anschließende Hook-Lauf importierte alle 14 wartenden
Ereignisse ohne Fehler. Der neue feste Job `crm-webhook-processing` trennt den
Import lokal von Registrierung und Renewal. Die Plattformkorrektur behält
terminal markierte Laufdatensätze bei Cleanup, damit verspätete Nachrichten
bestätigt werden können. Beide Codekorrekturen warten auf Rollout.

## Zeitraumziele bearbeiten und deaktivieren (lokal)

Die Migration `20261126131122_ManageSalesTaskPeriods` ergänzt Revision und
Deaktivierungszeitpunkt beim bestehenden EF-Startup. Aktive und geplante Ziele
können unter „Zielprofile“ bearbeitet oder deaktiviert werden. Deaktivierte
Zeiträume bleiben sichtbar und geben ihre Daten für Ersatzvorgaben frei.
Der Verteilungsjob ignoriert deaktivierte Ziele. Noch nicht online ausgerollt.

## Aufgabenverteilung nach Branche und Zeitraum (lokal)

Migration `20261126111101_AddSalesTaskPlanning` läuft beim Backendstart. Für
Bestandsleads übernimmt der nächste CRM-Vollimport die in Zoho gepflegte Branche.
Der Jobkatalog ergänzt `sales-task-distribution`, fester Takt alle 15 Minuten.
Der Job verteilt bereits vorliegende offene Sales-Vorgänge und ändert keine
CRM-Zuständigkeiten. Ein Zeitraumziel gilt für die bei Erfassung berechtigten
Sales-Benutzer. Bereits ausgegebene Aufträge bleiben bestehen und zählen für
die Tagesmenge, wenn sie zum aktuellen Branchenfilter passen. Eine noch offene
Zuweisung verhindert weitere Zuweisungen desselben Zielvorgangs.
„Meine Aufgaben“ ist die neue Startseite. Dieses Update ist noch nicht online.

## Zielprofile mit direkter Stückzahl (lokale Korrektur)

Nach Benutzerkorrektur zeigt die Seite pro Aufgabentyp nur die Anzahl pro Tag.
Die API akzeptiert Profile ohne Zeitanteile, Kapazität und Planminuten. Die
Korrektur braucht keine EF-Migration und ist noch nicht online ausgerollt.

## Aufgabenzielprofile als Generation 10 ausgerollt (26.11.2026)

Neue Seite `/task-goal-profiles`, Navigation „Zielprofile“, API
`/api/task-goal-profiles` und additive Migration
`20261126070435_AddTaskGoalProfiles`. Anwendung durch den vorhandenen EF-Startup,
kein separater Migrationsjob. Publikation `96388003-1296-4e92-b6b5-54ea0390a8b7`
wurde nach Wiederherstellung des vorherigen Router-Digests als Generation 10
angenommen. Beide Sales-Rollouts bestätigt. EF-Historie und beide Tabellen im
zentralen PostgreSQL bestätigt. Die öffentliche Seite liefert HTTP 200 und das
Frontend enthält die Zielprofile. Eine angemeldete Live-UI-Abnahme steht aus.

Prüfungen: 27 InMemory- und 29 PostgreSQL-Checks (einschließlich wiederholter
Migration, Tenant-Isolation, tenantgebundenem Fremdschlüssel, Autorisierung und
Bearbeitungskonflikten); nativer Chrome-Test für Erfassung, Liste, Vorschläge,
manuelle Mengen, Kapazitätshinweis, Bearbeitung, Validierung, Suche, Lesesicht,
Ladefehler und Konfliktanzeige. Frontend-Produktionsbuild und 10 Navigationstests
bestanden. Vite meldet weiterhin das große gemeinsame JavaScript-Bundle.
Mitarbeiterziele und Verteilungsjob sind noch nicht implementiert.

Reproduzierbar mit `dotnet run --project tests/TaskGoalProfiles`, für den lokalen
synthetischen PostgreSQL-Test zusätzlich `-- --postgres` (Port 55439,
Datenbank sales_team_test; Zugang ausschließlich synthetisch im Test).
UI: `node tests/TaskGoalProfilesBrowser.mjs`. Kein Live-CRM-Zugriff in diesen Tests.

## EF-Startup statt Schemajob (26.11.2026, Abnahme läuft)

Teams scheiterte nach frischer Anmeldung an PostgreSQL 42P01:
`sales_team_user_members` fehlte, obwohl die Migration
`20261125225434_AddSalesTeamUsers` im Backend kompiliert war.
Kein manuelles Nachholen der SQL-Migration: Benutzer verlangt automatisches
`Database.MigrateAsync()` beim Backend-Start durch die gemeinsame Library,
identisch zentral und On-Prem, ohne Migrationsjob.
Sales verwendet dafür Shared 0.1.102. Fehler verhindern Betriebsbereitschaft.
Die Plattform muss die neuen Startverbindungen vor dem Sales-Update unterstützen.
Rollout und tatsächlich angewendete EF-Historie separat nachweisen.

## Hook-Reparatur und Rollout (26.11.2026)

Zentraler Befund: mehrere Tausend wartende Ereignisse, 16 abgelaufene
Registrierungen mit gespeichertem Status active. Zwei Crawl-Zeitpläne zeigten
noch auf die entfernte OnPrem-Installation; gezielt auf zentrale Platzierung
zurückgesetzt. Ein neuer zentraler Crawl wurde eingeplant. Seine Ausführung
war durch alte Broker-Nachrichten ohne zentralen Joblauf blockiert (Start 403).
219 nachweislich verwaiste Nachrichten wurden nach erneutem DB-Abgleich per
bestätigter Veröffentlichung in eine dauerhafte Quarantäne-Queue verschoben.
Kein Queue-Purge und keine vorgetäuschte erfolgreiche Verarbeitung.
Lokale Korrekturen für Users-Einzelimport und Ereignisstatus nach Fehler getestet;
453 Hookprüfungen, 34 Task-Payload-Prüfungen und Frontendbuild bestanden.
Generation 6 / Publikation fc1bf1e9-3913-4b82-be5f-1aa584c1b5f0 ausgerollt;
Backend-Rollout bestätigt. Enthält auch die zuvor lokal geprüfte Teamverwaltung.
Der erste vollständige Live-Hooklauf 1d2a125e-2440-4173-88ea-b6e6f45442dc
importierte 93 Ereignisse und beendete die fachliche Nachverarbeitung. Sieben
Fehler waren alte Test-IDs (z.B. 999/asdfasf), die Zoho mit 204/404 beantwortet.
Insgesamt danach 189 processed, 2732 queued, 12 failed. Der begrenzte Rückstauabbau
läuft alle fünf Minuten mit maximal 100 Ereignissen. Der öffentliche Callback
auf Port 443 antwortet auf einen leeren Testpayload korrekt mit 400.
Live bestätigt: alle 16 Registrierungen einschließlich Users und vier generierter
Module erneuert, gültig bis 02.12.2026, alle mit dem konfigurierten Callback auf
Port 443. Lauf 56af20b6-3ac8-45cc-b1b9-54bde1f8dd16 abgeschlossen mit Warnungen
zu nicht mehr verfügbaren Datensätzen; insgesamt 286 Ereignisse verarbeitet.

Zusätzlicher Live-Befund: jsonb-Formatierung führte beim Aufgabenvergleich zu
erneuten PUTs unveränderter Tasks. Typisierter Projektionsvergleich korrigiert;
45 Task-/Projektionsprüfungen und 453 Hookprüfungen bestanden. Generation 7,
Publikation 6978b5d7-32d8-403a-98e8-516354923dbe, enthält diese Korrektur.
Generation 7 live bestätigt: Backend und Frontend 1/1 bereit. Lauf
029ac7e4-4c40-4357-b345-06da3b3d830f vollständig abgeschlossen in rund 24 Sekunden:
99 Datensätze erfolgreich gelesen, ein nicht mehr verfügbarer Datensatz (204).
Aufgabenabgleich: 1027 unverändert, 0 Updates, 0 neue Tasks; keine PUT-Requests
mehr. Fünf bereits bestehende Aufgabenanlagen bleiben von Zoho mit INVALID_DATA
für Feld id abgewiesen; keine Referenzen geraten oder Datensätze gelöscht.
Endstand der Prüfung: 385 processed, 2535 queued, 13 failed. Alle 16 Channels
gültig; Rückstauabbau alle fünf Minuten. Die fünf Aufgabenfehler und nicht mehr
abrufbare Ereignis-IDs sind weiterhin sichtbare Datenbereinigungsfälle.
Ein neuer von Zoho selbst ausgelöster Callback nach der Erneuerung wurde nicht
gesondert provoziert; belegt sind Registrierung, öffentlicher Empfangsweg und
Verarbeitung der bereits vorliegenden echten Ereignisse.

## Teams lokal geprüft, Arbeitslisten-403 offen (26.11.2026)

Teamübersicht und Teameditor sowie additive Datenbankmigration sind lokal
implementiert. 20 Backendprüfungen bestanden mit InMemory und PostgreSQL 17
(vollständige Migration in einer isolierten Testdatenbank). Browserprüfung für
Erfassung, Liste, Bearbeitung, Mitgliederentfernung, Suche und Lesesicht bestanden;
13 Navigations-/URL-Prüfungen bestanden. Kein Publish und keine Live-Migration.

Benutzer meldete nach der zentralen Rückstellung 403 auf der Arbeitsliste.
URL und Router sind zentral, Anfrage erreicht das Sales-Backend und wird dort
mit 403 abgewiesen. Tenant-Mitgliedschaften, Sales-Zuweisungen sowie effektive
tenantgebundene Keycloak-Rollen sind aktiv. OIDC-Client und Backend-Client sind
sales-plattform. Zentraler Migrationsblock ist weiterhin aufgehoben. Das Ergebnis
einer erneuten Benutzeranmeldung steht aus; Fehlerursache und Behebung sind nicht
bestätigt. Die bisherige HTTP-200-Prüfung betraf nur die öffentliche App-Shell.

## OnPrem-Test zurückgestellt (25.11.2026)

Auf Benutzerauftrag läuft Antonios Sales wieder über die zentrale Umgebung.
Die OnPrem-Leerinstallation d777a544-5d14-4417-8f66-a5fa43e69000 wurde regulär
stillgelegt (Removed, keine App-Pods/Deployments oder gültigen Prozessleases).
Kunden-VM, PostgreSQL, Vault und PVCs bleiben erhalten; kein Rückimport und keine
Löschung der OnPrem-Testdaten. Der zentrale Bestand war nie übertragen worden.
Seine migrationsbezogene Schreibsperre und die OnPrem-Platzierung sind aufgehoben.
Details und begrenzte Betriebsskripte im IdentityPlattform-Repository unter
docs/ki-kontext.md und artifacts/sales-return-*.sql.

Geprüft: zentraler App-Grant aktiv, Backend/Frontend 1/1 bereit, Einstieg
https://176.9.57.203:3003 HTTP 200 (curl -k); Bestandszählung vor/nach Rückstellung
unverändert: 703 Kunden, 263 Leads, 366 Deals. Browserlogin und fachliches
Schreiben nicht live geprüft. Keine App-Codeänderung oder Veröffentlichung.


## Lokalen Arbeitsstand veröffentlichen (25.11.2026)

Die frühere clean-main-/origin-main-Voraussetzung gilt beim App-Deploy nicht
mehr: deploy-all aktiviert WorkingTree. Auch deploy-remote bei Sales benutzt
diesen Weg. Der direkte Publisher bietet -WorkingTree explizit an; CI und
Publisher ohne diesen Schalter behalten ihre bisherigen Commit-Prüfungen.

Ein unveränderter Snapshot übernimmt die aktuellen Bytes aller getrackten
und neuen nicht ignorierten Dateien; Löschungen werden berücksichtigt.
Git-ignorierte neue Dateien (z.B. lokale Secrets und Buildausgaben) fehlen.
Links/Junctions werden abgelehnt. Weder Index noch Commit/Branch/Remote werden
verändert. Snapshot-ID und zusätzlicher SHA256-Inhaltsnachweis stehen im Beleg,
SourceKind=working-tree und BaseCommit kennzeichnen die Herkunft. Das bestehende
Wire-Feld sourceCommit transportiert in diesem Modus die Snapshot-ID, keinen
Git-Commit. Alte Portalansichten nennen dieses Feld noch Commit; für lokale
Snapshots ist das eine bekannte Beschriftungsgrenze. Image-Label source-kind
kennzeichnet den Modus ebenfalls. Kopie und erneute Quellenprüfung verhindern
Veröffentlichung eines während des Builds veränderten Arbeitsstands.

Bauen, Registry-Push und technische Plattformmeldung bleiben derselbe Ablauf;
keine GitHub Actions, kein Commit/Push erforderlich. Die Plattform entscheidet
über die verwalteten Instanzen; Online-Target ist kein Instanzfilter. Ein neuer
angenommener Sollstand ist noch keine abgeschlossene Live-Abnahme.

Geprüft: Snapshot-Test (Änderungen, neue/ignorierte/gelöschte Dateien, stabiler
Hash, unveränderter Index), beide App-Deploy-Vertragstests, native zentrale
Publication-Tests und beide Release-Candidate-Tests. Aufmass-Preview mit
uncommittetem WorkingTree bestanden. End-to-End-Publish noch zu prüfen.


## Deploy integriert Publish (25.11.2026)

Online-Aufrufe von `deploy-all.ps1` verwenden jetzt den zentralen Publisher
mit Phase Apply: lokal bauen, Images veröffentlichen und Release an die
Plattform melden. `deploy-remote.ps1` delegiert an denselben Einstieg; der alte
SSH-/sudo-Basis-Rollout wird nicht mehr aufgerufen. Keine GitHub Actions.
Ohne Zielangabe gilt Online-Publish; ax42-1 / ax42-1 / dev bleibt als bisheriger
Aufruf kompatibel. Diese Angaben filtern keine Instanzen; deren Platzierung
und Aktualisierung steuert die Plattform. Abweichende Ziele sowie SSH-, Tag-,
Installations- und Clusteroptionen werden online ausdrücklich abgelehnt.
`-Target local` und der lokale Rebuild bleiben beim Entwicklungsweg.
Preview, NoCache und ReceiptDirectory werden weitergereicht. Publisherfehler
brechen ab, ohne Fallback auf Basis-Deployments. Nach Publish wird keine
abgeschlossene öffentliche Live-Abnahme behauptet.

Hintergrund: Bei AufmassApp aktualisierte der alte Deploy nur Basis-Container,
während öffentlich verwendete verwaltete Instanzen auf ihrem alten Image
blieben. Sales verhindert diesen getrennten Online-Weg nun ebenfalls.
Der Publisher verlangt unverändert clean main gleich origin/main. Kein Commit,
Push oder tatsächlicher Sales-Publish im Rahmen dieser Anpassung.

Nachweis: native Test-DeployPublication.ps1 bestanden (Standard, bisheriger
Online-Aufruf, Remote-Alias, Preview, lokaler Weg, Optionen, Fehlerweitergabe).
Echter deploy-remote-Preview zeigt sales-plattform, korrekte zentrale Image-
Repositories und SourceClean=False. Live-Rollout/Anmeldung nicht geprüft.


## Installationsfreigabe statt zentraler Drain-Sperre (10.11.2026)

Shared 0.1.101 ist veröffentlicht und wird jetzt eingebunden. Im Installationsmodus
gelten signierte Leases; die nur für zentrale Runtime-Instanzen geeignete
Drain-Sperre wird dort nicht mehr registriert. Sie hatte den abschließenden
crm-subscription-maintenance-Auftrag trotz gültiger Installation blockiert.
68 fokussierte Shared-Tests, nativer Sales-Release-Build (0 Warnungen/Fehler)
und 438 synthetische Zoho-Webhook-/Handoff-Checks sind erfolgreich. Rollout folgt;
dieser Eintrag ist noch kein Nachweis eines abgeschlossenen Umzugs.

Antonios bestehender Umzug 6385aa00-a97e-468f-96af-8c6ebdf09db5 steht in
FinalizingApp: Daten geprüft und Ziel aktiviert. Quelle bleibt gesperrt und
erhalten. Der Benutzer hat inzwischen autonome Reparaturen und Wiederholungen
dieses Umzugs ausdrücklich erlaubt; keinen neuen Umzug oder Reset starten.

## Zentralen Bestand nach OnPrem übernehmen (09.11.2026, Sales deployed)

Quellstand `1e8d672114c0f29e254f4fb9f4c32e33dbebadaa` ist auf main gepusht,
lokal veröffentlicht und durch Identity als Generation **2 / Current** bestätigt
(Release `867d6582-d068-4cd6-bf4f-03a563cab0a9`). Laufende Sales-Pods verwenden
die neuen veröffentlichten Digests und sind bereit. Identity ist Helm98/deployed;
beide zentralen Runtime-Agents sind aktualisiert. Technischer Publisher ist nach
Betreiberanmeldung eingerichtet und lokal verschlüsselt gespeichert. Belege im
Plattformrepo: `artifacts/app-publications/sales-plattform/central-20261109/`
und `artifacts/central-app-pods-verify.log`.

OnPrem-Live-Abnahme bleibt offen: Kundenagent-Update läuft als Pod, erreicht aber
Broker TCP 5671 noch nicht (VM-Egress 84.44.224.117; vorgelagerte Hetzner-Freigabe
prüfen). Kunde verlangt außerdem Klärung „nur über Portal erreichbar“ versus
öffentliche App mit Identity-Anmeldung. Keine Migration für Antonio gestartet;
Benutzer startet diese selbst über die UI. Details im aktuellen Plattform-KI-Kontext.

Backend referenziert Shared 0.1.99. ZohoHookHandoffService akzeptiert dessen
explizit bestätigte zentrale Quelle (CentralMigrationId), ohne eine Quellinstallation
zu erfinden. Alle bisherigen Prüfungen für Zielinstallation, Generation und
ausstehende Hooks bleiben bestehen. Die Plattform übernimmt vorher Geschäftsdaten,
Einstellungen, Geheimnisse und Jobhistorie; erst die bestätigte App-Übergabe beendet
den Umzug. Keine Kundenzuordnung/CRM-Hooks im Hintergrund zum Test verändern.
Der Benutzer startet Antonios Migration selbst in der Tenant-App-UI.
Build und PostgreSQL-Adapter-/Handoff-Tests bestehen; lokaler Rollout ist bestätigt,
der UI-Live-Test bleibt separat. Kein erfolgreicher Datenumzug
allein aus Paketveröffentlichung oder Build ableiten.

## Einheitlicher Publisher: Build fertig, Einrichtung und Annahme offen (06.11.2026)

Der Sales-Code `bc0f960b5454519bd98308ffae1903f185be8c46` ist committed und
auf `main` gepusht. Der gemeinsame `BuildPublish`-Schritt ist abgeschlossen:
Backend und Frontend sind veröffentlicht, der vollständige v3-Kandidat liegt
im Plattformrepository unter
`artifacts/app-publications/sales-plattform/20261106-unified/`.

Die kompatible Plattform ist aus
`067b95e74439f3a6e7c2c6dccaccb9a77d4452fa` als **80/deployed** bereitgestellt
und unabhängig live geprüft. Beleg im Plattformrepository:
`artifacts/deploy-unified-2026-11-06/platform-unified79-20261106031015/live-verification80-20261106035214.json`.
Die `79` im Ordnernamen bezeichnet die Ausgangsrevision.

Die einmalige technische Publisher-Einrichtung benötigt weiterhin eine reale
Adminbestätigung. Der bisherige Device-Versuch ist ohne Benutzerfreigabe
abgelaufen; keine Credentials wurden gespeichert. **Kein neuer `Notify` und
keine Generation 2 sind bestätigt; Generation 1 bleibt live.** Imagepush,
Publisher-Einrichtung, Plattformannahme und Appkonvergenz bleiben getrennte
Nachweise. Kundeninstaller- und fachliche Abnahme sind weiterhin offen.
Die folgenden älteren Rolloutnachweise bleiben als Historie erhalten.

Einmalig im Plattformrepository:

```powershell
.\deploy\Configure-ApplicationPublishers.ps1 -AppKey sales-plattform -Apply
# Ohne -AppKey werden Sales und Aufmass eingerichtet; -Rotate ersetzt bewusst.
```

Nur diese Einrichtung verlangt eine Betreiberanmeldung. Ein vorhandener
gültiger Zugang wird wiederverwendet. Nach erfolgreicher Einrichtung liegt
das appgebundene Clientsecret lokal mit Windows-DPAPI geschützt und für Actions als `APP_PUBLISHER_CLIENT_SECRET`
im Sales-Environment `application-release`. Der normale Publishweg benutzt
Client-Credentials und öffnet keinen Benutzerlogin. Im Operatorportal lässt
sich der Publisher sperren; laufende Apps und Daten bleiben dabei erhalten.

Im Sales-Solutionverzeichnis mit Windows PowerShell 7.4+, Node, Git/GitHub CLI
und Docker Desktop im Linux-Modus:

```powershell
.\publish-app.ps1                  # Vorschau ohne Veröffentlichung
.\publish-app.ps1 -Phase Apply     # Images veröffentlichen und Sollstand melden
.\publish-app.ps1 -Phase BuildPublish
.\publish-app.ps1 -Phase Notify -ReceiptDirectory '<Belegverzeichnis>'
```

Ein neuer Build verlangt sauberes `main` auf exakt `origin/main`; gebaut wird
aus einem temporären Gitarchiv. Der vorhandene GitHub-CLI-Zugang dient Paketen
und GHCR, der eingerichtete technische Publisher nur der Sollstandsmeldung.
Standardbelege liegen unter
`IdentityPlattform/artifacts/app-publications/sales-plattform/` und enthalten
keine Credentials. `Notify` wiederholt einen vorhandenen Kandidaten auch nach
weiteren Quelländerungen unverändert. Nach unklarer Antwort denselben Beleg
verwenden: Publikations-ID und erwartete Generation bleiben gepinnt, ein
inzwischen geänderter Sollstand wird nicht automatisch überschrieben.
Der bereits gebaute Quellstand `bc0f960` bleibt im Beleg festgehalten;
spätere reine Dokumentationscommits erfordern keinen neuen Build für dessen
`Notify`. Die Meldung veröffentlicht weiterhin genau den gespeicherten Kandidaten.

**Publish SalesPlattform** führt nach erfolgreicher App-CI dieselben Phasen
über denselben Wrapper aus (`main`, Bestätigung `publish`). Das Environment
enthält weiterhin die getrennten Registry-/Paketcredentials; der vollständige
`IDENTITY_PLATFORM_DEPLOY_REF` muss das neue geprüfte Plattformtooling pinnen.
Beide Wege verwenden `identity-platform.application-release.v3` und
`publish-{Quellcommit}-{Publikations-ID ohne Bindestriche}`. GitHub OIDC und
Operator-Publishrouten sind keine alternativen Zugänge mehr. Plattform und
Agenten verteilen den angenommenen Sollstand; die App-Pipeline benötigt keine
Kubernetes-/SSH-Zugangsdaten. Zentraler Vertrag und Einrichtung:
[App-Pipeline](../../../../IdentityPlattform/docs/app-pipeline.md).

Die folgenden datierten Abschnitte sind historische Nachweise. Ihre früheren
Anmelde-, Versions- und Startanweisungen beschreiben den damaligen Stand und
sind keine aktuelle Anleitung für den einheitlichen Publisher.

## Historie: lokal nach GHCR veröffentlichen und Sollstand melden (05.11.2026)

Im Sales-Solutionverzeichnis mit nativem Windows PowerShell 7.4+, Node,
Git/GitHub CLI und Docker Desktop im Linux-Modus:

```powershell
.\publish-app.ps1                  # Vorschau ohne Build, Push oder Login
.\publish-app.ps1 -Phase Apply     # Images veröffentlichen, dann Plattformadmin anmelden
```

`BuildPublish` führt nur den Image-/Katalogschritt aus; die Ausgabe nennt das
Belegverzeichnis für `Notify -ReceiptDirectory '<Verzeichnis>'`. Die Quelle
muss für Builds sauber auf `main` liegen und exakt dem veröffentlichten
`origin/main` entsprechen. Ein temporärer Git-Export schützt die Arbeitskopie
vor Manifeständerungen. Bereits gebaute Digests werden nur mit unverändertem
Buildprofil wiederverwendet. `Notify` kann einen bestehenden Beleg auch nach
weiteren Quelländerungen unverändert wiederholen.

Der bestehende `gh`-Publisherzugang muss `write:packages` besitzen. Er wird nur
für Pakete/GHCR verwendet; die Sollstandsmeldung verlangt einen frisch
angemeldeten Plattformadministrator. Belege liegen standardmäßig unter
`IdentityPlattform/artifacts/local-app-publications/sales-plattform/` und
enthalten keine Zugangsdaten. Nach einer unklaren HTTP-Antwort denselben Beleg
erneut mit `Notify` verwenden. Ein zwischenzeitlich geänderter Sollstand führt
zu einem Konflikt und wird nicht automatisch überschrieben.

Die lokale Prüfung umfasst Metadaten, native PowerShell-Verträge und die echte
Sales-Vorschau. Neuer Imagepush, Adminlogin und Agentkonvergenz stehen als
Live-Nachweis noch aus. Plattformdetails:
[App-Pipeline](../../../../IdentityPlattform/docs/app-pipeline.md).

## .97 live; nächster Publishweg noch nicht ausgerollt (05.11.2026)

Salescommit `a2c757965ebab7e9ce424c45abf223c3cdec25c0` wurde mit Shared 0.1.97
über [42030387024](https://github.com/Linkybill/SalesPlattform/actions/runs/42030387024)
ausgerollt. Helmrevision 9 ist `deployed`. Beide Runtime-Pods nutzen die neuen
Digests und sind bereit, beide Bootstrap-Templates stehen auf 0. Der gefilterte
Lognachweis bestätigt am Backend genau eine gültige Startabfrage des zentralen
Sollstands. Nachweise: Plattform-Artifactordner `deploy-auto-2026-11-05`,
`sales-live-convergence42030387024.jsonl` und
`sales-startup-release-42030387024.jsonl`. Keine fachliche CRM-/Browserabnahme.

Der anschließende Umbau der Actions-Pipeline ist lokal vorbereitet:
**Publish SalesPlattform**, `main`, Bestätigung `publish`, Environment
`application-release`. CI baut beide Images in den zentralen Hammer2Fall-
Registry-Namensraum und übergibt per GitHub OIDC einen unveränderlichen Sollstand
an die Plattform. Containersteuerung erfolgt anschließend durch die Agenten;
der Workflow enthält keine Clustercredentials. Die neue Pipeline wurde noch
nicht live ausgeführt. Der CI-Schreibzugang wurde durch den Benutzer eingerichtet;
die Veröffentlichung des kompatiblen Plattform-Toolings steht vor dem ersten Lauf.
Einrichtung/Vertrag: [App-Pipeline](../../../../IdentityPlattform/docs/app-pipeline.md).

Lokale Abschlussprüfung: **2.000 .NET-Tests grün**, 0 Fehler/62
umgebungsgebundene Auslassungen; separat **16 PostgreSQL-Tests ohne Auslassung**.
Operatorportalbuild und 11 Release-/Reader-UItests bestanden. Shared **0.1.98**
ist lokal gepackt, noch nicht veröffentlicht. Der persönliche CI-Publisher
`Linkybill` ist eingerichtet; der akzeptierte `repo`-Scope gilt ausschließlich
für diesen CI-Zugang, nicht für den strikt lesenden Portalreader.

Aktuelle öffentliche Notify-URL: `https://176.9.57.203:3101/platform`.
Der neue Identity-Toolingpin, ein befugter persönlicher GHCR-Publisher für die
Organisation `Hammer2Fall`, nachgewiesene Pullrechte und Actions-Kontingent
bleiben Voraussetzungen des ersten neuen Laufs. Die Portalverwaltung des
separaten Kunden-Downloadreaders ist kein Ersatz für den CI-Schreibzugang.

## Main-CI, Paketbezug und Sales-Rollout bestätigt (05.11.2026)

Ausgerollter App-Commit: `7bd1872d697bcc9df145200ef09ff9d2461df8be`.
Shared **0.1.96** und React **0.1.69** sind regulär veröffentlicht
([Plattform-Paketlauf 41946549757](https://github.com/Hammer2Fall/IdentityPlattform/actions/runs/41946549757)).
Die [Main-CI 41947636407](https://github.com/Linkybill/SalesPlattform/actions/runs/41947636407)
und der [Release 42012981687](https://github.com/Linkybill/SalesPlattform/actions/runs/42012981687)
sind erfolgreich. Der Release führte die vollständige App-CI erneut aus,
veröffentlichte beide Images, exportierte den Jobkatalog am Backend-Digest und
erzeugte den Installations-Releasekandidaten.

Der [Deploymentjob 127198586807](https://github.com/Linkybill/SalesPlattform/actions/runs/42012981687/job/127198586807)
bestätigte am **05.11.2026 um 10:48 UTC** den App-Bootstrap auf `ax42-1/dev`,
Namespace `app-sales-plattform`. Verwendeter Plattform-Tooling-Pin:
`4742b3e6f0129e7bf44bfe1c5f895941c14fd63f`. Der Workflow prüft die dedizierte
CI-Identität und die gespeicherten Cluster-, Namespace- und PostgreSQL-UIDs,
vorhandene interne Zertifikate und die exakten Backend-/Frontend-Image-Digests.
Beide Bootstrap-Deployments bestanden `kubectl rollout status`.
Lokaler technischer Logbeleg:
`C:/git/IdentityPlattform/artifacts/deploy-auto-2026-11-05/sales-release-42012981687-deploy.log`.

Der anschließende lesende Clustercheck um **10:49 UTC** bestätigte Helm-Revision
**8** als `deployed`. Auch die durch die Plattform verwalteten Backend- und
Frontend-Instanzen verwendeten exakt die Images des Releases `42012981687` und
des Commits `7bd1872`. Alle vier aktuellen Pods (zwei Bootstrap-, zwei
Runtime-Pods) waren `Running` und `Ready`, mit **0 Neustarts**. Die tatsächlichen
Container-`imageID`-Digests entsprachen ebenfalls den publizierten Digests;
die Namespace-/Cluster-/Datenbank-Identitäten wurden vorher geprüft.
Beleg: `C:/git/IdentityPlattform/artifacts/deploy-auto-2026-11-05/sales-live-after42012981687.jsonl`.

Login, Browserbedienung und reale CRM-/Zoho-Abläufe sind damit noch nicht
fachlich abgenommen. Die technischen Belege bestätigen auch nicht einzeln den
Migrationsstand jeder Tenant-Datenbank oder eine neue Kundeninstallation. Die additive
Handoff-Migration und ihre Datenerhaltungsprüfungen bleiben im untenstehenden
lokalen Nachweis dokumentiert. Frühere Aussagen zu zurückgestellter
Paketveröffentlichung, Push und Deployment sind historische Zwischenstände.

## Shared 0.1.96: Consumerprüfung bestanden (05.11.2026)

Der reguläre Backend-Pin ist auf 0.1.96 gesetzt. Die einmalige Abfrage des
zentralen Appstands ist im gemeinsamen Startbaustein integriert; Sales
erhält weder einen eigenen Versionsdienst noch laufendes Versionspolling.
React und seine Paketdateien bleiben auf 0.1.69. Shared 0.1.96 ist lokal gebaut
und geprüft, aber noch nicht veröffentlicht.

Der neue lokale Prüfweg steht unter
`C:/git/IdentityPlattform/artifacts/startup-release-consumers/Run-ConsumerChecks.ps1`.
Er verwendet eine getrennte Quellenkopie, ein tatsächlich gepacktes .96-NuGet
mit ausdrücklich geprüftem SHA-256, einen isolierten Paketcache und ausschließlich
lokale Paketquellen. Backend und vier Fachtestprogramme werden seriell geprüft;
der Jobkatalogexport muss ohne Plattform-/Hoststart weiterhin vier Jobs liefern.
Paket-, DLL- und Quellenhashes werden gesondert verglichen. Der eigentliche
Einmal-beim-Start-Vertrag wird in den gemeinsamen Plattformtests geprüft.
Ergebnis: Backend und vier Testprogramme ohne Warnungen/Fehler gebaut;
**34 Task-, 438 Webhook-, 625 Report- und 23 Verbrauchsprüfungen** bestanden.
Jobkatalogexport liefert vier Jobs ohne Plattform-/Hoststart. Defaultpin .96
ohne Versionsoverride/Projektverweis geprüft; Paket-/DLL-/Quellenhashes stimmen.
Beleg: `C:/git/IdentityPlattform/artifacts/startup-release-consumers/run/validation.json`.
Der gemeinsame Startvertrag ist zusätzlich mit 82 fokussierten und 1837 gesamten
Plattformtests geprüft. Vor .96-App-Images die kompatible Plattform bereitstellen.
Keine Live-CRM-Aufrufe, Publikation, Pushes, Deployments oder neuen PG-/Frontendtests.
Ältere Nachweise bleiben erhalten.

## Reguläre Paketpins und lokaler Nachweis (04.11.2026)

Backend-Pin und Frontend-Paketdateien sind auf Shared 0.1.95 / React 0.1.69
aktualisiert. Der vorherige isolierte Lauf mit genau diesen echten Paketen
bestand Backendbuild, Frontend-Typecheck/Build, 34 Task-, 438 Webhook-,
625 Report-, 23 Verbrauchs- und 33 Node-Prüfungen sowie 15 native
PostgreSQL-Fälle. Nachweis: `C:/git/IdentityPlattform/artifacts/lc-1104-f/validation-summary.json`.
Die Testserver sind gestoppt; ihre Daten bleiben erhalten. Keine Live-CRM-Aufrufe.
Auch der anschließende Build der Original-App mit regulärem .95-Pin ohne
Versionsoverride sowie Frontend-Lint/Build und Paketvertrag sind bestanden.
Manifeste und Locks wurden beim lokalen TGZ-Bezug nicht verändert. Belege:
`C:/git/IdentityPlattform/artifacts/site-return95/regular-pins`.

Die Pakete sind noch unveröffentlicht. Lokale NuGet-Restores verwenden den
geprüften Paketfeed; der reguläre Registry-Build benötigt die spätere
Veröffentlichung. Der npm-Lock bindet die tatsächliche TGZ-SHA512 und lässt
ausschließlich deren unbekannten `resolved`-Endpunkt aus, entsprechend dem
[unterstützten npm-Lockformat](https://docs.npmjs.com/cli/v11/using-npm/config/#omit-lockfile-registry-resolved).
Weder Dateipfad noch fingierte Registry-URL ersetzen die normale Versionsabhängigkeit.
Push, Actions, Veröffentlichung und gemeinsame Cluster-/Installerabnahme
bleiben zurückgestellt. Die folgenden Nachweise sind historisch.

## Folgeintegration: freigegebener Jobkatalog (04.11.2026)

Der aktuelle Arbeitsstand benötigt nun Shared 0.1.92 für den festen
`--export-installation-job-catalog`-Modus. Er exportiert die vier tatsächlich
registrierten Jobs vor Plattform-/Hoststart. Der Releaseworkflow liest den
Katalog am exakt publizierten Backend-Digest ohne Containernetzwerk und nimmt ihn
in den Freigabekandidaten auf. Die Plattform bindet jede Installation an ihren
Releasekatalog; ein alter globaler Appstart kann die neue Handofffähigkeit nicht
mehr zurücksetzen. Der Workflow wurde nur geändert, nicht ausgeführt.
Reguläre Paketpins bleiben unverändert; gebaut/geprüft wird zunächst im lokalen
Isolat mit Versionsoverride. Der folgende 0.1.91-Nachweis bleibt historisch.
Details: `C:/git/IdentityPlattform/docs/installation-release-jobkatalog.md`.

Der aktuelle Quellstand wurde anschließend in einem neuen Isolat
`C:/git/IdentityPlattform/artifacts/lc-1104-d` mit dem tatsächlich gepackten
Shared 0.1.92 und React 0.1.68 geprüft. NuGet verwendete ausschließlich den
lokalen Paketfeed und schon vorhandene Abhängigkeiten; npm lief offline.
Backend und alle vier Fachtestprogramme bauen ohne Warnungen oder Fehler.
Bestanden: 34 Taskfälle, 438 synthetische Webhookprüfungen, 625 Reportprüfungen,
23 Verbrauchsprüfungen, 33 Node-Verträge, HTTPS-/Pipeline-/Scopeverträge sowie
Frontend-Typecheck und Produktionsbuild. Der tatsächliche Backend-CLI-Export
lieferte vier Jobs und das aktivierte Übergabeflag des CRM-Hookjobs, ohne
Hoststart oder Plattformverbindung. Der neue native PostgreSQL-16-Lauf bestand
zusätzlich 15 Migrations-/Datenerhaltungsfälle; sein Testserver wurde verifiziert
gestoppt und die Daten bleiben erhalten. Paketprovenienz und konsumierte
DLL-Hashes stehen in `lc-1104-d/consumption.json`; Shared-Paket-SHA256:
`69F20C76060E4B25ADE1DB5CF62687FD4919CBEE733CAE10E895F783FF2ACC69`.
Originale Paketpins und Lockdateien bleiben unverändert. Kein Registry-Publish,
Workflowlauf, Deployment oder Live-CRM-Aufruf; der reguläre Registry-Build
benötigt weiterhin die spätere Paketveröffentlichung und Pinaktualisierung.

## Lokaler Reviewstand für Installationsübergaben (04.11.2026)

Die neuen vertrauenswürdigen Job-Claims und technischen Abschlussquittungen
benötigen Shared **0.1.91**. Dieses Paket ist noch nicht veröffentlicht.
Der reguläre NuGet-Pin bleibt deshalb vorerst 0.1.88, npm bleibt 0.1.66;
ein unveränderter Registry-Build dieses Reviewstands ist noch nicht freigegeben.
Es wurde kein fingierter Registry-Lock oder lokaler Dateipfad in die regulären
Paketdateien eingetragen. Die spätere Veröffentlichung und die anschließende
gemeinsame Aktualisierung der Consumer sind ein eigener Schritt.

Der lokale Prüfweg verwendet eine getrennte Kopie der aktuellen Arbeitsdateien,
ein lokal gepacktes Shared-0.1.91-NuGet und React-0.1.68-TGZ sowie getrennte
NuGet-/npm-Caches. Restore und Build erhalten ausschließlich in dieser Kopie
`-p:IdentityPlatformSharedVersion=0.1.91`; die NuGet-Quellzuordnung bindet
`IdentityPlatform.Shared` ausschließlich an den lokalen Feed. Der npm-Dateiverweis
und der daraus entstehende Lock bleiben ebenfalls in der Prüfkopie.

Lokale Werkzeuge/Evidenz: `C:\git\IdentityPlattform\artifacts\local-sales-handoff-check.ps1`
und `artifacts\lc-1104-b` mit Quellen-Commit/Dateihashes, Pakethashes und
begrenzten Prozesslaufzeiten. Die ursprünglichen App-Caches und Paketdateien
werden nicht verändert. Keine Actions, Pushes, Veröffentlichung oder
Produktionsmigration durch diesen Prüfweg. Der native PostgreSQL-Prüfer verwendet
nur eine neue `sales_handoff_validation_<Guid>`-Datenbank auf dem markierten
lokalen Testserver; Testdaten und Protokolle bleiben nach dessen Stopp erhalten.

Die additive Migration `20261104132530_AddInstallationHookHandoff` ergänzt
ausschließlich die kundenseitigen Übergabejournale. Ihre Rückwärtsmigration
verweigert das Löschen dieser Daten.

Lokal am 04.11. geprüft: Backend-Releasebuild mit **0 Warnungen/Fehlern**,
34 Zoho-Taskfälle, 438 synthetische Webhookprüfungen, 625 Reportprüfungen,
23 Verbrauchsprüfungen, Frontend-Typecheck/Produktionsbuild mit lokalem React
0.1.68, 33 Node-Vertragsprüfungen und die drei HTTPS-/Pipeline-/Scopeverträge.
Der zusätzliche echte PostgreSQL-16-Lauf bestand **15 Migrations-,
Isolations- und Datenerhaltungsprüfungen** (Webhookprogramm dort insgesamt
453 Prüfungen). Der eigene Testserver wurde verifiziert gestoppt; Daten bleiben
erhalten. Evidenz liegt in `lc-1104-b\sales-postgres-59b77caeed3b4e93b3bdc78d5492eba2`.
Der finale lokale Shared-Pakethash (SHA256) lautet
`5145F5CD1D40E68229F78C1D0F03FB0431B082E37434881264CB99362F771EAA`.
Die Registry-spezifische Themeprüfung wurde am unveränderten Originalconsumer
bestanden; sie wird im absichtlichen TGZ-Isolat nicht als Registry-Nachweis ausgegeben.

Noch erforderlicher Integrationsschritt: Der zentral freigegebene Jobkatalog muss
releasegebunden aus dem CI-Artefakt importiert werden, einschließlich des neuen
Handoff-Flags. Die Installationsregistrierung prüft weiterhin strikt; eine alte
zentrale Definition mit Flag `false` wird nicht von einem Kundencontainer geändert.
Ohne diesen Freigabeschritt ist ein neues Installationsdeployment noch nicht
vollständig abgenommen. Wiederherstellung abgelaufener Channels und reale
Zoho-Zustellung sind ebenfalls getrennte offene Nachweise/Funktionen.

## CI-Wiederaufnahme (03.11.2026)

Der aktuelle Security-Stand wird wieder durch die volle CI geprueft. Die bereits
bekannte Framework-Fallbackwarnung NU1701 wird ausschliesslich am Paketverweis
ZOHOCRMSDK-8.0 4.0.0 unterdrueckt; andere Warnungen bleiben CI-Fehler. Dies ist
keine Zusage allgemeiner .NET-10-Kompatibilitaet des SDKs. Die bestehenden
Payload-/Webhook-Regressionen bleiben verpflichtend, ohne Live-CRM-Schreibzugriff.
Historische Hinweise auf die sichtbare NU1701-Warnung gelten fuer fruehere Builds.
Kein Deployment durch diesen Auftrag.

## Non-root Runtime (02.11.2026)

Backend und Frontend verwenden UID/GID 1654 im Image. Frontend-PID unter /tmp,
Cache/Konfigurationsverzeichnis passend berechtigt; HTTPS unveraendert.
Echter Frontend-Container: UID1654, CapEff0, NoNewPrivs1 und HTTPS200 geprueft.
Lokaler deploy-all nach ax42-1/dev erfolgreich, Helm Revision 7. Laufende zentrale
Backend-/Frontend-Instanzen ready und per exec mit UID1654 bestaetigt.
Plattform fuehrt die automatische Non-root-/DB-Rollentrennung zentral fort;
deren DB-/Credential-Live-Abnahme ist ein separater Nachweis im Plattformkontext.
Keine fachliche Aenderung, keine GitHub Actions gestartet.

## Dedizierter CI-Zugang live geprueft (31.10.2026)

Runtime laeuft im eigenen Namespace app-sales-plattform mit Shared 0.1.85.
Der neue CI-Zugang hat eigene SSH-/Kubernetes-Schluessel; Admission begrenzt
Schreibrechte auf den eigenen Bootstrap und verhindert Host-/Privilegzugriffe.
24 echte Zertifikats-/RBAC-/Admissionchecks und ein lokaler Helm-3-Rollout ueber
diesen Zugang bestanden. OCI-Images wurden lokal importiert; kein Actions-Lauf
und keine Registry-Veroeffentlichung Bestandteil dieser Abnahme.
Der alte gemeinsame Sales-Zugang bleibt identity-only. Der Release-Validator
verlangt jetzt die Betreiber-Markierung APP_CI_ISOLATION_VERIFIED=v3 sowie den
geprueften Tooling-Commit. Branch-Merge und GitHub-Konfiguration sind getrennte
Schritte; wegen Budget keine Actions starten.

## Runtime-Trennung, lokaler Rollout vorbereitet (31.10.2026)

Shared auf veroeffentlichte Version 0.1.85 aktualisiert. Die Plattform liefert
fuer ax42-1/dev den eigenen Namespace app-sales-plattform und appgebundene
Runtime-Credentials; Deployment-Passwoerter bleiben davon getrennt.
Backend-Build bestanden, bekannte Zoho-NU1701-Warnung bleibt. Live-Abnahme steht
noch aus. Benutzer fordert Abschluss ueber lokale deploy-all-Laeufe; keine
GitHub Actions wegen Budget. Die bestehende CI-Sperre bleibt erhalten.

## Sales-CI vorlaeufig gesperrt (30.10.2026)

Auf ausdrueckliche Benutzerentscheidung sind automatische Sales-Rollouts bis
zur Namespace-/Runtime-Credential-Trennung gesperrt. GitHub-Workflow release.yml
live auf disabled_manually gesetzt; keine aktiven Runs vorhanden. Der normale
CI-Build-/Testworkflow bleibt aktiv. Zusaetzliche Quellcode-Sperre erlaubt im
Release-Validator nur access_only; keine automatische Wiederaktivierung.

Serverseitige Einschraenkung durch erfolgreiche Betreiber-Terminalausgabe am
30.10.2026 bestaetigt: 118 serverseitige Checks und anschliessend 118 Checks
mit echter Sales-CI-Identitaet, 0 Abweichungen. Cluster/Namespace/Datenbank-Pins
stimmen. Erfolgreich angewendeter Operatoraufruf:
`C:\git\IdentityPlattform\deploy\restrict-sales-ci.ps1 -Apply`.
Er begrenzt drei vorhandene CI-Rollen auf Identitaetspruefungen und entfernt
zusaetzlich die ausdruecklich freigegebene Sales-User-Zuordnung im
BoardAutomation-Binding. RBAC-Sicherung auf dem Server:
/var/lib/identity-platform-ci/sales-ci-mi9a3pxh.
Laufende App, lokale Operator-Deployments, Runtime-Secrets und Daten bleiben erhalten.
Details: IdentityPlattform/docs/security-review-2026-10-29.md.

## Callback-Portkonflikt korrigiert (28.10.2026)

Der Server besitzt bereits den K3s-Traefik mit LoadBalancer-Ports 80/443.
Die zusätzliche hostPort-443-Bindung blockierte den Plattform-Traefik beim
Scheduling. Plattformchart korrigiert: exakte Webhook-IngressRoute am bestehenden
K3s-websecure-Einstieg, verifiziertes internes HTTPS zum Application Router.
Keine zweite Bindung von 443, kein zusätzlicher 8445-Listener. Sales-URL und
Tenant-AppSetting bleiben wie unten beschrieben. 27 Deploymenttests bestanden.
Gezielte Live-Reparatur erfolgreich: Traefik-Rollout abgeschlossen, öffentlicher
POST auf 443 ohne Tenant erreicht den Router und liefert dessen erwartete
HTTP-400-Antwort. Keine Änderung von Tenant-AppSettings/Zoho-Registrierungen
und kein Nachweis einer echten Zoho-Zustellung.

## Tenant aus Notification-Body unterstützt (28.10.2026, lokal)

Application Router liest neben dem Query nun `query_params.tenant_id` aus dem
JSON-Body. Body-only wird intern auf den bestehenden Sales-Query-/Headervertrag
normalisiert, ohne Body-Änderung. Ungültige, doppelte oder widersprüchliche Angaben
werden abgewiesen. JSON-Prüflimit 1 MiB. Keine Änderung an Sales-Receiver,
Channel-/Tokenprüfung oder Registrierung; diese sendet weiterhin den Query.
108 Plattform-Router-Endpunkttests bestanden, einschließlich Body-Erhalt und
Body-only ohne Content-Length. Plattform-Router muss ausgerollt werden.
Noch keine Live-Zustellung geprüft.

## Zusätzlicher Webhook-Einstieg 443 (28.10.2026, lokal vorbereitet)

Konfiguration und Helm-Route liegen im IdentityPlattform-Repository:
`appsettings.Deployment.json` → ax42-1/dev/PublicCallbacks/sales-zoho.
Öffentlich HTTPS 443 → Traefik intern 8445 → Application Router → Sales-Backend.
Exakter Webhook-Pfad; vorhandenes TLS-Secret, unveränderte Tenant-/Manifestprüfung.
Sales-Frontend und OAuth bleiben auf 3003. Kein Sales-Build für diese Route nötig.

Ausrollen aus einer interaktiven PowerShell 7 im Plattformverzeichnis:

```powershell
Set-Location C:\git\IdentityPlattform
.\deploy-all.ps1 -Target ax42-1 -Environment dev -PlatformOnly -SshConfig "$env:LOCALAPPDATA\IdentityPlatform\deploy-admin.sshconfig"
```

Danach im betroffenen Sales-Mandanten `zoho.webhookUrl` auf
`https://176.9.57.203/api/integrations/zoho/webhook` setzen (ohne Tenant-Query)
und „Hooks aktualisieren“ ausführen. Echte Zoho-Zustellung separat prüfen.
SSH-Zugang geprüft, sudo verlangt interaktive Passworteingabe; noch kein Rollout,
kein Tenant-Setting verändert und keine Live-Hook-Erneuerung ausgeführt.

## Diagnose-Event nach Fehler erneut einreihen (28.10.2026, lokal)

Failed-Dubletten im Diagnosemodus werden mit gleicher Ereignis-ID erneut
eingereiht; Retry-Zähler, Fehler und Verarbeitungszeit zurückgesetzt.
403 native Webhook-Checks und 13 Node-Vertragsprüfungen bestanden, einschließlich
persistierter Wiederaufnahme nach ausgeschöpften Versuchen und Schutz laufender
Events. Bekannte SDK-Warnung NU1701 bleibt. Keine Live-CRM-Aufrufe und kein Rollout;
der konkrete Fehler des im Screenshot gezeigten Events ist nicht verifiziert.

## DELETE-Phase vor POST (28.10.2026, lokal)

Hook-Job deaktiviert zuerst die zu ersetzenden alten Channels aller Module.
Danach erst Registrierung und lokale Speicherung; keine DELETEs nach POST.
Bestätigte Deaktivierung wird als disabled gespeichert. Fehler bei Deaktivierung
oder deren Speicherung verhindern den POST dieses Moduls. Bei späterem
Registrierungsfehler bleibt der alte Channel deaktiviert; Zustelllücke möglich.
Benutzer grenzt den Auftrag auf die Reihenfolge ein; zusätzliche Änderungen
an Channel-Logfreigabe und Log-Scope zurückgenommen.

Native Release-Ausführung mit 399 Webhook-Checks und 13 Node-Vertragsprüfungen
sowie Frontend-Typprüfung erfolgreich. SDK-Warnung NU1701 bleibt bestehen.
Kein Deployment und keine Live-Registrierung ausgeführt.

## Sales entscheidet über sichtbaren Tenant-Query (28.10.2026)

Sales gibt `tenant_id` in `CentralLogging:VisibleQueryParameters` und an der
Frontend-App-Shell frei. Dies ist eine Sales-Entscheidung für seine Logs, keine
Zoho-Ausnahme in der Plattform. Neue allgemeine Pakete Shared 0.1.83 / React
0.1.64 übertragen die Regel bis zur zentralen Speicherung. SDK-Antwortbereinigung
verwendet dieselbe App-Konfiguration. Andere Querywerte bleiben maskiert;
bekannte Geheimnisparameter lassen sich nicht freigeben. Beide Pakete lokal
in GitHub Packages veröffentlicht und aus der Registry eingebunden. Backend-
Releasebuild, Frontend-Typprüfung/-Build und 412 Webhook-Checks bestanden.
Die Prüfung umfasst die App-Policy vor der zentralen Antwortprotokollierung.
Noch kein Serverrollout; auch die Plattform muss die neue allgemeine
Event-Freigabeliste unterstützen, sonst maskiert ihr alter Ingest die URL erneut.

## Allgemeine HTTP-Logs und SDK-Start/Antwort (28.10.2026)

Paketupdate auf Shared 0.1.82 / React 0.1.63 aus lokal veröffentlichten und in
den Registries bestätigten Paketen abgeschlossen. Zoho-Registrierung erzeugt Start mit Request und Antwort mit Ergebnis
als getrennte zentrale Einträge, verbunden durch Span-/Aufruf-ID. Beide enthalten
Zeitstempel, Modul und Channel; Antwort zusätzlich Dauer/HTTP-Status. Zentrale
Erfassung unabhängig vom manuellen Joblogger. Geplante Registrierungen erhalten
damit dieselbe Diagnose. Neue Plattformpakete liefern allgemeine HTTP-Erfassung
und sprechende Titel einschließlich sichtbarer Zeit/Richtung im Frontend.
Native Releasebuilds für Backend und Frontend, TypeScript und 411 Webhook-
Prüfungen erfolgreich. Lockfile verweist auf GitHub Packages, kein lokaler
Tarball. Bestehende SDK-Kompatibilitäts- und Bundlegrößenwarnungen bleiben.
Noch kein Serverrollout; neue Logs erst nach Deployment und neuem Aufruf.

## Abgelösten Registrierungsweg entfernt (28.10.2026, lokal)

Auf Benutzerkorrektur den bisherigen JSON-Versandbuilder, `StringContent`,
den Registrierungsaufruf über `SendAsync` und dessen SDK-Sonderparameter
entfernt. Registrierung baut direkt SDK-Objekte und verarbeitet die SDK-
Antwort; kein Rückumbau in eine künstliche HTTP-Antwort. Logging und
Verbrauchserfassung liegen jetzt am SDK-Aufruf. Andere noch nicht umgestellte
CRM-Aufrufe behalten den HTTP-Sender. Jeweils 411 Checks unter nativem Windows
und im Linux-.NET-10-Container bestanden, einschließlich realem SDK-Aufruf an
lokalen Testempfänger. NU1701 bleibt sichtbar. Kein Serverrollout.

## Offizielles Zoho-SDK eingebunden (28.10.2026, lokal geprüft)

NuGet `ZOHOCRMSDK-8.0` 4.0.0 und explizites Newtonsoft.Json 13.0.4 eingebunden.
Callback-Registrierung sendet jetzt mit dem offiziellen
`NotificationsOperations.EnableNotifications` über `ZohoNotificationSdk`.
Bestehende Tokenverwaltung, Tenant-Zuordnung, Bestätigungsprüfung und
redigierte Austauschprotokolle bleiben erhalten; übrige API-Aufrufe sind
noch nicht auf das SDK umgestellt. Beim Restore einen vorhandenen Tippfehler
`Ve` statt `Version` an Npgsql auf den bisherigen Pin 10.0.3 korrigiert.

Backendbuild erfolgreich. 405 Webhook-Prüfungen unter nativem Windows sowie
im Linux-Container `mcr.microsoft.com/dotnet/aspnet:10.0` bestanden. Container
ohne externes Netzwerk und mit schreibgeschütztem Testverzeichnis: echte
SDK-HTTP-Aufrufe ausschließlich an einen lokalen synthetischen Empfänger.
Geprüft: Wire-JSON einschließlich Ablaufdatum und Tenant-Query, konkurrierende
Tokenzuordnung, Antwort-/Verbrauchsheader, HTTP 429 sowie Abbruch wartender
Aufrufe. Zusätzlich alle 12 Webhook-Deploymentverträge bestanden.

Erster Test deckte unterschiedliche transitive Newtonsoft-Versionen auf;
expliziter Pin behebt die MissingMethodException. NU1701 bleibt sichtbar,
weil Zoho das Paket für .NET Framework 4.6.1 ausliefert. Die Tests belegen
den verwendeten Registrierungspfad unter .NET 10, nicht das gesamte SDK.
Keine Live-CRM-Aufrufe, keine Registrierung geändert, noch kein Serverrollout.

## Request und Response in einem Logeintrag (22.10.2026, lokal)

Die jüngste Korrektur ersetzt die getrennten Diagnoseeinträge durch einen
Eintrag je `POST /crm/v8/actions/watch`: API-Pfad, Status, Modul und Channel-ID
in der sichtbaren Zeile, `request` und `response` mit redigierten Daten in
denselben Details. Zentrales Log und Job-Protokoll erhalten dasselbe Paar.
Transportfehler zeigen den gesendeten Request und `response.received = false`.
Die zusätzliche abschließende Aktionslog-Sammlung entfällt;
`apiRequests` in der Gesamtzusammenfassung bleibt erhalten. Die bestehenden
zentralen Maskierungen und Größenlimits gelten weiterhin. Sales-Backend-Rollout
erforderlich; noch kein Build oder Rollout dieser Korrektur nachgewiesen.

## Zoho-Response-Body im Job-Protokoll (22.10.2026, lokal)

Der bestehende Eintrag `Antwort: POST /crm/v8/actions/watch` enthielt bisher
nur den HTTP-Status. Beim manuellen Hook-Neuaufbau enthält sein aufklappbares
Detail künftig den redigierten gesendeten Request, den HTTP-Status und den
redigierten JSON-Antwortbody von Zoho. Verschachtelte Token-/Secret-Felder
werden entfernt; Nicht-JSON und Antworten über 32 KiB werden nicht als
Rohtext gespeichert. Die Gesamtzusammenfassung des Joblaufs zeigt die
Request-/Antwortpaare direkt unter `apiRequests`; die Aktionsübersicht im
Job-Protokoll enthält dieselben Angaben. Die zentralen Pfad-Einträge zeigen
Request und Response nach der zusätzlichen zentralen Maskierung als mehrzeiliges
JSON; URL-Querywerte werden dort verdeckt und Meldungen auf 4096 Zeichen
begrenzt. Die vollständigen redigierten Daten stehen in den Jobdetails.
Der bereits gelaufene Request ist damit nicht rückwirkend
ergänzbar. Ein Sales-Backend-Rollout ist erforderlich; noch kein Build oder
Rollout nachgewiesen.

## Ausgehende HTTP-Aufrufe für zentrale Übersicht (22.10.2026, lokal)

`IdentityPlatform.Dependency` steht im Sales-Backend wieder auf `Information`.
Dadurch werden die vorhandenen strukturierten Starts ausgehender HTTP-Aufrufe,
einschließlich Zoho CRM, an die zentrale Plattform übertragen. Die
Requestübersicht trennt eingehende und ausgehende Pfade; für
`POST /crm/v8/actions/watch` enthält das Job-Protokoll weiterhin den
redigierten konkreten JSON-Body. Sales- und Plattform-Rollout für die neue
Übersicht sind noch nicht nachgewiesen.

## Zentrale Logflut aus Sales-Backend begrenzen (21.10.2026, lokal)

`backend/appsettings.json` enthielt bisher keine `Logging:LogLevel`-Regeln. Das
Sales-Backend exportierte deshalb auch erfolgreiche ASP.NET-, HttpClient- und
Plattform-Request-/Dependency-Schritte auf Info-Stufe in die zentralen Logs.
Lokal auf `Warning` gefiltert: `Microsoft`, `System.Net.Http.HttpClient`
und die automatische Info-Spiegelung des
`PlatformJobWorker`. `IdentityPlatform.Request` bleibt auf Info-Stufe, damit
die zentrale HTTP-Requestübersicht die eingehenden Sales-Aufrufe zählen kann.
`IdentityPlatform.Dependency` wird seit der Ergänzung vom 22.10. wieder auf
Info-Stufe exportiert, damit auch ausgehende Aufrufe erscheinen.
Warnungen/Fehler sowie eigene Sales-Infoeinträge, insbesondere
`POST /crm/v8/actions/watch`, bleiben sichtbar;
die Job-Historie behält sämtliche Ereignisse und Details. Die Änderung betrifft
nur das Sales-Backend. Logs anderer Apps in der Ansicht „Alle Apps“ bleiben von
deren eigener Konfiguration abhängig. Noch kein Build oder Rollout nachgewiesen.

## Zoho-Subscription-Request-Log (21.10.2026, lokal)

Der Benutzer zeigte einen manuellen Lauf vom 21.10. um 23:07 Uhr mit 15
erneuerten Hooks, einer nicht bestätigten Users-Neuregistrierung und fünf
Warnungen. Die anschließende Suche in den zentralen Logs nach
`Zoho subscription request` blieb leer. Ursache im Quellcode nachvollzogen:
Die erste Implementierung schrieb den JSON-Body einschließlich des redigierten
Feldnamens `token` in eine einzeilige `ILogger`-Meldung. Der zentrale
`PlatformLogSanitizer` ersetzt eine solche Zeile vollständig durch
`[redacted credentials]`; dadurch verschwand auch der Suchmarker. Aus diesem
zentralen Log lässt sich der Body dieses Laufs nicht zurückholen.

Lokal korrigiert: Bei manuellen Hook-Neuregistrierungen schreibt der Adapter
unmittelbar vor dem Versand die konkrete Zoho-API-URL und den JSON-Body mit
echten Callback-, Channel-, Ablauf- und Event-Werten in die strukturierten
Details des tenantgeschützten Job-Protokolls. Das `token`-Feld ist dort
`[REDACTED]`, der gesendete Request unverändert. Ein zweiter Job-Eintrag meldet
den HTTP-Status und enthält seit der Ergänzung vom 22.10. auch den redigierten
Zoho-Antwortbody. Die sichtbaren Job-Meldungen und die zentralen Logs beginnen
mit `POST /crm/v8/actions/watch`; danach folgen Modul, Channel-ID und API-Ziel
beziehungsweise der Response-Status. Callback, Tenant-Query, Ablaufzeit, Events
und Optionen stehen im aufklappbaren redigierten JSON-Body. Geplante Läufe
bleiben ohne diese Zusatzprotokollierung. Eine abschließende Übersicht mit dem
Schritt `Aktion: POST /crm/v8/actions/watch` listet alle begonnenen Requests mit
Modul, Suchzeile und redigiertem JSON-Body. Da das
Plattform-Jobprotokoll Warnungen anheftet und sonst neueste Einträge zuerst zeigt,
erscheint die Übersicht nahe am Anfang; Warnungen und der Abschlussstatus können
davor stehen.
Kein Build oder Rollout der Korrektur nachgewiesen;
Windows-PowerShell konnte aus dieser Sitzung wegen `UtilBindVsockAnyPort` nicht
gestartet werden. Nach geprüfter Bereitstellung ist für einen neuen Mitschnitt
ein weiterer manueller Lauf erforderlich.

## Queue im Diagnosemodus (19.10.2026, lokal)

Auf Benutzerauftrag leitet der aktive Diagnosemodus verarbeitbare Events ohne
Channel-/Tokenprüfung in die normale Queue. Antwort enthält Ereignis-ID und
`authenticated: false`; neue Events erhalten `queued: true`, identische
Wiederholungen `queued: false`. Leere JSON-Probes werden jetzt mit HTTP 400
abgelehnt. Tenantprüfung, Dublettenerkennung und tokenfreie Speicherung bleiben.
Manifesttext und Regressionen angepasst. Kein Schemawechsel. Dieser Stand
erfordert einen Sales-Backend-Rollout; noch kein Rolloutnachweis für die Änderung.
Native Windows-Abnahme: 339 Webhook-Prüfungen und 12 Deploymentverträge bestanden.
Neue Tests verwenden EF-InMemory mit Plattform-Tenantkontext und prüfen echte
Queue-Speicherung, Tenant-Isolation, Dubletten, fehlende/falsche Tokens,
Worker-Payload-Lesbarkeit und Rückkehr zur normalen Validierung. Keine Live-CRM-
Aufrufe. Logs lokal ignoriert unter `backend/obj/diagnostic-queue-*.log`.

## Öffentlicher Diagnosemodus nachgewiesen (17.10.2026, 10:34 CEST)

Nativer Windows-HTTP-Test mit regulärer TLS-Prüfung: POST `{}` an den bekannten
Query-Callback des Testmandanten liefert um 10:34:13 CEST HTTP 202 mit
`status: diagnostic, queued: false, authenticated: false`. Damit sind der neue
Diagnosezweig und seine Aktivierung an diesem öffentlichen Einstieg nachgewiesen.
Dieser Request stammt ausdrücklich vom lokalen Diagnosetest, nicht von Zoho.
Der Rolloutstarter meldet Abschluss am 17.10.2026 um 02:57:34 CEST; die darin
enthaltene Kubernetes-Verbindungsfehlermeldung ist kein Gegenbeleg zum jetzt
beobachteten Diagnoseverhalten. Keine Behauptung zum Zustand aller Replikate.
Aktuelle Serverlogabfrage gestartet (PID 1644), wartet auf interaktive sudo-Eingabe.
Noch kein Nachweis für Eingang oder Ausbleiben eines echten Zoho-Callbacks.
Artefakt: `backend/obj/zoho-diagnostics/probe-open-webhook-result.json` (ignoriert).

## Webhook-Diagnose ohne Zeitlimit (17.10.2026)

Tenant-AppSetting `zoho.webhookDiagnostic` ergänzt; Standard aus. Bei Aktivierung
HTTP 202 ohne Channel-/Tokenprüfung, ohne Queue/Import, mit sicherem Eingangslog.
Tenant-/Routerprüfung unverändert. Kein Ablauf; Ausschalten oder Backend-Rollback
beendet den Test. Native Windows-Prüfungen: 319 Webhook-Checks und 12
Deploymentverträge bestanden. Diagnose-Logfilter um den neuen Eingang erweitert.
Sales-Rolloutstarter `backend/obj/zoho-diagnostics/start-diagnostic-remote.ps1`;
Status/Transcript unter `deploy-diagnostic-remote-status.json` / `.log` im selben
ignorierten Ordner. Sales-Rollout am 17.10.2026 um 01:46:57 CEST gestartet
(PID 40108, Status sales-running); PowerShell-Fenster in den Vordergrund
gebracht. Letzter Stand: VPN-Schlüsselabgleich mit interaktiver sudo-Eingabe.
Rolloutabschluss und Aktivierung noch nicht bestätigt.

## Rückumstellung auf Query – 17.10.2026, Sales-Rollout abgeschlossen

Auf jüngsten Benutzerauftrag erzeugt Sales wieder
`/api/integrations/zoho/webhook?tenant_id=<Mandant>`. Registrierung, Übersicht,
Prüfung und Postman-Export verwenden gemeinsam diese Adresse. Manifest-Hilfe
angepasst; native 308 Webhook-Prüfungen bestanden, einschließlich Erneuerung
noch gültiger Pfad-Registrierungen auf Query. Router unterstützt bereits beide
Formen und wird nicht erneut ausgerollt.

Lokaler Remote-Starter `backend/obj/zoho-diagnostics/deploy-query-remote.ps1`
für ausschließlich Sales auf ax42-1/dev erfolgreich abgeschlossen am
17.10.2026 um 01:27:58 CEST (`status: succeeded`, Deploy-All complete).
Status/Transcript: `deploy-query-remote-status.json` / `deploy-query-remote.log`
im selben ignorierten Verzeichnis. Jetzt Hooks aktualisieren und neue
Postman-Testdaten laden. Eine manuelle Zoho-Neuregistrierung wird durch den
Starter nicht ausgelöst; geplante Wartung berücksichtigt URL-Abweichungen.
Die aktuelle Zoho-Registrierung nach diesem Rollout ist noch nicht abgefragt.

Benutzer bestätigt ausdrücklich: Eingang 01:17:04 CEST war Postman. Auch die
erneute Logabfrage bis 01:22:32 CEST enthielt keinen passenden Eingang zum
genannten Versuch um 01:21. Keine echte Zoho-Zustellung nachgewiesen.

## Webhook-Serverdiagnose – 17.10.2026, 01:20 CEST

Nach weiterhin gemeldeten fehlenden Zoho-Zustellungen wurden per SSH lesend
Pod-Status und gefilterte Logs geprüft. Sales-Backend und Router bereit, keine
Containerneustarts. Der Runtime-Backend-Pod startete um 01:10:49 CEST; der
Bootstrap-Pod lief bereits seit 01:09:40 CEST. Das belegt unterschiedliche
Bereitschaftszeitpunkte, nicht die genaue Ursache der früheren Zusatzcheck-Antworten.

Backend-Log: 01:15:48 CEST Subscription-Verifikation abgewiesen; 01:17:04 CEST
Calls/edit mit einem Datensatz angenommen und eingereiht (Event-ID
`207d0162-a8d8-4b6f-9435-c5fc5a2b5181`). Die Herkunft Postman/Zoho ist aus
diesen Zeilen nicht bestimmbar und wurde beim Benutzer zur zeitlichen Zuordnung
angefragt. Keine weiteren passenden Webhook-Zeilen in den abgefragten Router-/
Traefik-Logs; ohne nachgewiesenes Zugriffslogging ist dies kein Beleg für
ausgebliebene Zoho-Verbindungsversuche.

Öffentliche TLS-Prüfung um 01:18:36 CEST: Leaf von Let's Encrypt YE2,
Gültigkeit bis 19.10.2026 03:25:25 UTC, vollständige Windows-Vertrauenskette
bis ISRG Root X1. Kein privates Entwicklungszertifikat am geprüften öffentlichen
Einstieg. Das belegt nicht die TLS-Validierung durch Zoho selbst.
Diagnoseskripte und gefilterte Ergebnisse liegen ausschließlich im ignorierten
Ordner `backend/obj/zoho-diagnostics`; keine weiteren Registrierungsänderungen.

## Tenant-Pfad ausgerollt, externe Nachprüfung erfolgreich – 17.10.2026

Plattform- und Sales-Deployment abgeschlossen; Sales laut Operatorausgabe
Helm-Revision 28 vom 17.10.2026, 01:09:37 CEST. Der neue Tenant-Pfad bestand
bereits die Zwischenprüfung nach dem Plattformlauf. Nach Sales gab der
Zusatzcheck nach zwölf Versuchen ohne protokollierte Einzelantworten auf;
seine Meldung „Rollout gestoppt“ war keine Rücknahme des erfolgreichen Rollouts.
Die damalige konkrete HTTP-Antwort und Fehlerursache sind nicht belegt.

Erneute native externe Prüfung am 17.10.2026 um 01:11:55 CEST mit regulärer
TLS-Prüfung: neuer Tenant-Pfad und alter Query-Callback liefern auf `{}` jeweils
HTTP 400 mit der erwarteten Sales-Validierung für fehlendes Modul/Channel/Token.
Frontend HTTP 200. Damit ist die öffentliche Weiterleitung zum Empfänger
bestätigt; kein Nachweis eines authentifizierten Zoho-Callbacks oder Imports.
Kein erneutes Deployment erforderlich. Nächster Schritt: Hooks aktualisieren,
Calls-Registrierung auf neue Pfad-URL prüfen, echte Änderung in Zoho speichern.

Der lokale Zusatzlauncher protokolliert künftig Statuscodes, erlaubt mehr
Anlaufzeit und unterscheidet `deployed-verification-pending` von einem fehlgeschlagenen
Deployment. Diagnoseartefakte liegen ignoriert unter `backend/obj/zoho-diagnostics`.

## Remote-Rollout des Tenant-Pfads gestartet – 17.10.2026, 01:00 CEST

Auf Benutzerauftrag lokales PowerShell-Fenster für ax42-1/dev gestartet
(PID 42764, Titel „Zoho Tenant-Pfad: Plattform dann Sales - ax42-1“).
Zunächst Plattform-`deploy-all.ps1 -PlatformOnly`, danach Prüfung des neuen
öffentlichen Pfads mit absichtlich unvollständigem Body, anschließend Sales-
`deploy-all.ps1`. Sales startet nur nach erfolgreicher Plattformphase und
Routingprüfung. Native sudo-Eingaben erfolgen im sichtbaren Fenster.
Zum Startnachweis Status `platform-running`, SSH-Vorprüfung läuft; noch kein
Abschlussnachweis. Launcher, Status und Transcript liegen ignoriert unter
`backend/obj/zoho-diagnostics/deploy-tenant-path-remote*`.
Keine manuelle Zoho-Neuregistrierung durch den Launcher.

## Tenant im Callback-Pfad – 17.10.2026, lokal geprüft

Sales erzeugt die öffentliche Callback-URL dynamisch mit Tenant im Pfad:
`https://<Host>/<tenantId>/api/integrations/zoho/webhook`, am zentralen Router
entsprechend `/apps/sales-plattform/<tenantId>/api/integrations/zoho/webhook`.
Basisadresse im Tenant-AppSetting bleibt ohne Tenant. Registrierung, Übersicht,
Soll-Abgleich und Postman-Export verwenden denselben URL-Builder. Die Diagnose
zeigt den erlaubten Pfad vollständig; die irreführende pauschale Beschriftung
„sicher gekürzt“ ist entfernt, Geheimnisse bleiben ausgeblendet.

Der Application Router im benachbarten Plattform-Repository ergänzt für diese
Pfadform intern den bisherigen `tenant_id`-Query. Kein Redirect; POST-Body,
Manifestfreigabe, Tenant-/App-Zuordnung, Trust und Subscription-Prüfung bleiben
erhalten. Alte Query-Callbacks funktionieren weiterhin. Kein Paketupdate und
keine Datenbankmigration.

Nativ unter Windows bestanden: 308 synthetische Sales-Webhook-Prüfungen,
125 Plattform-Router-/Webhook-Tests, TypeScript, Vite-Produktionsbuild und elf
Webhook-Vertragstests. Tests prüfen dynamische Tenant-URLs, beide öffentlichen
Einstiege, Body-/Query-Weitergabe, alte Query-Callbacks, fehlende Zuordnung,
Tenant-Konflikte und die erzwungene Erneuerung alter URL-Registrierungen.
Zwei anfänglich falsche Testaufbauten verwendeten den App-Port für den zentralen
Router-Pfad; nach Korrektur des Fixtures alle Tests erfolgreich. Bestehende
Plattform-XML-Dokumentationswarnungen und Vite-Chunkgrößenwarnung bleiben.

Noch nicht ausgerollt und keine Zoho-Registrierung verändert. Reihenfolge:
zuerst aktualisierten Plattform-Router separat bereitstellen, danach Sales,
anschließend „Hooks aktualisieren“ bzw. „CRM-Hooks erneuern“. Auch geplante
Wartung ersetzt alte URLs nach dem Sales-Rollout. Eine neue echte Calls-Änderung
muss danach die Zustellung belegen; ein Queryverlust durch Zoho ist nicht bewiesen.

## Postman-Testansicht für Webhooks – 16.10.2026

Implementiert und am 16.10.2026 auf ax42-1/dev ausgerollt. Unter Import → Hooks und Ereignisse
lädt „Postman-Testdaten laden“ die tatsächlich bei Zoho registrierten Werte über
die vorhandene Backend-Verbindung. Tenant-Admin-Prüfung, vollständiger Abgleich
von URL/Channel/Token/Ablauf, separate nicht cachebare Antwort. Die UI bietet
Callback-URL, Channel und Webhook-Token sowie nach Eingabe einer Zoho-Datensatz-ID
JSON/cURL zum Kopieren. OAuth-Zugang bleibt im Backend; kein Testversand und
keine Neuregistrierung durch diese Aktion. Details/Autorisierung siehe 02/05/08.

Native Windows-Prüfungen: Backend-/Test-Releasebuild ohne Warnungen/Fehler,
300 synthetische Webhook-Prüfungen und elf Webhook-Vertragstests bestanden.
TypeScript und Vite-Produktionsbuild bestanden; bekannter Hinweis auf großen
Frontend-Chunk. Native Chrome-Abnahme mit synthetischen Daten bestätigt echte
Testwerte im generierten Body, Kopieren, cURL-Quoting, ungültige Datensatz-IDs,
Schließen/Modulwechsel, Fehlerzustände und bestehende Hook-/Theme-/Usage-Ansichten.
Der erste Testlauf hatte noch einen veralteten Restore auf Shared 0.1.77;
nach Restore auf die bereits referenzierte 0.1.79 bestanden Build und Tests.
Keine Änderung der Paketversion und kein Zugriff auf produktive Tokenwerte.

Der Benutzer beauftragte anschließend das lokale Remote-Deployment. Nach Ende
des blockierenden Board-Rollouts wurde ausschließlich Sales über deploy-all.ps1
ausgerollt; Skripterfolg am 16.10.2026 um 21:41:58 CEST. Öffentlicher Einstieg
um 21:45 CEST HTTP 200; tatsächlich ausgeliefertes Bundle index-b6jEspGf.js
enthält „Postman-Testdaten laden“, „Channel-ID kopieren“ und /hooks/postman.
Authentifizierte Tokenausgabe bleibt der Benutzerabnahme vorbehalten.
Kein Nachweis einer behobenen historischen Zoho-403-Zustellung aus diesen Tests.

## Shared 0.1.79 vollstaendig integriert – 16.10.2026

Backend auf das lokal gebaute und nach GitHub Packages veroeffentlichte Shared
0.1.79 aktualisiert. NuGet-Assets bestaetigen 0.1.79 sowie die hinzugekommene
PKCS-Abhaengigkeit 10.0.13. Nativer Windows-Releasebuild ohne Warnungen bestanden.
Damit ist der unten dokumentierte 0.1.78-Paketstand abgeloest. Kein Live-Rollout.

## Shared 0.1.78 lokal ueber NuGet eingespielt – 16.10.2026

Backend-Pin auf 0.1.78 erhoeht und aus dem lokal gebauten Plattform-NuGet
restauriert. Shared wartet jetzt immer auf eine bestaetigte Runtime-Identitaet,
bevor fachliche Requests/Jobs zugelassen werden; kein RuntimeBootstrap-Schalter.
Nativer Windows-Releasebuild bestanden, mit bestehenden NuGet-Warnungen zu
System.Security.Cryptography.Pkcs 10.0.0. Paket anschliessend lokal nach GitHub
Packages veroeffentlicht, heruntergeladen und per SHA256 verglichen; erneuter
Restore mit regulaeren Paketquellen bestanden. Eingecheckte Paketquelle unveraendert;
kein Actions-Lauf, Commit/Push oder Server-Rollout. Plattform-Publish-Nachweis
im benachbarten IdentityPlattform/docs/ki-kontext.md beachten.

## Spezifikationsreports erfolgreich ausgerollt – 09.10.2026

Code-Revision 6a798ccf27502dd6e08370b6db2259ae2e1888be auf main gepusht.
[Sales-Release 37974521619](https://github.com/Linkybill/SalesPlattform/actions/runs/37974521619)
erfolgreich abgeschlossen am 09.10.2026 um 20:41:29 Uhr Europe/Berlin
(18:41:29 UTC). Validierung, gesamte CI, beide Images und Deployment erfolgreich.
Ziel ax42-1/dev; ausschließlich Sales, keine Plattform-/Datenbankaktualisierung.

Öffentlicher HTTPS-Nachweis mit Windows-Zertifikatsprüfung:
Einstieg https://176.9.57.203:3003 HTTP 200;
JavaScript /assets/index-Cm24ePCn.js HTTP 200 mit specified-reports,
lifetime und postalAreas; CSS /assets/index-C4odvy8e.css HTTP 200 mit
.specified-report. Die Report-Erweiterung wird damit tatsächlich ausgeliefert.

Nach Workflow-Abschluss antwortete der öffentliche Einstieg vorübergehend mit
HTTP 503 und „No running frontend component container is available.“ Nach dem
Runtime-Anlauf war die neue Version ohne weiteren Eingriff erreichbar.
Kein zusätzlicher Infrastruktur-Neustart und kein erneuter Release notwendig.

Kein CRM-Import oder produktiver Datenabgleich wurde ausgelöst. Datenparität zu
den ursprünglichen Analytics-Screenshots bleibt von dieser erfolgreichen
Veröffentlichung getrennt; die dokumentierten Datenvoraussetzungen gelten weiter.
Dieser Nachtrag ändert ausschließlich Dokumentation und benötigt keinen Rollout.


## Veröffentlichung beauftragt – 09.10.2026

Nach Abschluss der lokalen Implementierung lautet der neue Benutzerauftrag
ausdrücklich: push und deploy. Das vorherige Deployment-Verbot ist damit
aufgehoben. Der geprüfte Reportstand wird auf main veröffentlicht und über
release.yml ausschließlich für Sales auf ax42-1/dev ausgerollt. Der darunter
dokumentierte lokale Prüfstand bleibt als zeitlich vorheriger Nachweis erhalten.
Ein erfolgreicher Rollout wird erst nach dem tatsächlichen Release-Ergebnis
bestätigt; produktive Analytics-Parität ist davon unabhängig.

## Spezifikationsreports lokal umgesetzt und geprüft – 09.10.2026

**Nicht ausgerollt.** Jüngste Benutzeranweisung: kein Deployment starten.
Kein Release-Workflow, kein Push, keine produktive Datenänderung und kein
CRM-Import wurden für diese Erweiterung ausgelöst. Änderungen liegen lokal
im SalesPlattform-Arbeitsverzeichnis; die älteren Rolloutbelege darunter
beziehen sich ausschließlich auf die jeweils genannten Revisionen.

Umfang und Datenvoraussetzungen:
[Report-Umsetzungsstand](11-report-umsetzungsstand.md).
Abgleich der ursprünglichen Screenshots:
[Ausgangsbefund](10-report-screenshot-abgleich.md).

Native Windows-Prüfungen bestanden:

- Backend Release mit -warnaserror: 0 Warnungen, 0 Fehler.
- Reportnachweise: 373 Assertions.
- Kontaktregressionen: 25; bisherige Zusatzreports: 113.
- Importalias-Regressionsfälle: 20; neue Spezifikationsreports: 94.
- Gemeinsamer Zoho-Feldleser: Webhook 282 Checks, Task-Payload 34 Fälle.
- TypeScript und Vite-Produktionsbuild; Vite meldet den Bundle-Größenhinweis
  für das gemeinsame Frontend-Bundle, keine Buildfehler.
- 13 Darstellungs-/Navigations-/URL-Tests, darunter Geld-/Währungs-/
  Negativwertgrenzen für Zusatzdiagramme.
- Native Chrome-Abnahme mit synthetischen API-Antworten: sechs Kuchen,
  individuelle Nachweise, Kontakt-/Anruflisten, jährliche Flächen und
  Prozentumschaltung, Zielzeitmarke, Matrix-Suche/Seitenwechsel,
  Kundenfilter/Kartenbündelung und PLZ-Polygonkarte, mobile 390px-Ansicht,
  Navigation/Reload/Zurück/Vorwärts, Fokus und Escape.
- Browserprüfung fand einen verzögerten Kartenaufruf nach dem Unmount.
  Timer wird nun abgeräumt; Resize-Aufrufe prüfen die noch aktive Karte.

Keine Gleichheit der produktiven Analytics-Zahlen behauptet. Fehlende
Historien, Typ-/Produktzuordnung, Kalender, Standorte oder Gebietsgrenzen
sind weiterhin echte Datenvoraussetzungen und werden in den Reports erklärt.


## Kuchendiagramme ausgerollt und öffentliche Dateien bestätigt – 09.10.2026

Code-Revision 0bc837364b8603b323394e2865aa643f47378e4f auf main gepusht.
[Release 37930929711](https://github.com/Linkybill/SalesPlattform/actions/runs/37930929711)
erfolgreich abgeschlossen um 12:39:00 UTC; einschließlich CI mit den neun
UI-/Navigationsprüfungen und App-Deployment. Arbeitsstand vor dieser reinen
Nachweisdokumentation sauber.

Direkt nach dem Bootstrap-Rollout lieferte der öffentliche Einstieg zunächst
HTTP 503 mit „No running frontend component container is available.“
Die zentrale Runtime läuft unabhängig vom Bootstrap; ohne Infrastrukturänderung
wurde das Frontend in der Folgeprüfung erreichbar. Der genaue technische
Auslöser der vorübergehend fehlenden Route wurde nicht separat nachgewiesen.

Öffentliche HTTPS-Prüfung mit Windows-Zertifikatsprüfung: Einstieg HTTP 200,
JavaScript /assets/index-SVG7Ynsu.js HTTP 200 mit Kuchendiagramm-Code sowie
CSS /assets/index-DQezKPwX.css HTTP 200 mit .evidence-pie-chart. Damit ist die
neue Darstellung tatsächlich ausgeliefert. Keine produktiven CRM-Daten,
Tokens oder angemeldeten Reportantworten für diese Prüfung ausgelesen.
Die fachliche Abnahme mit synthetischen Daten steht im folgenden Prüfstand.
Keine zusätzlichen Runtime-/Plattform-Neustarts oder CRM-Änderungen.

## Kuchendiagramme und sichtbarer Report-Einstieg – 09.10.2026

Benutzerkorrektur: Reports waren ergänzt, gewünschte Kuchendiagramme fehlten;
der Report-Einstieg zeigte außerdem nur das Cockpit. Sechs Verteilungen sind
jetzt interaktive SVG-Kuchen mit Werten/Prozenten und denselben Nachweisen.
Steuerung startet im Jahresreport, Cockpit enthält „Diagramme anzeigen“.
Keine Backend-/Import-/Paket-/Schemaänderung; kein erneuter Import für Kuchen.

TypeScript, neun UI-/Navigationsprüfungen und vollständige native Chrome-Abnahme
bestanden: sechs Kuchen, passende Detailzeilen bei Segment-/Legendenklicks,
Tastatur/Fokus, Standard-Einstieg und 390px-Ansicht. Desktop-Vorschau visuell
geprüft. Vite-Produktionsbuild bestanden; bekannte Chunkgrößenwarnung bleibt.
Commit/Push und Veröffentlichung folgen über den Sales-Release.

Vorheriger Report-Release
[37925361464](https://github.com/Linkybill/SalesPlattform/actions/runs/37925361464)
für 42bcd1ac8f43bf0582188e04b437dbe955112db4 erfolgreich abgeschlossen.
Dieser veröffentlichte Stand enthält die Reportdaten, noch keine Kuchendarstellung.

## Zusätzliche Reports implementiert und geprüft – 09.10.2026

Benutzerauftrag: alle im Screenshot-Abgleich fehlenden Reports ergänzen.
Umfang/Definitionen stehen in Projektkontext, Regelwerk und Entscheidungen.
Native Windows-Releasebuilds ohne Warnungen/Fehler; 185 Report-Assertions,
25 Kontaktregressionen und 113 neue Reportprüfungen bestanden. TypeScript,
Vite-Produktionsbuild, sechs Navigationsprüfungen und vollständiger Chrome-Test
einschließlich neuer Diagramme/Detaildaten, Terminvorbereitung, getrennter
Statuslisten und 390px-Ansicht bestanden. Desktop-Vorschau visuell geprüft.
Die bestehende Vite-Chunkgrößenwarnung bleibt. Bestehende Report-CI führt die
neuen Backendprüfungen automatisch aus.

Keine Migration, keine Paketaktualisierung, keine CRM-Schreibvorgänge.
Reports verwenden bereits synchronisierte Daten; fehlende individuelle
Terminarten können in den Tenant-AppSettings zugeordnet werden. Der
Zoho-Mapper fordert zusätzlich Appointment_Type an, sofern das Feld im
Schema existiert; bisher nicht geladene Feldwerte benötigen einen Import.
Produktive Übereinstimmung mit separaten Zoho-Analytics-Formeln ist nicht
nachgewiesen. Commit/Push und Release dieses Folgestands werden separat
über die genaue Quellrevision dokumentiert.

Vorheriger Rollout: b3415765003ba50336ae1f3473ae052bbb4744d8 über
[37920346947](https://github.com/Linkybill/SalesPlattform/actions/runs/37920346947)
erfolgreich abgeschlossen am 09.10.2026, 10:58:59 UTC. Enthält die
Kontakt-/R-07-Korrektur und die zuvor offenen Diagnosen, noch nicht diese
zusätzlichen Reports. Historische Kontaktmarker benötigen weiterhin einen
vollständig erfolgreichen Full-Import.

## Veröffentlichung des offenen Sales-Stands beauftragt – 09.10.2026

Benutzer beauftragt Commit/Push aller offenen Sales-Änderungen und den
GitHub-Release auf ax42-1/dev. Der Stand umfasst Kontaktzählung/R-07-Reparatur,
Shared 0.1.77, die bereits vorbereitete Organisationsdiagnose, vollständige
Tenant-Callback-Anzeige sowie zugehörige Tests und Betriebsdokumentation.
Zusätzlich zur Backend-Abnahme: native Windows-TypeScript-Prüfung,
Vite-Produktionsbuild und Theme-/Hook-/Usage-Browsertest bestanden; bekannte
Chunkgrößenwarnung bleibt. Der Release-Workflow prüft dieselbe Revision erneut
vor dem Rollout. Deploymenterfolg und Live-Erreichbarkeit separat nachweisen.
Nach erfolgreichem Backend-Rollout ist ein vollständiger fehlerfreier CRM-Import
für die historische Kontaktmarkerbereinigung nötig.

## Schlummernde Leads: Task-Kontaktfehler korrigiert – 09.10.2026

Benutzerscreenshot bestätigt TEAM-ARBEITSLISTE mit nur einem R-07-Treffer und
fälschlicher Fälligkeit im Januar 2027. Fehlende Sales-Manager-Rolle bzw.
persönlicher Besitzerfilter sind damit für diese Ansicht ausgeschlossen.
Codebefund: Nicht-Anruf-Aktivitäten, darunter eigene CRM-Tasks, schrieben
LastContactAt fort. Aufgaben konnten dadurch Reaktivierungen unterdrücken.
Zusätzlich wurde generisches Zoho Last_Activity_Time als Lead-Kontakt übernommen.

Lokal korrigiert: Tasks zählen nicht als Kontakt, echte E-Mails/qualifizierte
Gespräche bleiben maßgeblich; explizites Last_Contact bleibt erhalten. Ohne
Kontakt ist R-07 sofort fällig. Ein vollständig erfolgreicher Full-Import mit
Accounts, Leads, Calls und Emails rekonstruiert historische Kontaktmarker vor
der bestehenden Vollbewertung. Teilimporte und Importfehler blockieren die
Rekonstruktion. Kein Schemawechsel und kein neuer CRM-Schreibweg.

Native Windows-Abnahme: Releasebuild mit Warnungen als Fehlern ohne Warnungen/
Fehler, 153 bestehende Report-Assertions, 25 neue Kontakt-/Reaktivierungsprüfungen
und 282 bestehende Webhook-Prüfungen bestanden. Neue Fälle nutzen synthetische
EF-InMemory-Tenantdaten, die echte Repository-/R-07-Logik und PostgreSQL-
SQL-Übersetzung. Sie prüfen Tasks, Zukunftsdaten, gelöschte E-Mails,
Gesprächsqualifikation, historische Bereinigung, wiederkehrende Lead-Imports,
Tenant-Isolation, Fälligkeit und Schutz vor unvollständigen Reparaturen.
Die bestehende Report-CI führt diese neuen Prüfungen ebenfalls aus.

Prüfstand vor Veröffentlichung: kein Commit/Push/Deployment dieser Korrektur und kein Zugriff auf
produktive CRM-Antwortinhalte. Nach Backend-Rollout ist ein erfolgreicher
vollständiger CRM-Import erforderlich, anschließend die Arbeitsliste neu
bewerten. Tatsächliche Vollständigkeit gegenüber der Zoho-Analytics-Auswertung
ist noch nicht live nachgewiesen; fehlende Branchen-Diagramme sind ein
separater Implementierungsumfang. Bereits vorhandene lokale Änderungen aus
anderen Arbeiten wurden erhalten.

## HTTP 503 nach erfolgreichem Sales-Rollout – 08.10.2026

Release [37765883834](https://github.com/Linkybill/SalesPlattform/actions/runs/37765883834)
und CI [37765868077](https://github.com/Linkybill/SalesPlattform/actions/runs/37765868077)
für `1a332847e056affa85ca78da10e0b3dd3a3bc144` erfolgreich. Laufende Sales-Images
entsprechen den Release-Digests; das Frontend liefert die neue Reiternavigation.
Diese Nachweise allein bestätigen keine funktionsfähige Arbeitsliste.

Benutzer meldete danach HTTP 503. Auch das öffentliche Backend-Manifest gab
503 ohne Body zurück. Der RuntimeDrainReporter erhielt keine Bestätigung;
die vorgesehene Identitätsprüfung sperrte deshalb Backend-Anfragen, obwohl
die Container-Healthchecks erfolgreich waren. Live-Befund im Broker:
`identity-runtime-activity-v1.in.telemetry` hatte keinen Consumer und wartende
Nachrichten; die zugehörige Plattform-API-Verbindung hatte keinen Kanal mehr.
Der ursprüngliche Auslöser des Kanalverlusts ist nicht nachgewiesen.

Um 14:59 UTC ausschließlich die Plattform-API auf ax42-1 kontrolliert neu
gestartet, mit unverändertem Image-Digest
`89d97efac7d1459967f5f6c522c8bbafde0b0dd32e847d86ddf501e0d7600bac`.
Danach wieder aktiver Telemetrie-Consumer, abgearbeitete Warteschlange und
keine neuen Bestätigungsfehler im beobachteten Sales-Backend. Manifest über
öffentlichen HTTPS-Einstieg mit Windows-Zertifikatsprüfung: HTTP 200.
Arbeitsliste ohne Anmeldung: HTTP 401, wie vorgesehen. Bestehende angemeldete
Browser-Anfragen an `/api/worklist` um 17:00:47 und 17:01:47 CEST lieferten
HTTP 200. Dafür wurden nur technische Statuslogs geprüft; keine Tokens oder
CRM-Antwortinhalte ausgelesen. Eine vollständige fachliche Abnahme aller
Dashboard-Funktionen ist damit nicht verbunden.
Keine Sales-Geschäftslogik, Images, Berechtigungen oder Daten geändert.

## Sales-CI-Zugang eingerichtet – 08.10.2026

Der Release-Lauf `37618824152` vom 07.10. scheiterte vor dem Rollout an
fehlendem `APP_CI_KUBECONFIG`; der erfolgreiche Build war kein Deployment.
Auf Benutzerauftrag wurde auf dem bestehenden ax42-1 ein eingeschränkter
Sales-CI-Zugang eingerichtet und per Einzelassistent geprüft/veröffentlicht.
Das Environment `sales-plattform-ax42-1-dev` enthält jetzt drei `APP_CI_*`-
Secrets für SSH, Hostkey und Kubeconfig sowie sieben Zielvariablen. Dieser
Zugang verwendet den unterstützten direkten SSH-Tunnel; kein VPN-Secret.

SSH, TLS, eigene CI-Identität sowie Cluster-, Namespace- und Datenbank-UID
lokal verifiziert. Der GitHub-Zugangstest
[37765596356](https://github.com/Linkybill/SalesPlattform/actions/runs/37765596356)
von `main` ist erfolgreich. Er prüft noch keinen Rollout oder Image-Pull.
Clientzertifikat gültig bis 06.01.2027, 10:39:12 UTC; rechtzeitig erneuern.
Keine Schlüssel oder Zertifikatinhalte in Git. Plattformzugänge unverändert.
App-Rollout und tatsächlich laufende Image-Revision separat nachweisen.

## Gleichzeitiger Netz-/Logmitschnitt – 07.10.2026

Gemeinsame Aufnahme 01:48:12–01:51:13 CEST abgeschlossen; Benutzer meldete
währenddessen eine gespeicherte Zoho-Änderung. Kontrollaufruf um 01:48:46
mit leerem JSON erreicht Backend (HTTP 400, Trace
`ef35345206ad8fea7cc62497e78f6abf`). Derselbe Aufruf ist auf der externen
Schnittstelle enp5s0 und in Traefik-, Router- und Backend-Logs sichtbar.
Pcap: 31 erfasste Pakete, 31 vom Filter empfangen, 0 Kernel-Drops; alle
Pakete gehören einer Verbindung des Kontrollaufrufs an. Kein weiterer
beobachteter TCP-Verkehr auf Port 3003 im Aufnahmefenster. Podstände und
Restartzähler davor/danach unverändert. Logstreams enthalten Einträge bis
01:51:10; Fehlerdateien leer. Beim gesteuerten Stop meldeten die Logsammler
Exit 1; tcpdump endete mit dem geplanten Timeout (124).

Der Testaufruf geht über den Internetanschluss des Benutzer-Arbeitsplatzes,
nicht aus Zohos Netz. Die Beobachtung ist auf den aufgezeichneten Host-Port
und Zeitraum begrenzt: kein Nachweis über tatsächlichen Zoho-Versand,
Verzögerungen, Abweichungen beim Ziel oder Filter vor der Serverschnittstelle.
Insbesondere erklärt sie nicht rückwirkend die Support-403 vom September.
Originale liegen im Operator-Home in `zoho-capture.QKZl6Cyp`; keine Rohlogs
oder Paketdaten in Git aufnehmen.

## Beobachtungsgrenzen und gemeinsame Aufzeichnung – 07.10.2026

Access-Logging inzwischen durch Operator aktiviert und im Live-Export bestätigt:
308 Zeilen von 01:27:30 bis 01:35:30 CEST, darin nur der eigene leere
Webhook-Test um 01:27:41 (2 Byte, OriginStatus/DownstreamStatus jeweils 400).
Keine weitere protokollierte Callback-Anfrage; daraus folgt kein Nachweis,
dass Zoho nichts gesendet hat. TLS 1.2 ohne SNI wurde mit erfolgreicher
Zertifikatsprüfung getestet; das ist kein Test aus Zohos Netzwerk/Client.

Lesendes, zeitbegrenztes Serverskript `zoho-capture-20261007.sh` im
Operator-Home vorbereitet (lokale Kopie in `backend/obj/zoho-diagnostics`).
Es erfasst 180 Sekunden TCP/3003 auf enp5s0 in beiden Richtungen, parallel
Traefik-/Router-/Sales-Backend-Logs sowie Podstände davor/danach. Fehler und
tcpdump-Verluststatistik bleiben in eigenen Dateien; vorzeitiger Abbruch wird
vermerkt. Kein Neustart oder Firewall-Eingriff. Kontrollaufruf muss während
derselben Aufnahme von außen erfolgen, bevor negative Beobachtungen bewertet
werden. Pakete vor dem Server (etwa Provider-Firewall) und Zohos tatsächlicher
Versand sind damit weiterhin nicht beobachtbar. ShellCheck und Bash-Syntax
geprüft; die gemeinsame Aufnahme ist noch nicht gestartet.

## Prüfung der vorgeschalteten Infrastruktur – 07.10.2026

Export des laufenden `identity-platform-traefik` (Traefik 3.7.12), seiner
Boundary-ConfigMap und der Ingress-Ressourcen geprüft: App-Einstieg `:8444`
mit Prefix `/` zum Application-Router, Middleware `public-boundary,registered-app`,
keine zusätzliche Auth-/IP-Sperre, TLS mindestens 1.2 und `sniStrict: false`.
Zugriffslogging ist im Export nicht eingeschaltet. Die zuvor geprüften
Hostregeln und der Hetzner-Firewall-Screenshot zeigen Freigaben für IPv4/3003;
dies ist kein rückwirkender Nachweis für den Support-Aufruf vom September.

Temporäre JSON-Patches für Access-Logging und dessen Rücknahme unter
`backend/obj/zoho-diagnostics` vorbereitet und ins Operator-Home kopiert.
Sie prüfen Containername, Image und vorhandene Argumentliste, bevor sie nur
Logging-Argumente ersetzen. JSON-Logs erlauben ausgewählte Verbindungs-/Statusfelder;
Header und Queryparameter werden verworfen, Bodys nicht protokolliert.
Aktivierung benötigt interaktives sudo, ist noch nicht erfolgt und startet den
gemeinsamen Proxy wegen Recreate kurz neu. Ein späterer Helm-Rollout überschreibt
die temporäre Änderung. Kein behobener Zustellfehler oder echter Zoho-Eingang
nachgewiesen; TLS-Abbrüche vor HTTP erzeugen auch mit Access-Logging keinen
HTTP-Zugriffseintrag.

## Organisationsdiagnose – 06.10.2026

Der explizite Zoho-Verbindungstest liest jetzt die Organisations-ID über `/crm/v8/org`
und zeigt sie zusammen mit der API-Domain. Abruffehler liefern einen sicheren
Hinweis, keine bestätigte Organisation und keine Provider-Rohantwort.
Native Windows-Abnahme: Backend-Releasebuild mit Warnungen als Fehlern und
Frontend-TypeScript-/Vite-Build bestanden (bekannte Chunkgrößenwarnung).
Lokal vorbereitet, noch nicht deployt; keine Live-Organisationsabfrage und kein
Nachweis einer behobenen Callback-Zustellung. Beide Sales-Komponenten benötigen
einen Rollout. Interaktives Remote-sudo bleibt beim Operator.

## Vollständige Hook-URL sichtbar – 06.10.2026

Frontend zeigt unter „Callback-URL für diesen Mandanten“ die vollständige
Adresse aus validierter Basis-URL und aktiver Tenant-ID. Der Einstellungswert
steht getrennt im aufklappbaren Bereich „URL-Einstellung“. Die tatsächliche
Zoho-Registrierung bleibt separat prüfbar; Anzeige ändert keine Subscriptions.
Native TypeScript-/Vite-Abnahme und Chrome-Test mit exakter Tenant-URL sowie
390px-Layout bestanden. Bekannte Vite-Chunkgrößenwarnung. Für diese Änderung
ist das Frontend neu bereitzustellen; in diesem Lauf kein Server-Rollout.

## HTTP 503 nach gemeldetem Remote-Rollout – 06.10.2026

ReplicaSet-Vergleich durch Benutzer bestätigt: Die Runtime-Podvorlagen vom
28.09. verwendeten das Init-Image `runtime-agent@sha256:02161f6a78d6384cac7d8e314cd10f9c99b81b5bc52fd848f252df453c336cc2`.
Die neuen Vorlagen vom 06.10. um 01:26:19 CEST verwenden
`runtime-agent@sha256:a1db4fd9b788aae3023f4cfc749bec4873fa109589c218d7caaaab93d8db41b9`.
Beide Stände haben `IfNotPresent` und keine imagePullSecrets. Eine Änderung
der Pull-Policy ist damit ausgeschlossen. Der neue Digest und der zugehörige
anonyme GHCR-Pull mit 401 sind belegt; warum der alte Digest zuvor nutzbar
war (z.B. lokaler Imagebestand oder damaliger Registry-Zugriff), ergibt sich
nicht aus ReplicaSets. Explizites IfNotPresent im lokalen Fix allein behebt
diesen Vorfall nicht; maßgeblich ist die Weitergabe der Pull-Secret-Verweise.

Historischer Vergleich: Die lokalen Sales-Releasewerte vom 20.09., 28.09.
und 06.10. enthalten jeweils ein leeres `imagePullSecret`; dessen Fehlen ist
also keine neue Änderung dieses Sales-Rollouts. Der Plattform-Executor behält
laut bereits am 18.09. enthaltenem Code das bisherige Init-Image bei gleicher
App-Imageversion. Bei geändertem App-Image übernimmt er das aktuell konfigurierte
Helper-Image. Das ist ein belegter möglicher Auslöser beim nächsten App-Rollout,
aber der tatsächliche alte Init-Digest ist ohne alte Live-ReplicaSets noch
nicht bestätigt. Lesender ReplicaSet-Vergleich beim Benutzer angefragt, da
der eigene SSH-Aufruf weiterhin am interaktiven sudo-Erfordernis scheitert.

Nachfolgend durch Benutzer-Liveausgaben eingegrenzt: Bootstrap-Backend und
-Frontend laufen 1/1 Ready mit dem richtigen neuen Release. Beide Runtime-
Instanzpods hängen in `Init:ImagePullBackOff`; `identity-routing-address`
versucht das private Plattform-Runtime-Agent-Image anonym von GHCR zu laden
und erhält HTTP 401. Damit liegt der nachgewiesene Startfehler beim privaten
Init-Image, nicht beim Sales-App-Image. Plattformkorrektur für die Weitergabe
der Agent-Pull-Secret-Verweise an Runtime-Pods sowie explizites IfNotPresent
lokal umgesetzt und mit 39 .NET- und fünf Helm-/Pipeline-Tests geprüft.
Details im Plattform-KI-Kontext vom 06.10.2026. Agent-/Chart-Rollout und
Live-Erfolg der beschriebenen Betriebsreparatur stehen noch aus.

Benutzer meldet erfolgten Rollout, danach fehlendes Frontend. Öffentlich
reproduziert: `/` liefert 503 „No running frontend component container is
available.“, `/manifest.json` liefert 503 für das Backend. Router-Pod laut
Antwortheader: `identity-platform-application-router-7d4b98749b-5lq4w`.
Der lokale Releasebeleg
`app-sales-plattform-4efc8f6da7334c44979a960cf4dd7cc7` enthält Shared 0.1.77,
beide Komponenten mit Tag
`sha-f21bab5f18feaca5c3c05717acbeef852e01f0e5-1791242414468-1`, Namespace
`identity-platform` und die richtige öffentliche URL. Dies bestätigt die
Build-/Releasekonfiguration, nicht die Runtime-Registrierung.

Der zentrale Remote-App-Deploy wartet nur auf den Bootstrap-Rollout;
Registrierung, Runtime-Instanzplanung und Router-Erreichbarkeit sind keine
Erfolgskriterien dieses Skripts. Die 503-Antwort belegt fehlende nutzbare
Routingziele für beide Komponenten, noch nicht deren genaue Ursache.
Live-Pod-/Agent-/Registrierungsdiagnose benötigt Operatorzugriff: SSH funktioniert,
`sudo -n` verlangt ein Passwort und unprivilegiertes kubectl darf die
K3s-Konfiguration nicht lesen. Deploymentausgabe beim Benutzer angefragt;
keine spekulative Änderung an Replikas, Routing oder Berechtigungen.

## Bibliotheksupdate und Webhook-Abnahme 06.10.2026

GitHub Packages direkt abgefragt: Shared **0.1.77** ist die neueste stabile
NuGet-Version und ersetzt in Sales **0.1.74**. React **0.1.60** ist weiterhin
der aktuelle veröffentlichte npm-Stand; mit `npm ci` frisch installiert,
Manifest und Lockfile bleiben auf dieser exakten Version. Keine lokale
Paketkopie und keine neue Veröffentlichung.

Der bereits gesicherte Callback-Fix bleibt aktiv: Der Adapter erhält Basis-URI
und Tenant-ID getrennt und bildet `notify_url` mit `?tenant_id=<Mandanten-ID>`
direkt im ausgehenden Payload. Fehlender Tenant oder Query in der Basis-URI
werden vor Versand abgewiesen. Der manuelle Hook-Job ersetzt die alten Channels.

Nativ unter Windows bestanden: Releasebuild mit Warnungen als Fehlern,
282 Webhook-Prüfungen, 153 Report-Prüfungen, 23 Verbrauchs-/SQL-Prüfungen,
34 Zoho-Task-Payload-Fälle, 22 Webhook-/Routing-/Theme-/Navigationsverträge
sowie TypeScript-/Vite-Produktionsbuild. Bekannte Vite-Chunkgrößenwarnung.

Beide Linux/amd64-Releaseimages über die zentralen App-Buildfunktionen lokal
erfolgreich gebaut (kein Upload): Backend-Manifestdigest
`sha256:ac25e3229f4adab1841fff9c66972bd7f3ccb009cb36286e6ea23f9a213efcaa`,
Frontend-Manifestdigest
`sha256:59c688d203a85b67783e6781071f3d085cb51d2f80972dc36d58af2d159a76ea`.
Temporäre Releasewerte und Image-Tags liegen unter
`backend/obj/webhook-release-20261006/`. Der Build enthält die lokale
Shared-Pin-Änderung zusätzlich zum bestehenden Commit; der SHA-Anteil des
Release-Tags allein beschreibt diesen uncommittierten Unterschied nicht.

Deploymentplan für `ax42-1`/`dev` gegen Plattform `ax42-1` als Vorschau
aufgelöst; öffentlicher Sales-Einstieg weiterhin `https://176.9.57.203:3003`.
SSH und Docker erreichbar. Der Server verweigert `sudo -n k3s kubectl ...`
mit `sudo: a password is required`. Auch der vorgesehene Operator-Rollout
verlangt interaktives sudo; ohne diese Eingabe kein Server-Rollout und keine
Live-Neuregistrierung. In einer nativen PowerShell 7 im Sales-Appverzeichnis:

```powershell
./deploy-all.ps1 -Target ax42-1 -PlatformTarget ax42-1 -Environment dev
```

Danach im betroffenen Tenant „Hooks aktualisieren“ ausführen, die registrierte
URL einschließlich Tenant-Query prüfen und eine echte Zoho-Zustellung abnehmen.
Lokale Tests und gebaute Images sind kein Nachweis einer behobenen Live-Zustellung.

## Lokale Sicherung 04.10.2026

Alle offenen Code-, Test- und Kontextänderungen werden auf Benutzerauftrag
gemeinsam committed. Enthalten sind Zoho-Callback-/Schema-/Mapping-Korrekturen,
die ausschließliche Webhook-Konfiguration über Tenant-AppSettings,
Reportannahmen für fehlende EUR-Währung bzw. fehlenden Betrag und die
Jahresziel-Maske samt API, Validierung und Konfliktschutz. Die nachfolgenden
Arbeitsberichte behalten ihre ursprünglichen Datums- und Rolloutgrenzen.
Keine erneute Live-Zoho-Registrierung, kein Deployment oder Paket-Publish;
ein lokaler Commit ist kein Nachweis der produktiven Wirksamkeit.

Vor der Sicherung nativ unter Windows erneut geprüft: **153 Report-/Mapping-
Prüfungen, 282 synthetische Zoho-Webhook-Prüfungen, zehn Webhook-Vertragstests
und die Frontend-TypeScript-Prüfung bestanden**. Die Tests schreiben weder
in eine produktive Datenbank noch nach Zoho.

## Dokumentationsabgleich 02.–03.10.2026

Git-Historie und Arbeitsbaum wurden am 03.10. gelesen. Keine neuen Sales-Commits
in diesem Zeitfenster; bestehende lokale Änderungen betreffen Zoho-Adapter,
Schema-/Hook-Verarbeitung, Webhook-Settings und Deployment-Defaults sowie
Reports/Jahresziele mit Frontend und Tests. Die folgenden datierten Abschnitte
bleiben deren Nachweise. Weder neue Tests noch ein Sales-Rollout oder eine
Zoho-Live-Neuregistrierung wurden durch diesen Dokuauftrag durchgeführt.
Plattform-Shared 0.1.77 in Aufmass ist kein automatisches Sales-Paketupdate.
GAEB und Azure-Security sind in ihren jeweiligen Repository-Kontexten verlinkt,
siehe [Projektkontext](00-projektkontext.md).

## Callback-Registrierung erzwingt Tenant-ID – 30.09.2026

Lokal: Zoho-Adapter erhält Basis-URI und Tenant-ID getrennt und baut daraus
die vollständige notify_url direkt im Request-Payload. Ungültige Tenant-ID
oder Query in der Basisadresse werden vor Versand abgewiesen.
Native Windows-Abnahme: 282 synthetische Zoho-Prüfungen einschließlich
Releasebuild und zehn Webhook-Vertragstests bestanden. Zwei bereits
veraltete Teststellen (fehlender Abstractions-Import und Event-Parameter
bei CanKeepSubscription) an den vorhandenen Produktionsstand angepasst.
Kein Deployment, keine Live-Neuregistrierung oder erfolgreiche Zustellung
in diesem Lauf nachgewiesen. Der Supportbefund vom 28.09. bleibt dadurch
nicht als produktiv behoben gewertet.

## Zoho-Webhook-URL nur noch Mandanten-AppSetting – 20.09.2026

`Zoho__WebhookUrl` wird nicht mehr in `appsettings.Deployment.json`, im lokalen
Deployment-Environment oder über `Zoho:WebhookUrl` konfiguriert. Die Hook-
Basisadresse bleibt als Manifest-Setting `zoho.webhookUrl` im Scope `tenantApp`
erhalten und muss pro Mandant unter Tenant-Portal → SalesPlattform → AppSettings
gesetzt werden. Fehlt der Wert, blockieren Hook-Job, Übersicht und Live-Prüfung
sichtbar statt auf einen globalen Deployment-Default zurückzufallen. Die
Tenant-ID wird bei Registrierung weiterhin automatisch als Query ergänzt.

Statisch geprüft: Deploymentprofile und lokales Environment enthalten keinen
Webhook-Default mehr, der Backend-Resolver hängt nicht mehr von `ZohoOptions`
ab, und Doku/UI verweisen nicht mehr auf einen Deployment-Fallback. Native
Windows-Regressionen sind noch offen, weil Windows-PowerShell aus der aktuellen
WSL-Sitzung mit `UtilBindVsockAnyPort` nicht gestartet werden konnte.

## „Hooks aktualisieren“ baut Hooks neu auf – 20.09.2026

Der Benutzerbefund `SubscriptionsUnchanged: 12`, `SubscriptionsRenewed: 0`
belegte den bisherigen No-op bei einem manuellen Wartungslauf. Jetzt erzwingt
`Trigger = manual` neue Channels/Tokens für alle verfügbaren relevanten Module.
Geplante Läufe bleiben fristgesteuert. Der bisher irreführende reine Lesebutton
heißt „Übersicht aktualisieren“. „Hooks aktualisieren“ startet nach Bestätigung
den bestehenden tenantadmin-geschützten Plattformjob, einschließlich zentraler
Queue/Exklusivgruppe, ohne neue Plattform-API oder Shared-Paketversion.

Neu anlegen/bestätigen → lokal speichern → alten Channel deaktivieren/bestätigen.
Fehler werden pro Modul isoliert und sicher im Jobprotokoll sichtbar. Bei
Registrierungsfehler bleibt der alte lokale Status unangetastet, bei unklarem
DB-Commit werden keine Channels gelöscht; bei Cleanup-Fehler bleibt die neue
Zuordnung aktiv. Cancellation/Prozessabbruch können Channels bis zum Ablauf
hinterlassen; keine automatische Orphan-Bereinigung. Der bestehende Crawl bleibt
Lückenschluss. Siehe [Neuaufbau und Grenzen](02-datenmodell-und-zoho.md#hooks-wirklich-aktualisieren).

Native Windows-Abnahme: **276 synthetische Zoho-Prüfungen**, **10 Webhook-
Vertragstests**, Backend-Releasebuild ohne Warnungen/Fehler, TypeScript-/Vitebuild
und Chrome-Test bestanden. Abgedeckt sind Bestätigung/Abbruch/Doppelclick,
tenantbezogener POST, 403/409/unklare Antwort ohne automatischen Retry, sichere
Providerbestätigungen, Registrierungs-/Speicher-/Cleanup-Fehler, unklarer Commit
und Cancellation an den Phasengrenzen. Bekannte Vite-Chunkgrößenwarnung bleibt.

Noch kein Rollout oder Live-Zoho-Schreibtest. Sales-Backend und -Frontend neu
bereitstellen, danach im Tenant „Hooks aktualisieren“ bestätigen oder den Job
manuell starten. Bei zwölf vorhandenen verfügbaren Hooks und vollständigem
Erfolg erwartet: `SubscriptionsRenewed: 12`, `SubscriptionsUnchanged: 0`, keine
Warnungen. Eine Cleanup-Warnung kann trotz erhöhtem Renewed-Zähler auftreten;
immer Warnungen/Jobprotokoll prüfen, danach Live-Prüfung und neuen Testanruf.
Keine OAuth-/Firewall-/Schlüsseländerung, keine Migration, kein Commit/Push.

## Erweiterte Zoho-Hook-Diagnose – 20.09.2026

Der vorhandene manuelle Prüfbutton ergänzt URL/Ablauf/Ereignisse um Feldfilter,
sicheren Token-Hash-Vergleich und lokalen Channel-Status/Ablauf. Keine Rohdaten,
Tokens oder Hashes im Browser/Log; keine Registrierungsschreibzugriffe oder
Callback-Proben. Unbekannte Filterformate sind nicht prüfbar, nicht automatisch
filterfrei. Nach dem Providerabruf nochmals gelesener lokaler Zustand schützt
vor einer Bestätigung inzwischen erneuerter Channels. Details und Grenzen:
[Zoho-Diagnose](02-datenmodell-und-zoho.md#registrierung-direkt-bei-zoho-prüfen).

Native Windows-Abnahme: Backend-Releasebuild ohne Warnungen/Fehler, **213
synthetische Zoho-Prüfungen**, **9 Webhook-Vertragstests**, TypeScript-/Vitebuild
und Chrome-Smoke-Test bestanden. Browserfälle umfassen Erfolg, Feldbedingungen,
Token-Abweichung, lokalen Ablauf, Scope/403, Wiederholung und 390px-Layout.
Bekannte Vite-Warnung für einen JS-Chunk über 500 kB bleibt. Der erste Testlauf
hatte veraltete Paketauflösung; Restore mit `backend/NuGet.Config` und bereits
vorhandenen Paket-Credentials im Testprozess löste dies ohne Credentialänderung.

Noch nicht ausgerollt. Für diese Erweiterung **nur Sales-Backend und -Frontend**
neu bauen/deployen; keine Migration, kein Plattform-/Shared-Paketupdate.
Danach im gewünschten Tenant **Import → Hooks und Ereignisse → Calls →
Registrierung bei Zoho prüfen**. Die echte Providerantwort und Callback-Zustellung
bleiben live abzunehmen. Zum damaligen Diagnosestand erzwang ein manueller Start
noch keine Erneuerung; die nachfolgende Neuaufbau-Korrektur ändert dies explizit.
Keine Live-Zoho-Abfrage, kein Commit/Push oder Serverdeployment in diesem Lauf.

## Direkte Paketaktualisierung – 19.09.2026

Shared **0.1.74** und Common-React **0.1.60** aus GitHub Packages integriert.
Die Komponenten wurden lokal nativ gebaut und direkt veröffentlicht, ohne
Git-Push oder Publish-Workflow. Die Korrekturen betreffen zentrale Trace-Suche
und die lokale Diagnose von Logexportfehlern. Vorhandene Zoho-/UI-Änderungen
bleiben erhalten. Kein Serverdeployment durch dieses Paketupdate.

Nativ unter Windows: frischer Registry-Restore, Backend-/Frontendbuild,
TypeScript-Prüfung und zwölf Root-/Theme-/Navigationsverträge bestanden.
Der Theme-Vertrag prüft eine exakte Registry-Version samt Lockfile, installiertem
Paket und Theme-Funktionen, ohne die historische Version 0.1.59 festzuschreiben.
NuGet-Download und npm-Lockfile stimmen per Hash mit den veröffentlichten
Artefakten überein.

## Zoho-Registrierung live prüfen – 19.09.2026

Frontend/Backend um **Import → Hooks und Ereignisse → Registrierung bei Zoho
prüfen** erweitert. Modul wählen, manuelle lesende Zoho-Abfrage; die normale
Übersicht ruft Zoho nicht auf. Lokale Channel-ID/Soll-URL werden tenantisoliert
aufgelöst. Rückgabe ohne Tokens/Rohantworten; Vergleich von Callback-URL,
Ablauf und Ereignissen. Kein automatisches Reparieren oder Zustelltest.
Details: [Liveprüfung](02-datenmodell-und-zoho.md#registrierung-direkt-bei-zoho-prüfen).

OAuth-Defaults und Overrides ergänzen `ZohoCRM.notifications.READ`. Bestehende
Verbindungen benötigen bei Scope-Fehler nach dem Rollout eine erneute
Autorisierung über **Zoho verbinden**; kein stilles Upgrade bestehender Grants.
Kein Plattformupdate, keine Migration und keine neue Shared-/React-Version.

Nativ unter Windows bestanden: Releasebuild mit **161 synthetischen Webhook-
Prüfungen**, **9 Webhook-Verträge**, Scope-Tests, TypeScript-/Vitebuild sowie
Chrome-Smoke-Test einschließlich neuer Liveprüfungs-UI und bestehender
Theme-/Hook-/Usage-Fälle. Bekannte JS-Chunkgrößenwarnung bleibt. Keine echte
Zoho-Lese-/Schreibanfrage in diesen Tests, kein Commit/Push oder Deployment.
Zum Bereitstellen Sales-Backend und -Frontend neu bauen/ausrollen; Live-Abnahme
und die Ursache der bisher fehlenden Zoho-Zustellung bleiben offen.

## Hook-Registrierung: `channel_expiry` korrigiert – 19.09.2026

Gemeldeter Livefehler: Zoho lehnt `channel_expiry` bei `/crm/v8/actions/watch`
mit HTTP 400 / `INVALID_DATA` (erwartet `datetime`) ab. Der Sales-Adapter
verwendet jetzt ganze Sekunden mit explizitem Offset statt `.ToString("O")`.
Die Laufzeit bleibt unverändert unter sieben Tagen. Details:
[Zoho-Hook-Datumsformat](02-datenmodell-und-zoho.md#zoho-hook-registrierung-datumsformat).

Regression zuerst mit altem Format reproduziert (Zeitstempel mit sieben
Nachkommastellen), danach nativ unter Windows bestanden: **132 Webhook-/Settings-
Prüfungen** einschließlich 45 neuer Payload-Prüfungen sowie **34 Task-Payload-
Fälle**, jeweils mit Release-Build. Nur synthetische Daten, keine CRM-Aufrufe.
Kein Deployment, Push oder neuer Commit in diesem Korrekturlauf. Sales-Backend
neu bauen/ausrollen, anschließend `CRM-Hooks erneuern` manuell starten und
eine neue Zoho-Änderung bis Eingang und Verarbeitung prüfen. Live-Abnahme offen.
Für diesen Fix keine Plattform-, Shared-Paket- oder Datenbankänderung erforderlich.

## Aktueller Quellenabgleich und Sicherungsstand – 19.09.2026

Der gesamte lokale Arbeitsstand wird je Repository committed; dieser Auftrag
umfasst keinen Push oder Rollout. Die datierten Abschnitte darunter sind
historische Umsetzungsschritte. Angaben wie "kein Commit/Push" und alte Paket-
Pins beschreiben deren damaligen Zeitpunkt. Benutzer-Deployments wurden gemeldet,
ihre Image-/Quellrevisionen hier aber nicht erneut geprüft.

Aktuelle Paketdateien: Shared **0.1.73**, Common-React **0.1.59** einschließlich
Registry-Lockfile. Quellstand enthält Arbeit/Steuerung-Navigation, Report-
Nachweistabellen, Common-Themes, tägliche CRM-Verbrauchsauswertung, tenantbezogene
Hook-URL/Übersicht und Webhook-Vertrag sowie Zoho-Scope-/Task-Payload-Korrekturen.
Es gibt jetzt vier synthetische .NET-Prüfprogramme unter `tests/` (keine
Live-CRM-Integrationstests); ältere Aussagen "kein .NET-Testprojekt" gelten nicht
als Beschreibung dieser Regressionen.

Vor Sicherung erneut nativ unter Windows geprüft: 34 Task-Payload-Fälle,
87 Webhook-/Settings-Prüfungen, 129 Report-Assertions, 23 Verbrauchs-/SQL-
Prüfungen, 18 Node-Verträge sowie Scope-/HTTPS-/Pipeline-Prüfungen bestanden.
TypeScript-/Vite-Produktionsbuild bestanden; bekannte Warnung für einen JS-Chunk
über 500 kB bleibt. Der SQL-Test übersetzt die echte Npgsql-Abfrage, ohne eine
Datenbank zu kontaktieren. Keine produktiven CRM-Aufrufe, keine Schlüsseländerung.

Der zentrale SSH-Fix gilt bereits mit aktualisiertem lokalem Plattform-Tooling.
Die App-Fehlerisolation benötigt dagegen API/DeploymentController/Router-Rollout,
keine Sales-/Aufmass-Neuinstallation. Der Webhook-Vertrag erfordert separat
zuerst die Plattform und danach Sales-Manifest/Backend. Quellen, Tests und
Live-Grenzen: [Plattformstand 19.09.2026](../../../../IdentityPlattform/docs/stand-2026-09-19.md).

```powershell
# Sales: konfigurierte Platzierung nur anzeigen
.\deploy-all.ps1 -Environment dev -Preview
# Explizit: beide Targets sind Pflicht; kein stiller Standortwechsel
.\deploy-all.ps1 -Target ax42-1 -PlatformTarget ax42-1 -Environment dev -Preview
```

## Tagesverbrauchsdiagramm – 19.09.2026

Frontend/Backend um `/api/integrations/usage/daily` und den Tagesverlauf in
API-Verbrauch erweitert. 7/30/90 UTC-Tage, geschätzte Verbrauchseinheiten,
Requests und Fehler; getrennte Reihen je Provider/Verbindung/Einheit und
Tageswerttabelle. Tenant-Admin-Zugriff und lokale Tenant-Datenhaltung bleiben.
Keine neue Migration oder Shared-Paketversion. 23 synthetische Aggregations-/
SQL-Übersetzungsprüfungen und nativer Chrome-Test bestanden. Kein Rollout,
kein Commit/Push, keine produktiven CRM-/Datenbankabfragen.
Abschließender Backend-/Test-Releasebuild ohne Warnungen/Fehler, Frontendbuild
und 18 bestehende Theme-/Navigation-/URL-/Webhook-Verträge bestanden. Bekannte
Vite-Warnung wegen eines JavaScript-Chunks über 500 kB bleibt unverändert.

## Korrektur: mandantenbezogene Hook-URL – 19.09.2026

Das Sales-Manifest registriert jetzt `zoho.webhookUrl` im Scope `tenantApp`,
Anzeige **Zoho Webhook-URL** unter Tenant-Portal → SalesPlattform → AppSettings.
Kunden mit verschiedenen Frontend-Hosts verwenden jeweils ihre eigene URL.
Job und Übersicht lesen denselben Tenant-Wert; leer/nicht gesetzt blockiert
die Hook-Registrierung sichtbar. Es gibt keinen Deployment-Fallback. Ungültige
URLs blockieren die Registrierung; sie werden nicht durch eine andere Adresse
ersetzt. Eine Änderung wirkt beim nächsten Hook-Job ohne OAuth-Neuverbinden oder Backend-Neustart.
Zum Bereitstellen des neuen Settings muss dieser Backend-/Manifeststand ausgerollt
werden; Anzeige der Quelle benötigt auch das neue Frontend. Keine neue
Paketversion/Migration. Keine Domains/Zertifikate provisioniert, kein Live-Rollout.

Native Abnahme: 87 Hook-/Settings-Prüfungen, 18 Verträge, Backend-/Frontendbuild
und Chrome-Test bestanden. Zwei verschiedene Kunden-Hosts werden getrennt
aufgelöst; Benutzerwerte und fremde Tenant-Werte überschreiben den Mandantenwert
nicht. Frontend-Build weiterhin mit bekannter Chunkgrößenwarnung.

## Hook-Übersicht und Ereignislogs – 19.09.2026

Sales-Frontend und -Backend lokal erweitert: CRM-Integration zeigt Tenant-Admins
URL, Modulregistrierungen und Ereignisstatus; technische Logs und Joblogs nutzen
die Ereignis-ID. Endpoint `/api/integrations/zoho/hooks` ist lesend und zusätzlich
Tenant-Admin-geschützt. Neue Queue-Payloads werden ohne Prüf-Token gespeichert.
Kein Paketupdate und keine Migration. Bestehende Alt-Payloads bleiben unverändert.

Native Backend-/Frontend-Builds, 71 Hook-Prüfungen, 16 Vertragstests und Chrome-
Test (Filter, Pagination, Fehler/Refresh, Detailansicht, mobile Darstellung)
bestanden. Bekannte Frontend-Chunkgrößenwarnung. Kein Commit/Push oder Rollout.
Für diesen Arbeitsstand gelten weiterhin die unten beschriebenen API-/Router-
Voraussetzungen des öffentlichen Webhook-Vertrags. Nach dem Rollout Schema-Cache
und `CRM-Hooks erneuern` prüfen/starten. Der konfigurierte Job verarbeitet bis zu
100 wartende Ereignisse pro Lauf; die Übersicht ändert den Zeitplan nicht.

## Common-Themes integriert – React 0.1.59, 19.09.2026

Das lokal gebaute gemeinsame React-Paket **0.1.59** wurde in GitHub Packages
veröffentlicht. Sales verwendet es aus der Registry in `frontend/package.json`
und `package-lock.json`, kein lokaler Paketverweis. Der gemeinsame Umschalter
bietet Hell/Dunkel/System; Sales initialisiert die Browserpräferenz vor dem
ersten React-Render. Eigene Stylesheets verwenden die gemeinsamen Theme-Tokens.

Native Windows-Prüfungen: 138 Common-Tests, zwölf Sales-Integrations-/Navigations-/
URL-Tests, Typecheck und Produktionsbuild bestanden. Chrome-Test mit installiertem
Registry-Paket ohne Alias prüft Systemmodus, Umschaltung, gespeicherte Auswahl
nach Reload, Report-Dialog/Tabelle und 390px-Handylayout. Bekannte Vite-Warnung:
ein JS-Chunk über 500 kB. Kein Serverrollout, kein Commit/Push dieses Arbeitsstands.

Für die Themes kann Sales nun mit diesem lokalen Arbeitsstand gebaut/ausgerollt
werden. Git-/CI-Rollout benötigt zusätzlich dessen Commit/Push. Der ebenfalls
lokal enthaltene Webhook-Vertrag verlangt separat zuerst die aktualisierte
Plattform-API und den Application Router (siehe folgenden Abschnitt). Keine neue
NuGet-Version erforderlich. Aufmass wurde in dieser Sales-Integration nicht verändert.

## Webhook-Anbindung 19.09.2026 – lokaler Implementierungsstand

Remote-Deploymentprofile setzen keine `Zoho__WebhookUrl` mehr. Die öffentliche
Callback-Basis-URL ist ausschließlich das Tenant-AppSetting `zoho.webhookUrl`.
Das Backend-Manifest meldet den exakten POST-Pfad
über den generischen `webhooks`-Vertrag an der Plattform an. Hierfür sind
**zuerst Plattform-API und Application Router, danach Sales** neu auszurollen;
anders als beim separaten ValidateSet-Skriptfix ist das eine Laufzeitänderung.
Shared 0.1.73 überträgt das Manifest bereits unverändert; keine neuen NuGet-/npm-
Pakete und keine Datenbankmigration. Danach im Tenant `CRM-Hooks erneuern`
manuell starten; dort werden Channel und Token automatisch verwaltet. Keine
manuelle Channel-/Tokenpflege; die Tenant-ID wird bei Registrierung ergänzt.
URLs werden je Tenant unter `zoho.webhookUrl` gepflegt (siehe Korrektur oben).

Geprüft unter nativem Windows: synthetische Webhook-Sicherheits-/URL-/Erneuerungs-
Tests (`tests/ZohoWebhook`), vier Sales-Deployment-Vertragstests und Rendern der
echten Sales-Profile für ax42-1 und ax42-2. Plattform: komplette API-/Router-Suite
(955 bestanden, 13 übersprungen) und neun Runtime-Profiltests. Kein Serverrollout,
keine Live-Zoho-Anfrage. Für den Betriebsnachweis muss danach eine reale Änderung
in Zoho als verifiziertes Event und beim Hook-Wartungslauf als verarbeitet erscheinen.

## Paketupdate 19.09.2026 – React 0.1.58 / Job-Liveverbindung

Frontend-Manifest und Registry-Lockfile referenzieren das lokal gebaute und in
GitHub Packages veröffentlichte `@hammer2fall/identity-platform-react` **0.1.58**
(Plattform-Commit `7538c13`). Die zentrale SignalR-Anbindung verwendet bei
Cross-Origin-Aufrufen Bearer-Tokens ohne Browser-Credentials (`withCredentials:
false`). Der Fix ist im installierten Registry-Paket nachgewiesen; kein lokaler
Tarball-Verweis. NuGet bleibt auf dem bereits veröffentlichten
`IdentityPlatform.Shared` **0.1.73**.

Nativ unter Windows: Paketinstallation, TypeScript-Prüfung, Vite-Produktionsbuild
und alle drei Root-URL-/Runtime-Profiltests bestanden. Der Testloader bindet die
neue `SessionView`-Abhängigkeit aus dem tatsächlich installierten Paket ein.
Vite meldet weiterhin einen Chunk über 500 kB. Kein Serverrollout oder Nachweis
einer erfolgreichen Live-Verbindung; dafür Sales neu bauen/ausrollen und die
Jobübersicht im Browser prüfen. Die folgenden Abschnitte sind historische Stände.

## Paketupdate 17.09.2026 – Shared 0.1.73

Das Backend referenziert das veröffentlichte `IdentityPlatform.Shared` **0.1.73**
(Plattform `cc8c7e1`, erfolgreicher Publish-Lauf `35222731466`). Nativ unter
Windows: frischer Restore aus GitHub Packages und Release-Build ohne Warnungen
oder Fehler bestanden. Sales hat weiterhin kein eigenes .NET-Testprojekt;
der Build ist kein API-Test. React bleibt unverändert.
Shared liefert aggregierte Broker-Drain-Meldungen; die vorhandene Jobintegration
bleibt appseitig bestehen. Server-Enrolment ist Aufgabe des Infrastruktur-Agenten.
Kompatible Plattform und Runtime-Infrastruktur vor der App separat aktualisieren.
Kein Serverrollout; ältere Paketstände unten sind historische Nachweise.

## CI-VPN 17.09.2026

Der Release-Workflow übergibt `APP_CI_TRANSPORT`/`APP_CI_VPN` an das zentrale
Plattform-Tooling. Serverbootstrap 00 richtet optional zum bestehenden
Plattformbetrieb einen gemeinsamen App-CI-Zugang einschließlich separatem
WireGuard-VPN auf UDP 51821 ein; 02 veröffentlicht den Repository-/Environment-
Peer als Secret. Diese 02-Phase läuft im vollständigen 00-Aufruf automatisch,
einschließlich Setzen des geprüften Tooling-Pins nach erfolgreicher Plattform-CI.
Deployment bleibt separat. Die bestehenden Plattform-Credentials bleiben unverändert.
Workflow und VPN-fähigen Plattform-Commit veröffentlichen; vollständigen
geprüften SHA in `IDENTITY_PLATFORM_DEPLOY_REF` setzen. Alter Pin mit VPN wird
abgewiesen, kein öffentlicher SSH-Fallback. Keine App-/Paketänderung und kein
durch diese Änderung nachgewiesener Live-Rollout.

## Pipeline-Umstellung 16.09.2026

`Deploy SalesPlattform` (`.github/workflows/release.yml`) rollt ausschließlich
Sales auf `ax42-1/dev` im Namespace `identity-platform` aus, neben der Plattform.
Keine Plattform-/Datenbankaktualisierung. App-CI, GHCR-Builds und digest-gepinnter
Helm-Rollout nutzen dasselbe zentrale Tooling wie Aufmass. Kein SCP/Remote-Shell-
Deployment. `access_only` prüft nur den Zugang; Standard ist echter Rollout.
Environment: `sales-plattform-ax42-1-dev`, eigene `APP_CI_*`-Zugangsdaten,
Repository-Secret `PACKAGES_TOKEN` und vollständiger geprüfter Plattform-SHA
in `IDENTITY_PLATFORM_DEPLOY_REF`. Deployment ausschließlich von `main`,
ohne Branch-Override; das Environment ebenfalls auf `main` begrenzen.
Anleitung: [App-Pipelines](../../../../IdentityPlattform/docs/app-pipeline.md).
Veröffentlichung auf `main` beauftragt. GitHub-Environment ausschließlich für
`main` eingerichtet; App-CI-Secrets/Zielvariablen und Repository-Secret
`PACKAGES_TOKEN` fehlen noch (Prüfung 16.09.2026). Deshalb noch kein Deployment,
keine Secret-/RBAC-/Paketänderung. Ältere Meldungen unten sind historische Stände.

## Paketupdate 15.09.2026 – zentrale Browser-Authentifizierung

Frontend-Manifest und Registry-Lockfile verwenden das veröffentlichte
`@hammer2fall/identity-platform-react` **0.1.56** (Plattform `039b179`,
erfolgreicher Publish `34949426286`). NuGet bleibt unverändert auf **0.1.71**.
Die vorhandenen `authorizedFetch`-Aufrufe profitieren ohne Axios-Umbau von
gemeinsamer Token-Erneuerung, Erkennung verspäteter 401 und höchstens einem
GET-/HEAD-Replay. Schreibaktionen werden nicht automatisch wiederholt;
Netzwerkfehler und beliebige 401 löschen keine gültige Sitzung. Job-Liveverbindungen
und Browser-Logs beziehen Tokens ebenfalls zentral.

Nativ unter Windows: Neuinstallation aus dem Registry-Lockfile, Typprüfung
und Frontend-Produktionsbuild bestanden. Kein Serverrollout.
Die folgenden Abschnitte dokumentieren ältere Stände.

## Paketupdate 14.09.2026 – Shared 0.1.71 / geordneter Instanz-Auslauf

Das Backend referenziert das veröffentlichte **IdentityPlatform.Shared 0.1.71**
(Plattform `623c901`, erfolgreicher Publish `34899664801`). Der vorhandene
`AddIdentityPlatform()`-Aufruf bindet den neuen Drain-/Aktivitätsvertrag ein;
zentrale CRM-Jobs werden dabei bis zu ihrem tatsächlichen Abschluss erfasst.
React bleibt auf **0.1.55**, Manifest und Registry-Lockfile unverändert.

Nativ unter Windows: frischer Registry-Restore mit bestätigter GitHub-Packages-
Herkunft und Backend-Releasebuild ohne Warnungen/Fehler bestanden. Sales hat
kein eigenes .NET-Testprojekt. Eine veraltete separate NuGet-Credentialvariable
wurde bei der Prüfung durch den gültigen vorhandenen `GITHUB_PACKAGES_TOKEN`
nur im Prüfprozess übersteuert; keine Secrets gespeichert/geändert.
Kein Serverrollout. Plattform, Runtime-Agent und App separat aktualisieren.
Die folgenden Abschnitte dokumentieren ältere Stände.

## Veröffentlichungsstand 14.09.2026 – reguläre Logging-Pakete

Integration `b3a904e` auf `main` gepusht. Nach erfolgreichem Plattform-Publish
(`28f7bd5`, Lauf `34868012893`) sind die regulären Referenzen auf
`IdentityPlatform.Shared` **0.1.70** und `@hammer2fall/identity-platform-react`
**0.1.55** einschließlich Registry-Lockfile aktualisiert. Keine lokalen Archive
oder temporären Versionsoverrides in der Releasekonfiguration. HelloWorld wird
weiterhin im Plattform-Repository mit Projekt-/Dateiverweisen gebaut.

Native Windows-Prüfungen mit frischen Registry-Caches bestanden: Backend-
Releasebuild ohne Warnungen/Fehler, Frontend-`npm ci`, Typprüfung und
Produktionsbuild. Kein eigenes .NET-Testprojekt; der Build ist kein API-Test.
Sales-GitHub-CI bleibt durch das fehlende Repository-Secret `PACKAGES_TOKEN`
blockiert (Lauf `34868020405`); es wurden keine Secrets verändert.
Kein Image-/Serverrollout. Für den Betrieb zuerst die Plattform aktualisieren,
danach die App neu bauen/deployen. Ältere Abschnitte sind Zwischenstände.

## Änderung 14.09.2026 – gemeinsamer App-Rollout

Sales, Aufmass und HelloWorld nutzen jetzt denselben zentralen Builder und
Rolloutablauf. `deploy-all.ps1` und `rebuild-all.ps1` sind nur noch Delegationen.
`appsettings.Build.json` beschreibt Dockerfile-/Kontext-/Manifestpfade;
`deploy/local-environment.ps1` erhält ausschließlich die bisherigen lokalen
Sales-Mailpit-/Zoho-Einstellungen. App-Startup registriert über Shared,
kein Warten auf Registrierungslogs oder öffentlichen HTTP-200 im Deployment.
Native Windows-Tests mit simulierten Containerwerkzeugen sowie Sales-HTTPS-/
Delegationsverträge bestanden. Kein Image-/Serverrollout, kein Paketupdate.
Details: [Zentrales Tooling](../../../../IdentityPlattform/docs/app-deployment-tooling.md).

## Korrektur 13.09.2026 – Installation ohne öffentlichen Web-Smoke

Lokaler Rebuild und gemeinsames Remote-/CI-Tooling hängen keine automatische
Startseiten-/Asset-Abnahme mehr an den Container-Rollout an. Startup-Registrierung
über Shared bleibt im Startup, Kubernetes-Bereitschaft wird geprüft; Browserzugriff, Login
und Routing sind separat abzunehmen. Der HTTPS-Vertragstest schützt diese
Trennung. Skriptänderungen lokal, noch nicht nativ getestet/committed/gepusht;
keine Library-/Imageänderung. Ältere Hinweise auf automatische HTTPS-Abnahme
im Rebuild beschreiben den vorherigen Ablauf.

## Ergänzung 13.09.2026 – Shared 0.1.62

Das Backend wurde nach erfolgreicher Paketveröffentlichung auf
`IdentityPlatform.Shared` **0.1.62** aktualisiert (Library-Commit `bbe4bd5`,
Publish-Lauf `34755308925`). Registry-Restore und tatsächliche Auflösung dieser
Version sind geprüft. Der bestehende Aufruf `builder.AddIdentityPlatform()`
meldet mit injizierter Runtime-Konfiguration Manifest und Standort beim App-Start;
das Deployment übernimmt keine separate Registrierung. Vor dem App-Rollout die
Plattform für diesen Startup-Vertrag aktualisieren. Keine Secret-/URL-Änderungen.

Nativ unter Windows bestanden: Release-Build ohne Warnungen/Fehler, drei
Root-/OIDC-Tests und HTTPS-/Lifecycle-Verträge. Auch der linux/amd64-Backend-
Imagebuild über Windows Docker Desktop mit dem Registry-Paket bestand.
Ein eigenes .NET-Testprojekt
existiert weiterhin nicht; der Build wird nicht als API-Test ausgegeben.
React unverändert. Consumer-Update lokal, noch nicht committed/gepusht und
nicht auf einem Server ausgerollt; ältere Paketstände unten sind historisch.

## Ergänzung 12.09.2026 – Remote-Integration

`IdentityPlatform.Shared` wurde nach erfolgreicher Veröffentlichung auf
`0.1.60` aktualisiert; React bleibt `0.1.50`. Der obsolete HTTP-/Container-DNS-
Default für die Platform API wurde entfernt. Der gemeinsame Deploymentplan
liefert die öffentliche HTTPS-Origin; API-Aufrufe nutzen `/api`.
`dev/main` installiert Sales weiterhin auf AX42-1 bei derselben Plattform.
WireGuard-/Remote-Bootstrap wird ausschließlich vom gemeinsamen Plattform-
Tooling geliefert, nicht als zweite Sales-Implementierung. Grenzen:
[Server-VPN](../../../../IdentityPlattform/docs/server-vpn.md).

Die ersten nativen Consumer-Builds wurden beim Registry-Restore mit HTTP 401
blockiert (kein Compilerfehlernachweis). `GITHUB_PACKAGES_TOKEN` lokal und
`PACKAGES_TOKEN` in CI benötigen gültigen Paketzugriff. Kein Live-Rollout.

Dieser Abgleich konsolidiert die Arbeit vom 08.–10.09.2026. Architektur,
gemeinsame Fehlerkorrekturen und Betriebsgrenzen stehen im
[Plattform-Gesamtstand](../../../../IdentityPlattform/docs/stand-2026-09-10.md).
Ältere Tagesnotizen sind historische Nachweise, keine noch offenen Aufträge.

## Auslieferungsstand

- Sales-Commit `691e9c2` wurde auf `main` gepusht.
- Gemeinsame Plattformkorrekturen: `bd533b7` auf `main` gepusht.
- React-Library `0.1.50` ist veröffentlicht und in Sales-Paketmanifest und
  Lockfile übernommen. Das Backend verwendet `IdentityPlatform.Shared` `0.1.59`
  mit dem einheitlichen `/api`-Vertrag; NuGet-Versionen werden unabhängig verwaltet.
- Native Windows-Prüfungen: Backend-Release-Build ohne Warnungen/Fehler,
  Frontend-Lint/-Build, drei Root-/OIDC-Vertragstests und HTTPS-Vertragstests
  bestanden. Ein eigenes Sales-.NET-Testprojekt existiert nicht.
- Das ist kein Nachweis eines erfolgreichen vollständigen Hetzner-Rollouts
  oder eines interaktiven Microsoft-Logins. Diese Abnahmen bleiben offen.

## Profile und Aufruf

Lokale Befehle ausschließlich in Windows PowerShell, kein WSL. Im Sales-Ordner:

```powershell
.\deploy-all.ps1 -Target local -PlatformTarget local -Environment dev
# Alternativer Zielrechner, kein zusätzlicher Plattform-Rollout:
.\deploy-all.ps1 -Target ax42-1 -PlatformTarget ax42-1 -Environment dev

# Separater Runtime-Cluster, zugehörige Plattform bleibt AX42-1
.\deploy-all.ps1 -Target ax42-2 -PlatformTarget ax42-1 -Environment dev
```

`appsettings.Deployment.json` ist die Quelle der Sales-URLs:

| Profil | Sales-Frontend |
| --- | --- |
| local / dev | `https://127.0.0.1:3003` |
| ax42-1 / dev | `https://176.9.57.203:3003` |

Zoho-Redirect-/Frontend-Callbacks stehen ebenfalls hier unter `BackendUrls`.
Das öffentliche `assets/deployment-config.js` liefert die aufgelösten
Runtime-URLs, niemals Secrets. Vite-Defaults sind kein Remote-Deploymentprofil.
`ClusterNamePrefix` verändert Namen, nicht Ports/URLs. Keine zweite Installation
auf demselben Target/Environment mit unverändertem Portprofil erstellen.

## Zuständigkeiten und korrigierte Fehler

Sales deployt nur Sales. Die Plattform muss vorher separat installiert und mit
dem Vertrag `registration-v1` aktualisiert sein. Das Sales-Manifest meldet seine
URLs; die Plattform richtet daraus die HTTPS-Einstiege ein und lädt bekannte
aktive Manifeste auch nach ihrem Neustart. Kein statischer Sales-Eintrag in
einem zweiten Plattform-Helm-Profil.

Der Weg ist Traefik → zusammengeführter Application Router → Sales. Der Router
wählt tenant-/app-bezogen zulässige Shared-/Dedicated-Ziele; Sales führt keinen
eigenen Cluster- oder Routerpool. Backend-Runtime-Env und zentrale Secret-
Verweise kommen aus dem Plattformgenerator. Keine App-Brokerpasswörter,
keine Backend-Credentials im Frontend, keine pauschalen Scale-0/1-Rebuilds.

Die gemeldeten Deployabbrüche betrafen unter anderem Kubernetes-Ausgabe/
Profilabfrage, den alten Registrierungsvertrag, Helm-Ownership einer vorhandenen
ConfigMap, Feldbesitz von `manifest.json` sowie gleichzeitige `value`- und
`valueFrom`-Setter. Korrekturen und Schutzgrenzen sind im Gesamtstand beschrieben.
Ein erneuter Fehler ist gezielt zu diagnostizieren; weder Cluster/PVCs löschen
noch fremde ConfigMaps ungeprüft übernehmen. Image-Import oder ein erfolgreicher
Registrierungsjob allein beweist keinen erfolgreichen Helm-Rollout.

## Anmeldung und Settings

React `0.1.49` stabilisierte Token-Erneuerung/Settings-Entwürfe; `0.1.50`
trennt App-Root, Tenant-Pfad und OIDC-Callback und verhindert identische
Redirectschleifen. Sales nutzt diese gemeinsame Implementierung, keine eigene
Renewal-/Loginlogik. TLS umfasst auch nginx/Kestrel und interne Backchannels;
Entwicklungszertifikate benötigen eine vertrauenswürdige lokale Root-CA.

Die Einladung eines bereits bekannten Entra-Benutzers ist ein anderer Fehler:
die Korrektur liegt in Platform API/Tenant Portal, nicht in Sales oder einem
weiteren Library-Update. Tenant-Mitgliedschaft entsteht erst bei authentifizierter
Annahme; E-Mail-Gleichheit allein darf keine beliebigen Konten verknüpfen.

## Nächste Abnahme

Plattform separat aktualisieren, danach Sales separat deployen und den korrekten
Kontext prüfen. Anschließend HTTPS, Microsoft-Login/Einladung, Tenant-Wechsel,
Settings-Entwürfe bei Token-Erneuerung und Zoho-Callbacks live prüfen. Keine
Produktions-, Backup-/Restore- oder unbeaufsichtigte Pipeline-Freigabe aus den
lokalen Buildresultaten ableiten.
## 03.12.2026: Aktuelle Fehlerkorrekturen online auf AX42-1

Auf Benutzerauftrag lokal gebaut und online veröffentlicht. Shared 0.1.104
erfolgreich zu GitHub Packages publiziert; Plattform regulär mit Helm-Revision
134 ausgerollt (Tenant-Portal-Sitzungsfix, Keycloak-Broker-Verschachtelung).
Sales über den Plattform-Publisher aus WorkingTree-Snapshot veröffentlicht,
Generation 51; kein direkter Austausch nur der Bootstrap-Deployments.
Publication-ID df68365d-e3c4-4290-b0cc-2f668bb59fb0, Source-ID
4de5f6063b3a270025398d57922360c70cbe0367. Beleg im Plattformrepo unter
artifacts/app-publications/sales-plattform/fixes-20261203.
Backend/Frontend jeweils 1/1 bereit; Digests entsprechen dem Kandidaten.
Öffentlicher Einstieg Port 3003 HTTP 200, Bundle index-Dwp9gh8N.js.
Shared 0.1.104 aus laufender Backend-deps.json bestätigt. Verständlicher
Schema-Cache-Jobfehler und Hook-Warnungen mit Datensatzkontext damit ausgerollt.
Keine historischen Jobwarnungen umgeschrieben. Einladungs-/MFA-Durchlauf und
Fehlerdarstellung bei einem neuen realen Fehler bleiben fachliche Benutzerabnahme.
