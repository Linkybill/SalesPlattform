# Offene Punkte, Entscheidungen und Status

## 17.12.2026 · PostgreSQL-Abgleich für Aufgabenverteilung

Der Suchindex für Zuweisungen am gleichen Ziel und Tag erlaubt mehrere
unabhängige Aufgaben. Die Eindeutigkeit pro Aufgabe bleibt bestehen. Der
CRM-Abgleich ergänzt fehlende Aufgabenverknüpfungen als neue Zeilen und
bewahrt vorhandene Zuständigkeiten abgeschlossener CRM-Aufgaben. Vertragsaufgaben
verwenden den aktuellen Kundenbesitzer, wenn am Vertrag keiner hinterlegt ist.
Die Migration wird beim nächsten Sales-Rollout angewendet.

## 17.12.2026 · Wochenübersicht für Vertrieb und Vertretung

**Lokal umgesetzt. Ausrollung offen.**

„Meine Woche“ zeigt offene zugewiesene Aufgaben, geplante Anrufe und Termine
der aktuellen Kalenderwoche von Montag bis Sonntag in Europe/Berlin. Ältere
offene Aufgaben und Aufgaben ohne Datum bleiben zusätzlich in der Übersicht
sichtbar. Zurückgestellte Aufgaben erscheinen am wirksamen Planungstag.

„Teamwoche“ zeigt dieselben Daten für aktive Vertriebsteams, denen die
angemeldete Person angehört. Team und zuständige Person sind auswählbar.
Aufgaben folgen der Plattformzuweisung, Anrufe und Termine der eindeutigen
aktiven CRM-Besitzerzuordnung. Vorhandene CRM-Links öffnen die Vorgänge für
die Bearbeitung mit den dort erteilten Rechten. Die Übersicht dient der
Abstimmung einer Vertretung, die Zuständigkeit wird über die bestehenden
Abläufe geändert.

Backend- und Frontend-Build, Navigationstests und der Chrome-Test für
Wochenansichten, Wechsel, Filter und Mobilansicht sind erfolgreich.
Die Wochenabfragen wurden zusätzlich auf einer isolierten PostgreSQL-17-
Datenbank mit synthetischen Teams und Mandanten geprüft.

## 13.12.2026 · Persönlicher Einstieg für alle Sales-Mitarbeiter

**Lokal umgesetzt, nicht ausgerollt.** Aus dem Auftrag und den vier Abbildungen in
`Salesplattform.docx` ergibt sich das [Aufgabenpaket für Luna](12-aufgabenpaket-luna-mitarbeiteransichten.md).
Links beginnen „Mein Tag“ (Start), „Meine Kunden“ und „Meine Zahlen“. Alle
bisherigen Menüpunkte einschließlich „Meine Aufgaben“ bleiben in ihrer
bisherigen Reihenfolge und mit denselben Rechten dahinter. Die spätere
Bereinigung ist ein eigener Auftrag. Persönliche Ansichten bleiben auch für
die Leitung auf die eigene Person beschränkt. Die bestehenden Teamansichten
und Reports behalten ihre bisherigen Berechtigungen.

Die getrennten Bestandskunden- und Leadlisten, persönlicher Tagesfortschritt,
Aktenverlauf, Ziel-Pace und sechs Kennzahlen sind implementiert. Die persönlichen
API-Routen verlangen `sales-access`; Datenabfragen nutzen die aktuelle
Mitgliedschaft und eindeutige aktive primäre CRM-Besitzerzuordnungen. Der lokale
Frontend-/Backendbuild sowie Navigation, Aufgabenfeedback und ein synthetischer
Browserlauf für persönliche Ansichten sind bestanden. Die Prüfungen und vier
Bildbelege sind im Aufgabenpaket aufgeführt. Die synthetische Browserfixture
belegt keine isolierte Backend-/Datenbankabnahme zwischen zwei Memberships und
Mandanten; diese Rechteabnahme bleibt offen.

Offen sind die fachliche Berechtigung für „Klären / Lead“, ein verbindlicher
Wert für Inbound-Herkunft sowie passende Zielarten für gewonnene Abschlüsse und
Terminwochenziele und die historische Termin-zu-Abschluss-Quote. Fehlen diese
Daten, weist die persönliche Ansicht die Werte als nicht verfügbar aus. Der
Dokumenttext verlangt getrennte Listen und hat Vorrang vor der gemischten
Beispieltabelle. Es wurden keine Rollen, Regeln, CRM-Daten oder produktiven
Einstellungen geändert; kein Deployment. Details: [Aufgabenpaket](12-aufgabenpaket-luna-mitarbeiteransichten.md).

## Offen zum 02.12.2026: Vollständige Zuweisungshistorie

Der Benutzer hat angesprochen, dass pro Aufgabe nachvollziehbar sein muss, wodurch sie verteilt wurde. Diskutierter Vorschlag, noch nicht implementiert: Aufgabenherkunft (erzeugender Filter) von Zuweisungsherkunft trennen. Jede Zuweisung bekommt Quellenart, Quellen-ID und Revision, damalige Rolle, Empfänger, Beginn und Ende sowie Entzugsgrund. Rückgabe in den Pool beendet eine historische Zuweisung; spätere Verteilung erzeugt einen neuen Historieneintrag, ohne frühere Einträge zu verlieren.

Ist-Stand: SalesTaskAssignment hält RuleCode/PlanId, Mitglied und Datum. PlanId bezeichnet je nach Weg Profil oder Ziel und enthält keine explizite Quellenart/-Revision. priority-period-unassigned protokolliert alte Zuweisungs-ID, Mitarbeiter, alten Plan, Zuweisungstag und neuen Zeitraumstand/Grund. Die Revision darin ist die neue Zeitraumrevision, kein Snapshot der früheren Zuweisungsgrundlage. Die alte Zuweisungszeile wird entfernt. SalesTaskPriorityState dient der einmaligen Anwendung pro Mitglied/Planrevision, nicht als Zuweisungshistorie.

Nächster fachlicher Ausbau: Historienmodell und Anzeige festlegen, automatische und manuelle Zuweisungen sowie CRM-Zuständigkeit berücksichtigen; unbekannte Altherkunft ausdrücklich als unbekannt führen. Dieser Dokumentations-/Pushauftrag implementiert den Vorschlag nicht. Die rollenbezogene Zeitraum-Neuverteilung selbst ist bereits umgesetzt. Deployment bleibt separat.

## Kontextabgleich 30.11.2026

Lokal umgesetzt: „Aufgabenstatus und Zuständigkeiten abgleichen“, fester Fünf-Minuten-Takt mit stündlichem Sicherheitsabgleich. CRM-Crawl bleibt ergänzend zu Hooks; gewünschte Mandanteneinstellung vier Stunden, Code-Default unverändert.

Offen: Sales-Backend/Frontend ausrollen, Migrationen `SyncTaskFeedback` und `RuleTaskReset` auf der Zieldatenbank prüfen, CRM-Schreib-/Abschluss-/Resetwege live abnehmen und gegebenenfalls OAuth für Tasks.DELETE erneuern. Regeldatei nur nach ausdrücklicher Vorschau/Bestätigung anwenden. Kein Reset, Restore oder Deployment Teil dieses Commit-/Push-Auftrags. Keine offenen Plattform-Codeänderungen vorgefunden; deren Abnahmen bleiben separat dokumentiert.

## 29.11.2026: Keine pauschale Sperre zwischen Regeln

Auf ausdrücklichen Nutzerwunsch blockieren unterschiedliche Aufgabenfälle am selben Datensatz einander nicht mehr. Entfernt wurden die Zielreservierung bei der Erzeugung, die pauschalen Sperren in beiden Vorschauformaten und die Reservierungen nach Ziel/Tag bei der Verteilung. Unterschiedliche Regeln dürfen gleichzeitig Aufgaben am selben Kunden erzeugen und zuweisen. Dublettenschutz bleibt pro Regel/Fallschlüssel sowie pro WorkItemId bei Zuweisungen bestehen; historische Fälle ohne rekonstruierbaren Snapshot bleiben innerhalb ihrer eigenen Regel konservativ behandelt. Die vorhandenen Anrufregeln bleiben aktiv; zusätzliche Anrufsperren werden ausdrücklich vorerst nicht implementiert.

595 synthetische Backend-Prüfungen bestanden, einschließlich unabhängiger Erzeugung und Zuweisung für denselben Kunden in Schema 1 und 2 sowie unveränderter Idempotenz. Änderung lokal, nicht ausgerollt. Die JSON-Regeldefinitionen müssen für diese generische Engine-Änderung nicht erneut angepasst werden.


## 29.11.2026: Finaler Regeldateistand – getrennte Verlängerungsfälle

Revision `2026-11-29-query-cases-2` der Datei `backend/RuleArtifacts/task-rules.defaults.json` enthält 40 Regeln, davon 38 aktive. Auf ausdrücklichen Nutzerwunsch sind beide Verlängerungsregeln aktiv und überschneidungsfrei: DEFAULT-RENEWAL hat >30 bis einschließlich 90 Tage Restlaufzeit und Priorität 90; MIG-R-06-contract-customer hat 0 bis einschließlich 30 Tage und Priorität 100. Es handelt sich um getrennte Aufgabenfälle mit getrennten Regel-IDs. Die Eskalation innerhalb derselben Aufgabe wurde aus dieser Definition entfernt. Der generische Datumsoperator `afterDays` steht im Editor als „in mehr als … Tagen“ zur Verfügung. Frühere Angaben zur Deaktivierung von DEFAULT-RENEWAL und zur Prioritätsanhebung derselben Aufgabe sind überholt.

Datei und ausdrückliche UI-Wiederherstellung sind lokal fertig. Prüfungen: 585 synthetische Backend-Prüfungen einschließlich Intervallgrenzen und Aufgabenwechsel, TypeScript und nativer Chrome-Test für Fallfelder sowie bestätigte Wiederherstellung bestanden. Keine produktiven Regeln geändert; Backend/Frontend ausrollen und anschließend „Defaults wiederherstellen“ prüfen und bestätigen. Keine automatische Anwendung beim Deployment.


## 29.11.2026: Regeldatei nur auf ausdrücklichen UI-Wunsch wiederherstellen

Die aktuellen 40 UI-Regeln wurden lesend aus dem produktiven Mandanten exportiert und in `backend/RuleArtifacts/task-rules.defaults.json` korrigiert abgelegt (Revision `2026-11-29-query-cases-1`). Die Datei wird als Deployment-Artefakt und eingebettete Ressource ausgeliefert. Es gibt keinen automatischen Import beim Start, Lesen, Aufgabenabgleich oder Deployment. Frühere Hinweise auf automatische Standardregel-Migrationen sind damit überholt. Code-Vorlagen und ihre automatische Anlage wurden aus dem Backend entfernt; historische Seed-Szenarien existieren nur noch als Testdaten.

Die UI-Funktion „Defaults wiederherstellen“ zeigt zuerst den Dateistand und die zusätzlich zu deaktivierenden Regeln. Erst nach ausdrücklicher Bestätigung werden die gespeicherten UI-Regeln ersetzt. Adminprüfung, Mandantenbindung, zehn Minuten gültiger Vorschau-Nachweis, Bestand-/Dateifingerprint und Planungssperre schützen vor fremden Mandanten und zwischenzeitlichen Änderungen. Bestehende Regel-IDs bleiben anhand des Codes erhalten; tatsächliche Änderungen erhöhen die Version. Weitere Regeln werden deaktiviert, nicht gelöscht. Aufgaben und ihre Historie werden nicht direkt verändert. Derselbe Restore ist idempotent. UI-Änderungen bleiben bis zum nächsten ausdrücklich gestarteten Restore erhalten.

Korrekturen in der Datei: aktive Regeln auf Schema 2; Lead-Reaktivierung nach letztem Kontakt statt einmal je Lead; Zuständigkeitsfall mit Owner-ID/Zuweisungsdatum/Kontakt; Stufenfall mit Pipeline und verknüpfter `stage.id`; Deal-Reaktivierung nach späterem Abschluss-/Kontaktanker; redundantem Umsatzvergleich bereinigt. Die überlappende Regel DEFAULT-RENEWAL ist deaktiviert, MIG-R-06-contract-customer bleibt aktiv: gleicher Vertrag+Vertragsende-Fall bei 90 Tagen mit Priorität 90, innerhalb 30 Tagen dieselbe Aufgabe mit Priorität 100. Insgesamt 40 Regeln, 37 aktiv. Die deaktivierte historische Vorgangsregel bleibt als inaktiver Eintrag erhalten.

Geprüft: 575 synthetische Backend-Prüfungen einschließlich aller Artefakt-Konfigurationen, Restore/Versionsverhalten/Isolation/Idempotenz und Prioritätserhöhung derselben Vertragsaufgabe; TypeScript; nativer Chrome-Test mit Auswahl verknüpfter Fallfelder, Bestätigungszwang und Restore. TaskRules-Projekt kompiliert; PostgreSQL-Testlauf nicht ausgeführt. Keine produktiven Regeln geändert, kein Deployment. Backend und Frontend gemeinsam ausrollen, danach UI-Vorschau prüfen und bestätigen. Für diese Regeldatei keine neue Datenbankmigration.


## 29.11.2026: Ausschließlich gespeicherte UI-Regeln

Korrektur der vorherigen Entscheidung: Es gibt keine fachliche Unterscheidung zwischen Standard- und individuellen Regeln. Keine automatische Neuanlage aus Code-Vorlagen beim Lesen, Verteilen oder Abgleichen. Nur gespeicherte UI-Regeln definieren Aufgaben. Vorhandene Regeln bleiben erhalten. Die beauftragte Schärfung der Reaktivierung prüft ausschließlich die gespeicherte Logik, unabhängig von Code, Name und Bearbeiter; sie erzeugt keine Regeln.


## 29.11.2026: Aufgabenfälle aus verknüpften Abfragequellen

Fallfelder dürfen positive verknüpfte Quellen als alias.feld referenzieren. Pro Hauptdatensatz bleibt es bei einer Aufgabe; der Fall umfasst die sortierte Menge passender verknüpfter Datensätze samt ausgewählten Werten und Beziehungspfad. Nur Treffer vollständiger UND/ODER-Gruppen zählen. Negative Beziehungen liefern keine auswählbaren Fallwerte. Bestehende unqualifizierte Schlüssel bleiben unverändert. Die Standard-Reaktivierung verlorener Deals berücksichtigt den letzten Kontakt zusätzlich zum Abschluss; nur unveränderte systemgelieferte Regeln werden automatisch angepasst.


## 29.11.2026: Benutzer vor Aufgabenexport aktualisieren

Der Job „Aufgaben ins CRM synchronisieren“ lädt zuerst den vollständigen CRM-Benutzerbestand einschließlich Aktivstatus. Erst nach erfolgreichem Abgleich exportiert er Aufgaben. Unbekannte oder inaktive Verantwortlichen-IDs werden nicht an das CRM gesendet.


## 29.11.2026: Admin-Reset für Regelaufgaben

Manueller Admin-Job löscht nur Origin=rule samt eindeutig verknüpften CRM-Tasks. CRM zuerst; Fehler erhalten die lokale Aufgabe. Filter bleiben bestehen. Gelöschte CRM-Links bleiben als Tombstones gegen verspätete Hooks erhalten. Der nächste Erzeugungslauf darf neue Aufgaben erzeugen.


## Nicht regelbasierte Aufgaben: Feldabgleich und Mitarbeitervermerke (29.11.2026, lokal)

Benutzerentscheidung: Nicht regelbasierte Aufgaben werden in beide Richtungen
feldweise synchronisiert, ohne Zeitstempel-/Versionsentscheidung oder Konfliktdialog.
Der gespeicherte Synchronisationsstand dient nur dem Aenderungsvergleich und der
Unterdrueckung unveraenderter Ruecklaeufe. Echte CRM-Aenderungen am selben Feld
werden uebernommen; unabhaengige lokale Aenderungen an anderen Feldern bleiben
zur Uebertragung vorgemerkt. Titel, Beschreibung, Status, Faelligkeit und aufloesbare
Besitzer-/Zielverknuepfungen werden abgeglichen. Unaufgeloeste lokale Verknuepfungen
sind keine Anweisung, den bekannten CRM-Besitzer oder CRM-Bezug zu loeschen.
Regelaufgaben bleiben ausschliesslich durch Sales gefuehrt.

Meine Aufgaben bietet fuer eigene offene Aufgaben ohne Regelbezug die Aktionen
Erledigt mit Kommentar und Rueckfrage stellen. Rueckfragen sind nach bestaetigter
Benutzerentscheidung Aufgabenvermerke; die Aufgabe bleibt offen. Kommentartext,
Autor und Zeitpunkt werden in der Beschreibung und im Ereignisprotokoll gespeichert.
Abschluss und Kommentar werden gemeinsam persistiert. Mandant/Zuweisung und
Regelherkunft werden serverseitig geprueft; Request-ID verhindert doppelte Vermerke
bei Wiederholung. Fehler erhalten den Entwurf, Buttons sind waehrend Speichern gesperrt.
Keine automatische Mail-/Chat-Benachrichtigung.

Eigener Shared-Job crm-task-sync (Aufgaben ins CRM synchronisieren), standardmaessig
minuetlich, manuell startbar, gemeinsame ConcurrencyGroup crm-synchronization.
Die direkte Spiegelung aus Import-/Hook-Nachverarbeitung entfaellt. CRM-Importaufgaben
werden nur ueber ihre vorhandene CRM-ID aktualisiert, nicht erneut angelegt. Der Adapter
sendet fuer nicht regelbasierte Aufgaben ausschliesslich geaenderte Felder einschliesslich
expliziter Leerwerte. Fehler bleiben durch den unveraenderten Synchronisationsstand
wiederholbar. Die UI bestaetigt lokale Speicherung und vorgemerkte CRM-Uebertragung.

Migration SyncTaskFeedback ergaenzt Description/TaskDueAt an Aktivitaeten; vorhandene
Zoho-Rohdaten liefern die initiale Beschreibung, sodass neue Kommentare sie erhalten.
Modellsnapshot geprueft. 515 synthetische Backendpruefungen, 49 Payloadpruefungen,
TypeScript und nativer Chrome-Browsertest (Frage/Abschluss, Rechteanzeige, Fehler,
Retry-ID und 390px) bestanden. Keine PostgreSQL-Migrationsausfuehrung, kein Deployment
und keine Live-CRM-Schreibaufrufe. Fuer Inbetriebnahme Sales-Backend/Frontend inklusive
Migration ausrollen; kein Shared-NuGet-/Plattformupdate erforderlich.

## Regelaufgaben: Sales fuehrt, Lebenszyklus nach Aufgabenfallschluessel (29.11.2026)

Benutzerentscheidung: Fuer Aufgaben mit Origin=rule ist SalesPlattform fuehrend.
CRM-Rueckimporte duerfen weder Inhalt/Zuweisung noch Abschluss dieser Aufgaben
veraendern. Importierte CRM-Aufgaben ohne Regelbezug behalten ihr Verhalten.
Beide Regelformate nutzen jetzt denselben Materialisierungspfad: nach vollstaendiger
Auswertung bleibt ein offener Aufgabenfall nur bei gleichem GenerationKey im
Filterergebnis offen. Zugewiesene Aufgaben sind davon nicht ausgenommen.
Ein geaenderter Schluessel schliesst den alten Fall und kann einen neuen erzeugen;
bereits abgeschlossene Schluessel werden nicht erneut erzeugt. Filterdeaktivierung,
-entfernung und fehlende/inaktive Ziele erhalten eigene Abschlussgruende.

Der Abschluss schreibt CompletedAt/CompletedBy, einen lesbaren Autovermerk in
Reason sowie ein Ereignis mit altem/neuem Schluessel, Regelversion, Konfiguration
und aktuellen Pruefdaten. Bedingungen/Gruppen werden generisch ausgewertet;
Graphregeln nennen auch Kundenbedingung und Treffer verknuepfter Quellen.
Alle Filter werden vor Mutationen ausgewertet; relationale Ausfuehrung erfolgt
in einer Transaktion. Keine Abschluesse aus abgeschnittenen Erzeugungsbatches.

CRM-Task-Payload und Aenderungsvergleich beruecksichtigen den von Sales gefuehrten
Abschlussstatus. Der bestehende CRM-Abgleich uebertraegt auch bereits gespiegelte,
inzwischen geschlossene Aufgaben samt Autovermerk. Vor dem ersten Export bereits
beendete Faelle erzeugen keine nachtraeglichen CRM-Aufgaben. Reine CRM-Importaufgaben
werden weiterhin nicht exportiert. Die Aufgabenansicht verwendet fuer Regelaufgaben
den lokalen Abschlussstatus. Keine neue Jobregistrierung in dieser Aenderung.

Lokal umgesetzt, synthetische Regressionen fuer beide Regelformate, zugewiesene
Faelle, Schluesselwechsel, Dublettenschutz, CRM-Rueckimport und fehlerhafte Auswertung.
Kein Deployment und keine Live-CRM-Schreibaufrufe.

## Jobinstanz entscheidet ueber CRM-Ausfuehrung (29.11.2026, lokal)

Benutzerentscheidung: Importdatensaetze sind Fortschritts-/Historienprotokolle,
keine zweite Ausfuehrungssperre. Allein die mandantengebundene Jobsteuerung in
IdentityPlatform.Shared mit ConcurrencyGroup crm-synchronization entscheidet
ueber parallele Importe. ZohoSyncService entfernt seine zusaetzliche Sperre und
gleicht alte offene Protokolle anhand der Jobinstanz ab. Cancelled, Revoked und
Interrupted schliessen offene Protokolle/Module als cancelled; bei anderen
beendeten Jobs bleiben unvollstaendige Importe als failed erkennbar.
Unknown laesst das Protokoll unveraendert, bricht aber den neuen Job nicht ab.
Dies ersetzt ausdruecklich die vorherige Vorgabe, bei unbekanntem Status den
neuen Import abzubrechen. Normale Jobabbrueche speichern den Importabschluss
mit separatem begrenztem Cleanup-Token; nach hartem Prozessende erfolgt der
Abgleich beim naechsten Import. Shared selbst muss hier nicht geaendert werden.
Regressionen fuer Statusabgleich, Historienerhalt und Idempotenz angepasst.
Diff geprueft; kein Build/Testlauf, kein Deployment, keine Live-Datenaenderung.

## Kaltakquise: Zuweisung erst bei Verteilung (29.11.2026)

Benutzerentscheidung: Aufgaben aus Nichtbestandskundenfiltern im Verteilungspool werden ohne Person erstellt. Erst der Verteilungsjob weist sie zu. Der CRM-Besitzer darf nicht vorab als Aufgabenbesitzer dienen. Dies praezisiert die Besitzerlogik der Fachspezifikation fuer Kaltakquise. Bestandskunden und quellengebundene interne Pruefaufgaben behalten ihre Zustaendigkeit.

## Konsolidierter Arbeitsstand 29.11.2026

Verbindlich ist der aktuelle Stand in 00-projektkontext.md: Aufgabenfilter
unterscheiden Bestandskunden und Nichtbestandskunden; Aufgaben behalten ihren
Filterbezug oder werden als CRM-Aufgaben ohne Regelbezug importiert. Die neue
quellenuebergreifende Filterauswertung ersetzt die bisherigen festen Generatoren.
Verteilregeln referenzieren Filter mit Tagesmengen. Fehlende Referenzen sind
sichtbar und bereinigbar; beim Entfernen eines Filters werden Verweise entfernt.

Die Verteilregeloberflaeche hat entfernbare Filtereintraege und sendet keine
versteckten alten Planungswerte zurueck. Tokenaktualisierungen sollen den Editor
nicht mehr neu laden. Die Erstellungsvorschau ist direkt am jeweiligen
Filtereintrag per Menue erreichbar; der separate Erklaerblock wurde entfernt.

Offen bleibt die Laufzeitvalidierung des gesamten Aenderungsstands nach dem
Deployment durch den Benutzer. Ergaenzte Regressionstests wurden nicht ausgefuehrt.
Es wurde kein Build gestartet und kein Deployment durch den Agenten vorgenommen.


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

## Lokaler Aufgabenreset und CRM-Herkunft (29.11.2026, noch nicht ausgerollt)

Benutzerentscheidung: ausschließlich Aufgaben in SalesPlattform löschen; CRM-Aufgaben
behalten und neu übernehmen. Keine CRM-Löschung. Der mandantenbezogene Operatorlauf
`deploy/reset-local-tasks.sql` ist vorbereitet, aber NICHT ausgeführt. Erst nach
Deployment des neuen Backends, mit angehaltenen Schreibern und Datenbanksicherung
anwenden; sonst kann der alte Generator sofort wieder Altaufgaben erzeugen.

Neu erzeugte Aufgaben speichern Origin=rule, Filter-ID/-Code und Erzeugungsversion.
Bekannte CRM-Rückimporte behalten diese Herkunft. Unbekannte CRM-Aufgaben erhalten
Origin=crm ohne Filterbezug. Sie werden aus vorhandenen importierten Aktivitäten
projiziert, auch wenn das CRM seit dem Reset keine Änderung gemeldet hat. Eigene
Navigation: „Aufgaben ohne Regelbezug (aus CRM)“. Explizite Zuweisung ausschließlich
über eindeutiges CRM-Aufgabenbesitzer-Mapping; kein Mengenprofil, kein Kundenbesitzer-
Fallback. Fehlende/mehrdeutige Mappings bleiben unzugewiesen. CRM-Importaufgaben
werden nicht erneut als neue CRM-Aufgaben exportiert. Nach dem bewussten Reset
ist der bisherige lokale Filterbezug gelöscht; erhaltene CRM-Aufgaben erscheinen
folglich ohne Regelbezug.

Lokale Codeänderungen; kein Deployment, kein Build und keine Testausführung.
Regressionen für wiederholten Import, Mappingentzug/-konflikt, Erledigung und
Erhalt bekannter Herkunft ergänzt, noch nicht ausgeführt.

## Konfigurierbarer Erzeugungsschlüssel je Aufgabenfilter (28.11.2026)

Bestätigte Bezeichnung in der Oberfläche: „Aufgabenfall“, mit der Frage
„Was definiert einen neuen Aufgabenfall?“. Technisch bleibt es ein expliziter
Schlüssel je Filter; er wird nicht automatisch aus allen Filterkriterien abgeleitet.

Filter wählen zusätzliche CRM-Felder für die Eindeutigkeit einer Aufgabe.
Tenant, Filter, Datenquelle und Datensatz-ID bilden immer die Basis, damit
verschiedene Kunden nicht versehentlich dieselbe Aufgabe teilen. Wählbare
Zusatzfelder sind letzter Kontakt, Status, Pipeline/Stufe (Deals) und Vertragsende
(Verträge). Ohne Zusatzfelder gilt einmal je Datensatz; mit Zusatzfeldern einmal
je Wertekombination. DEFAULT-RENEWAL verwendet Vertragsende. Werte werden bei
Erzeugung unveränderlich gespeichert, nicht später aus dem CRM rekonstruiert.
Auch erledigte Aufgaben sperren dieselbe Kombination. Offene Aufgaben am selben
Ziel verhindern weiterhin parallele Aufgaben. Eine Schlüsseländerung benötigt
erneute Vorschau/Aktivierung. Historische Erzeugungsereignisse liefern den
Snapshot für Altdaten; ohne belegbaren Snapshot bleibt die Sperre konservativ.

## Aufgabenfilter erzeugen, Verteilregeln verteilen (28.11.2026)

Verbindliche Korrektur: Aktive Aufgabenfilter erzeugen aus CRM-Datensätzen einen
Aufgabenbestand, auch ohne Mitarbeiterziel oder aktiven Zeitraum. Verteilregeln
(bisher Zielprofile) referenzieren diese Filter über stabile Codes mit einer Menge
je Filter. Der Anzeigename dient der Auswahl und der Navigation, nicht als Schlüssel.
Zeitraumzuweisungen haben weiterhin Vorrang vor persönlichen Zuweisungen.
Bestandskundenfilter weisen über das eindeutige CRM-Besitzermapping zu und sind
von der mengenbasierten Verteilung ausgeschlossen. Datenquellen bleiben kombinierbar.
Neue Filter dürfen keine vorhandenen Arbeitsvorgänge als Erzeugungsquelle verwenden.
Historische Vorgänge und Zuweisungen werden erhalten. Nicht eindeutig in CRM-Filter
übersetzbare Altdefinitionen bleiben als deaktivierte Definition sichtbar; ihre
fachliche Bedeutung darf bei der Umstellung nicht erfunden werden.

## Eindeutige Zuordnung ist der Aufgabenempfänger (28.11.2026)

Aus der letzten Vorgabe ein CRM-Benutzer → genau ein Plattformbenutzer folgt:
keine zusätzliche Rolle zur Bestätigung oder bloßen Mitansicht. Jede gültige,
eindeutige Zuordnung mit verifizierter Mitgliedschaft erhält die Aufgaben.
Vertretung wird durch Bearbeiten der Zuordnung abgebildet. Ein Plattformbenutzer
kann mehrere CRM-Benutzer übernehmen. Alte Mehrfachkonflikte bleiben gesperrt.

## Regelmodell, feste Kundentrennung und verknüpfte Daten (28.11.2026)

Verbindlicher Auftrag: Regel-ID plus displayName, Beschreibung und Definition;
keine separat wählbare Aufgabenkategorie und kein zweiter Navigations-/Aufgabentitel.
Bestandskunden haben mindestens einen nicht gelöschten Deal mit Status won am
Kunden, auch wenn weitere Deals offen sind. Bestandskundenregeln werden unabhängig
von Zielprofilen erzeugt und direkt über das eindeutige CRM-Kundenbesitzer-Mapping
zugewiesen. Restregeln schließen solche Kunden fest aus und werden ausschließlich
über Mitarbeiter-/Zeitraumziele mit positiver Regelmenge angewandt.

Das Aufgabenziel (Kunde/Lead/Deal/bestehender Vorgang) ist unabhängig von der
Filterdatenquelle: Bedingungen auf Ziel, verknüpften Kunden, Leads und Deals
können kombiniert werden. UND-Bedingungen derselben verknüpften Quelle einer
Gruppe müssen am selben Datensatz gelten; zwischen Gruppen gilt ODER. Keine
freien SQL-Fragmente. Vorschau, Ausführung und KI-Katalog teilen diese Semantik.
Historische Kategorien werden nur zur Alt-Datenauflösung verwendet. Migration,
Tests, Veröffentlichung und Live-Prüfung sind Teil des Auftrags.

## CRM-Benutzer eindeutig zuordnen (28.11.2026)

Neuester Auftrag ersetzt Mehrfachzuordnung desselben CRM-Benutzers: pro Tenant
darf ein CRM-Benutzer nur einem Plattformbenutzer zugeordnet sein, unabhängig
von der Rolle. Ein Plattformbenutzer darf weiterhin mehrere CRM-Benutzer haben.
Prüfung im serverseitigen Planungslock vor dem gemeinsamen Speichern, auch bei
Bearbeitung und Mehrfachauswahl. Ein Wechsel ersetzt das bisherige Paar ohne
automatisch eine Vertretung zurückzulassen. Alt-Konflikte werden angezeigt und
nicht willkürlich bereinigt; sie dürfen keine automatischen Zuweisungen auslösen.

## Kompakte Zuordnungsübersicht (28.11.2026)

Neuester Benutzerauftrag ersetzt den Formularaufbau: links Plattformbenutzer
ohne Zuordnung, rechts CRM-Benutzer ohne Zuordnung, darunter bestehende Paare
als Tabelle mit Bearbeiten/Löschen/Neu. Alle drei Bereiche gleichzeitig sichtbar.
Der Editor bietet links die Plattformauswahl und rechts die CRM-Auswahl inklusive
Vorschlägen. Beim Bearbeiten wird ein Paar in einem Settings-Schreibvorgang ersetzt;
bei ungültiger Auswahl bleibt die bisherige Zuordnung erhalten.

## Rollen verständlich ändern und weitere Zuordnungen pflegen (28.11.2026)

Gespeicherte Vertretungen benötigen keine erneute Bestätigung. Rollenänderungen
werden nach ihrer Wirkung beschriftet: Aufgaben zuweisen oder nur als Vertretung
einsetzen. Technische ID-Texte entfallen. Jede bestehende Zuordnung bietet einen
Einstieg zum Ergänzen weiterer CRM-Benutzer für genau diesen Plattformbenutzer.

## Eigenständige Benutzerzuordnung statt AppSettings (28.11.2026)

Benutzerauftrag: Zuordnungen werden auf einer eigenständigen Hauptseite mit
Vorschlägen, Such-/Statusfiltern und echter Auswahl aktiver Plattformbenutzer
gepflegt. Keine Eingabe von E-Mail oder internen IDs erforderlich. Der generische
Manifest-Listeneditor entfällt; bestehende Werte bleiben im tenantgebundenen Store
erhalten. Verantwortliche und Vertretungen werden am Vorschlag direkt zugeordnet.

## Explizite Bestandskunden-Zuständigkeit und Abgleich (28.11.2026)

Umsetzung beauftragt: gespeicherte Aufgaben-Zuweisungen zu Kunden mit mindestens
einem nicht gelöschten gewonnenen Deal folgen dem CRM-Kundenbesitzer. Offene
Aufgaben werden bei Besitzer-/Mappingänderung abgeglichen, erledigte bleiben
historisch unverändert. Unstrukturierte Arbeitslistenvorgänge ohne gespeicherte
Aufgabenzuweisung werden dabei nicht nachträglich verteilt. Dieser Abgleich
ersetzt nicht die noch ausstehende Trennung der Regelgenerierung nach Kundentyp.

Mappings erhalten eine serverseitig verifizierte Plattform-Mitgliedschaft und
eine Rolle (verantwortlich/Vertretung). Ein Verantwortlicher je CRM-Besitzer;
mehrdeutige Alt-Mappings werden nicht willkürlich aufgelöst. Fehlende Zuordnung
führt zu einer gespeicherten Aufgabe ohne Empfänger mit Klärungsgrund.
Vertretungen sehen dieselbe Aufgabe, erzeugen keine Duplikate.

Ein Shared-App-Job prüft minütlich einen dauerhaften Änderungsauftrag und führt
spätestens stündlich einen vollständigen Abgleich aus. CRM-Änderungen und neue
Zuweisungen signalisieren atomar über Datenbanktrigger; Mappingänderungen nach
erfolgreichem Settings-Speichern. Wiederholungen sind idempotent, Änderungen
werden protokolliert. Keine CRM-Besitzer werden zurückgeschrieben.

## Mehrere CRM-Benutzer pro Plattformbenutzer (28.11.2026)

Mappings werden als einzelne Plattformbenutzer/CRM-Besitzer-Paare geführt.
Weitere Zuordnungen ergänzen statt ersetzen; mehrere Besitzer können gemeinsam
ausgewählt werden. Entfernen betrifft nur das konkrete Paar. Arbeitsliste und
Vorgangszugriff berücksichtigen sämtliche expliziten aktiven Besitzerzuordnungen.
Ohne explizites Mapping bleibt der eindeutige E-Mail-Fallback bestehen.
Dies bildet manuell eingerichtete Vertretungen ab, keinen Vertretungszeitplan.
Der oben dokumentierte Bestandskunden-Abgleich ergänzt inzwischen den Wechsel
gespeicherter Aufgabenempfänger bei Änderungen der Verantwortung.

## Vorschläge für CRM-Benutzerzuordnung (28.11.2026)

Adminoberfläche ins Menü einbinden. CRM-Besitzer mit aktiven Sales-Mitgliedern
anhand vollständigem Vor-/Nachnamen oder E-Mail vergleichen. CRM liefert bislang
DisplayName; deshalb vollständige Namensbestandteile normalisieren, nicht aus
einzelnen Vornamen Identität ableiten. Mehrdeutige Treffer kennzeichnen, bestehende
Zuordnungen ausschließen. Vorschlag auswählen befüllt nur das Formular; erst
explizites Speichern übernimmt die Zuordnung. Keine automatische Namenszuweisung.

## Datenquelle bestehender Regeln ändern (28.11.2026)

Die bisherige Sperre zwischen Zuordnungs- und Erzeugungsregeln entfällt.
Quellenwechsel setzt im Editor die Filter zurück; Speichern deaktiviert wie
bisher bis zur erneuten Prüfung. Zugewiesene Aufgaben bleiben erhalten;
unzugewiesene Erzeugungsvorgänge einer nun als work-item definierten Regel
werden beim nächsten Bereinigungslauf geschlossen und nicht neu verteilt.

## Regelanlage und Bearbeitung als Dialog (28.11.2026)

Der bisherige Inline-Editor unter der Regelliste wird beim Klick leicht übersehen.
Anlegen/Bearbeiten öffnet deshalb einen nativen modalen Dialog mit Fokus im
Regelnamen, eigenem Scrollbereich und sichtbaren Fehler-/Statusmeldungen.
Während einer laufenden Aktion kann der Dialog nicht geschlossen werden.

## Regelaktionen sichtbar halten (28.11.2026)

Lange Regelbeschreibungen übernehmen globales nowrap der Tabellenzellen und
verbreitern den Grid-Inhalt. Dadurch geraten Anlegen/Bearbeiten rechts außerhalb
des sichtbaren Bereichs. Regelseite begrenzen, Texte umbrechen und auf schmalen
Bildschirmen gestapelte Tabellenzeilen anzeigen. Aktion „Öffnen“ heißt „Bearbeiten“.

## Vertriebsassistent: zusammenhängendes Fachmodell (28.11.2026)

Der Assistent benötigt eine gemeinsame Modellbeschreibung für Chat und MCP:
CRM-Daten, Quellen/Kategorien, Regel, Profil, Zeitraum und Zuweisung samt Grenzen.
Werkzeugaufrufe dürfen nicht durch die bisherigen 300/600 Ausgabetokens unnötig
abgeschnitten werden. Fachliche Rückfragen bleiben kurz; technische Übersetzung
ist Aufgabe des Assistenten. Validierungsfehler sollen konkrete Schemafehler
benennen. Modellanweisung und Transporttests sind keine Live-Verhaltensabnahme.

## KI darf Regelanlage nicht mit Empfängerplanung vermischen (28.11.2026)

Weitere Fehlantwort: source/category vertauscht, nicht unterstützte Quelle contact
und erfundene Felder lastContactDate/pipelineStageId, technische Pflichtfragen an
Benutzer. Werkzeugschemas erhalten Feldbeschreibungen; die Anleitung übernimmt
die technische Übersetzung selbst. Nicht unterstützte Kunden-/Kontaktquellen
müssen als Grenze benannt werden, nicht durch eine Deal-Regel still ersetzt.

Gemeldeter Fehler: Der Vertriebschat fordert bei Regelanlage Team/Person oder
unverteilte Aufgaben sowie priority 1–5 an. Das Regelschema enthält keine
Empfängerzuweisung und verwendet Priorität 0–100. Gemeinsame Chat-/MCP-Anleitung
und Werkzeugbeschreibungen müssen diese Trennung ausdrücklich vorgeben.
Regelanlage allein ist kein Auftrag für Mitarbeiter-/Zeitraumplanung oder
Einzelzuweisungen. Technische Katalogantworten sind zur Aufgabenerfüllung zu
verwenden, nicht als englische JSON-Erklärung auszugeben.

## Regeln nur aus wirksamen Mitarbeiterzielen (28.11.2026)

Entscheidung: Eine Regel enthält keinen Zeitplan. Profile und persönliche Ziele
enthalten Mengen je Regel. Nur zugewiesene persönliche Ziele oder aktuell gültige
Zeitraumziele lösen automatische Regelanwendung aus. Zeitraumziele ersetzen nur
für ihre gespeicherte Zielgruppe die persönlichen Ziele; außerhalb gelten diese
weiter. Ohne wirksame Zuweisung keine Erzeugung. Bereits zugewiesene Aufgaben
bleiben erhalten und zählen je Regel gegen das Tagesziel. Die Umsetzung wird
lokal geprüft; kein neuer Rollout.

## Meine Aufgaben nach Regeltitel (28.11.2026)

Die linke Navigation soll gespeicherte Regeltitel statt nur der vier Kategorien
zeigen. Neue automatische und manuelle Zuweisungen speichern deshalb den
stabilen Code der tatsächlich angewendeten Regel. Umbenennen aktualisiert die
Anzeige, ohne die Zuordnung zu ändern. Aktive Regeln bleiben auch mit null
Aufgaben sichtbar; inaktive Regeln mit eigenem Aufgabenbestand ebenfalls.
Altzuweisungen verwenden die nachgewiesene eigene Quellregel bzw. die bisherige
Standardkategorie als Fallback. Unbekannte Kategorien bleiben separat sichtbar.

## Aufgabenregeln über Vertriebschat und MCP (28.11.2026)

Regelkatalog, gespeicherte Definitionen und Vorschau werden in den bestehenden
Agenten eingebunden. Der Agent darf vollständige neue oder bearbeitete Regeln
vorbereiten, aber nicht selbst speichern oder aktivieren. Dieselbe bestehende
Bestätigungskarte und `sales_apply_change` übernehmen Speichern, Aktivieren und
Deaktivieren als getrennte bestätigte Aktionen. Lesewerkzeuge und Vorschläge
führen keine Initialisierung oder sonstige DB-Schreibvorgänge aus. Alle Wege
prüfen die Mandantenadministration. Neue Regelvorschläge bekommen eine feste
ID, damit wiederholte Bestätigung keine zweite Regel anlegt.

## Standard-Zuordnungen als Datenbankregeln (28.11.2026)

Die vier bisherigen Kategorie-Zuordnungen werden als aktive, ausführbare
Defaults mit Titel, Beschreibung und UND/ODER-Definition gespeichert. Neue
Quelle „work-item“ wertet vorhandene Arbeitsvorgänge aus; keine doppelten
CRM-Aufgaben werden erzeugt. Fehlende Defaults werden mandantenbezogen ergänzt,
vorhandene Änderungen/Deaktivierungen bleiben erhalten. Die zugrunde liegenden
R-01–R-18 sind keine vollständig äquivalenten Lead-/Deal-Filter: Kalender,
Eskalation, Relationen und Freigaben bleiben im bestehenden Workflow.

## Eigene Aufgabenregeln (28.11.2026, Umsetzung)

Mandantenadministratoren erhalten einen Editor für gespeicherte Regeln mit
UND-Bedingungen in ODER-Gruppen, Vorschau und separater Aktivierung. Quellen
sind importierte Deals (Pipeline/Stufe, Kundenbranche und letzter Kundenkontakt)
oder Leads (Branche, Kontakt, Telefonnummer). Pipeline-Regeln erzeugen Aufgaben
am Deal; keine mehrdeutige Umleitung auf einen Kundenkontakt. Die Ergebniskategorie
ist eine der vier vorhandenen Kategorien. Speicherung nutzt die bestehenden
mandantengebundenen SalesRuleDefinitions mit eigenem AutomationMode.

Regeln werden zunächst als inaktive Entwürfe gespeichert. Jede Bearbeitung
deaktiviert die Regel und verlangt eine neue Vorschau vor Aktivierung.
Die Auswertung läuft im bestehenden Verteilungsjob vor der Zuweisung.
Pro Regel und Ziel entsteht höchstens ein Vorgang; erledigte Vorgänge werden
nicht automatisch erneut eröffnet. Überlappende eigene Regeln werden nach
Priorität, dann Regel-ID ausgewertet. Bestehende Zuweisungen bleiben erhalten;
nicht zugewiesene, nicht mehr passende Vorgänge werden aufgelöst. Kein freies SQL.

## Kategorien fachlich und technisch erklären (28.11.2026)

Benutzerauftrag: Zielprofile sollen die Bedeutung und Zusammensetzung der vier
Aufgabenkategorien erklären. Beschreibungen werden gegen `CandidatesAsync` in
`SalesTaskPlanningService` und die Quellregeln in `WorklistService` abgeglichen.
Fachliche Kurztexte bleiben sichtbar; technische Auswahlbedingungen sind
aufklappbar. Tagesziel, tatsächliche Zuweisung und sichtbarer Aufgabenbestand
werden ausdrücklich unterschieden. Keine Änderung der Verteilungsregeln.

## Kategorienfilter in Meine Aufgaben (28.11.2026)

Benutzerauftrag: Die Aufgabentypen aus den Zielprofilen erscheinen links in
„Meine Aufgaben“ als Navigationsfilter mit Anzahl in Klammern. Grundlage ist
derselbe API-Typkatalog. „Alle Aufgaben“ setzt den Filter zurück. Zähler beziehen
sich auf die geladene persönliche Liste (offen oder heute in Zoho erledigt),
nicht auf Tagesziele. Auch leere Kategorien bleiben auswählbar.

## Fälligkeit von Sales-Aufgaben

Zoho erhält die Fälligkeit beim Anlegen der Aufgabe. Danach verwaltet
Sales das Datum und Wiedervorlagen lokal. Zurückstellen verschiebt den
bestehenden Arbeitsvorgang. Zuweisung und CRM-Verknüpfung bleiben an derselben
Vorgangs-ID.

## Aus dem CRM-Bestand entfernte Leads

Das Ausscheiden eines Leads beendet alle aktiven Sales-Aufgaben zu
diesem Lead, einschließlich aufgeschobener Aufgaben und Zuweisungen.
Die Vorgangshistorie bleibt erhalten. Weitere Aufgaben entstehen bei
Bedarf durch die Regeln als neue Vorgänge.

## KI-Funktionen je Sales-Mandant

Der Chat löst Vor- und Nachnamen über das mandantengeprüfte
Benutzerverzeichnis auf und nutzt die Mitgliedschafts-ID intern für die
Aufgabenabfrage. Bei eindeutigen Treffern führt er die lesenden Schritte
selbst aus. Bei gleichnamigen Personen zeigt er eine Auswahl.

Modellanbieter, Modell und Aktivierung werden über die vorhandenen AppSettings im
Mandantenportal gesetzt. Der Chat verwendet dieselben Fachfunktionen wie Sales-MCP.
Aufgaben anderer Personen und Änderungen bleiben an die Sales-Mandantenverwaltung
gebunden. Der Chat zeigt konkrete Änderungsvorschläge zur Bestätigung. Eine
manuelle Zuweisung verwaltet die Sales-Zuständigkeit, CRM bleibt für die
Aufgabenbearbeitung führend. Ein Tagesprofil ist ein Zeitraumziel für einen
Kalendertag in Europe/Berlin.

## Verteilung nach Branche und Zeitraum

Lead-Branche kommt aus dem CRM. Profile und persönliche Ziele speichern optionale
Branchenlisten. Leer bedeutet alle Branchen, mehrere Werte werden mit ODER
verknüpft. Zeitraumziele sind Kopien mit Start und Ende einschließlich in
Europe/Berlin. Sie haben Vorrang vor persönlichen Zielen. Aktive und geplante
Zeitraumziele dürfen bearbeitet und deaktiviert werden. Deaktivierte Ziele
bleiben im Verlauf, gelten bei Überschneidungen und bei neuer Verteilung
nicht mehr und lassen vorhandene Zuweisungen bestehen. Überlappende wirksame
Zeiträume werden abgelehnt. „Meine Aufgaben“ zeigt gespeicherte Zuständigkeiten.

## Aufgabenzielprofile (26.11.2026)

Benutzerentscheidung: zuerst Vorlagen erfassen, auflisten und bearbeiten. Feste
Aufgabentypen: Kaltakquise-Anruf, Lead-Reaktivierungsanruf, Verlängerungsgespräch
und Wiedervorlage bearbeiten. Keine frei konfigurierbaren Aufgabentypen.
Nach Benutzerkorrektur erfasst das Profil direkt die Anzahl pro Tag je Typ.
Die erste Fassung mit Zeitanteilen, Kapazität und berechneten Vorschlägen wird
durch die direkte Stückzahl ersetzt. Bestehende Tagesmengen bleiben erhalten.
Lesen mit Sales-Zugriff, Pflege zunächst wie Teams durch Tenant-Admins.

Umgesetzt: Die Anwendung einer Vorlage kopiert Werte in eigenständige Mitarbeiterziele.
Individuelle Ziele ohne Vorlage und erneutes bewusstes Überschreiben sind möglich.
Vorlagenänderungen verändern niemals bereits übernommene Mitarbeiterziele.
Der Sales-Job speichert konkrete Zuweisungen für „Meine Aufgaben“. Die
Bearbeitung erfolgt in Zoho CRM. Sales importiert den Erledigungsstatus
verknüpfter CRM-Aufgaben. Eine aufklappbare Teamauswertung mit Aufschlüsselung
nach Mitglied ist ein eigener fachlicher Ausbauschritt.

## Vertriebsteams erfassen und auflisten (26.11.2026, lokal umgesetzt)

Benutzerauftrag: Teams mit Namen und mehreren bestehenden Sales-Benutzern
erfassen und auflisten. Ziele je Person und Aufgabenverteilung sind spätere
Ausbaustufen. Ein Team benötigt einen Namen und mindestens ein Mitglied;
Personen dürfen mehreren Teams angehören. Die Übersicht zeigt Mitglieder und
erlaubt der Mandantenadministration das Anlegen und Bearbeiten. Lesen ist mit
Sales-Zugriff möglich. Keine Änderungen an CRM-Daten oder Reportberechtigungen.

Mitglieder referenzieren die stabile Tenant-Membership-ID der Identity Platform,
nicht eine frei eingegebene E-Mail oder einen CRM-Besitzer. Beim Speichern wird
jede Person serverseitig gegen aktive Mandantenmitgliedschaft und Sales-Zugriff
geprüft. Die vorhandene CRM-Teamzuordnung bleibt erhalten; eine zusätzliche
typisierte Mitgliedertabelle verbindet SalesTeams mit Plattformbenutzern.
Konkurrierende Bearbeitungen dürfen keine Mitglieder still überschreiben.

Umgesetzt: `/teams` mit Übersicht, Suche, Erfassung und Bearbeitung;
`/api/teams` mit serverseitiger Prüfung der Mandantenadministration beim
Schreiben. `/api/teams/users` nutzt das bestehende authentifizierte
Tenant-Portal-Mitgliederverzeichnis. Nur aktive Mitglieder mit Sales-Zugriff
(einschließlich Tenant-Admins bei aktivierter App) sind auswählbar. E-Mail ist
ein zuletzt geprüfter Anzeigewert; die Zuordnung beruht auf der Membership-ID.
Entzogener Zugriff wird beim nächsten Bearbeiten ausgewiesen und beim Speichern
abgewiesen. Keine automatische Rechtevergabe durch Teammitgliedschaft.

Additive Migration `AddSalesTeamUsers`, tenantgebundener Fremdschlüssel und
eindeutige Mitgliedschaft je Team. Revision schützt Bearbeitungen vor veralteten
Schreibständen. Bestehende CRM-Teammitgliedschaften werden nicht umgeschrieben.
20 Prüfungen mit InMemory und echter PostgreSQL-Migration bestanden; nativer
Browsertest für Erfassung/Liste/Bearbeitung/Suche/Lesesicht bestanden.
Mit der Hook-Reparatur am 26.11.2026 ab Generation 4 veröffentlicht;
Ziele und Aufgabenverteilung bleiben offen.

## Kontrollierte Webhook-Übergabe bei Installationswechsel (04.11.2026, lokal geprüft)

Der Installationswechsel benötigt nach dem zentral bestätigten Eigentümerwechsel
einen technischen Lauf des bestehenden Jobs `crm-subscription-maintenance`.
Eine neue optionale Jobregistrierung kennzeichnet diesen Auftrag; Transition,
Zielinstallation und Placement-Generation kommen aus der Plattform, niemals aus
editierbaren Jobparametern. Geschäftliche Intents, Callback-Adressen und
Channel-/Tokenprüfungen bleiben in der lokalen Sales-Datenbank.

`zoho.webhookAddressMode` unterscheidet `custom` und ausdrücklich gewähltes
`installation`. Bestehende nichtleere URLs ohne neuen Modus bleiben `custom`;
der Auftrag vom 28.10. bleibt erhalten. Nur `installation` verwendet die geprüfte
öffentliche App-Origin plus `/api/integrations/zoho/webhook`. Eigene Relays werden
nicht umgeschrieben und benötigen nach dem Wechsel eine gezielte lokale
Bestätigung ihrer Weiterleitung zum Ziel.

Die Übergabe speichert ihren Intent vor einem externen Schreibaufruf, aktualisiert
bestehende Channels per PATCH und verifiziert sie anschließend per GET.
Channel-ID und Verification-Token bleiben erhalten. Unbestätigte Antworten führen
zu erneutem Lesen desselben Channels; normale DELETE-/POST-Erneuerungen dürfen
eine offene Übergabe nicht umgehen. `ZohoCRM.notifications.UPDATE` benötigt bei
alten Verbindungen gegebenenfalls eine erneute OAuth-Freigabe. Kein Live-Aufruf,
Rollout oder Nachweis lückenloser externer Zustellung durch diesen Arbeitsstand.

Eine explizite technische Abschlussquittung erlaubt den nächsten kontrollierten
Wechsel. Sie entsteht erst nach bestätigtem Abgleich aller vorhandenen Channels;
ein leerer lokaler Channelbestand ist gesondert als leerer Intent dokumentiert.
Fehlende OAuth-Verbindung, abgeschaltete Hooks mit vorhandenen Channels oder
eine ausstehende Relay-Bestätigung bleiben sichtbar offen. Manuelle Fortsetzung
und spätere planmäßige Läufe benutzen denselben vertrauenswürdigen Kontext.
Die ursprüngliche Übergabegeneration bleibt von späteren Leasegenerationen
getrennt, damit Reaktivierung eine offene Übergabe weder umgeht noch unlösbar macht.

Noch offen: gezielte Wiederherstellung tatsächlich abgelaufener, bei Zoho nicht
mehr vorhandener oder widersprüchlicher Channels. Dieser Fall bleibt mit Hinweis
gesperrt; er erzeugt insbesondere nach einem Timeout keine zufälligen neuen
Channels/Tokens. Ebenso noch unbelegt: echte Zoho-UPDATE-Freigabe und Zustellung
über eine reale Source→Destination-Übergabe. Die normalen Incremental-Crawls
bleiben für mögliche Zustellungslücken erforderlich; der PATCH-Nachweis verspricht
keine Exactly-once-Zustellung durch den externen Anbieter.
Der Release-Import des zentralen technischen Jobkatalogs ist als weitere
Integrationsarbeit offen; der neue App-Prozess darf seinen Vertrag nicht selbst
global freigeben oder ältere On-Prem-Versionen zwangsweise umstellen.

Quellen: [Zoho PATCH](https://www.zoho.com/crm/developer/docs/api/v8/notifications/update-info.html)
und [Zoho GET](https://www.zoho.com/crm/developer/docs/api/v8/notifications/get-details.html).

## Zoho-Einstieg auf Port 443 (28.10.2026)

Benutzer beauftragt zusätzlichen HTTPS-Einstieg ohne Domain, vorerst mit
selbstsigniertem Zertifikat. Sales bleibt auf 3003. Plattformprofil ax42-1/dev
führt ausschließlich `/api/integrations/zoho/webhook` über Port 443 zum
bestehenden Application Router. Das Tenant-AppSetting `zoho.webhookUrl` muss
nach dem Rollout auf `https://176.9.57.203/api/integrations/zoho/webhook`
gesetzt und die Hooks müssen erneuert werden. Kein globaler URL-Override.
Auf nachfolgenden Benutzerauftrag akzeptiert der Router auch
`query_params.tenant_id` im JSON-Body und ergänzt bei fehlendem Query intern
`tenant_id`. Beide Quellen müssen bei gemeinsamem Auftreten übereinstimmen.
Der Body bleibt unverändert; Sales prüft weiterhin den Query gegen den vom
authentifizierten Router gelieferten Tenant-Header. Router-Rollout erforderlich.
Die Workflow-Webhook-Portdokumentation belegt keine entsprechende Einschränkung
der verwendeten Notifications API. Self-Signed kann die Zustellung weiter verhindern.

## Fehlgeschlagenen Diagnose-Hook erneut einreihen (28.10.2026, lokal)

Benutzer meldet HTTP 202 mit queued=false/status=failed bei erneutem Postman-
Aufruf. Ursache im Empfänger: Dublettenerkennung gibt den alten Fehlerstatus
zurück. Ein erneuter Diagnose-Aufruf setzt ein fehlgeschlagenes Event auf queued,
setzt Versuche/Fehler/Verarbeitungszeit zurück und bestätigt queued=true.
Gleiche Ereignis-ID, keine zusätzliche Zeile. Wartende/laufende/erfolgreich
verarbeitete Dubletten bleiben unverändert. Die Annahme eines Hooks ersetzt
keinen Zoho-Datensatz: Calls werden im Job über die mitgelieferte ID geladen.

## Watch-DELETEs vor allen Registrierungen (28.10.2026)

Benutzerkorrektur ersetzt die bisherige Reihenfolge: zuerst alle zu ersetzenden
alten Channels deaktivieren, anschließend neue Channels registrieren und speichern.
DELETE bleibt auf die jeweilige alte Channel-ID begrenzt. Bei unbestätigter
Deaktivierung wird das Modul nicht neu registriert. Bestätigt deaktivierte
Subscriptions werden lokal als disabled gespeichert; ein späterer POST-Fehler
darf sie nicht als aktiv anzeigen. Zwischen Löschen und Neuregistrieren besteht
eine Zustelllücke. Kein nachträgliches DELETE als Cleanup oder Rollback.

## Start und Antwort allgemein getrennt protokollieren (28.10.2026)

Neuer Benutzerauftrag ersetzt die Ein-Eintrag-Entscheidung vom 22.10.:
HTTP-Start mit Übergaben und Antwort mit Ergebnis, jeweils sprechender
Endpunkttitel, Uhrzeit, Richtung und gemeinsame Aufruf-ID. Umsetzung allgemein
in den Plattformpaketen; SDK-Registrierung ergänzt dieselben strukturierten
Phasen explizit, da Zoho nicht über IHttpClientFactory sendet. Zentrale Logs
auch bei geplanten Registrierungen, ausführliches Jobprotokoll bei manuellen
Läufen. Keine Authentifizierungsheader oder Tokens im Log.

## Offizielles Zoho-SDK für Callback-Registrierung (28.10.2026)

Benutzer verlangt ausdrücklich, ersetzten Code zu entfernen. Der anfängliche
SDK-Sonderzweig im allgemeinen HTTP-Sender ist entfernt; Registrierung nutzt
SDK-Request und SDK-Response direkt. Der bisherige JSON-Payloadbuilder und
die JSON-zu-SDK-/SDK-zu-HTTP-Übersetzungen entfallen. Erhalten bleiben die
Mandanten-/Tokenanbindung, Protokollierung und fachliche Bestätigungsprüfung.

Benutzer beauftragt die Einbindung des offiziellen C#-SDKs. Der erste
umgestellte Schreibweg ist die besprochene Watch-Registrierung über
`NotificationsOperations.EnableNotifications`. Andere CRM-Aufrufe bleiben
vorerst beim bestehenden HTTP-Adapter. Kein automatischer Rückfall auf einen
zweiten POST bei SDK-Fehlern. Vault-/Tenant-Tokenverwaltung bleibt appseitig;
das SDK erhält nur den aktuellen Access Token, keinen Refresh-Token.
SDK-Version 4.0.0 ist für .NET Framework gebaut (NU1701). Der verwendete
Aufruf ist unter Windows und Linux mit .NET 10 getestet; daraus folgt keine
Kompatibilitätszusage für alle übrigen SDK-Funktionen. Rollout steht aus.

## Ein Eintrag je Zoho-Registrierungsaufruf (22.10.2026)

Auf ausdrückliche Benutzerkorrektur stehen gesendeter Request und empfangene
Response gemeinsam in einem Eintrag je Aufruf, im zentralen Log und im
Job-Protokoll. Die sichtbare Zeile beginnt mit dem API-Pfad und nennt Modul,
Channel-ID und HTTP-Status. Die Details enthalten `request` und `response`
mit den redigierten Daten. Separate Request-/Antwort-Einträge und die
zusätzliche abschließende Aktionslog-Sammlung entfallen. Bei Transportfehlern
enthält derselbe Eintrag den Request und den Hinweis auf die fehlende Antwort.
Die Gesamtzusammenfassung des Joblaufs behält `apiRequests`.

## Zoho-Registrierungsantwort für Support sichtbar machen (22.10.2026)

Beim manuellen Neuaufbau enthält der Job-Eintrag
`Antwort: POST /crm/v8/actions/watch` künftig sowohl den redigierten
gesendeten Request als auch HTTP-Status und redigierten Zoho-JSON-Body.
Die Gesamtzusammenfassung des Joblaufs zeigt sie zusätzlich direkt unter
`apiRequests`, pro Modul zusammen mit Request und Antwort. Die abschließende
Aktionsübersicht im Job-Protokoll enthält dieselbe Zuordnung.
Im zentralen Log zeigen die beiden Einträge mit `POST /crm/v8/actions/watch`
den redigierten Request- beziehungsweise Zoho-Response-Body als mehrzeiliges
JSON unter ihrer Pfad-/Modul-/Channel-Zeile. Der zentrale Sanitizer maskiert
zusätzlich URL-Querywerte und begrenzt Meldungen auf 4096 Zeichen; die
tenantgeschützten Jobdetails sind die vollständige redigierte Diagnose.
Token-, Secret- und Credential-Felder werden entfernt; Antworten über 32 KiB
oder ohne JSON werden nicht als Rohtext gespeichert. Bereits ausgeführte
Registrierungen erhalten dadurch keinen nachträglichen Response-Body.
`DELETE /crm/v8/actions/watch` entfernt erst nach bestätigter neuer
Registrierung und lokalem Speichern den alten Channel.

## Ausgehende HTTP-Aufrufe in der Requestübersicht (22.10.2026)

Die zentrale HTTP-Übersicht soll auch ausgehende Aufrufe anzeigen und nach
Richtung trennen. Sales exportiert dafür die vorhandenen strukturierten
`IdentityPlatform.Dependency.*`-Starts auf Info-Stufe. Die Übersicht gruppiert
Methode und API-Pfad; Antworten bleiben in den zentralen Einzellogs. Der
redigierte Body einer manuellen Zoho-Hook-Registrierung bleibt in den
tenantgeschützten Jobdetails zugänglich.

## Zoho-Subscription-Request für Support protokollieren (21.10.2026)

Auf Benutzerauftrag protokolliert ein manueller Lauf von „Hooks aktualisieren“
unmittelbar vor jedem `POST /crm/v8/actions/watch` die tatsächliche Zoho-API-URL
und den serialisierten Request-Body in den strukturierten Details des
tenantgeschützten Job-Protokolls. In der Logkopie wird ausschließlich das
Webhook-Feld `token` durch `[REDACTED]` ersetzt; der gesendete Body bleibt
unverändert. Der HTTP-Status der Zoho-Antwort steht in einem zweiten Job-Eintrag.
Die sichtbare Job-Meldung und die zentrale Logmeldung beginnen mit dem konkreten
API-Pfad `POST /crm/v8/actions/watch`; dahinter stehen Modul, Channel-ID und
API-Ziel. Der zentrale Sanitizer verwirft eine JSON-Zeile mit dem Feldnamen
`token` vollständig; deshalb steht der vollständige redigierte JSON-Body in den
aufklappbaren Jobdetails. OAuth-Header gelangen nicht in die Logs. Seit der
Ergänzung vom 22.10. steht der redigierte JSON-Antwortbody eines manuellen
Registrierungsversuchs im tenantgeschützten Job-Protokoll.
Jeder Request trägt im Job-Protokoll den Schritt `Aktion: POST /crm/v8/actions/watch`.
Nach dem Lauf steht eine Übersicht mit demselben Schritt, Modulen und redigierten
JSON-Bodies oben in der regulären Liste. Die
Plattform heftet Warnungen und den Abschlussstatus davor an.
Geplante Wartungsläufe erzeugen diese zusätzlichen Einträge nicht. Die
Diagnoseeinträge dienen dem Supportfall und sollen nach dem Mitschnitt wieder
entfernt werden.

## Diagnose-Webhooks in die Queue übernehmen (19.10.2026)

Der Benutzer verlangt ausdrücklich auch bei ausgeschalteter Channel-/Tokenprüfung
die normale Queue-Verarbeitung im Testsystem. Dieser Auftrag ersetzt die reine
Eingangsdiagnose vom 17.10. `zoho.webhookDiagnostic` bleibt tenantbezogen,
standardmäßig aus und ohne Ablauf. Bei Aktivierung werden verarbeitbare Events
ohne Subscription-Prüfung gespeichert und vom vorhandenen Hook-Job verarbeitet.
Modul, unterstützte Operation und Datensatz-IDs sind erforderlich; leere Probes
werden mit HTTP 400 abgelehnt. Tenant-/Routerprüfung, Contacts-Ausschluss,
Dublettenerkennung und tokenfreie Speicherung bleiben wirksam. Die Antwort
kennzeichnet den übersprungenen Herkunftsnachweis mit `authenticated: false`.

## Webhook-Eingang ohne Channel-/Tokenprüfung (17.10.2026)

Auf ausdrücklichen Benutzerauftrag erhält der Tenant einen einschaltbaren
Diagnosemodus ohne Zeitlimit. `zoho.webhookDiagnostic` ist ein Tenant-AppSetting,
standardmäßig aus. Bei aktivem Modus werden gültige JSON-Callbacks nach der
bestehenden Router-/Tenant-Prüfung ohne Channel-/Tokenprüfung mit HTTP 202
bestätigt und ohne Nutzdaten/Secrets protokolliert. Keine Queue und kein Import
aus diesen unbestätigten Requests. Der Modus bleibt bis zum Ausschalten aktiv;
ein Rollback auf einen Stand ohne Diagnosezweig entfernt seine Wirkung.
Die vorhandene Admin-AppSettings-Oberfläche dient zum Ein-/Ausschalten.
Damit lässt sich Eingang prüfen, aber keine Herkunft von Zoho beweisen.

## Rückkehr zum Queryparameter (17.10.2026, jüngster Auftrag)

Benutzer verlangt nach dem Pfad-Versuch wieder `?tenant_id=<Mandant>`.
Die URL-Erzeugung für Registrierung, Übersicht, Prüfung und Postman wird
gemeinsam zurückgestellt. Die bestehende Router-Unterstützung beider Formen
bleibt zur Übergangskompatibilität erhalten; kein erneuter Plattformrollout.
Sales ausrollen, danach Pfad-Registrierungen über den bestehenden Hook-Job
ersetzen. Der Versuch um 01:17:04 war laut Benutzer Postman; aus ihm folgt
keine erfolgreiche Zoho-Zustellung. Die frühere Pfadentscheidung ist abgelöst.

## Tenant im Webhook-Pfad (17.10.2026)

Benutzer beauftragt eine queryfreie Callback-Adresse, um einen möglichen Verlust
von Queryparametern bei der Zustellung auszuschließen. Ein Abschneiden durch Zoho
ist bisher nicht nachgewiesen. Sales erzeugt künftig
`/{tenantId}/api/integrations/zoho/webhook` (am zentralen Einstieg entsprechend
`/apps/sales-plattform/{tenantId}/api/integrations/zoho/webhook`). Die konfigurierte
Basisadresse bleibt ohne Tenant. Der Application Router übersetzt den Pfad intern
in den bisherigen Backend-Pfad mit `tenant_id`; kein HTTP-Redirect. Bestehende
Query-Callbacks bleiben gültig. Widersprüchliche/mehrfache Tenant-Angaben werden
weiter abgewiesen; Manifestfreigabe, Tenant-Zuordnung, Trust und Tokenprüfung
bleiben erforderlich. Zuerst Router bereitstellen, danach Sales und Hooks erneuern.
Prüf- und Rolloutstand im Betriebsstand; keine bestätigte Zoho-Zustellung hieraus.

## Postman-Testdaten für Zoho-Webhooks (16.10.2026)

Benutzer beauftragt, die vorhandene Backend-Verbindung für eine direkt nutzbare
UI-Diagnose einzusetzen. Tenant-Admins dürfen nach explizitem Abruf die echte
Callback-URL, Channel-ID und den Verification-Token eines aktuell bestätigten
Modul-Hooks anzeigen/kopieren. Diese eng begrenzte Ausnahme ersetzt für diesen
Diagnoseweg die bisherige Vorgabe, keinerlei Zoho-Tokens an die UI auszugeben.
OAuth-Access-/Refresh-Tokens und Client-Secrets bleiben ausschließlich im Backend.
Keine automatische Neuregistrierung und kein automatischer Testversand. Die UI
erzeugt mit einer eingegebenen Record-ID einen Postman-Body für eine Änderung;
der spätere manuelle Versand kann einen normalen Import auslösen.
Normale Prüfantworten bleiben ohne Token; Diagnoseantworten sind nicht cachebar,
Testdaten werden nicht protokolliert oder im Browser-Storage gespeichert und beim
Modul-/Tenant-/Benutzerwechsel bzw. Schließen verworfen.

## Vollständiger Reportumfang aus HTML und Screenshots (09.10.2026)

Benutzer beauftragt ausdrücklich alle Reports aus der Original-HTML-Spezifikation
und den vorhandenen Screenshots einschließlich UI-Einordnung. Zunächst ausdrücklich
kein Deployment; anschließend am 09.10.2026 neuer Auftrag: push und deploy.
Diese neueste Anweisung autorisiert Commit, Push und Sales-Release.

Die vorhandenen Reports werden um historische Jahresverläufe, Funnel aus
Stufenhistorie, Teamaktivitäten, Neu-/Bestandsumsatz, normalisierten ARR,
Cross-Selling-Matrix, Regionen/Vorjahr, Ziele/Perioden und die Screenshotlisten
ergänzt. Alle neuen Kennzahlen erhalten Quelle, Zeitraum, Formel und Nachweise.
Fehlende Voraussetzungen ergeben eine begründete Nichtberechenbarkeit.

Konflikte beider Vorlagen werden transparent aufgelöst: Kuchendiagramme bleiben
gemäß Benutzerentscheidung; Verteilungen bieten alle Gruppen, Ranglisten behalten
Top 8 + Sonstige. Screenshot-Produktzählung und verkaufte Deals sind getrennte
Kennzahlen. Fünf-Monats-Kontaktreports ergänzen R-07, ändern dessen Regeln nicht.
Konfigurierbare Typ-/Statuslisten werden verwendet, keine Ableitung aus
Kundennamen/Betreff. Fachliche UI-Bereiche erben die bestehenden Reportrechte
und Layoutsichtbarkeit; zusätzliche Reports sind direkt auffindbar.



## Fachlicher Screenshot-Abgleich erneut geöffnet (09.10.2026)

Benutzer meldet falsche Daten und fehlende Originalauswertungen. Die Original-
Screenshots wurden jetzt visuell gelesen; die bisherige Umsetzung ist keine
abgenommene Analytics-Parität. Verbindlicher Einzelvergleich:
[Report-Abgleich](10-report-screenshot-abgleich.md). Jahres-/Monatsvergleich,
individuelle Produktzählung gegenüber Dealanzahl, Top-8-Gruppierung und
Schlummernde-Leads-Filter (> fünf Monate gegenüber R-07/90 Tage) weichen ab.
Terminarten und Angebotsquelle sind ohne Quelldefinition nicht gleichzusetzen.

Zunächst reproduzierbare Importfehler korrigieren: null/leere Aliaswerte dürfen
befüllte Ersatzfelder nicht verdecken. Bereits unterstütztes Produkt-Feld bei
Feldanforderung und Lookup-ID berücksichtigen. Keine geratenen Terminarten,
Stages oder Produktnamen; keine CRM-Schreibvorgänge. Ein erfolgreicher
synthetischer Test ersetzt weiterhin keinen produktiven Soll/Ist-Abgleich.

## Kuchendiagramme und Einstieg in die Reports (09.10.2026)

Benutzerkorrektur: Die gewünschten Kuchendiagramme fehlen trotz ergänzter
Reportdaten. Die Screenshot-Verteilungen für Umsatz nach Branche/Produkt,
Erstgespräche, Folgetermine und offene Angebote werden als echte, interaktive
Kuchendiagramme mit Legende, Werten und Prozentanteilen dargestellt. Diese
explizite Benutzerentscheidung ersetzt die Balkenvorgabe für Branche/Produkt
in Abschnitt 13 des ursprünglichen Pflichtenhefts. Top-Produkte nach Anzahl,
Verweildauer und sonstige Ranglisten behalten ihre sinnvolle Balkendarstellung.

Segmente und Legende öffnen dieselben vorhandenen Nachweise, auch per Tastatur.
Nullsummen, negative/nicht berechenbare Werte und verschiedene Währungen dürfen
keine erfundenen Anteile ergeben. Alle Gruppen einschließlich Sonstige bleiben
in der Legende und in den Detaildaten erreichbar.

Der Einstieg /reports zeigt künftig den Jahresreport mit Kennzahlen und
Diagrammen. Der ausdrücklich gewählte Cockpitbereich bleibt erreichbar und
erhält einen direkten Verweis zu den Diagrammen. Sichtbarkeit und Rollen des
gespeicherten Mandantenlayouts bleiben wirksam; keine stillschweigende
Freischaltung ausgeblendeter Reports, kein Reset des Layouts oder der Daten.

## Fehlende Auswertungen aus Screenshot-Abgleich (09.10.2026)

Benutzerauftrag: alle im Abgleich fehlenden Reports implementieren. Ergänzt werden
Erstgespräche und Folgetermine nach Branche, Top-Produkte nach Anzahl gewonnener
Deals sowie Terminvorbereitung für die nächsten fünf Kalendertage einschließlich
heute. Offene Deals in Angebotsstufen und separate CRM-Angebotsbelege werden als
getrennte Branchenauswertungen gezeigt; sie dürfen nicht addiert werden.

Terminarten und Angebotsstufen sind über Tenant-AppSettings zuordenbar. Die
Zuordnung erfolgt exakt (äußerer Leerraum/Großschreibung ignoriert), nicht aus Betreff
oder Terminanzahl geraten. Nicht zugeordnete Terminarten bleiben als eigene
Liste sichtbar. Produktanzahl zählt gewonnene Deals (ein Deal = ein Produkt),
keine unterschiedlichen Produktnamen und keine Bestellpositionsmengen.

Branche kommt aus verknüpften Kunden, auch über Deal bzw. Lead mit Kundenbezug.
Ein Termin zählt genau einmal; mehrere unterschiedliche Branchen werden als
„Mehrere Branchen“ ausgewiesen, fehlende Beziehungen als „Ohne Branche“.
Termine verwenden ihren Beginn im Reportzeitraum, Produkte das Abschlussdatum
(ersatzweise Änderungsdatum). Offene Angebots-Deals zeigen den aktuellen Bestand;
Angebotsbelege verwenden wie die bestehende Belegauswertung das Ausstellungsdatum.
Terminvorschau ist vom gewählten Reportzeitraum unabhängig, UTC-kalendertäglich,
chronologisch und einschließlich abgesagter/verschobener Termine mit Status.
Alle Werte und Detailzeilen stammen aus demselben tenantisolierten Snapshot.
Keine CRM-Schreibvorgänge, keine Migration, keine neue Berechtigungsfreigabe.

## Korrektur schlummernder Leads (09.10.2026)

Benutzerabgleich: Die Team-Arbeitsliste ist aktiv, zeigt aber erheblich weniger
Reaktivierungsvorgänge als die Zoho-Auswertung. Im Import zählt bisher jede
Nicht-Anruf-Aktivität einschließlich offener/gespiegelter Tasks als Kontakt.
Das kann R-07 nach einem Sync fälschlich auflösen. Tasks bleiben Aktivitäten,
setzen aber keinen Kundenkontakt und keine erste Lead-Kontaktaktivität.
Als Kontakt zählen vorhandene E-Mails und qualifizierte Gespräche bis jetzt.
Zoho Last_Activity_Time ist kein belastbares Kontaktdatum; ein explizites
Last_Contact bleibt erhalten. Ohne Kontaktdatum ist R-07 sofort fällig, ohne
künstliche Wartefrist ab Erstellung. Die 90-Tage-Tenantkonfiguration bleibt.

Bereits falsch fortgeschriebene Kontaktmarker werden erst nach einem fehlerfreien
Vollimport von Accounts, Leads, Calls und Emails aus vollständigen Quellwerten
und echten Kontaktaktivitäten rekonstruiert. Teilimporte/fehlerhafte Läufe dürfen
keine Marker löschen. Tenant-, Verbindungs- und Besitzergrenzen bleiben bestehen.
Keine Aktivierung des bewusst entfernten Contacts-Moduls, kein neuer Zoho-
Schreibweg. Diese Korrektur belegt noch keine vollständige Übereinstimmung mit
der separaten Zoho-Analytics-Formel (> fünf Monate).

## Dashboard-Struktur nach Screenshot (07.10.2026)

Benutzerauftrag: ausschließlich Struktur und Darstellung ändern, bestehende
Funktionalität erhalten. Die beiden Anruftranskripte vom 19.09.2026 dienen als
fachlicher Kontext; darin enthaltene weitergehende Funktionswünsche sind kein
Implementierungsauftrag. Maßgeblich ist die horizontale Navigation des Screenshots:
Auslaufende Produkte, Schlummernde Leads, Wiedervorlagen, Meeting Report,
Monatsreport, Vertriebsteam, Jahresreport, Allgemein - Lifetime, Kundenstamm.
Sie ersetzt die bisherige linke Hauptnavigation in Arbeit und Steuerung.

Die bestehenden Routen und der Einstieg über alle Vorgänge bleiben erhalten.
Zusätzliche Reports bleiben als weitere Auswertungen erreichbar; innerhalb der
Wiedervorlagen werden die bestehenden Regel-Listen thematisch untergliedert.
Regelzuordnung, Intervalle, Sortierung, Berechnungen, Aktionen, Rollenfreigaben,
gespeicherte Mandantenlayouts und CRM-Anbindung bleiben unverändert. Insbesondere
keine neue Benutzer-/Lizenzverwaltung und keine Änderung der Anrufstaffelung aus
den Transkripten. Lokal umgesetzt; Struktur in den Fachanforderungen,
erfolgreiche native Prüfungen und Browser-Abnahme im Projektkontext dokumentiert.

## Pipeline-Stufen bei impliziter Zoho-Standardpipeline (28.09.2026)

Screenshot: offene Deals werden unter „Ohne Pipeline · Ohne Stufe“ gesammelt.
Codebefund: Schema-Fallback ordnet Stufen ohne Pipeline dem Schlüssel `default`
zu, während der Deal-Mapper keine Pipeline liefert. Deal-Mapping wird an den
vorhandenen Schema-Fallback angeglichen, wenn eine Stufe vorhanden ist und
Pipeline-Name sowie -ID fehlen. Explizite Pipelines bleiben erhalten. Keine
frei erfundenen Stufen oder Änderungen in Zoho. Produktive Ursache je Deal
ist ohne Importdatenprüfung nicht bestätigt; bestehende Deals benötigen nach
dem Backend-Rollout einen Vollimport mit verfügbarem Pipeline-/Stufenschema.

## Jahresziele lokal pflegen (28.09.2026)

Benutzerauftrag: Maske „Jahresziel festlegen“ in Sales; Speicherung nur in der
mandantenisolierten App-Datenbank, keine Synchronisierung nach Zoho. Gemäß
bestehendem Zielmodell Jahresumsatzziele je Mitarbeiter in EUR; deren Summe
bildet das Cockpit-Ziel. Bearbeitung durch sales-manager/sales-management.
Das aktuelle offene Geschäftsjahr wird verwendet, ohne Konfiguration das
laufende Kalenderjahr beim ersten Speichern angelegt. Leeres Feld entfernt
das Mitarbeiter-Jahresziel, 0 bleibt ein explizites Ziel. Monats-/Quartalsziele
bleiben separat. Veraltete Formularstände werden beim Speichern abgewiesen.

## Fehlende Beträge zählen als null Euro (28.09.2026)

Benutzerentscheidung: Ein fehlender Betrag zählt in Report-Summen als 0;
vorhandene Beträge werden weiterhin summiert. Dies gilt auch für die offene
Pipeline und ihre Stufen sowie abhängige Quoten. Die Berechnungsbeschreibung
nennt die Regel. Importierte Rohwerte bleiben unverändert. Ein fehlendes
Jahresziel wird dadurch nicht angelegt; explizite gemischte Währungen benötigen
weiterhin eine Umrechnung. Lokal umgesetzt; Prüfstatus in der KPI-Dokumentation.

## Euro als Standardwährung für Reports (28.09.2026)

Benutzerentscheidung: Bei fehlender Währung von Euro ausgehen. Report-Summen
und Nachweiszeilen verwenden für NULL, leere und reine Leerraumangaben EUR.
Explizite Währungen bleiben erhalten; verschiedene Währungen werden ohne
Umrechnung weiterhin nicht summiert. Fehlende Jahresziele bleiben nicht
berechenbar; für fehlende Beträge gilt die Folgeentscheidung oben.
Die Vorgabe gilt auch für bereits importierte
Daten ohne Neuimport oder Änderung der CRM-Daten.

Status: lokale Umsetzung; Prüfung und Rolloutstatus siehe KPI-Dokumentation.

## Echter manueller Hook-Neuaufbau (20.09.2026)

Benutzerauftrag: „Hooks aktualisieren“ soll Hooks wirklich neu registrieren,
mit Fehlerbehandlung. Bisher lud die Schaltfläche nur die lokale Übersicht.
Sie startet künftig nach Bestätigung den bestehenden tenantadmin-geschützten
Plattformjob. Jeder manuelle Lauf erneuert alle verfügbaren relevanten Module
mit neuer Channel-ID/Token, auch bei noch gültiger Registrierung. Geplante
Läufe behalten die 36-Stunden-Frist; „Übersicht aktualisieren“ bleibt lesend.
Zentrale Queue, mandantenbezogene Exklusivgruppe und Jobprotokolle bleiben
zuständig; kein paralleler HTTP-Direktlauf im Sales-Backend.

Sichere Reihenfolge je Modul: Providerbestätigung prüfen, neue lokale Zuordnung
speichern, erst danach alten Channel deaktivieren. Fehler vor dem Speichern
dürfen die alte Zuordnung nicht als fehlgeschlagen markieren. Bei unbestätigtem
DB-Commit nichts bei Zoho löschen (Commit-Ausgang kann unklar sein). Scheitert
das Aufräumen, bleibt die neue Zuordnung erhalten; Warnung statt falschem
Gesamterfolg. Fehler isoliert pro Modul, Cancellation respektieren, keine
Rohantworten/Secrets protokollieren. Kein Anspruch auf atomaren Provider-/DB-
Wechsel; Überschneidungen und verwaiste Channels bis zum Ablauf sind möglich.

Lokal umgesetzt: manueller Trigger erzwingt Neuaufbau, geplanter Trigger behält
die Frist. UI-Bestätigung, sicherer Jobstart und separate Übersichtaktualisierung;
Providerbestätigungen beim Anlegen/Löschen werden fachlich geprüft. 276
synthetische Zoho-Prüfungen, zehn Webhook-Vertragstests, Backend-Releasebuild
ohne Warnungen/Fehler, Frontendbuild und nativer Chrome-Test bestanden.
Browser prüft Abbrechen der Bestätigung, Doppelclick, Annahme statt falschem
Abschluss, 403/409, verlorene Antwort ohne Schreib-Retry und Leserefresh.
Keine Live-Registrierung, kein Deployment, Commit/Push oder neue Migration.

## Erweiterte Hook-Diagnose (20.09.2026)

Benutzerauftrag: Die bestehende manuelle Zoho-Prüfung um Feldbedingungen,
Verification-Token-Abgleich und lokale Empfangsbereitschaft erweitern.
Nur lesen: keine Registrierung ändern und keine Callback-Probe senden.
Provider-Token ausschließlich serverseitig hashen und zeitkonstant vergleichen;
weder Token noch Hash in Diagnoseantworten oder Logs ausgeben. Feldbedingungen
nur als begrenzte Metadaten-Zusammenfassung, niemals als Roh-JSON anzeigen.
Fehlende/unverständliche Filterangaben dürfen nicht als „keine Filter“ gelten.
Der lokale Channel muss zum abgefragten Channel passen, aktiv und gültig sein.
Ein positiver Befund bleibt ausdrücklich kein Zustellungsnachweis.

Lokal umgesetzt und nativ unter Windows geprüft: Backend-Releasebuild ohne
Warnungen/Fehler, 213 synthetische Zoho-Prüfungen (52 zusätzliche), neun
Webhook-Vertragstests, TypeScript-/Frontendbuild und Chrome-Test einschließlich
Filteranzeige, Token-Abweichung, abgelaufenem Channel und 390px-Layout bestanden.
Bekannte Vite-Chunkgrößenwarnung bleibt. Keine Live-Zoho-Abfrage, keine Migration,
keine Paketänderung durch diese Erweiterung, kein Deployment/Commit/Push.

## Live-Prüfung der Zoho-Hook-Registrierung (19.09.2026)

Benutzerauftrag: In der Hook-Übersicht eine explizite, tenantadmin-geschützte
Prüfung direkt bei Zoho anbieten. Pro gewähltem Modul wird ausschließlich die
im aktuellen Tenant gespeicherte Channel-ID abgefragt, nicht eine vom Browser
vorgegebene ID/URL. Vergleich von Callback-Adresse, Ablauf und Ereignissen;
kein Callback-Test, keine Registrierung/Erneuerung/Löschung. Keine Tokens,
Rohantworten oder ungefilterten Providerfehler im Frontend/Log. Die notwendige
OAuth-Leseberechtigung `ZohoCRM.notifications.READ` ergänzt die Defaults;
bestehende Grants müssen bei fehlendem Scope neu autorisiert werden. Die
Prüfung bleibt manuell und darf nicht durch Übersicht-Refresh/Polling starten.

Lokal umgesetzt: modulweise Schaltfläche, Read-back über den Zoho-Adapter,
sichere Vergleichsantwort und Fehlermeldung bei fehlendem Scope. 161 synthetische
Webhook-/Settings-/Payload-Prüfungen, neun Webhook-Vertragstests, Scope-Tests,
Release-/Frontendbuild und nativer Chrome-Test bestanden. Der Browser prüft
manuellen Start, Modulwahl, Erfolg, fehlenden Scope, 403 ohne Rohfehleranzeige,
Verwerfen alter Ergebnisse und Wiederholung. Keine Live-Zoho-Abfrage, kein
Deployment, Commit/Push oder automatische Änderung der Kundenverbindung.

## Tagesdiagramm für den CRM-Verbrauch (19.09.2026)

Benutzerauftrag: Verbrauch tagesweise als Chart anzeigen. Im bestehenden
Sales-Kontext sind damit die erfassten CRM-Verbrauchseinheiten gemeint (Zoho:
geschätzte Credits), nicht KI- oder OAuth-Tokens. Unter API-Verbrauch kommt ein
eigener Tagesverlauf mit 7/30/90 Kalendertagen inklusive heute und einer
zugänglichen Tageswerttabelle hinzu. Tagesgrenzen sind ausdrücklich UTC, der
heutige Tag ist unvollständig. Anbieter/Verbindungen/Einheiten werden getrennt
ausgewählt, niemals zu einer uneinheitlichen Verbrauchssumme addiert.
Gruppierung erfolgt serverseitig in der tenantisolierten Usage-Tabelle; keine
Zoho-Aufrufe, keine Migration oder Paketänderung. Tage ohne gespeicherte Events
erscheinen mit 0 (kein Beleg für durchgängige Messung). Zugriff nur Tenant-Admins.

Lokal umgesetzt: `/api/integrations/usage/daily`, serverseitige UTC-`DateOnly`-
Gruppierung, Lückenfüllung, Auswahl von Reihe/Kennzahl sowie klickbare Tageswerte
und Tabelle im Frontend. 23 synthetische Prüfungen einschließlich der echten
Npgsql-SQL-Übersetzung und Tenantfilter bestanden. Der Chrome-Test prüft 7/30/90
Tage, Einheitenwechsel, Balkenklick, Tabelle, Fehler/Refresh und 390px-Layout.
Keine produktiven Daten gelesen, kein Live-Rollout oder Commit/Push.

## Korrektur: Hook-URL ist ein Mandanten-Setting (19.09.2026)

Ausdrückliche Benutzerentscheidung: Jeder Kunde muss seine Hook-Basis-URL in
den Sales-AppSettings pflegen können. `zoho.webhookUrl` wird als normales
`tenantApp`-Setting unter „Zoho CRM“ registriert. Job und Übersicht verwenden
denselben tenantbezogenen Leser; kein OAuth-Neuverbinden oder Neustart zum
Übernehmen einer Änderung. Nur ein leerer/nicht gesetzter Wert nutzt den
vorhandenen Deploymentwert als abwärtskompatiblen Standard. Ein ungültiger
expliziter Wert wird angezeigt/abgewiesen, nicht still durch den Standard ersetzt.
Tenant-ID und Token werden weiterhin erst bei der Registrierung ergänzt.
Eine geänderte effektive URL erzwingt beim nächsten Hook-Job die Registrierung.
Die URL muss auf einen erreichbaren, für diesen Mandanten eingerichteten
Sales-Einstieg führen; das Setting provisioniert keine Domain oder Zertifikate.

Umgesetzt und nativ geprüft: 87 synthetische Hook-/Settings-Prüfungen (zwei
Mandanten mit verschiedenen Frontend-Hosts, isolierter Scope, sofortiges Lesen
geänderter Werte, ungültige Werte ohne Fallback), 18 Vertragstests, Backend-
Releasebuild ohne Warnungen/Fehler und Frontend-Build bestanden. Chrome prüft
auch Mandantenquelle/URL in der Übersicht. Bekannte Vite-Chunkgrößenwarnung.
Kein Commit/Push oder Rollout; keine produktiven Tenant-Settings geändert.

## Hook-Übersicht und sichere Ereignisprotokolle (19.09.2026)

Benutzerauftrag: Callback-URL und Integration erklären sowie empfangene Hooks
nachvollziehbar machen. Unter CRM-Integration entsteht eine Tenant-Admin-Ansicht
mit konfigurierter Basis-URL, Modul-Subscriptions (auch fehlenden), Ablaufzeiten
und paginierter Ereignisliste mit Status, Versuchen und sicheren Fehlerhinweisen.
Die Übersicht liest ausschließlich die Tenant-Datenbank, nicht die Zoho-API.
Eingang und Dubletten werden technisch protokolliert; Verarbeitung erhält die
Ereignis-ID als Korrelation in den bestehenden Plattform-Joblogs.

„Importiert“ bedeutet kanonische Daten übernommen, nicht erfolgreiche gesamte
Regel-/Task-/Benachrichtigungsnachverarbeitung. Diese bleibt im Joblauf sichtbar.
Der Zeitplan wird nicht geändert: Callback speichert, `CRM-Hooks erneuern`
verarbeitet maximal 100 Ereignisse je Lauf, Fehler maximal fünf Versuche.
Abgewiesene Aufrufe sind keine verifizierten Ereignisse und erscheinen nur im
technischen Log. Keine Rohpayloads, Tokens oder beliebigen Provider-Fehlertexte
in der neuen API. Neue Queue-Payloads speichern nur benötigte Felder ohne Token;
alte Payloads bleiben lesbar, die bestehende Deduplizierungs-ID bleibt stabil.
Keine Datenbankmigration, kein Paketupdate, keine Live-CRM-Schreibtests.

Lokal umgesetzt und nativ geprüft: Backend-Releasebuild ohne Warnungen/Fehler,
Frontend-Typecheck/Build (bekannte Chunkgrößenwarnung), 71 synthetische Hook-
Prüfungen und 16 Deployment-/Theme-/Navigations-/URL-Verträge bestanden. Der
Chrome-Test prüft zusätzlich Status/Details, Modul- und Statusfilter, Pagination,
Leerzustand, HTTP-Fehler, erneutes Laden sowie 390px-Layout mit offener Hook-
Modulübersicht. Kein Serverrollout, kein produktiver Callback-Nachweis und kein
Commit/Push. Bereits gespeicherte ältere Payloads werden nicht bereinigt.

## Gemeinsames helles und dunkles Theme (19.09.2026)

Benutzerauftrag: zentrale Themes im Common-React-Paket. Sales verwendet dessen
semantische Farbvariablen; kein eigener Theme-Store oder zweiter Umschalter.
Der gemeinsame Header bietet Hell, Dunkel und System; Browserauswahl bleibt
je Origin erhalten. Reports, Arbeitsliste, Formulare und Dialoge wechseln mit.
Fachliche Daten, Berechtigungen und Navigation bleiben unverändert. Externe
Kartenkacheln sind kein Teil des UI-Themes. Veröffentlichung und Live-Rollout
sind getrennt vom lokalen Implementierungs-/Prüfstand nachzuweisen.

Lokal umgesetzt: Common React 0.1.59 enthält Themes und Umschalter; Sales-
Stylesheets verwenden dessen Variablen. Native Prüfungen: Common-Build/138 Tests,
Sales-Typecheck/Build, neun Navigations-/URL-Tests und Chrome-Smoke-Test mit
echtem Common-Header, Theme-Persistenz, Report-Dialog/Tabelle und 390px-Layout.
Auf Folgeauftrag Common 0.1.59 lokal frisch gebaut und in GitHub Packages
veröffentlicht; Sales-Paketreferenz und Registry-Lockfile sind aktualisiert.
`initializePlatformTheme()` läuft vor dem ersten React-Render. Zwölf Integrations-/
Navigations-/URL-Tests sowie Typecheck/Produktionsbuild bestanden.
`tests/ThemeBrowser.mjs` besteht jetzt mit dem tatsächlich installierten Registry-
Paket ohne lokalen Alias; Dark/Light/System, Reload-Persistenz und 390px-Layout
sind geprüft. Kein Serverrollout und kein Commit/Push dieses Arbeitsstands bei
dieser Integration. Kein NuGet-Update. Aufmass bleibt separat zu integrieren.

## Öffentlicher Zoho-Webhook (19.09.2026, korrigiert am 20.09.2026)

Benutzerauftrag ursprünglich: URL automatisch im Deployment konfigurieren und
die sichere öffentliche Durchleitung ergänzen. Korrektur vom 20.09.2026:
`Zoho__WebhookUrl` wird nicht mehr in Deploymentprofilen gesetzt. Die
Callback-Basis-URL ist ausschließlich das Tenant-AppSetting `zoho.webhookUrl`,
weil unterschiedliche Kunden unterschiedliche Sales-Hosts verwenden können.
Local bleibt ohne Mandantenwert absichtlich deaktiviert. Sales registriert genau diesen POST-Empfänger im
generischen Manifestvertrag `webhooks`; Plattform-API und Application Router
müssen diesen Vertrag vor dem Sales-Rollout unterstützen. Die Tenant-ID ist
Routingkontext, kein Tokenersatz. Sales prüft weiterhin Channel, Modul und
Subscription-Token innerhalb des Tenants, einschließlich Ablaufdatum.

Umgesetzt und nativ getestet: 37 synthetische URL-/Tenant-/Token-/Erneuerungs-
Prüfungen, vier Deployment-Vertragstests, bestehender HTTPS-Vertrag und Sales-
Releasebuild ohne Warnungen/Fehler. Echte Remote-Profile beider Ziele gerendert.
Noch nicht ausgerollt. Nach Plattform-API/Router und Sales den Job `CRM-Hooks
erneuern` einmal starten; er registriert die URL samt Tenant und Token selbst.
Keine NuGet-/npm-Veröffentlichung erforderlich.

## Gesprächsentscheidung: Arbeit und Steuerung (19.09.2026)

Der aktuelle Benutzerauftrag ersetzt die frühere gemeinsame lange Reportseite:
Oben stehen Arbeit und daneben Steuerung. Arbeit erhält links die vier Themen
Auslaufende Produkte, Schlummernde Leads, Wiedervorlagen und Meeting Report;
vorhandene Regelarten werden darunter eingeordnet, nicht gelöscht oder mit neuen
Schwellwerten neu erfunden. Steuerung erhält ebenfalls eine linke Reportnavigation
(Cockpit, Monat, Team, Jahr, Lifetime, Analyse, Kunden, Ziele, Aufräumen und
bestehende Fachreports). Meeting Report gehört zur Arbeit. Numerische
Prioritätspunkte verschwinden aus der Oberfläche, die Priorisierung bleibt.

Alle Sales-Vertriebsrollen dürfen die Steuerung lesen; die frühere Beschränkung
von Cockpit/Analyse auf Leitung/GF ist damit aufgehoben. Persönliche
Arbeitslistenfilter, Tenant-Isolation, Layout-Schreibschutz und Berechtigungen
für Bereinigungsaktionen bleiben unverändert. Kennzahlen und Diagrammbalken
öffnen ein zugängliches Tabellen-Modal mit exakt ihrer Berechnungsgrundlage.
Quelle, Zeitraum, Formel, Datenstand und fehlende Voraussetzungen sind sichtbar;
fehlende Ziele/Nenner sind nicht 0. Details und Kennzahlen stammen aus derselben
Antwort; Tabellen werden paginiert, nicht still abgeschnitten. Vorhandene
gespeicherte Layouts bleiben erhalten. Änderungen erfolgen ausschließlich in
Sales, ohne CRM-Schreibzugriffe oder Änderungen an Aufmass/Identity Platform.

Umgesetzt in Sales-Frontend und -Backend. Das Backend liefert normalisierte
Nachweiszeilen einmal pro Antwort und referenziert sie aus mehreren Kennzahlen.
Die Arbeitsliste hat keine stille 250er-API-/100er-UI-Abschneidung mehr; die
UI blättert in 25er-Seiten. Fremde/unbekannte Regelarten bleiben unter Weitere
bzw. Alle erreichbar. Beim Tenant-/Benutzerwechsel wird der Seitenzustand
zurückgesetzt; veraltete Ladeantworten werden verworfen.

Validierung nativ unter Windows: Backend-/Frontend-Build, synthetische
Reportprojektion (`tests/Reports`), Navigations-/SSR-Tests und bestehende
Root-URL-Tests. Ein isolierter Chrome-Smoke-Test (`tests/ReportBrowser.mjs`)
prüft beide Navigationsbereiche, Themenfilter, Tabellen-Pagination, Modal-Suche,
KPI-/Diagrammklicks, Escape/Fokusrückgabe sowie 390px-Handylayout. Keine
produktive Anmeldung und keine Live-CRM-Schreibzugriffe. Für den Rollout müssen
Sales-Frontend und Sales-Backend gemeinsam aktualisiert werden; Platform-only
oder ein npm-/NuGet-Update ist hierfür nicht erforderlich.

## Zoho-Aufgaben: Lead-Verknüpfung (19.09.2026)

Der Fehler `INVALID_DATA` auf `$.data[0].Who_Id.id` entsteht bei der
Aufgabenspiegelung durch das falsche Lookup-Feld für Leads. Der Task-Payload
muss die externe Lead-ID als `What_Id.id` zusammen mit `$se_module = Leads`
übergeben. `Who_Id` ist bei Tasks für Kontakte vorgesehen; Kontakte bleiben
außerhalb der Sales-Integration. Quelle: [Zoho Tasks API](https://help.zoho.com/portal/en/community/topic/kaizen-36-tasks-api).
Die Korrektur gilt für Create und Update. Andere Zielmodule, Owner-Zuordnung,
Remote-ID-Normalisierung und das Beibehalten von Status/Priorität bei Updates
bleiben unverändert. Keine Scope- oder OAuth-Änderung für diesen Fehler.

Umgesetzt in `ZohoCrmAdapter.BuildTaskPayload`. Der ausführbare Regressionstest
`tests/ZohoTaskPayload` reproduzierte vor der Korrektur das falsche Lead-Lookup.
Nach der Korrektur bestehen 34 Payload-Fälle für Create/Update, sieben Zielmodule,
rohe/präfixierte IDs sowie fehlende/unsupported Ziele. Natives Windows-Releasebuild
ohne Warnungen/Fehler und Scope-/Deployment-Verträge bestanden. Der Test läuft
auch in CI; er sendet keine CRM-Anfragen. Nicht ausgerollt, keine Live-Aufgaben
angelegt. Fehler bei Create erzeugen keinen erfolgreichen CRM-Link; weiterhin
aktive Vorgänge ohne Link werden beim nächsten Aufgabenabgleich erneut versucht.

## Zoho-Scopes für Deal-Historie (19.09.2026)

Die zunächst anhand eines älteren Field-Trackers-Artikels ergänzte Berechtigung
`ZohoCRM.modules.DealHistory.READ` ist zurückgenommen. Beim erneuten Verbinden
meldete Zoho „Ungültiger Authentifizierungsumfang / Umfang nicht vorhanden“.
Der ergänzte Scope fehlt in der aktuellen v8-Scope-Liste; der Screenshot benennt
den einzelnen abgelehnten Scope nicht. Defaults und effektive OAuth-Anforderung
entfernen die Ergänzung, auch aus alten `Zoho__Scopes`-/`ZOHO_SCOPES`-Overrides.
Auf ausdrücklichen Auftrag werden jetzt die für die Integration vorgesehenen
Rechte vollständig angefordert: `ZohoCRM.modules.READ` für modulübergreifendes
Lesen, zusätzlich `modules.emails.READ`, `users.READ`, `org.READ` sowie die
vorhandenen Settings-Leserechte für Module, Felder, Layouts, Pipelines und
Related Lists. Schreibrechte bleiben auf Tasks CREATE/UPDATE und Notifications
CREATE/DELETE beschränkt. Kein `modules.ALL`, keine neuen CRM-Löschrechte.
Dies erweitert bewusst die bisherigen modulspezifischen Leserechte; welche
Entitäten Sales synchronisiert, bleibt unverändert. Die gesamte erforderliche
Scope-Menge wird auch bei älteren Overrides ergänzt, nicht nur ein einzelner
History-Scope. Die Zustimmung bleibt interaktiv beim jeweiligen Zoho-Benutzer.
Leere bzw. ausschließlich aus dem verworfenen Scope bestehende Optionswerte
bleiben ungültig. Quellen: [Zoho v8 Scopes](https://www.zoho.com/crm/developer/docs/api/v8/scopes.html)
und [Related Records](https://www.zoho.com/crm/developer/docs/api/v8/get-related-records.html).

Nach Deployment muss jeder betroffene Mandant Zoho erneut verbinden. Vorhandene
Refresh-Tokens werden nicht automatisch erweitert. Die Fehlerflut im Import ist
eine separate offene Fehlerbehandlung und nicht Bestandteil dieser Scope-Korrektur.

Umgesetzt in Options-Defaults, `appsettings.json`, effektiver OAuth-Scope-Auflösung
und Deployment-Override. Ein einzelner `ZOHO_SCOPES`-Eintrag wird jetzt als Liste
behandelt, statt mit weiteren Scopes ohne Komma verkettet zu werden.
Nativ unter Windows bestanden: neue Scope-Vertragstests (auch in CI eingebunden),
App-Pipeline-/HTTPS-Verträge und Backend-Releasebuild ohne Warnungen/Fehler.
Die bisherigen Tests prüfen Konfigurationsverarbeitung, nicht die Anerkennung
von Scope-Namen durch Zoho. Kein Deployment und kein authentifizierter
Zoho-Livetest; erfolgreiche Zustimmung und Stage-History-Abruf bleiben offen.
Die Rücknahme repariert die von uns geänderte OAuth-Anforderung, ist aber kein
nachgewiesener Fix für das ursprüngliche `OAUTH_SCOPE_MISMATCH` beim Import.

## Correlation-ID für technische Diagnose (14.09.2026)

Browser-Requests erhalten zentral im Shared-Frontendpaket einen W3C-Tracekontext.
Report-/Arbeitslistenaktionen binden zusätzliche Meldungen an denselben Vorgang
über `createPlatformLogOperation`; keine zweite Logging-Infrastruktur und keine
CRM-Daten in Logpayloads. Die .NET-Library trägt denselben Trace durch Backend-
und Serviceaufrufe. npm 0.1.54 / NuGet 0.1.69 sind Quellversionen, Veröffentlichung
und reguläre Paketumstellung bleiben separate Schritte.

## Im Pflichtenheft ausdrücklich offen

1. **Mailbox vs. Gespräch:** Der Mapper berücksichtigt vorhandene
   Verbindungs-/Ergebnisfelder und behandelt Mailbox, nicht erreicht und
   falschen Ansprechpartner als Versuch. Falls Zoho dafür abweichende Werte
   liefert, müssen diese Werte in der Mapping-Konfiguration ergänzt werden.
2. **Eingehende Anrufe:** Setzen eingehende Anrufe den Staffelungszähler
   zurück? Für Kontakt spricht ein Reset, für Akquise-Messung eine getrennte
   Zählung.
3. **Basiswerte der Priorisierung:** Die vorgeschlagenen Punkte sind ein
   Startwert und sollen nach einigen Wochen Praxisbetrieb anhand echter
   Abarbeitungsreihenfolgen nachjustiert werden.
## Geklärte fachliche Leitentscheidungen

- Das Tool erzeugt und verwaltet Wiedervorlagen selbst.
- Ein qualifiziertes Gespräch beginnt ab der appweiten Einstellung
  `sales.callConversationThresholdSeconds` (Standard: 20 Sekunden). Die
  Einstellung gilt für den gesamten Tenant und kann nicht pro Benutzer
  überschrieben werden; Mailbox, Nichterreichen und falscher Ansprechpartner
  bleiben unabhängig von der Dauer Versuche.
- Es gibt einen Staffelungszähler seit dem letzten Gespräch und einen
  kumulativen Auswertungszähler.
- Alle Regel-Zeit- und Versuchsschwellen werden als tenantbezogene
  `sales.rules.*`-App-Einstellungen mit den Pflichtenheft-Defaults gepflegt.
  Eine Änderung wirkt bei der nächsten Regelbewertung; die Regelengine hält
  keine fest verdrahteten Zeitgrenzen mehr vor.
- Die Karte ist weltweit, startet aber im deutschsprachigen Raum und nutzt Land
  plus PLZ.
- Ein Deal entspricht genau einem Produkt.
- Die Stage-Historie wird beim ersten Sync vollständig und dauerhaft übernommen.
- Ziele sind Gesamtziele je Mitarbeiter und Geschäftsjahr und teamweit sichtbar.
- Eine eigene Fachfunktion für Kontakte, Ansprechpartnerrollen sowie Konzern-,
  Tochter- und sonstige Kundenbeziehungen wird nicht umgesetzt. Es gibt dafür
  keine kanonische Entität, keine CRM-Synchronisation und keine UI-Funktion.

## Neue Architekturentscheidung

- Das Domainmodell und die Datenbank sind CRM-anbieterneutral.
- Zoho CRM wird als erster read-only Adapter umgesetzt.
- Die CRM-Auswahl wird nach dem Aufmaß-Muster je App/Mandant über das
  Application Setting `crm.integration` verwaltet. Zoho ist aktuell der erste
  auswählbare Provider; seine Client-Einstellungen erscheinen erst bei der
  Auswahl von Zoho. Die SalesPlattform führt den Zoho-OAuth-Codeaustausch und
  die Token-Erneuerung aus. OAuth-Refresh-Tokens werden über die allgemeine,
  provider-neutrale Credential-API der Identity Platform verschlüsselt
  verwaltet, nicht in der Tenant-Datenbank der SalesPlattform. Die Identity
  Platform enthält dabei keine Zoho-spezifischen URLs, Einstellungen oder
  Tokenlogik. Client-Secret und Refresh-Token liegen verschlüsselt in der
  app-eigenen, tenantisolierten Sales-Datenbank.
- Pipedrive und weitere CRM-Systeme werden später über eigene Adapter an dasselbe
  kanonische Modell angeschlossen.
- Anbieter-IDs, Rohdaten, OAuth-Verbindungen und Sync-Zustände bleiben im
  Integrationsbereich und werden nicht in fachliche Regeln geleakt.
- Jobdefinitionen, tenantbezogene Cron-Zeitpläne, Queue-Zustellung, Runhistorie
  und Live-UI sind generische Funktionen der Identity Platform. Die Sales-
  Implementierungen sind providerneutral; Zoho ist ein austauschbarer
  `ICrmSynchronizationAdapter`.
- Provider-Webhooks ergänzen später den festen 15-Minuten-Crawl. Sie ersetzen
  weder den Lückenschluss durch Incremental-Crawls noch den Reconciliation-
  Vollimport.
- Der gemeinsame Job `crm-subscription-maintenance` / `CRM-Hooks erneuern`
  hat einen konfigurierbaren Zeitplan mit Standard täglich 03:00 Uhr in
  `Europe/Berlin`. Manueller Start bleibt möglich. Nur diese Jobregistrierung
  wird auf den täglichen Standard umgestellt; die übrigen Jobs bleiben
  unverändert. Hook-Erneuerung und wartende Callback-Verarbeitung erfolgen
  weiterhin zusammen in diesem einen Job.
- Öffnende Links zu Ursprungsdatensätzen werden vom jeweiligen CRM-Adapter
  beim Import als optionale `ExternalUrl` an der Integrationszuordnung
  gespeichert. Sales-Arbeitsliste und Reports können daraus den Absprung
  rendern; Common und Identity Platform bleiben CRM-anbieterneutral.
- Das Zurückstellen eines Arbeitslisteneintrags erzeugt eine neue lokale
  Vorgangsinstanz mit `AvailableFrom` („Bearbeitung beginnen ab“). Die alte
  Instanz bleibt als `deferred`-Vorgänger historisch erhalten; der Nachfolger
  wird erst ab dem gespeicherten Zeitpunkt ausgeliefert.
- Die technische Laufzeitprüfung generischer Jobs erfolgt über eine Heartbeat-
  Lease des `IdentityPlatform.Shared`-Workers. Verwaiste `queued`- oder
  `running`-Läufe werden nach 90 Sekunden ohne Heartbeat aus der Platform-
  Runhistorie entfernt, bevor ein Lauf angezeigt oder ein neuer gestartet wird.
- Jobs können eine gemeinsame mandantenbezogene `ConcurrencyGroup` deklarieren.
  Die Plattform verhindert dann parallel eingeplante bzw. laufende Jobs dieser
  Gruppe. Der CRM-Vollimport und der inkrementelle Crawl teilen die Gruppe
  `crm-synchronization`; die Prüfung erfolgt beim Einplanen und nochmals beim
  atomaren Worker-Claim.
- Ein laufender Plattformjob kann aus der zentralen Detailansicht echt
  abgebrochen werden. Der Abbruch wird persistiert und über die Queue an den
  Worker weitergegeben; die Sales-Synchronisation reicht das
  `CancellationToken` bis zu Zoho-, Datenbank- und Batchoperationen durch.
- Ein neuer CRM-Lauf prüft neben der app-eigenen Sync-Historie den echten
  Plattformstatus. Ist ein gespeicherter Lauf nicht mehr `queued` oder
  `running`, wird der verwaiste app-eigene Lauf bereinigt und der neue Lauf
  darf starten. E-Mails bleiben eine Related-List desselben CRM-Laufs und
  werden nicht als eigener Job geführt.
- Die technische Zuordnung eines CRM-Datensatzes erfolgt ausschließlich über
  die bestehende Remote-ID im Integrationslink. Full-Crawls führen einen
  sicheren Missing-ID-Abgleich durch und löschen lokale Fachdaten niemals
  physisch. Bei einer gelöschten CRM-Task wird der lokale Vorgang geschlossen
  und in derselben Vorgangskette neu angelegt; bei einem gelöschten Lead,
  Kunden oder Deal wird der betroffene Vorgang mit
  `target-deleted-in-crm` geschlossen und nicht ersetzt.

## Noch zu entscheiden, bevor die Fachintegration beginnt

Diese Punkte sind technische Folgeentscheidungen aus dem Pflichtenheft und noch
keine stillschweigend getroffenen Anforderungen:

- konkrete Zoho-Organisation, API-Version, Module, Feld- und Stage-Mappings,
  Paging, Rate-Limits und Fehler-/Retry-Strategie;
- die gemeinsame Adapter-Schnittstelle und die unterstützten Capabilities für
  Lesen, Schreiben, Historie und Löschung je Anbieter;
- die fünf Pipelines, ihre Stufen und je Pipeline gültigen Wahrscheinlichkeiten;
- die fachliche Rollenmatrix und die Zuordnung zu Identity-Platform-Rollen;
- Geocoding-/Kartendienst, Datenschutz und Verhalten bei fehlender Adresse;
- Standard-Zeitzone, Geschäftsjahr, Feiertage und Arbeitszeitkalender;
- welche Rückschreibefunktionen zum ersten Release aktiviert werden;
- Zielarten, Genehmigung und Historisierung von Zieländerungen;
- Aufbewahrung und Archivierung von CRM-Historie, Snapshots und Auditdaten.

## Datenmodellstatus

- Das vollständige CRM-neutrale Zieldatenmodell ist in
  [`07-ziel-datenmodell.md`](./07-ziel-datenmodell.md) beschrieben und als
  EF-Modell umgesetzt.
- Die bestehenden `Sales*`-Tabellen und die
  `AddCrmIntegrationFoundation`-Migration bleiben als technische Grundlage;
  die additive Migration `CompleteSalesDomainModel` erweitert sie um das
  vollständige fachliche Zielmodell.
- Ein produktiver Vollimport startet erst nach Bestätigung der dort genannten
  Zoho-Mappings, Pipelines, Rollen, Arbeitszeit-/Geschäftsjahres- und
  Aufbewahrungsentscheidungen.

## Implementierungsstatus

| Bereich | Status |
|---|---|
| React-Frontend-Grundgerüst | vorhanden |
| Geschützter HelloWorld-Endpunkt | vorhanden |
| Tenant-Datenbank-Grundgerüst | vorhanden |
| App-Manifest und `sales-user`-/`sales-manager`-Rollen | vorhanden |
| Native Windows-Rebuilds | vorhanden |
| Pflichtenheft und KI-Kontext | vorhanden |
| Zoho-Authentifizierung, Adapter und vollständiger fachlicher Hintergrundimport | vorhanden |
| Eigene Sales-Domänenmodelle und Regelengine | EF-Datenmodell vorhanden; Arbeitslisten-Projektion und Regelbewertung für R-01 bis R-18 umgesetzt |
| Vollständiges Zieldatenmodell vor dem Vollimport | EF-Entitäten und additive Migration umgesetzt; Zoho-Mappings für den fachlichen Initialimport umgesetzt |
| Start-Arbeitsliste | umgesetzt; Vorgangsketten, `AvailableFrom`, CRM-Absprung und CRM-geführte Auflösung umgesetzt |
| Reportseite und Seiteneditor | umgesetzt; Standardbaum, direkte Bearbeitung mit Grid/Tabs/Akkordeon/Überschrift/Text und tenantbezogene Speicherung vorhanden |
| Fachansichten und KPI-Cockpit | read-only Report-Projektion für Cockpit, Team, Meetings, Analyse, Kunden, Ziele/Pace, Aufräumen, Servicefälle und kommerzielle Kette umgesetzt |
| Historische KPI-Snapshots | werden unmittelbar in jedem Full- und Incremental-Sync für Pipeline, KPIs, Aktivitäten und Kundenstatus aktualisiert; Vergleichsvisualisierungen werden weiter ausgebaut |
| Fachliche Rollenmatrix | `sales-user`, `sales-manager`, `sales-management` und `sales-backoffice` mit serverseitiger Report-Freigabe angelegt |

Jede neue Implementierung soll diese Tabelle und die betroffenen Infodateien
mitpflegen. Ein Eintrag „vorhanden“ im Startgerüst bedeutet nicht, dass der
gesamte fachliche Zielumfang umgesetzt ist.

## Tenantgebundene Zoho-Registrierung (30.09.2026)

Support meldet eine Zustellung an die Basis-URL ohne Tenant-Query. Der
Zoho-Adapter soll deshalb Basis-URI und Tenant-ID zwingend separat annehmen
und die vollständige notify_url erst beim Aufbau des Provider-Payloads bilden.
Eine leere Tenant-ID muss vor jedem Provideraufruf abgewiesen werden.
Der laufende Serverstand und die tatsächliche Zoho-Registrierung sind damit
noch nicht verifiziert.
## Fachwissen des Vertriebsagenten bedarfsgerecht abrufen (28.11.2026)

Das ausführliche Fachmodell wird nicht mehr jedem Modellaufruf beigefügt.
Das lesende Werkzeug `sales_model_info` liefert thematisch begrenzte Anleitungen
für Aufgabenfilter, Aufgabenfälle, Verteilung, Zuweisung und Aufgabenabfragen.
Ein kurzer Grundprompt verlangt vor entsprechenden Arbeiten den passenden Abruf.
`sales_rule_options` bleibt die verbindliche Quelle für erlaubte Felder, Operatoren
und aktuelle Pipeline-/Stufen-IDs. Technische Übersetzung übernimmt der Agent;
fehlende fachliche Entscheidungen und bestätigungspflichtige Änderungen bleiben
beim Benutzer. Werkzeugwissen wird nicht als dauerhaftes Gesprächsgedächtnis behauptet.
## KI schlägt Aufgabenfälle vor (28.11.2026)

Bei Filteranlage soll der Agent aus fachlichem Zweck, Quelle und erlaubten
Fallfeldern einen konkreten Aufgabenfall empfehlen, statt die technische Auswahl
vom Benutzer zu verlangen. Datenstruktur belegt Möglichkeiten, nicht die gewünschte
Wiederholung: Empfehlung begründen und im bestätigungspflichtigen Vorschlag zeigen.
Bestehende Fallfelder bei Änderungen ohne entsprechenden Auftrag erhalten.
## Unbekannte KI-Werkzeuge korrigieren (28.11.2026)

Gemeldeter Fehler: Modell verwendet `tool_manager` und fordert danach den bereits
bekannten Auftrag erneut an. Unbekannte Werkzeugaufrufe erhalten serverseitig
gültige Werkzeugnamen und einen konkreten Korrekturhinweis, ohne Alias-Ausführung
oder zusätzliche Rechte. Grundprompt verlangt direkte Sales-Aufrufe und Fortsetzung
des ursprünglichen Auftrags. Kundenkontakt ist importierte E-Mail oder als Gespräch
gewerteter Anruf; Kalendermonate sind nicht stillschweigend in Tage umzudeuten.
## Nachrichtenkontext über echte Provider-Serialisierung prüfen (28.11.2026)

Erneute Fehlermeldung: Agent fragt nach dem Infoabruf allgemein nach einem neuen
Auftrag. Prüfung muss System-/Entwickleranweisung, ursprünglichen Benutzerauftrag,
Assistenten-Werkzeugaufrufe und zugehörige Werkzeugergebnisse in jeder tatsächlich
serialisierten Provider-Anfrage umfassen, einschließlich Streaming. Synthetische
Modellprüfungen vor der Serialisierung reichen dafür nicht aus. Fachwissen bleibt
auf Abruf; Auftrags- und Nachrichtenkontext darf dabei nicht entfallen.

## Ollama-Kontextfenster für Werkzeugdialoge (28.11.2026)

Echter Qwen-Test reproduziert den Auftragsverlust bei unverändert vollständigen
Provider-Nachrichten. Laufzeit meldet nur 4096 Kontexttokens. Für Sales wird der
Ollama-Dienst über einen versionierten systemd-Drop-in auf 32768 gesetzt;
OpenAI-Kompatibilitätsaufrufe können num_ctx nicht pro Anfrage setzen. Keine
Modellgewichte oder Benutzerpräferenzen ändern. Nach Neustart Kontextlänge und
denselben Auftrag erneut am echten Modell mit isolierter Testdatenbank prüfen.
Weitere echte Durchläufe zeigen fehlerhafte Gruppenstruktur bzw. frei erfundene
Entwürfe ohne Werkzeugaufruf. JSON-Bindungsfehler erhalten deshalb konkrete
Korrekturhinweise; das Info-Werkzeug liefert ein vollständiges Beispiel. Für lokale
Ollama-Auftragsbearbeitung werden Temperatur und Presence-Penalty auf 0 gesetzt,
statt den kreativen Modellstandard (1 bzw. 1,5) zu übernehmen. Freigaben bleiben
unverändert erforderlich; ein Textentwurf gilt nicht als bestätigbare Werkzeugaktion.
Eine begrenzte Abschlussprüfung korrigiert einmal eine reine Textaufforderung zum
Speichern/Aktivieren, wenn noch keine Bestätigungskarte existiert. Sie erhält den
vollständigen Nachrichtenkontext und ergänzt einen Systemhinweis zur Vorbereitung;
sie führt keine Änderung selbst aus. Ein Modellturn wird vor der Ausgabe gepuffert,
damit die nicht ausführbare Speicherfrage nicht vor der Korrektur angezeigt wird.
## Chatentwürfe bei erneuter Anmeldung erhalten (28.11.2026)

Unbestätigte Chatvorschläge werden serverseitig für denselben Mandanten und Benutzer
gesichert und nach Wiederanmeldung erneut geladen. Kein Approval-Token in dauerhaftem
Browser-Speicher. Ablauf und erneute Berechtigungsprüfung der bestehenden Bestätigung
bleiben erhalten; keine automatische Wiederholung von Schreibaktionen. Verwerfen und
erfolgreiches Bestätigen entfernen den gespeicherten Vorschlag. Vorschläge werden nicht
dadurch zu gespeicherten oder aktiven Aufgabenfiltern.

## 29.11.2026 – Sichtbarer Arbeitsstatus im Vertriebschat

Laufende Chat-Aufträge erhalten einen dauerhaft sichtbaren Ladeindikator direkt
unter dem Chatkopf, mit aktuellem Arbeitsschritt und verstrichener Zeit. Auch
minimiert bleibt die Aktivität sichtbar. Keine erfundene Prozentanzeige; längere
Wartezeiten erhalten einen Hinweis. Auf Benutzerwunsch kein Build und kein Deployment.

## 30.11.2026: Aufgabenrollen und vererbte Profile

Umsetzungsentscheidung: Mitarbeiter und Profile erhalten jeweils eine optionale fachliche Aufgabenrolle (keine Berechtigungsrolle). Alle Profile derselben Rolle wirken dynamisch; Tagesmengen mehrerer Profile addieren sich, Branchen bleiben je Profil erhalten. Persönliche Ziele ersetzen die gesamte Rollenvererbung, auch mit Nullmengen; Zurücksetzen aktiviert sie wieder. Bestehende Zeitraumziele behalten Vorrang. Bestehende Zuweisungen bleiben erhalten. Rollen werden tenantgebunden durch Admins gepflegt.

## 30.11.2026: Zentrale Aufgabenrollen

Benutzerkorrektur: Rollen werden als eigene mandantenbezogene Liste gepflegt und ausschließlich per ID an Mitarbeitern und Profilen referenziert. Namen sind keine Zuordnungsschlüssel mehr. Bestehende Namen werden bei Migration zusammengeführt; Umbenennen erhält Zuordnungen. Verwendete Rollen können nicht gelöscht werden.

## 01.12.2026: Profilwerte als Obergrenzen

Beauftragte Änderung betrifft ausschließlich automatische Verteilung vorhandener Filteraufgaben. DailyTarget begrenzt neue Zuweisungen pro Berliner Tag und gleichzeitig offene Aufgaben je Mitarbeiter/Filter. Offene Altaufgaben zählen mit; heutige Abschlüsse geben kein neues Tageskontingent frei. Mehrere wirksame Profile mit gleichem Filter teilen die niedrigste Grenze, Branchenzugang ist die Vereinigung ihrer Branchen. Plan-/Profilwechsel setzt Zähler nicht zurück. Persönliche und Zeitraumüberschreibungen behalten Vorrang. Keine neuen Auslöser, Eskalationen oder Änderung der CRM-Bestandskundenzuständigkeit.

## 01.12.2026: Zeitraumziele mit Rollen und Neuverteilung

Benutzerentscheidung: Zeitraumziele referenzieren zentrale Rollen. Bei Aktivierung bzw. Änderung werden offene verteilbare Filteraufgaben der betroffenen Mitarbeiter in den Pool zurückgegeben und nach dem Zeitraumziel neu verteilt. Keine Aufgabe löschen/abschließen. CRM-gebundene Bestandskundenaufgaben und CRM-Importaufgaben bleiben ausgenommen. Einmalige Anwendung je Mitglied/Planrevision; neue Rollenmitglieder werden nachgezogen. Bei Austritt/Ende Rückkehr zur normalen Verteilung. Überlappende Zeiträume nur für getrennte Rollen.
