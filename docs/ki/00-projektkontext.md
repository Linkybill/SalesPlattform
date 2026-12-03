# Projektkontext

## Übergabe 03.12.2026: Importdiagnosen und Online-Stand

Sales wurde lokal gebaut und auf AX42-1 als Generation 51 veröffentlicht;
Backend und Frontend jeweils bereit, Shared 0.1.104 im laufenden Backend geprüft.
Fehlender Zoho-Schema-Cache erscheint als verständlicher Jobfehler. Hookwarnungen
nennen Modul, Datensatz-ID, Operation und begrenzte fachliche Inhaltsfelder;
keine vollständigen CRM-Payloads oder Secrets ausgeben. Details und Nachweise:
[Integrationsarchitektur](06-integrationsarchitektur.md) und
[Betriebsstand](09-deployment-und-betriebsstand.md).

Einladungs-, Kontoverknüpfungs- und MFA-Diagnosen gehören zur Identity Platform:
deren docs/ki-kontext.md ist dafür maßgeblich. Eine erfolgreiche abschließende
Einladungsannahme ist noch nicht nachgewiesen. Benutzer beauftragt das Committen
aller aktuellen Änderungen beider Repositories einschließlich Kontextpflege.

## Übergabe 02.12.2026: Aufgabensteuerung und offener Herkunftsnachweis

Implementiert: zentrale Aufgabenrollen, Rollenreferenzen an Mitarbeitern und Profilen, Profilwerte als Obergrenzen, persönliche Überschreibungen sowie rollenbezogene Zeitraumziele mit vorrangiger Neuverteilung. Filter erhalten keine Rolle und bleiben alleinige Erzeuger der Aufgaben. Vorrang: Zeitraumziel vor persönlicher Vorgabe vor Rollenprofilen. Bei Aktivierung/Änderung und Ende/Austritt eines Zeitraumziels werden offene verteilbare Filterzuweisungen der betroffenen Mitglieder einmalig aufgehoben; die Aufgaben bleiben im Pool. Keine Eskalationen und keine neue Profilart.

Offen, nur besprochen: vollständige Zuweisungshistorie mit expliziter Quellenart, Quellen-ID/-Revision, damaliger Rolle und Start/Ende/Grund je Zuweisung. Der aktuelle Code speichert Filtercode und PlanId sowie Ereignisse beim Zeitraum-Entzug, aber keinen vollständigen unveränderlichen Herkunftsnachweis. Nicht als implementiert behandeln. Details: [offene Punkte](05-offene-punkte-und-entscheidungen.md), [Datenmodell](07-ziel-datenmodell.md), [Prüf- und Rolloutstand](09-deployment-und-betriebsstand.md).

## 01.12.2026: Zeitraumpriorität nach Rollen mit Rückgabe in den Pool

Zeitraumziele benötigen mindestens eine zentrale Aufgabenrolle. SalesTaskPlanRole referenziert Plan und Rolle über tenantgebundene Fremdschlüssel; Rollen mit Zeitraumverwendung sind löschgeschützt. Aktuelle Mitarbeiterrollen bestimmen die Empfänger dynamisch. Überlappende aktive Zeiträume sind für dieselbe Rolle verboten, für getrennte Rollen erlaubt. Alte Ziele ohne Rollen behalten ihren gespeicherten Empfängerkreis bis zur Bearbeitung; keine automatische globale Umdeutung.

Beim nächsten Verteilungsjob nach Beginn oder Änderung gehen alle offenen verteilbaren Filteraufgaben der betroffenen Mitglieder zurück in den Pool: Die Zuweisung wird entfernt, die Aufgabe bleibt mit Inhalt und Verlauf erhalten. Ein Ereignis protokolliert alte Zuweisung, Mitarbeiter, Plan und Anlass. Ausgenommen bleiben CRM-Importaufgaben, CRM-gebundene Kundenaufgaben und abgeschlossene Aufgaben. Auch bisher passende offene Filteraufgaben werden neu verteilt. Tagesabschlüsse bleiben bei der Grenzberechnung erhalten.

SalesTaskPriorityState speichert je Mitglied die angewandte Planrevision. Unveränderte Fünf-Minuten-Läufe entziehen Aufgaben nicht erneut. Änderungen des Zeitraumziels und neue Rollenmitglieder werden nachgezogen. Bei Austritt aus der Zielrolle, Deaktivierung oder nach dem inklusiven Enddatum wird ebenfalls einmal in den Pool zurückgegeben und nach den dann wirksamen Vorgaben verteilt. Mitarbeiter außerhalb der betroffenen Rollen bleiben unverändert. Bei knappen Aufgaben erhalten Zeitraumempfänger Vorrang vor normalen Profil-/Benutzerempfängern. Filter erzeugen Aufgaben weiterhin unabhängig; keine Eskalationen oder neuen Aufgabenauslöser.

Oberfläche: Rollenauswahl am Zeitraumziel, betroffene Rollen in der Historie und Hinweis auf Neuverteilung. KI-Tageszielwerkzeuge liefern Rollenoptionen, verlangen Rollen-IDs und nennen den Entzug im Vorschlag. Das Speichern ist lokal; Wirkung ab nächstem Verteilungslauf. Backendmutationen und Job teilen die bestehende Planungssperre.

## 01.12.2026: Obergrenzen statt additiver Tagesmengen (lokal)

Die automatische Verteilung nutzt den vorhandenen Wert DailyTarget je Mitarbeiter/Filter sowohl als Maximum neuer Zuweisungen am Berliner Kalendertag als auch als Maximum gleichzeitig offener Aufgaben. Verfügbar = Obergrenze minus Maximum aus heute zugewiesen und aktuell offen. Heutige abgeschlossene Aufgaben verbrauchen weiterhin das Tageskontingent; offene/scheduled/snoozed Aufgaben aus Vortagen verbrauchen offene Kapazität. Regelaufgaben folgen dem lokalen Status, nicht einem veralteten CRM-Abschlussflag. Ein niedrigeres Limit entfernt keine vorhandenen Aufgaben.

Mehrere wirksame Profile mit demselben Filter teilen die niedrigste Obergrenze statt Mengen zu addieren; mindestens ein zugehöriger Branchenfilter muss passen. Null in einem überlappenden Profil sperrt diesen Filter. Zähler beziehen sich auf Mitarbeiter und Filter, unabhängig vom ursprünglichen Profil/Plan. Rollen-/Profilwechsel und persönliche Überschreibungen setzen diese Zähler nicht zurück. Zeitraumziele und persönliche Überschreibungen behalten ihre bisherige Priorität und folgen derselben Grenzberechnung. Unterschiedliche Filter haben unabhängige Grenzen; keine neue globale Grenze oder neue Konfigurationsfelder.

Unter geeigneten Mitarbeitern wird je Filter die geringste relative Auslastung bevorzugt, danach die heutige Zuweisungszahl. Neue Zuweisungen aktualisieren beide Zähler sofort. Filtererzeugung, Priorität und CRM-geführte Bestandskundenzuweisung bleiben erhalten. Keine Eskalationen, zusätzlichen Auslöser oder automatische Änderung von CRM-Besitzern. Manuelle administrative Zuweisungen bleiben ausdrücklich manuell; ihr Bestand zählt beim nächsten automatischen Lauf mit, sofern dem Filter zuordenbar.

## 30.11.2026: Zentrale Aufgabenrollen ersetzen Freitext (lokal)

Benutzerkorrektur umgesetzt: eigene Rollenliste unter Verteilregeln → Aufgabenrollen. Mitarbeiter und Profile referenzieren mandantenbezogene Rollen per RoleId; Umbenennen erhält Zuordnungen. Anlegen, Umbenennen und Löschen unbenutzter Rollen sind administrativ möglich. Persönliche und Zeitraumziele behalten Vorrang. Dieser Eintrag ersetzt die frühere Zuordnung über Rollennamen. Noch nicht ausgerollt.

## 30.11.2026: Aufgabensteuerung über Rollen (lokal)

Mitarbeiter und Verteilprofile erhalten eine optionale Aufgabenrolle. Alle passenden Profile gelten dynamisch, unabhängig von Groß-/Kleinschreibung; ihre Tagesmengen addieren sich je Mitarbeiter, Branchen bleiben je Profil erhalten. Rangfolge: aktives Zeitraumziel > persönliche Ziele (einschließlich Nullmengen) > Rollenprofile. Persönliche Ziele können auf Rollenvererbung zurückgesetzt werden. Bestehende Zuweisungen bleiben bestehen. Details und Prüfgrenzen: 04-rollen-ansichten-und-berechtigungen.md und 09-deployment-und-betriebsstand.md.

## Kontextabgleich 30.11.2026

Aufgabenstatus und Zuständigkeiten (`customer-task-ownership`) sowie Erzeugung/Verteilung (`sales-task-distribution`) laufen fest alle fünf Minuten. Der erste Job verarbeitet bereits importierte CRM-Daten, einschließlich Erledigt-Status nicht regelbasierter CRM-Aufgaben, und stößt Regelmaterialisierung/Bestandskundenerzeugung an. Spätestens stündlich erfolgt sein Sicherheitsabgleich.

Hooks liefern gezielte Änderungen; Crawl bleibt Sicherheitsnetz, Vollimport vollständiger Bestandsabgleich. Gewünschter Mandanten-Cron für den Crawl: `0 */4 * * *`; Code-Default bleibt 15 Minuten. Speicherung im Mandanten wurde hier nicht vorgenommen oder verifiziert. Der lokale Gesamtstand und Prüfgrenzen stehen im [Betriebsstand](09-deployment-und-betriebsstand.md). Neuere Einträge ersetzen widersprechende historische Aussagen.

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


## 29.11.2026: Abfrageweite Aufgabenfall-Felder

Schema 2 unterstützt `alias.feld` in deduplicationFields für beliebig tief positiv verknüpfte Quellen. Die Oberfläche bietet diese Felder mit Quellenbezeichnung an. Eine negative Beziehung oder deren Nachkommen liefern keine auswählbaren Fallwerte. Höchstens acht Felder bleiben zulässig.

Ein Fall bleibt eine Aufgabe je Hauptdatensatz: Aus vollständigen passenden UND/ODER-Gruppen werden die Zeugen je ausgewähltem Feld als sortierte, deduplizierte Menge mit Datensatz-ID, Beziehungspfad und Wert gebildet. Trefferreihenfolge, doppelte ODER-Gruppen, ungewählte Felder und unpassende Datensätze ändern den Schlüssel nicht. Bestehende unqualifizierte Schlüssel bleiben kompatibel. Vorschau und Erzeugung verwenden denselben Graphen; eine Änderung der Fallwerte kann die bisherige offene Aufgabe ersetzen. Nicht mehr erfüllte Bedingungen schließen unabhängig vom Schlüssel.

Die Standardregel MIG-R-14 verwendet künftig `reactivationAnchorAt` (späterer Wert aus bisherigem Abschlussanker und letztem Kundenkontakt) für Wartefrist, Fälligkeit und Schlüssel. Ein neuer Kontakt beendet den Treffer; erst nach erneuter Wartefrist entsteht ein neuer Fall. Unveränderte systemgelieferte R-14-Definitionen werden bei der nächsten Initialisierung versioniert aktualisiert. Individuell bearbeitete Regeln bleiben erhalten. Die Schlüsseländerung kann einmalig einen bisherigen passenden Altfall schließen und ersetzen.

Lokal geprüft: Backend-Build, 561 synthetische Backend-Prüfungen einschließlich verschachtelter Trefferkorrelation, Lifecycle und Reaktivierung; TypeScript und nativer Chrome-Test für Auswahl/Speichern/Negativbeziehungen und 390px-Layout. Kein Deployment und keine produktive Regeländerung ausgeführt. Backend und Frontend gemeinsam ausrollen; keine neue Datenbankmigration.


## 29.11.2026: Aktuelle Benutzer vor Aufgabenexport

„Aufgaben ins CRM synchronisieren“ lädt vor jedem Export alle CRM-Benutzer über den vorhandenen paginierten Users-Abruf. ID, Name, E-Mail und Aktivstatus werden mandantenbezogen aktualisiert; vorhandene interne Owner-IDs und Mitarbeiterzuordnungen bleiben erhalten. Fehlende Benutzer werden inaktiv. Erst nach erfolgreichem Benutzerabgleich beginnt der Export mit demselben Provider. Nicht vorhandene/inaktive Owner-IDs oder fehlende Links werden mit einer Zuordnungswarnung zurückgestellt, statt ungültige Owner.id-Werte zu senden. Absichtlich unzugewiesene Aufgaben bleiben zulässig. Kein Namensabgleich oder stiller Wechsel des Verantwortlichen. Benutzerzahlen stehen im Jobprotokoll.

Backend-Build und 540 synthetische ZohoWebhook-Prüfungen bestanden. Kein Live-CRM-Aufruf, kein Deployment; keine neue Migration erforderlich.


## 29.11.2026: Aufgabenabgleich alle fünf Minuten

Der feste Zeitplan von `sales-task-distribution` („Aufgaben erzeugen und verteilen“) ist auf `*/5 * * * *` geändert. Regelauswertung, Erstellen, regelbedingtes Schließen und Verteilen laufen damit alle fünf Minuten. Änderung lokal; Backend-Rollout erforderlich.


## 29.11.2026: Admin-Reset für Regelaufgaben

- Neuer manueller Job `sales-rule-task-reset` („Regelbasierte Aufgaben zurücksetzen“) auf der bestehenden, admin-geschützten Jobs-Seite; kein automatischer Zeitplan.
- Löscht nur Aufgaben des aktuellen Mandanten mit `Origin=rule`, inklusive geschlossener Aufgaben, Zuweisungen, Vermerken, Beziehungen und zugehörigen Benachrichtigungen/Auswertungen. Regeln und nicht regelbasierte Aufgaben bleiben erhalten.
- CRM-Aufgaben werden zuerst über ihre vorhandenen Links gelöscht; Fehler erhalten die Sales-Aufgabe. Pro Aufgabe eigener Commit, Fehlerdetails und Fortschritt im Joblauf. Keine CRM-Suche anhand von Titeln.
- Migration `20261129170000_RuleTaskReset` ergänzt `IntegrationEntityLink.TaskResetDeletedAt`. Links und importierte Aktivitäten bleiben als gelöschte Integrationshistorie erhalten; verspätete Hooks können diese Aufgaben nicht wiederbeleben.
- Reset, Erzeugung, Importe, Aufgabenexport und Hook-Verarbeitung teilen die Jobgruppe `crm-synchronization`. Zusätzlich schützt die bestehende Planungssperre lokale Änderungen pro Aufgabe. Hook-Erneuerung bleibt separat.
- `ZohoCRM.modules.tasks.DELETE` wird auch bei alten Scope-Overrides angefordert; bestehende Verbindungen benötigen erneute OAuth-Autorisierung. DELETE deaktiviert Zoho-Workflows (`wf_trigger=false`).
- Filter bleiben aktiv. Ein späterer Erzeugungslauf kann passende Aufgaben neu anlegen.
- Lokal geprüft: Backend-Build, 530 synthetische ZohoWebhook-Prüfungen einschließlich Reset/Isolation/Fehler/Retry/Tombstones und Migrationssnapshot, 49 Payload-Prüfungen. Keine Live-Löschungen, keine Migration ausgeführt, kein Deployment.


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
Validierung: Backend/Testprojekt gebaut; 501 synthetische Hook-/Importpruefungen
(darunter 21 Lebenszykluspruefungen) sowie 47 CRM-Payloadpruefungen bestanden.
PostgreSQL-TaskRules-Suite mangels lokaler Testdatenbank nicht ausgefuehrt.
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

## Kaltakquise ohne vorzeitige Personenzuweisung (29.11.2026, lokal)

Beide Filter-Engines erzeugen Nichtbestandskundenaufgaben im Verteilungspool ohne CRM-Besitzer. Die Personenzuweisung erfolgt spaeter durch den bestehenden Verteilungsjob. Graph-Neuauswertung setzt keinen CRM-Besitzer nach. Regressionen fuer beide Erzeugungspfade, Neuauswertung und erhaltene Bestandskundenlogik ergaenzt. Build des Testprojekts erfolgreich (0 Warnungen/Fehler). Tests nicht ausgefuehrt: lokale Docker-/PostgreSQL-Testumgebung nicht verfuegbar. Kein Deployment.

## Aufgabenerstellung: Vorschau direkt am Filtereintrag (29.11.2026, lokal)

Der separate Block „Welche Aufgaben erzeugen die Filter?“ auf der Verteilregelseite
ist entfernt. Filtereinträge im Editor und in der Übersicht haben ein Menü mit
„Aufgabenerstellung Preview anzeigen“. Ein Dialog lädt die vorhandene Vorschau-API
und zeigt Treffer, verfügbare Aufgabenfälle, Sperrgründe und vorhandene CRM-Links.
Die Vorschau erzeugt keine Aufgaben. Lade- und Fehlerzustand sind sichtbar;
Schließen oder Mandantenwechsel bricht die Anfrage ab. Syntax und Diff geprüft;
kein Build, kein Testlauf und kein Deployment.

## Speichern der Verteilregel: versteckte Altfelder (29.11.2026, lokal)

Read-DTO liefert weiterhin SharePercent/MinutesPerTask/Priority. Der Editor hatte
diese durch Objekt-Spread unbemerkt übernommen und zurückgesendet; historische
Nullwerte wie Priority=0 lösten die Backendvalidierung für optionale Planungswerte
aus, obwohl der Benutzer nur gültige Tagesmengen bearbeitete. Entwurf und
Speicher-Payload projizieren jetzt ausdrücklich nur taskType/dailyTarget sowie
Name, Branchen und Revision. Alte Planungswerte werden nicht mitgesendet und
bleiben serverseitig unverändert. Backendvalidierung bleibt für explizite Angaben
erhalten. Browserfixture liefert problematische Altfelder und lehnt deren
Rückübertragung ab; bestehender Bearbeiten-/Speichern-Test deckt diesen Fall ab.
Syntax/Diff geprüft, Test nicht ausgeführt; kein Build, kein Deployment.

## Verteilregeln: Nachladen bei Sitzungswechseln unterbunden (29.11.2026, lokal)

Ladeeffekte hingen an der Identität des user-Objekts und authorizedFetch-Callbacks.
Sitzungs-/Tokenaktualisierungen konnten dadurch erneut alle Daten laden; loading
entfernte zudem den Mitarbeiter-/Zeitraumeditor aus dem Komponentenbaum. Jetzt
stabiler Fetch-Wrapper mit jeweils aktueller Authentifizierungsfunktion sowie
skalare Benutzer-/Mandantenidentität als Auslöser. Keine gespeicherten Tokens im
Wrapper. Echte Benutzer-/Mandantenwechsel brechen alte Reads ab und löschen den
vorigen Entwurf; reine Token-Erneuerung tut dies nicht. Nach einmaligem Laden bleibt
der Planeditor auch beim expliziten Nachladen und bei dessen Fehlern eingebunden.
Regression simuliert wiederholt neue Benutzerobjekte/Fetch-Callbacks und prüft
ausbleibende zusätzliche Requests und erhaltenen Entwurf. Nicht ausgeführt.
Syntax/Diff geprüft; kein Build und kein Deployment.

## Verteilregeln: fehlende Filterreferenzen (29.11.2026, lokal)

Neue Übersicht „Filterverweise prüfen“ nennt betroffene Verteilregeln sowie aktive
Mitarbeiter-/Zeitraumzuweisungen mit Filtercode und Fehlergrund. Fehlend/entfernt
ist von vorhanden, aber nicht verteilbar getrennt; inaktiv allein ist kein Fehler.
Editoren blenden unbekannte Referenzen nicht mehr still aus. Fehlende Verweise
können explizit gesammelt bereinigt werden; ungeeignete vorhandene bleiben zur
manuellen Korrektur erhalten. Leere Profile/Pläne sind zulässig.

Filtereditor bietet „Filter entfernen und Verweise bereinigen“. Admin-Endpunkt
prüft Version und entfernt unter gemeinsamer Planungssperre alle zugehörigen
Profil-/Planverweise (auch in gespeicherten historischen Zeitraumplänen), erhöht
deren Revision und markiert den Filter als deleted-task-filter. Filter-ID und Code
bleiben als Herkunftsnachweis für bestehende Aufgaben erhalten. Standardseeding
und Auswahlkatalog dürfen entfernte Standardfilter nicht wiederherstellen.
Profil-Speicherung verwendet dieselbe Planungssperre; alte Editorstände werden
über Revision abgewiesen. Alle Abfragen bleiben mandantengebunden.

Regressionen für fehlende/inaktive Referenzen, Mengen-/Branchenerhalt,
idempotente Bereinigung und leere Profile/Pläne ergänzt, nicht ausgeführt.
Syntax/Diff geprüft. Keine Live-Bereinigung, kein Build, kein Deployment.

## Filter aus Verteilregel entfernen (29.11.2026, lokal)

Editor ersetzt die horizontal überbreite Tabelle durch responsive Filterzeilen.
Tagesmenge und „Aus Verteilregel entfernen“ bleiben sichtbar; Beschreibung ist
aufklappbar. Entfernen ändert den Entwurf und wird erst beim Speichern wirksam.
Auch der letzte Filter kann entfernt und die leere Verteilregel gespeichert werden;
die Aufgabenfilter selbst werden nicht gelöscht. Backendvalidierung entsprechend
angepasst, Regression für persistierte Entfernung aller Einträge ergänzt.
Bestehende Mitarbeiter-/Zeitraumziele sind weiterhin separate gespeicherte Pläne.
Syntax/Diff geprüft; kein Build, keine Testausführung und kein Deployment.

## Bezeichnung Nichtbestandskunden (29.11.2026)

Verbindlicher Anzeigename ist „Nichtbestandskunden“, nicht „Alle anderen“.
15 gespeicherte Migrationsnamen im aktuellen Mandanten direkt umbenannt und
nachgeprüft: keine alte Bezeichnung mehr in den Filternamen. Oberfläche und
Seeding lokal entsprechend angepasst. Kein Deployment.

## Migrierte Filter eindeutig benannt (29.11.2026)

Auf Benutzerauftrag 35 automatisch migrierte Filter im Mandanten
5ec8374a-29f5-40c9-973b-6dc02aa4bba6 direkt umbenannt: Tätigkeit · Bestandskunden/
Alle anderen · Datenquelle. Mitarbeiter-/Terminprüfungen nennen stattdessen ihre
konkrete Quelle. Beispiel: „Kontakt aufnehmen · Bestandskunden · Leads“.
Nur unveränderte Migrationsnamen mit passendem UpdatedBy wurden angepasst;
Version erhöht und Audit-Autor system:task-filter-names gesetzt. Filterbedingungen,
Codes, Aufgaben und Zuordnungen unverändert. Nachkontrolle: keine doppelten Namen
unter task-rule-v1. Kein Deployment. Lokales Seeding/Bestandskorrektur entsprechend
angepasst, damit neue Mandanten ebenfalls eindeutige Namen erhalten.

## Verbindliche Klarstellung: genau zwei Filterarten (29.11.2026)

Die spätere Benutzerklarstellung korrigiert die zwischenzeitliche Entfernung der
Listenunterteilung: Es gibt genau „Bestandskunden“ und „Alle anderen“. Keine dritte
Art „Ohne Kundenbezug“. Oberfläche zeigt diese zwei Ansichten, Zahlen ausdrücklich
als „N Filter“. Beim Anlegen wird die gewählte Art vorbelegt; Editor hat dieselben
zwei Optionen. Die fachliche Grenze bleibt gewonnener Deal am Kunden ja/nein.
Dies ersetzt widersprüchliche frühere UI-Entscheidungen weiter unten in der Datei.
Lokal geändert, Syntax/Diff geprüft, kein Build und kein Deployment.

## Keine zusätzliche Filterkategorisierung (29.11.2026, lokal)

Alle Aufgabenfilter stehen gemeinsam in der Liste; die drei Bereichsbuttons und
ihre Listenunterteilung entfallen. Im Editor gibt es ausschließlich die fachliche
Kundenbedingung „Bestandskunden“ oder „Nichtbestandskunden“ (gewonnener Deal ja/nein).
API und KI-Katalog bieten nur customer/acquisition. Frühere internal-Definitionen
werden beim Lesen kompatibel als acquisition behandelt; beim Speichern wird der
neue Wert persistiert. Quellengebundene Zuständigkeit für Mitarbeiterprüfungen
wird anhand der Quelle erkannt, nicht anhand einer dritten Filterkategorie.
Kein Deployment oder Build; Syntax/Diff geprüft.

## Treffer-Vorschau direkt in der Filterliste (29.11.2026, lokal)

Jede gespeicherte Definition hat eine Aktion „Treffer-Vorschau“, ohne Öffnen oder
Ändern des Editors. Nutzt den bestehenden tenant-/admin-geschützten Preview-Endpunkt.
Zeigt Anzahl passender Datensätze, verfügbare neue Aufgabenfälle und Differenz als
vorhanden/gesperrt. Bis zu 20 Beispiele mit passenden Gruppen, Erzeugungsstatus und
CRM-Datensatzlink. Inaktive Definitionen werden ausdrücklich als hypothetische
Vorschau markiert. Abbruch/Stale-Response-Schutz bei Mandantenwechsel und Auswahl.
Die Vorschau erzeugt keine Aufgaben. Überlappende Filter und spätere Änderungen
können die tatsächliche Erzeugungszahl verändern; diese Grenze bleibt sichtbar.
Syntax/Diff geprüft; kein Build, keine Testausführung, kein Deployment.

## CRM-Aufgaben blockierten Erzeugung und Verteilung (29.11.2026)

Live-Diagnose nach 01:30 MEZ: 222 offene regelbasierte Aufgaben (211 Cold-Call,
9 Reaktivierung, eine MIG-R-07, eine MIG-R-11), davon nur die interne Aufgabe
zugewiesen. Alle 221 unzugewiesenen Aufgaben hatten eine CRM-Zuweisung am selben
Ziel/Tag. 3.329 importierte CRM-Aufgaben, davon 3.114 offen. Der letzte Filterlauf
wertete 1.352 Treffer aus, erzeugte aber null zusätzliche Aufgaben.
Ursache: generische offene-Ziel-Sperre der Graph-Erzeugung sowie Zielreservierungen
und Tagesreservierungen der Verteilung berücksichtigten auch regelbezugslose
CRM-Aufgaben. Lokal korrigiert: Origin=crm beziehungsweise RuleScope=crm von diesen
pauschalen Sperren ausschließen. Eigene Filteraufgaben und Aufgabenfallschlüssel
bleiben gegen doppelte Erzeugung geschützt. Explizite Filterbedingungen bleiben
unverändert. Regression ergänzt, noch nicht ausgeführt; kein Build/Deployment.

## Meine Aufgaben: nutzbare CRM-Aufgabenkarten (29.11.2026, lokal)

Die breite Tabelle wurde durch responsive Karten mit sichtbaren CRM-Aktionen
ersetzt. Aufgabe und verknüpfter Datensatz haben separate Links, sofern das CRM
gültige HTTPS-URLs geliefert hat. Fehlende Links werden benannt, nicht erfunden.
Mine-DTO ergänzt Ziel-/Kundenname für Kunde, Lead, Deal und Vertrag, Kontakttelefon
und E-Mail bei Leads, CRM-Verantwortlichen, Fälligkeit, Beschreibung und Status.
Suche über Titel/Bezug/Kontakt/Verantwortlichen sowie 25 Karten je Seite.
Die fehlerhafte UTF-8-Kodierung im Beschreibungstext der CRM-Navigation korrigiert.
Syntax und Diff geprüft; kein Build, keine ausgeführten Tests, kein Deployment.

## Arbeitsliste: Filterherkunft und Navigation (29.11.2026, lokal)

„CRM-Aufgaben ohne Regelbezug“ ist ein gültiger Dashboard-Bereich und oberer
Navigationseintrag. Vorher fiel dessen URL-Auswahl auf „Alle“ zurück. Links stehen
aktive gespeicherte Aufgabenfilter und Filter mit sichtbaren Aufgaben, mit Anzahl.
`section=rule:<Code>` erhält die Auswahl beim Neuladen sowie Zurück/Vorwärts.
Alte feste Themen begrenzen die Filterliste nicht mehr. Aufgaben nennen ihren
erzeugenden Filter als anklickbaren Namen und dessen gespeicherte Erzeugungsversion.
CRM-Aufgaben ohne Herkunft werden ausdrücklich als solche bezeichnet.
Syntax/Diff geprüft; kein Build, keine Testausführung und kein Deployment.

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

## 29.11.2026 – Lange Chat-Aufträge (lokal, nicht deployed)

Auf Benutzerauftrag kein pauschales Gesamtzeitlimit für Chat-Aufträge: Hub/API
verwenden nur noch den Abbruchtoken, der Modellclient kein SDK-Netzwerkzeitlimit.
SignalR bleibt ausschließlich LongPolling: neue HTTP-Polls werden authentifiziert,
mit erneuerten Tokens; kein Verbindungsabbruch am Ablauf des ursprünglichen Tokens.
Die zuvor verlangten 240 Sekunden Mindestlaufzeit sind deshalb in Sales entfernt.
Gateway-Manifest: 3600 Sekunden Inaktivität zwischen Modell-Antwortdaten statt 125;
kein Gesamtzeitlimit. Gateway separat ausrollen, App-Publish genügt dafür nicht.
Verbindungsfehler, Logout, manuelles Abbrechen und die bestehende Werkzeugrunden-
Begrenzung bleiben möglich. Kein dauerhafter Hintergrundjob über Verbindungsverlust.

sales_rule_options liefert nun auch Filteranleitung und Aufgabenfall-Empfehlungen;
dadurch entfallen separate Info-Modellrunden. Nach Fehlern bleiben Benutzerauftrag
und Fehlermeldung sichtbar, bereits gespeicherte Karten werden nachgeladen.
Spinner, Arbeitsschritt und verstrichene Zeit stehen dauerhaft unter dem Chatkopf.
Kein Build, keine ausgeführten Regressionstests und kein Deployment auf Benutzerwunsch.
Die folgenden Rolloutnachweise beschreiben den vorherigen Stand.

## Sitzung und unbestätigte Chat-Entwürfe (28.11.2026)

React-Paket 0.1.74 erneuert die OIDC-Sitzung auch bei sichtbar geöffnetem Tab
periodisch. Sales fordert vor langen SignalR-Aufrufen 240 Sekunden Restlaufzeit.
Token-Laufzeiten und Sicherheitsprüfungen bleiben unverändert. Der genaue
terminale Fehler der gemeldeten Abmeldung ist noch nicht nachgewiesen.
Bestätigungskarten werden vor Ausgabe in sales_chat_drafts gespeichert, an
Mandant und Benutzer gebunden, und nach Neuanmeldung geladen. Die Freigabe gilt
weiterhin zehn Minuten; abgelaufene Karten zeigen Beschreibung und ursprünglichen
Auftrag für eine erneute Prüfung. Beim Laden werden eigene Karten älter als
24 Stunden entfernt; höchstens 30 Karten werden angezeigt. Keine automatische
Bestätigung oder Wiederholung von Schreibzugriffen. Vollständige Chatverläufe
und noch nicht vorbereitete Antworten werden damit nicht gespeichert.


## Echter Modelltest: Kontextfenster und Argumentkorrektur (28.11.2026)

Qwen reproduzierte den Auftragsverlust nach Infoabruf bei nur 4096 Kontexttokens.
Auf dem HTTP-Weg waren Systemanweisung, Benutzerauftrag und Werkzeughistorie
vollständig vorhanden. Versionierter Host-Drop-in `deploy/ollama/60-sales-context.conf`
setzt den Dienststandard jetzt auf 32768; `/api/ps` bestätigt den geladenen Wert.
Der echte Nachtest behielt damit den Auftrag und die 28-Tage-Bedingung bei.
Zusätzlich werden JSON-Bindungsfehler mit einem konkreten Gruppenstrukturhinweis
an das Modell zurückgegeben. Anleitung zeigt ein vollständiges verschachteltes
Filterbeispiel und erlaubt Vorschau/Vorbereitung ohne erneute Grundsatzfrage.
Ein Test mit echtem OpenAI-Adapter prüft die vollständige serialisierte Rollenfolge
über sieben SSE-Iterationen inklusive Fehlerkorrektur und Bestätigungskarte.
Der optionale Live-Modelltest verwendet nur synthetische CRM-Daten und speichert
keine produktive Regel. Kundenname wird automatisch an den Filtertitel angehängt.
Echter Qwen-Nachweis: eine Bestätigungskarte für „Bestandskunden kontaktieren“,
source/scope customer, lastContact olderThan 28 und deduplicationFields lastContact;
0 Treffer im synthetischen Datenbestand. Keine produktive Regel angelegt.
Ollama-Aufrufe verwenden Temperatur/Presence-Penalty 0. Eine einmalige Korrekturrunde
verhindert, dass eine reine Textaufforderung zum Speichern ohne Karte als fertiger
Entwurf ausgegeben wird. Wissensversion `2026-11-28.4`.

## KI-Werkzeugkorrektur (28.11.2026)

Unbekannte Funktionsaufrufe wie `tool_manager` werden nicht ausgeführt oder als
Alias umgedeutet. Der Agent erhält `unknown_sales_tool`, tatsächlich verfügbare
Funktionsnamen und die Anweisung, den ursprünglichen Auftrag ohne erneute
Grundsatzfrage fortzusetzen. SDK-Dispatch, Mandantenschutz und Bestätigungskarten
bleiben erhalten. Wissensversion `2026-11-28.3` präzisiert Kundenkontakt:
importierte E-Mails oder als Gespräch gewertete Anrufe. Der Filter unterstützt
Tage, keine Kalendermonate; 90 Tage für drei Monate nur als offengelegter Vorschlag.

## Agentenwissen auf Abruf (28.11.2026)

Wissensversion `2026-11-28.2`: Der Agent empfiehlt bei Filteranlage aktiv den
Aufgabenfall: Vertragsende für Verlängerungen, letzter Kontakt für Kontaktzyklen,
einmal je Lead für Erstansprache. Er erklärt erste/erneute Erstellung, nötige
CRM-Aktualisierung und Sperre bei offenem oder bereits erledigtem gleichen Fall.
Auswahl wird fachlich begründet zur Bestätigung vorgeschlagen, nicht eigenmächtig
aktiviert. Bestehende Fallfelder bleiben bei anderen Änderungen erhalten.

`sales_model_info(topic)` liefert versioniertes Fachwissen für `overview`,
`filters`, `task_cases`, `distribution`, `assignments` und `tasks`. Chat und
MCP-Prompts enthalten nur noch eine kurze Abruf-/Bestätigungsanweisung.
`sales_rule_options` ergänzt die erlaubten Felder, Operatoren, Werteformate,
Beispiele und aktuellen Pipeline-/Stufen-IDs. Kein freies SQL oder kompletter
DB-Schemazugriff. Das generische Wissen darf auch ein Sales-Benutzer lesen;
administrative Kataloge und Änderungen behalten ihre bestehenden Berechtigungen.
Das Werkzeugwissen gilt im aktuellen Modellkontext; keine dauerhafte Speicherung
über weitere Chat-Turns zugesichert. Integration mit synthetischem Modell prüft
Infoabruf → Katalog → Fehlerkorrektur → Bestätigungskarte; keine Aussage über
fehlerfreie Interpretation jedes frei formulierten Auftrags durch ein Live-Modell.

## Aufgabenfall je Filter (28.11.2026)

Der Filtereditor fragt „Was definiert einen neuen Aufgabenfall?“. Technisch
konfiguriert `deduplicationFields` zusätzliche Felder neben der festen Basis
Tenant + Filter-ID + Quelle + Datensatz-ID. Wählbar: letzter Kontakt, Status,
bei Deals Pipeline/Stufe, bei Verträgen Vertragsende. Kein Ableiten aus allen
Filterkriterien, kein freies SQL und kein zusätzlicher Zeitplan. Eine Stufe ist
ein Zustandswert, keine ID eines wiederholten Stufeneintritts.

DEFAULT-RENEWAL verwendet Vertragsende: gleicher Vertrag und gleiches Ende
bleiben nach Erledigung gesperrt; ein neues Ende erlaubt im Vorlaufzeitraum
einen neuen Fall. Ohne Zusatzfelder bleibt es bei einmal je Datensatz. Offene
Aufgaben verhindern weiterhin parallele Aufgaben am selben Ziel. Fehlende Werte
sind stabil, Feldreihenfolge und Umbenennung des Filters erzeugen keinen neuen Fall.
Definitionen werden über die bestehenden KI-Werkzeuge erstellt und bearbeitet.

Neue Aufgaben speichern Fallhash und ursprüngliche Feldwerte unveränderlich;
ein tenantbezogener Unique-Index sichert den Hash. Migration
`20261128204923_ConfigurableTaskGenerationKeys` übernimmt historische Werte aus
Erzeugungsereignissen. Ohne belegbaren Feldstand bleibt die alte Sperre bestehen.
Vorschau und Erzeugung vergleichen dieselben Werte, auch gegen erledigte Aufgaben.
Ändern der Fallfelder deaktiviert den Filter und erfordert neue Vorschau/Aktivierung.

Geprüft: 133 PostgreSQL-Prüfungen inklusive echter Altdatenmigration, neuer
Vertragslaufzeit, Kontaktzyklus, offener Aufgaben und Unique-Index; 1.152 historische
Bedingungsvergleiche; 47 Profilprüfungen; MCP/HTTP/SignalR/KI inklusive Speichern
der Fallfelder; lokaler Browserablauf mit Auswahl, Speichern und Vorschauinvalidierung;
Frontendbuild. Rolloutnachweis separat in `09-deployment-und-betriebsstand.md`.

## Aufgabenfilter und Verteilregeln getrennt (28.11.2026, neuer Stand)

Dieser Abschnitt ersetzt die vorherige Vermischung von Aufgabenerzeugung und
Zuordnung vorhandener Vorgänge. Aktive **Aufgabenfilter** erzeugen Aufgaben aus
Kunden, Leads, Deals oder Verträgen, auch wenn keine Verteilregel zugewiesen ist.
CRM-Quellen Kunde/Deal/Lead lassen sich je Bedingung über denselben Kunden
kombinieren. Vertragsende ist über `contractEnd / withinDays` filterbar.
**Verteilregeln** (vorher Zielprofile) enthalten ausgewählte Filter mit einer
Aufgabenanzahl je Tag. Die Oberfläche bietet einen Filterselektor mit Mengen;
gespeichert werden stabile Codes, angezeigt werden `displayName` und Beschreibung.
Zeitraumziele übersteuern persönliche Ziele; Bestandskunden werden weiterhin
direkt über das eindeutige CRM-Kundenbesitzermapping zugewiesen.

Der bestehende Shared-Job führt alle 15 Minuten zuerst die mengenunabhängige
Erzeugung und dann die Verteilung aus. Der Abgleich nach Filter-/Besitzeränderungen
führt ebenfalls die Erzeugung aus. Keine neuen Zeitpläne oder direkten CRM-Schreibwege.
Bekannte unveränderte Standarddefinitionen werden unter Tenant-Lock auf CRM-Filter
umgestellt: Kaltakquise ohne dokumentierten Kontakt, Reaktivierung ab 90 Tagen,
Vertragsverlängerung innerhalb der nächsten 90 Tage. Fristen sind editierbar.
IDs, Mengenverweise, individuelle Namen/Prioritäten und historische Aufgaben bleiben.
Die alte Wiedervorlagen-Definition und individuell geänderte Arbeitsvorgangsfilter
bleiben deaktiviert sichtbar und lassen sich ausdrücklich als CRM-Filter neu definieren.
Ihre Vorgangsbedingungen sind keine CRM-Erzeugungskriterien und werden nicht erfunden.
Neue Speicherung/Aktivierung von `work-item` als Filterquelle wird serverseitig abgewiesen.

KI: bestehende Filterwerkzeuge und Fachprompt korrigiert; zusätzlich
`sales_list_distribution_rules` und `sales_prepare_distribution_rule` für
wiederverwendbare Filter-/Mengen-Zuordnungen mit revisionsgebundener Bearbeitung
und separater Bestätigung. Keine automatische Mitarbeiterzuweisung bei Regelanlage.
Vorhandene API-Pfade und Speichermodelle bleiben kompatibel; keine Schemaänderung.
Lokale Nachweise: 116 PostgreSQL-Prüfungen, 1.152 historische Bedingungsvergleiche,
47 Profilprüfungen, MCP/HTTP/SignalR/KI inklusive Verteilregelbestätigung, zwei
Browserabläufe sowie 16 Navigations-/URL-/Themetests erfolgreich.
Rolloutnachweis wird in `09-deployment-und-betriebsstand.md` ergänzt.

## Rollout abgeschlossen (28.11.2026)

Der nachfolgend beschriebene Regel-/Mappingstand läuft als Sales-Generation 27;
beide endgültigen Komponenten sind bereit, Migrationen angewendet und Jobs
erfolgreich. Plattform separat auf Revision 130 aktualisiert. Lokale UI-Tests
bestanden; automatisierter Live-Browserstart wurde von der Freigabeprüfung
blockiert. Vollständige Belege und Abnahmegrenzen in
`09-deployment-und-betriebsstand.md`, Abschnitt „Generation 27 live“.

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


## Vorrangige Regel: ein CRM-Benutzer, ein Plattformbenutzer (28.11.2026)

Ein CRM-Benutzer darf pro Tenant nur einmal gemappt sein, unabhängig von seiner
Rolle. Ein Plattformbenutzer darf weiterhin mehrere verschiedene CRM-Benutzer
übernehmen. Diese Entscheidung ersetzt die zuvor erlaubte Zuordnung desselben
CRM-Benutzers zu Verantwortlichem plus weiteren Vertretern.
Save prüft unter dem tenantgebundenen Planungslock; konkurrierende Schreibaufrufe
können keine zweite Zuordnung anlegen. Bearbeiten ersetzt das Paar vollständig,
ohne eine weitere Vertretung zu behalten. Mehrfachauswahl scheitert als Ganzes
bei einem belegten CRM-Benutzer. Bereits belegte CRM-Benutzer sind in der Auswahl
gesperrt und zeigen den zugeordneten Plattformbenutzer; Vorschläge schließen sie aus.
Alte Mehrfachzuordnungen werden als Konflikt markiert, nicht automatisch gelöscht.
Sie lösen keine automatische Aufgaben-Zuweisung aus und gewähren keinen gemappten
Arbeitslistenzugriff. Ein E-Mail-Fallback darf explizite Zuordnungen nicht umgehen.

## Aktuelle Zuordnungsübersicht: drei Bereiche (28.11.2026, lokal)

Ersetzt den bisherigen Formularaufbau: links Plattformbenutzer ohne Mapping,
rechts aktive CRM-Benutzer ohne Mapping, direkt darunter bestehende Paare als
kompakte Tabelle mit Plattformbenutzer, CRM-Benutzer, Rolle, Bearbeiten/Löschen.
„Neue Zuordnung“ und „Zuordnen“ öffnen einen Dialog mit Plattformauswahl links
und CRM-Auswahl rechts (mehrere CRM-Benutzer bei Neuanlage möglich). Vorschläge
werden passend zum ausgewählten Plattformbenutzer direkt rechts angezeigt.
Bearbeiten erlaubt den Wechsel beider Benutzer sowie der Rolle; ein Paar wird
in einem Settings-Schreibvorgang ersetzt. Ungültige Änderungen erhalten das
Original. Die beiden Listen ohne Zuordnung aktualisieren sich nach jeder Änderung.
Desktop-Übersicht, mobile Ansicht und Abläufe im Browser geprüft; Backend-/
Frontendbuild und PostgreSQL-Integration bestanden. Noch nicht ausgerollt.

## Verständliche Zuordnungsaktionen (28.11.2026, lokal)

Gespeicherte Zuordnungen zeigen Plattformbenutzer, CRM-Benutzer, Rollenwirkung
und tatsächlichen Aufgabenempfänger. „Als verantwortlich bestätigen“ entfällt:
„Aufgaben diesem Benutzer zuweisen“ ändert die Verantwortung, „Nur als Vertretung
einsetzen“ wechselt zur Mitansicht. Bestehende Vertretungen benötigen keine
zusätzliche Bestätigung. „Weitere CRM-Benutzer zuordnen“ öffnet die Auswahl für
den Benutzer dieser Zeile; im Dropdown kann auch ein anderer gewählt werden.
Ältere Zuordnungen ohne Mitgliedschaft lassen sich separat mit derselben Rolle
neu speichern, ohne daraus ungewollt einen Verantwortlichen zu machen.

## Benutzerzuordnung als eigene Arbeitsseite (28.11.2026, lokal)

Hauptnavigation neben Teams: „CRM-Benutzerzuordnung“, Route `/owner-mappings`.
Vorschläge mit Treffergrund, direkte Zuordnung als Verantwortlicher/Vertretung,
Suche, Statusfilter und Übersichtszähler. Der ergänzende Zuordnungsbereich lädt
aktive Plattformbenutzer als echte Namens-/E-Mail-Auswahl; CRM-Benutzer werden
per Mehrfachauswahl verbunden. Keine E-Mail-/ID-Eingabe erforderlich.
Der generische Manifest-Listeneditor `crm.ownerMappings` wurde entfernt; die
bestehenden Daten bleiben im lokalen tenantgebundenen Settings-Store erhalten.
Neue Benutzerliste `/api/owner-mappings/users` verlangt Tenant-Adminrechte.
Backend-/Frontendbuild und Browserablauf bestanden. Noch nicht ausgerollt;
beim Rollout auch das App-Manifest neu registrieren.

## Bestandskunden-Zuweisungen nachführen (28.11.2026, lokal)

Gespeicherte offene Aufgaben mit Kundenbezug und mindestens einem gewonnenen
Deal (`won`, nicht gelöscht) folgen dem CRM-Kundenbesitzer. Die bestätigte
primäre CRM-Benutzerzuordnung liefert die gespeicherte Plattform-Mitgliedschaft.
Vertretungen sehen dieselbe Aufgabe mit Kennzeichnung; fehlende/mehrdeutige
Zuordnungen bleiben ohne Empfänger unter „Zuständigkeit klären“ auf der
CRM-Benutzerzuordnungsseite. Alt-Mappings müssen dort bestätigt werden.

Der Job `customer-task-ownership` verarbeitet dauerhafte Änderungsaufträge
minütlich und prüft auch ohne Ereignis spätestens stündlich. Neue Aufgaben werden
bereits im Verteilungslauf korrigiert. Erledigte Aufgaben bleiben unverändert,
Änderungen werden als Vorgangsereignis protokolliert. Keine Übernahme beliebiger
Altvorgänge ohne gespeicherte Zuweisung. Die eigenständige, hart nach Kundentyp
getrennte Regelgenerierung ist weiterhin offen; dieser Stand implementiert den
Zuständigkeitsabgleich. Migration und Backend-/Frontend-Rollout erforderlich.

## Mehrfachzuordnung für Vertretungen (28.11.2026, lokal)

Ein Plattformbenutzer kann mehrere CRM-Benutzer übernehmen. Speichern ergänzt
einzelne Paare und ist je Paar idempotent; Checkboxen erlauben eine gemeinsame
Auswahl. Entfernen betrifft nur das ausgewählte Paar. Der bisherige Löschaufruf
ohne Besitzer-ID wird bei mehreren Zuordnungen abgewiesen. Bestehendes Mapping-JSON
bleibt lesbar; die neue Zuständigkeitsfunktion benötigt die oben beschriebene Migration. Vorschläge schließen nur vorhandene
Paare aus, nicht den bereits anderweitig zugeordneten Plattformbenutzer.

Arbeitsliste und Vorgangsaktionen verwenden sämtliche aktiven, nicht gelöschten
CRM-Besitzer aus den expliziten Zuordnungen. Ohne explizite Zuordnung wird nur ein
eindeutiger aktiver E-Mail-Treffer verwendet. Kein automatischer CRM-Besitzerwechsel,
kein Vertretungszeitraum. Der oben beschriebene Abgleich führt gespeicherte
Bestandskunden-Zuweisungen nach. Vertretungen werden manuell ergänzt/entfernt.

## CRM-Benutzerzuordnung mit Vorschlägen (28.11.2026, lokal)

Die vorhandene Zuordnungsseite ist jetzt als Admin-Menüpunkt und Route
`/owner-mappings` eingebunden. `/api/owner-mappings/suggestions` vergleicht
aktive CRM-Besitzer mit aktiven Sales-Mitgliedern desselben Mandanten.
Vollständige Vor-/Nachnamen werden mit dem CRM-DisplayName abgeglichen
(Reihenfolge, Großschreibung, Akzente normalisiert); exakte E-Mail ist ein
weiteres Kriterium. Keine Teilnamen- oder unscharfen automatischen Zuordnungen.
Mehrere Kandidaten und ein Plattformbenutzer bei mehreren CRM-Besitzern werden
als mehrdeutig markiert. Bestehende Zuordnungen werden nicht erneut vorgeschlagen.
Auswählen befüllt nur das Formular; erst „Zuordnung speichern“ schreibt über
den bestehenden Mappingweg. Membership-ID und primäre Verantwortung werden
beim Speichern geprüft und hinterlegt. Noch kein Rollout.

## Datenquelle auch bei bestehenden Regeln editierbar (28.11.2026, lokal)

Die Sperre zwischen work-item und lead/deal wurde in Editor, Speicherung und
KI-Entwurfsvorschau aufgehoben. Ein Wechsel setzt im Editor Filter/Vorschau zurück;
Speichern deaktiviert die Regel und verlangt erneute Prüfung/Aktivierung.
Bereits zugewiesene Aufgaben behalten ihre Herkunft. Alte unzugewiesene eigene
Erzeugungsvorgänge werden bei Umstellung auf work-item nicht weiter verteilt
und im Bereinigungslauf geschlossen. Regelcode und Profilreferenzen bleiben stabil.
Browser-/PostgreSQL-Prüfungen bestanden; noch kein Rollout.

## Regel-Editor als Modal (28.11.2026, lokal)

„Regel anlegen“ und „Bearbeiten“ öffnen jetzt einen nativen modalen Dialog
statt des Inline-Editors unter der Liste. Fokus im Namen, eigener Scrollbereich,
Status/Fehler im Dialog, Schließen per Schaltfläche oder Escape; während laufender
Aktionen gesperrt. Browser prüft Modalstatus, Fokus/Rückkehr und mobile Größe.
Frontendbuild und Editorablauf bestanden. Noch nicht ausgerollt.

## Aufgabenregeln: sichtbare Anlegen-/Bearbeiten-Aktionen (28.11.2026, lokal)

Globale nowrap-Tabellenstile haben lange Regelbeschreibungen und dadurch den
gesamten Grid-Inhalt verbreitert. Regelseite begrenzt jetzt die Spaltenbreite
und bricht Texte um; mobil werden Tabellenzeilen gestapelt. „Öffnen“ wurde in
„Bearbeiten“ umbenannt. Browserprüfung mit langer Beschreibung bei 1440/390 px
und Frontendbuild bestanden. Noch kein Frontend-Rollout.

## Vertriebsassistent mit gemeinsamem Fachmodell (28.11.2026, lokal)

`SalesChatDomain` erklärt CRM-Kunde/Lead/Deal, Arbeitsvorgang, Quelle/Kategorie,
Regel, Profilkopie, persönliche Ziele, Zeitraumvorrang, Teams und Einzelzuweisung.
Dasselbe Fachmodell wird dem Chat und allen vier MCP-Prompts mitgegeben.
Der Katalog beschreibt Quellen, Kontaktbezug und nicht unterstützte Funktionen.
Keine direkte Kundenquelle, keine Wiedererzeugung erledigter Regel/Ziel-Paare,
keine versteckte Teamplanung. Der Agent soll diese Grenzen offen benennen.

Ausgabetokenlimit auf 4096 angehoben: strukturierte Regelaufrufe benötigen mehr
Platz als die bisherigen 300/600 Tokens. Sichtbare Antworten sollen knapp bleiben.
Bekannte Regelvalidierungsfehler kommen als sichere, konkrete Werkzeugantwort
zum Modell zurück, statt nur einen generischen Fehler zu liefern. Nicht bekannte
Infrastrukturfehler werden dadurch nicht offengelegt. Neue Regeln benötigen
keine ruleId. Fehlerkorrektur erzeugt weiterhin nur Bestätigungsvorschläge.

## KI-Regelanlage: Empfängerplanung getrennt (28.11.2026, lokal)

Zusätzlich unterscheiden die tatsächlichen KI-Werkzeugschemas source und category
über Feldbeschreibungen. Der Assistent soll Fachsprache selbst in Bedingungen
übersetzen, keine technischen Pflichtfelder abfragen und keine contact-Quelle
erfinden. Direkte Kunden-/Kontaktregeln sind derzeit nicht unterstützt; diese
Grenze muss bei Kunden ohne Dealbezug offen benannt werden. Integration prüft
die übergebenen Schema-Beschreibungen und die entsprechende Modellanleitung.

Die gemeinsame Chat-/MCP-Anleitung verbietet jetzt ausdrücklich, bei einer
Regelanlage Team/Person, Verteilungsmodus, Aufgabenmenge oder Zeitplan abzufragen.
Ein Regelauftrag autorisiert keine Zuweisungs-/Planungswerkzeuge. Der Katalog
weist Empfänger-, Mengen- und Zeitplanung als getrennt aus und liefert den
Prioritätsbereich 0–100 strukturiert. Die frühere pauschale Aussage „Regeln
gelten mandantenweit“ wurde durch die Unterscheidung Katalog/Anwendung ersetzt.
Werkzeugdaten sollen für den Auftrag verwendet werden, ohne ungefragte englische
JSON-Erklärungen. Integration prüft, dass die korrigierten Anweisungen am Modell
ankommen. Keine Aussage über zuverlässige Befolgung durch das reale Modell;
kein Deployment in dieser Korrektur.

## Aufgabenregeln aus wirksamen Zuweisungen (28.11.2026, lokal)

Regeln enthalten Auswahlbedingungen, keinen Zeitplan. Profile, persönliche Ziele
und Zeitraumziele verwenden jetzt Tagesmengen je Regel. Aktivierung allein löst
keine Erzeugung aus. Der Job berücksichtigt nur Regeln mit offener Tagesmenge
aus persönlichen Mitarbeiterzielen oder einem aktuell gültigen Zeitraumziel.
Ein Zeitraum ersetzt persönliche Ziele ausschließlich für seine gespeicherte
Zielgruppe; danach greifen die persönlichen Ziele wieder. Bereits heute
zugewiesene Aufgaben zählen je Regel weiter. Bestehende Profile funktionieren
über eine Zuordnung ihrer bisherigen Kategorien zu den vier Standardregelcodes.
Meine Aufgaben zeigt wirksame Regeln und Regeln mit eigenem Aufgabenbestand.
Profil-/Zeitraumeditor und KI-Tagesprofilwerkzeuge verwenden denselben Regelkatalog.
Noch nicht ausgerollt; diese Entscheidung ersetzt die frühere globale Anwendung
aller aktivierten Regeln und die Mengensteuerung nur nach vier Kategorien.

## Meine Aufgaben nach Regeltitel (28.11.2026, lokal)

Die linke Navigation der Startseite zeigt jetzt gespeicherte Regeltitel mit
persönlicher Aufgabenanzahl. Der Filter verwendet stabile Regelcodes, nicht
die Kategorie. So bleiben mehrere Regeln derselben Kategorie getrennt.
Die ausgewählte Regel zeigt ihre gespeicherte Beschreibung. Aktive Regeln
ohne Aufgaben bleiben mit null sichtbar; deaktivierte Regeln bleiben sichtbar,
solange eigene Aufgaben dazugehören. „Alle Aufgaben“ setzt die Auswahl zurück.
Zuweisungen speichern die angewendete Regel mit der neuen additiven Migration
`20261128115356_TrackAssignmentRule`. Noch nicht ausgerollt.

## Aufgabenregeln im Vertriebschat und MCP (28.11.2026, lokal)

Der vorhandene Agent kann jetzt Regeln suchen, Definitionen laden, erlaubte
Felder und echte Pipelines/Stufen nachschlagen und ungespeicherte Entwürfe
prüfen. Neue/überarbeitete Regeln werden als konkrete Bestätigungskarte
vorbereitet. Speichern legt einen inaktiven Entwurf an; Aktivieren und
Deaktivieren sind separate bestätigte Aktionen. Dieselben Werkzeuge sind
per MCP verfügbar, mit Prompt `sales_task_rules`. Keine neue KI-Anbindung
oder zusätzliche Credentials: vorhandenes Modell und Aktivierung pro Mandant.
Nur Mandantenadministratoren. Integration mit synthetischem Modell, echtem
MCP-/SignalR-Transport und isoliertem PostgreSQL geprüft; noch kein Rollout.

## Vier Standard-Zuordnungen aus der Datenbank (28.11.2026, lokal)

Kaltakquise, Lead-Reaktivierung, Verlängerung und Wiedervorlage sind jetzt
aktive Defaults in `SalesRuleDefinitions` mit Titel, Beschreibung und
ausführbarer UND/ODER-Definition. Quelle `work-item` ordnet vorhandene Vorgänge
zu; deren Identität bleibt erhalten. Die feste Kategorie-Switchlogik wurde
ersetzt. Die ursprünglichen Workflow-Regeln R-01–R-18 bleiben zuständig für
Erzeugung, Kalender, Eskalation und Freigaben und sind nicht als einfache
CRM-Filter dupliziert. Fehlende Defaults werden beim Öffnen des Regelkatalogs
oder beim Verteilungslauf ergänzt. Vorhandene Betreiberänderungen und
Deaktivierungen bleiben erhalten. Noch kein Rollout oder Live-DB-Eingriff.

## Eigene Aufgabenregeln (28.11.2026, lokal)

„Aufgabenregeln“ bietet Mandantenadministratoren einen Editor für Deals und
Leads: UND-Bedingungen in ODER-Gruppen, Pipeline-/Stufenauswahl aus importierten
Daten, Branche, Status, letzter Kontakt sowie Telefonnummer bei Leads.
Jede Regel definiert Aufgabentitel, Kategorie und Priorität. Erst Entwurf
speichern, dann Vorschau mit Anzahl, Beispielen und passenden Gruppen prüfen,
anschließend ausdrücklich aktivieren. Bearbeiten deaktiviert die Regel.

Der Verteilungsjob erzeugt alle 15 Minuten passende Vorgänge, bevor die
bestehenden Tagesziele angewendet werden. Pipeline-Regeln betreffen Deals;
Branche und letzter Kontakt stammen dabei vom Kunden. Keine automatische
Auswahl eines Ansprechpartners. Technische Grenzen und Prüfungen siehe
`06-integrationsarchitektur.md` und `09-deployment-und-betriebsstand.md`.
Keine Änderung an Shared-Paketen oder Datenbankschema. Noch nicht ausgerollt.

## Fachliche und technische Kategoriehilfe (28.11.2026, lokal)

Zielprofile erklären jetzt die vier Aufgabenkategorien, deren Auswahlbedingungen
und die Zusammensetzung der Tageszuweisungen. Technische Details sind aufklappbar.
Die ausgewählte Kategorie in „Meine Aufgaben“ zeigt dieselbe Beschreibung.
Regelbasis ist der bestehende Backendcode; noch kein Rollout.

## Meine Aufgaben: Kategoriennavigation (28.11.2026, lokal)

Die Aufgabenansicht hat links Filter für die vier Typen aus dem Zielprofilkatalog
mit der jeweiligen Aufgabenanzahl in Klammern. „Alle Aufgaben“ zeigt die gesamte
persönliche Liste. Zähler und Liste verwenden dieselben geladenen Aufgaben;
leere Kategorien bleiben sichtbar. Noch nicht ausgerollt.

## Übergabe und Deploymentbedarf (28.11.2026)

Die Plattform-Runtime-Übersicht zeigt Sales und Board Automation wegen einer
zu eng auf `identity-platform` begrenzten Pod-Abfrage als „0 / Ausstehend“.
Der Fix liegt in IdentityPlattform im `KubernetesRuntimeInventoryProvider`;
der Plattform-API-Rollout steht noch aus. Für diesen Anzeigefehler ist kein
Sales-Rollout nötig. Plattform separat aus `C:\git\IdentityPlattform` mit
`./deploy-all.ps1 -Target ax42-1 -Environment dev -PlatformOnly` aktualisieren.

Die vorhandenen Sales-Änderungen am Vertriebschat, MCP und der Aufgabenplanung
sind davon unabhängig und benötigen einen eigenen Sales-Rollout. Die
Namenssuche im Chat setzt den neuen Plattform-Endpunkt für Mandantenmitglieder
voraus: zuerst Plattform, danach Sales ausrollen. Commit und Push belegen
keinen Online-Stand; in dieser Übergabe wurde kein Deployment ausgeführt.
Generation 14 bleibt der zuletzt hier dokumentierte bestätigte Sales-Rollout.

## Vertriebschat (27.11.2026, lokal)

Der aktivierte Vertriebsassistent ist auf den Sales-Seiten über den Tab
„Vertriebschat“ unten rechts erreichbar. An seiner Stelle öffnet sich das
angedockte Chatfenster. Es bleibt beim Scrollen verankert und passt sich
kleinen Bildschirmen an. Minimieren und
interne Seitenwechsel erhalten den Gesprächszustand im laufenden Appbaum;
Mandanten-/Benutzerwechsel setzen ihn zurück. Die bisherige Assistentenroute
zeigt weiterhin die Vertriebsauswertung und öffnet das Chatfenster.
Frontend-Produktionsbuild bestanden; noch kein Rollout oder visueller Browsercheck.


## Vertriebsassistent mit MCP und Microsoft Agent Framework

Die Portal-AppSettings für Sales steuern Anbieter, Modell und Aktivierung
pro Mandant. Das Häkchen **KI-Feature aktivieren** blendet den Sales-Chat
ein. Der Chat und MCP bieten Skills für Aufgabenabfragen, Zuweisungen
und Tagesprofile. Änderungen erfordern eine konkrete Bestätigung
und die bestehenden Mandantenadministratorrechte.

Der lokal implementierte Einstieg **Vertriebsassistent** zeigt
Anrufprioritäten und dringende Vertragsverlängerungen aus der bestehenden
Arbeitsliste. Eigene offene Aufgaben stehen bei der Anrufreihenfolge zuerst.
Die optional aktivierbare KI erklärt Empfehlungen anhand derselben Quellen.
Modell und Anbieter werden in den Mandanteneinstellungen gepflegt.
Die API-Schlüssel stellt der Betreiber zentral für das Sales-Backend bereit.
Technischer Vertrag und MCP-Zugang stehen in
[Integrationsarchitektur](06-integrationsarchitektur.md).

## Aktueller Online-Stand (26.11.2026)

Sales Generation 14 läuft auf `ax42-1`. Shared NuGet `0.1.103`
betreibt die fachlichen Jobs in Sales. Die gemeinsame Jobs-Seite aus React
`0.1.73` nutzt die tenantgebundene Sales-API. „Meine Aufgaben“ zeigt
persistierte Zuständigkeiten und den importierten CRM-Status. Bearbeitet
werden die Aufgaben in Zoho CRM. Den bestätigten Rollout und die übernommenen
Zeitpläne dokumentiert der [Betriebsstand](09-deployment-und-betriebsstand.md).
Die folgenden datierten Zwischenstände beschreiben frühere Implementierungsphasen.

## Persönliche Aufgaben und Zeitraumziele (lokal)

Die neue Einstiegsseite „Meine Aufgaben“ zeigt gespeicherte eigene Zuweisungen.
Das bisherige „Arbeit“ bleibt im Menü. Lead-Branche wird aus Zoho übernommen.
Vorlagen, persönliche Ziele und Zeitraumziele verwenden Tagesmengen und
optionale Branchenfilter. Ein Zeitraumziel speichert eine Kopie für Start und
Enddatum und übersteuert persönliche Ziele für neue Verteilungen. Der feste
Sales-Job `sales-task-distribution` läuft viertelstündlich.

## Aufgabenzielprofile (26.11.2026, lokal)

Unter „Zielprofile“ können Tenant-Admins benannte Vorlagen mit einer direkt
editierbaren Stückzahl pro Tag und Aufgabentyp pflegen.
Feste Typen: Kaltakquise-Anruf, Lead-Reaktivierungsanruf, Verlängerungsgespräch,
Wiedervorlage bearbeiten. Sales-Benutzer haben Lesezugriff. Additive EF-Migration
AddTaskGoalProfiles wird über den bestehenden Backendstart angewandt.
Rolloutstand siehe `09-deployment-und-betriebsstand.md`. Mitarbeiterziele
übernehmen Vorlagenwerte als eigenständige Kopie. Der Sales-Job speichert
Aufgabenzuweisungen für „Meine Aufgaben“.

## Hook-Importreparatur (26.11.2026)

Zoho-V8-Vertrag erneut abgeglichen: Users-Endpunkt/Antwortformat und `users.all`
korrigiert, Ereignisstatus nach Fehlern im Stapel erhalten, abgelaufene bereits
entfernte Channels vor Ersatz per GET gegenprüfen. 453 synthetische Hookchecks
bestanden. Zentrale Crawl-Platzierung repariert und Hook-Zeitplan für Antonio
auf fünf Minuten gestellt. 219 verwaiste Broker-Nachrichten ohne Joblauf
gesichert in Quarantäne verschoben; keine fachlichen Daten gelöscht. Erster
vollständiger Live-Lauf importierte 93 Ereignisse, anschließend insgesamt 189.
Generation 7 ausgerollt: zusätzlich jsonb-fester Vergleich ausgehender Aufgaben,
live 1027 unveränderte Aufgaben ohne PUT übersprungen. Abschlussstand 385
verarbeitete Ereignisse und 16 gültige Channels. Restliche Warnungen und
Rückstau in 09-deployment-und-betriebsstand.md.

## Vertriebsteams (26.11.2026, lokal)

Neue Navigation „Teams“: Teamname und vorhandene Sales-Benutzer erfassen,
auflisten, suchen und bearbeiten. Lesen mit Sales-Zugriff, Pflege durch
Mandantenadministration. Mitglieder sind stabile Plattform-Membership-IDs;
CRM-Besitzer sind keine Voraussetzung. Additive Tabelle sales_team_user_members,
tenantgebundener Fremdschlüssel und Revisionsprüfung. Ziele/Aufgabenverteilung
sind noch nicht Bestandteil. Backend-/PostgreSQL- und Browsertests bestanden;
Mit Hook-Reparatur ab Generation 4 veröffentlicht. Details in 05-offene-punkte-und-entscheidungen.md.

Separat: gemeldetes HTTP 403 der zentralen Arbeitsliste erreicht das Backend;
Tenant-App-Zugriff und Keycloak-Rollen geprüft aktiv. Ursache noch nicht bestätigt,
Rückmeldung nach Neuanmeldung steht aus. Lokal zeigt ein Ladefehler keine
irreführende Anzahl „0 offene Vorgänge“ mehr.

## OnPrem-Test zurückgestellt (25.11.2026)

Antonios Sales ist auf Benutzerauftrag wieder zentral freigegeben. Die aktive
OnPrem-Leerinstallation wurde regulär stillgelegt; ihre VM und Daten bleiben
erhalten. Zentraler Bestand unverändert, migrationsbezogene Schreibsperre und
OnPrem-Platzierung aufgehoben. Zentraler Einstieg HTTP 200, Backend/Frontend
bereit; Browserlogin nicht geprüft. Details im aktuellen Deploymentkontext.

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


## Technischer Publisher: Sales gebaut, Annahme noch offen (06.11.2026)

Lokal und in GitHub Actions verwendet Sales denselben `publish-app.ps1`-Einstieg
und denselben appgebundenen technischen Publisher. Nach einmaliger Einrichtung
im Plattformrepository mit
`.\deploy\Configure-ApplicationPublishers.ps1 -AppKey sales-plattform -Apply`
verlangt ein normaler Publishaufruf keine Betreiberanmeldung oder Bestätigung.
Nur die Einrichtung benötigt den Plattformadministrator; `-Rotate` ersetzt
einen Zugang ausdrücklich. Lokal schützt Windows-DPAPI das Clientsecret,
Actions verwendet `APP_PUBLISHER_CLIENT_SECRET` im Environment
`application-release`. Der Registry-/Paketzugang bleibt davon getrennt.

`-Phase Apply` baut beide Images aus sauberem, veröffentlichtem `main` und
meldet den vollständigen Sollstand mit dem technischen Zugang. `BuildPublish`
und `Notify -ReceiptDirectory ...` erlauben getrennte Schritte; Wiederholungen
behalten Publikations-ID, Inhalt und Generation. Lokal und CI verwenden
`identity-platform.application-release.v3`, ohne GitHub-Laufnummern oder einen
separaten Operator-Publishweg. Plattform und Agenten übernehmen die Ausrollung;
bestehende Daten und historische Publikationsbelege bleiben erhalten.

Der Sales-Code `bc0f960b5454519bd98308ffae1903f185be8c46` ist committed und
auf `main` gepusht. `BuildPublish` ist abgeschlossen; beide Images und der
vollständige Kandidat sind unter
`IdentityPlattform/artifacts/app-publications/sales-plattform/20261106-unified/`
belegt. Die kompatible Plattform **80/deployed** aus `067b95e` ist unabhängig
live geprüft. Ein erfolgreicher Imagepush ist noch keine Sollstandsannahme.

Die einmalige Publisher-Einrichtung benötigt weiterhin die reale
Adminbestätigung: Der bisherige Device-Versuch ist ohne Freigabe abgelaufen;
keine Credentials wurden gespeichert. Noch kein neuer `Notify` und keine
Generation **2** sind bestätigt; **Generation 1 bleibt live**. Die technische
Publikation über den neuen Zugang sowie Kundeninstaller- und fachliche
Abnahme stehen weiterhin aus. Spätere reine Dokumentationscommits ändern den
gespeicherten Build-Quellstand nicht; `Notify` verwendet denselben Beleg.
Bedienung und verbindlicher aktueller Vertrag stehen im
[Deploymentkontext](09-deployment-und-betriebsstand.md) und zentralen
[Publishvertrag](../../../../IdentityPlattform/docs/app-pipeline.md).

Die folgenden datierten Abschnitte bleiben historische Entwicklungs- und
Betriebsnachweise. Frühere Betreiberanmeldungen je Veröffentlichung und
GitHub-OIDC-Publishzugänge sind keine aktuellen Bedienungsanweisungen.

## Historie: lokale zentrale App-Veröffentlichung ergänzt (05.11.2026)

`publish-app.ps1` ergänzt die Actions-Veröffentlichung für lokale Windows-Builds.
Standard ist eine lesende Vorschau. `-Phase Apply` baut und pusht aus einem
sauberen, veröffentlichten `main` beide Images nach GHCR, öffnet anschließend
die echte Plattformadmin-Anmeldung und meldet den vollständigen Sollstand.
Die Plattform und ihre Agenten übernehmen den Rollout. `BuildPublish` und
`Notify -ReceiptDirectory ...` erlauben getrennte Schritte und die Wiederholung
desselben öffentlichen Belegs ohne erneuten Build. GitHub-Publisherzugang und
Plattformadmin-Anmeldung bleiben getrennt; keine Eingabe eines Kunden-PAT.

Native Metadaten-/PowerShell-Vertragstests und die Sales-Vorschau sind geprüft.
Der neue lokale Publishweg wurde damit noch nicht live veröffentlicht oder
ausgerollt. Bedienung und Grenzen stehen im
[Deploymentkontext](09-deployment-und-betriebsstand.md) und im zentralen
[Publishvertrag](../../../../IdentityPlattform/docs/app-pipeline.md).

## Zentraler Publishweg vorbereitet; .97 live bestätigt (05.11.2026)

Die neue `release.yml` veröffentlicht geprüfte Backend-/Frontend-Images unter
`ghcr.io/hammer2fall/identityplattform-sales-plattform-…` und meldet Manifest,
Jobkatalog und Digests per GitHub OIDC an die Identity Platform. Die Plattform
und ihre Agenten übernehmen den Rollout. Direkte Clusterzugänge entfallen aus
diesem Workflow. Der neue Weg ist lokal geprüft, **noch nicht veröffentlicht
oder deployed**. CI-Registry-Schreibzugang ist durch den Benutzer eingerichtet;
der erste Imagepush und integrierte Live-Test stehen aus.
Plattformarchitektur und Einrichtung:
[App-Pipeline](../../../../IdentityPlattform/docs/app-pipeline.md).

Die abschließende integrierte Plattformprüfung ist grün: **2.000 .NET-Tests,
0 Fehler, 62 umgebungsgebundene Auslassungen**, separat **16/16** native
PostgreSQL-Fälle, Operatorportalbuild und **11** Release-/Reader-UItests.
EF meldet keine offenen Modelländerungen; Shared **0.1.98** ist lokal gepackt,
noch nicht veröffentlicht. Der CI-Publisher `Linkybill` ist in beiden
App-Environments eingerichtet; GitHubs zusätzliches `repo` ist dafür ausdrücklich
akzeptiert. Der getrennte Portalreader bleibt ausschließlich `read:packages`.
Dies ist der lokale Implementierungsnachweis, kein neuer Live-Rollout.

Der neue Notify-Einstieg ist der Plattformrouter
`https://176.9.57.203:3101/platform`. Nach Veröffentlichung muss
`IDENTITY_PLATFORM_DEPLOY_REF` auf das neue geprüfte Tooling aktualisiert werden.
Images liegen im Organisationsnamensraum `Hammer2Fall`; Publisher-PATs gehören
einem befugten persönlichen Konto. Der neue plattformeigene Portal-Reader ist
für Kundendownloads vorgesehen und ersetzt vorhandene Runtime-Pull-Secrets
nicht. Der echte Actions-Lauf bleibt durch das Kontingent blockiert.

Der vorherige `.97`-Stand `a2c757965ebab7e9ce424c45abf223c3cdec25c0` ist
dagegen erfolgreich live: [Release 42030387024](https://github.com/Linkybill/SalesPlattform/actions/runs/42030387024),
Helmrevision 9, beide Runtime-Pods bereit mit den veröffentlichten Digests.
Das Backend bestätigte genau eine zentrale Startabfrage mit `Current`, ohne
Neustart. Cluster-, Namespace- und Datenbankidentität blieben erhalten.
Dies ersetzt keine fachliche Browser-/CRM-Abnahme. Die folgenden älteren
Hinweise auf einen noch ausstehenden `.97`-Rollout sind durch diesen Nachweis überholt.

## Shared 0.1.97: einheitliche Startabfrage lokal geprüft (05.11.2026)

Der Backend-Defaultpin ist auf die gemeinsame Bibliothek **0.1.97**
gesetzt; React bleibt **0.1.69**. Die bestehende `AddIdentityPlatform`-Integration
fragt den zentral gespeicherten Sollstand einmal beim Start auch im bisherigen
Shared-/Dedicated-Runtimebetrieb ab. Der Runtime-Snapshot ist an Ziel und
Umgebung gebunden; er bestätigt weder einen Rollout noch einen Datenumzug.
Verwaltete Instanzen dürfen beim Neustart keinen alten Appstand zurückschreiben.
Benachrichtigung und stündliche Wiederholung erfolgen zentral an die Agenten;
Sales erhält keinen eigenen Versionsdienst oder Pollingzyklus.

Der echte lokale .97-Paketconsumer ist nativ geprüft: Backend und vier
Fachtestprogramme bauten mit **0 Warnungen / 0 Fehlern**. **34 Task-, 438 Webhook-,
625 Report-/Import- und 23 Verbrauchsprüfungen** bestanden (zusammen **1.120**).
Der Jobkatalogexport lieferte weiterhin **4 Jobs** vor dem Hoststart. Es gab keine
Live-CRM-Aufrufe. Der gemeinsame Start-/Benachrichtigungsvertrag wird getrennt in
den Plattformtests geprüft; die Consumerläufe bestätigen die Paketintegration.

Prüfer: `C:/git/IdentityPlattform/artifacts/startup-release97-final-consumers/Run-ConsumerChecks.ps1`.
Nachweis: gleicher Ordner, `run/validation.json`, `run/results.jsonl` und `run/logs/`.
Verwendet wurde der reguläre .97-Defaultpin mit isoliertem Feed/Cache, ohne
Versionsoverride, Projektverweis oder Remote-Paketquelle. Paket-SHA256:
`1623400824F7D6430CE4AF7803FECD9A4D079D94CB3F9C4D5016CDA06C90D661`.
Shared-DLL-SHA256:
`AA5D17A40FD83F9CE7A7C6A83E474F55A4E277C2648BF2D6C706E7A45FE99C24`.
Alle **7 DLL-Kopien** aus beiden Consumerprüfungen stimmten exakt; Original- und
Isolatquellen waren während der Prüfung unverändert. Die danach erfolgte
Aktualisierung dieses Nachweisabschnitts ist keine erneute Quellprüfung.

Shared .97 ist im [Paketlauf 42026694858](https://github.com/Hammer2Fall/IdentityPlattform/actions/runs/42026694858)
erfolgreich veröffentlicht und in der Registry bestätigt. **Der .97-App-Rollout
folgt nach der kompatiblen Plattform.** Der darunter belegte
.96-Liverollout bleibt der bisherige Betriebsstand. Fachlichkeit und React sind
unverändert; keine neue Browser-, echte Cluster- oder fachliche Live-Abnahme.
Kompatible Plattform vor den nächsten App-Images bereitstellen.

## Sales-Release erfolgreich ausgerollt (05.11.2026)

Shared **0.1.96** und React **0.1.69** sind tatsächlich in GitHub Packages
veröffentlicht ([Paketlauf](https://github.com/Hammer2Fall/IdentityPlattform/actions/runs/41946549757)).
Der Main-Stand `7bd1872d697bcc9df145200ef09ff9d2461df8be` hat die
[Main-CI](https://github.com/Linkybill/SalesPlattform/actions/runs/41947636407)
und den [Sales-Release](https://github.com/Linkybill/SalesPlattform/actions/runs/42012981687)
bestanden. Am 05.11.2026 wurden die exakt veröffentlichten Backend-/Frontend-
Images auf `ax42-1/dev` im isolierten Namespace `app-sales-plattform`
ausgerollt; beide Bootstrap-Deployments haben den Kubernetes-Rollout bestätigt.

Der anschließende lesende Livecheck bestätigte Helm-Revision **8** als
`deployed` und auch die beiden zentral verwalteten Runtime-Instanzen auf exakt
demselben Release. Alle vier aktuellen Pods (Bootstrap und Runtime) waren
`Running`/`Ready`, ohne Neustarts; die tatsächlichen `imageID`-Digests stimmten.
Login, UI und CRM-/Zoho-Verhalten benötigen weiterhin eine fachliche
Live-Abnahme. Details und Grenzen stehen in
`09-deployment-und-betriebsstand.md`. Die folgenden lokalen Zwischenstände
bleiben Historie; deren Aussagen zu unveröffentlichten Paketen und noch
ausstehendem Push/Deployment sind durch diesen Abschnitt überholt.

## Einmalige Abfrage des zentralen Appstands lokal geprüft (05.11.2026)

Der Backend-Pin verwendet Shared 0.1.96; React bleibt 0.1.69.
Die vorhandene `AddIdentityPlatform`-Startintegration übernimmt den neuen
gemeinsamen Startvertrag. Es wird kein appseitiges Versionspolling ergänzt;
Containersteuerung bleibt zentral. Export und Migrationsmodus beenden sich
weiterhin vor dem Hoststart. CRM-Fachlichkeit und Kundendaten sind unverändert.
Der echte lokale .96-Paketconsumer ist gebaut und mit den vorhandenen Fachtests
geprüft. Nachweise: `09-deployment-und-betriebsstand.md`. Der einmalige Startvertrag
selbst ist in den Plattformtests nachgewiesen. Shared .96 ist unveröffentlicht;
kompatible Plattform vor neuen App-Images ausrollen. Kein Push oder Deployment.

## Reguläre Installationsintegration (04.11.2026)

Die regulären Paketdateien verwenden jetzt Shared 0.1.95 und React 0.1.69.
Beide echten lokalen Pakete sind im Consumerlauf `lc-1104-f` geprüft; die
Veröffentlichung bleibt ausdrücklich zurückgestellt. Der npm-Lock enthält
Version und echte Paketintegrität ohne erfundene Registry-Adresse.
Prüfzahlen und lokaler Paketweg: `09-deployment-und-betriebsstand.md`.
Keine Pushes, Actions oder Deployments; die gemeinsame reale Abnahme folgt
später. Die folgenden Abschnitte dokumentieren frühere Zwischenstände.

## Aktueller lokaler Reviewstand: Webhook-Übergabe (04.11.2026)

Die kontrollierte Übergabe bestehender Zoho-Channels ist lokal geprüft. Der
Reviewcode benötigt Shared 0.1.91 aus einem isolierten lokalen Feed; reguläre
Registry-Pins bleiben bis zur tatsächlichen Veröffentlichung unverändert.
Ergebnisse, Prüfweg und Grenzen stehen in `09-deployment-und-betriebsstand.md`
und `05-offene-punkte-und-entscheidungen.md`. Die folgende Consumer-Abnahme
bezieht sich auf den vorherigen Stand mit Shared 0.1.88, nicht auf diesen
unveröffentlichten Reviewcode. Keine Live-Zoho-Schreibaufrufe oder Deployments.

## Installationsconsumer lokal geprüft (04.11.2026)

Shared 0.1.88 und React 0.1.66 regulär aus den veröffentlichten Registries
übernommen; npm-Lockdatei aktualisiert. Backend-Releasebuild ohne Warnungen,
Frontend-Produktionsbuild, 412 synthetische Zoho-Webhookprüfungen, 32 Node-
Vertragstests sowie OAuth-/HTTPS-/Pipelineverträge lokal bestanden. Die
GitHub-CI und die Live-Installation sind gesonderte Nachweise; kein Deployment.
Jobparameter, Fortschritt, Logs und Ergebnisse werden im Installationsmodus
direkt über das Sales-Backend in der lokalen Installationsdatenbank geführt.
Scheduling, Jobfreigabe und technische Laufzustände bleiben bei der Plattform.
Die vorhandene Shell übergibt `VITE_INSTALLATION_ID`; CRM-Fachlichkeit unverändert.
Auch der eigene Hook-Neuaufbau bereitet den Lauf lokal vor und sendet zentral nur
die Lauf-/Installationskennung. OAuth verwendet die öffentliche Kunden-App-Origin;
unbestätigte Jobzustände erlauben keine automatische Verwaist-Bereinigung.
Gesamtstand im Plattform-Repository: `docs/ki-app-installationen.md`.

## App-Installationsintegration begonnen (04.11.2026)

Direkte Integration von Shared-Zielversion 0.1.86: expliziter gemeinsamer
Migrations-Job vor Hoststart sowie `VITE_INSTALLATION_ID` für den Browsermodus
ohne zentralen Diagnoseexport. Keine CRM-/Fachmodelländerung. Vollständiger
Umstellungsplan und offene Nachweise im benachbarten Plattform-Repository:
`docs/ki-app-installationen.md` und `docs/app-installationen-umsetzung.md`.
Installer-/Deploymentintegration noch in Arbeit, keine Live-Abnahme behauptet.
Shared 0.1.86 und React 0.1.65 sind in GitHub Packages veröffentlicht und
regulär eingebunden. Backend-Build (0 Warnungen/Fehler), TypeScript und
Frontend-Produktionsbuild bestanden; bekannter Bundlegrößenhinweis bleibt.

## Diagnose-Hook nach Fehler erneut einreihen (28.10.2026, lokal)

Erneut gesendete fehlgeschlagene Diagnose-Events werden wieder auf queued
gesetzt, statt mit queued=false/status=failed am Dublettenpfad zu enden.
Gleiche Ereignis-ID; Versuche und Fehler werden zurückgesetzt. Die Verarbeitung
lädt den Datensatz weiterhin über seine echte Zoho-ID. Kein Live-Rollout.

## Watch-Reihenfolge korrigiert (28.10.2026, lokal)

Auf Benutzerauftrag zuerst alle erforderlichen alten Channels deaktivieren,
erst danach neue registrieren. Kein DELETE nach POST. Deaktivierungen werden
lokal gespeichert; Fehler sperren das betroffene Modul für die Neuregistrierung.
Die bisherige Reihenfolge „neu speichern, dann alt deaktivieren“ ist ersetzt.
Details in Datenmodell/Entscheidungen, Prüfstand im Betriebsstand.

## Übergabe für Git-Veröffentlichung (28.10.2026)

Benutzerauftrag: gesamten aktuellen Quellstand einschließlich Kontexten committen
und pushen; GitHub Actions wegen aufgebrauchten Guthabens überspringen.
Zoho-Notification-Registrierung nutzt direkt das offizielle SDK; der ersetzte
HTTP-Registrierungspfad ist entfernt. Andere CRM-Aufrufe bleiben separat.
Gemeinsame Pakete: Shared 0.1.83 und React 0.1.64, lokal nach GitHub Packages
veröffentlicht und aus der Registry eingebunden. Allgemeine HTTP-Diagnose zeigt
Start/Übergaben und Antwort/Ergebnis mit Uhrzeit und Endpunkttitel.
Sales gibt ausschließlich `tenant_id` als sichtbaren Queryparameter frei;
die Plattform enthält keine Zoho-Sonderregel. Backend-/Frontend-Builds,
Typprüfung und 412 Webhook-Checks bestanden. SDK-Kompatibilitätswarnung NU1701
bleibt bestehen. Für die vollständige Änderung Plattform und Apps ausrollen;
Paketveröffentlichung und Git-Push ersetzen kein Deployment. Details und
historische Nachweise in `09-deployment-und-betriebsstand.md`.

## Diagnose-Webhooks werden eingereiht (19.10.2026, lokal)

Neuer Benutzerauftrag ersetzt die reine Eingangsdiagnose vom 17.10.:
`zoho.webhookDiagnostic` überspringt Channel-/Tokenprüfung, schreibt verarbeitbare
Events aber in die normale tenantisolierte Queue. Der vorhandene Hook-Job
verarbeitet diese Events. Modul, Operation und Datensatz-IDs bleiben erforderlich;
HTTP 202 enthält Ereignis-ID, `queued: true` und `authenticated: false`.
Identische Wiederholungen erzeugen keine zweite Zeile. Test-/Rolloutstand siehe
Betriebsstand.

## Webhook-Diagnose ohne Zeitlimit (17.10.2026, lokal)

Benutzer verlangt einen Test ohne Channel-/Tokenprüfung und ohne Ablauf.
Tenant-AppSetting `zoho.webhookDiagnostic` (Standard false) aktiviert reine
Eingangsbestätigung/Protokollierung ohne Queue oder Import. Einschalten in den
Sales-AppSettings unter Zoho CRM; bestehende Tenant-/Routerprüfung bleibt.
Details in Datenmodell, Entscheidung und Betriebsstand.

## Rückkehr zum Query-Callback (17.10.2026)

Neuester Benutzerauftrag ersetzt den folgenden Pfad-Versuch: Sales registriert
wieder `/api/integrations/zoho/webhook?tenant_id=<Mandant>`. Basisadresse bleibt
unverändert; Registrierung, Übersicht, Soll-Abgleich und Postman-Export folgen
dem gemeinsamen Builder. Sales-Rollout und anschließende Hook-Erneuerung nötig;
der Router unterstützt Query bereits. Bestehende Pfad-Aufrufe bleiben kompatibel.
Prüf-/Rolloutstand im Betriebsstand. Eingang 01:17:04 vom Benutzer als Postman
bestätigt, weiterhin keine nachgewiesene echte Zoho-Zustellung.

## Tenant-Pfad für Zoho-Webhooks (17.10.2026)

Auf Benutzerauftrag erzeugt Sales Callback-Adressen mit Tenant im Pfad statt
im Query. Die konfigurierte Basisadresse bleibt ohne Tenant; der aktualisierte
Application Router übersetzt intern auf den bisherigen Backend-Vertrag.
Zuerst Router, danach Sales ausrollen und Hooks erneuern. Alte Query-Callbacks
bleiben am Empfänger unterstützt. Lokaler Arbeitsstand; Details in Datenmodell,
Entscheidungen und Betriebsstand. Ein Queryverlust durch Zoho ist nicht belegt.

## Postman-Testdaten für Webhooks (16.10.2026)

Auf Benutzerauftrag ergänzt Import → Hooks und Ereignisse eine explizite
Tenant-Admin-Aktion „Postman-Testdaten laden“. Die vorhandene Backend-Verbindung
liest und verifiziert die reale Modulregistrierung und liefert Callback-URL,
Channel und Webhook-Token. Mit einer Zoho-Datensatz-ID erzeugt die UI kopierbares
JSON und cURL für Postman. OAuth-Zugang bleibt im Backend; kein automatischer
Testversand. Details/Schutzgrenzen in Datenmodell und Entscheidungen,
Prüf-/Rolloutstand im Betriebsstand.

## Spezifikationsreports im lokalen Arbeitsstand (09.10.2026)

Die jüngste Benutzeranforderung ergänzt Kontaktreports, Prozess-/Teamberichte,
echte Lifetime-Jahresverläufe, Kunden-/Gebietsauswertungen und Periodenziele.
Übersicht, Formeln, Voraussetzungen und verbleibende Lücken:
[Report-Umsetzungsstand](11-report-umsetzungsstand.md).
Implementierung geprüft und Code-Revision 6a798cc über Release 37974521619 erfolgreich ausgerollt. Öffentliche HTML-/JS-/CSS-Antworten mit neuen Report-Komponenten bestätigt; Nachweis im Betriebsstand.


## Kuchendiagramme und Report-Einstieg korrigiert (09.10.2026)

Nach Benutzerkorrektur zeigen Umsatz nach Branche/Produkt, Erstgespräche,
Folgetermine und beide offenen Angebotsauswertungen echte SVG-Kuchendiagramme
mit Legende, Werten und Prozenten. Segmente und Legende öffnen die vorhandenen
Nachweise per Maus/Tastatur. Top-Produkte nach Anzahl bleiben als Rangliste.
Der Einstieg /reports öffnet den Jahresreport mit Diagrammen; ein ausdrücklich
gewähltes Cockpit bietet „Diagramme anzeigen“. Gespeicherte Sichtbarkeit und
Berechtigungen bleiben wirksam. Keine Änderung von Berechnungen/Importdaten.

TypeScript, neun Darstellungs-/Navigationsprüfungen und native Chrome-Abnahme
mit sechs Kuchen, Segmentklicks, Tastatur/Fokus, richtigem Einstieg und Mobilansicht
bestanden. Kuchendarstellung 0bc8373 über Release 37930929711 erfolgreich
ausgerollt; öffentliche HTML-/JS-/CSS-Antworten und Kuchendiagramm-Marker
bestätigt. Kurzzeitig fehlte nach dem Rollout die Frontend-Route; Folgeprüfung
HTTP 200 ohne zusätzlichen Infrastruktur-Eingriff. Details im Betriebsstand.

## Fehlende Screenshot-Reports ergänzt (09.10.2026)

Erstgespräche/Folgetermine nach Branche, Top-Produkte nach Anzahl, offene
Angebots-Deals und separate Angebotsbelege nach Branche sind in Analyse und
damit Monats-/Jahres-/Lifetime-Reports integriert. Meeting Report startet mit
der konfigurierbaren Fünf-Tage-Terminvorbereitung und bietet getrennte
Status-/Wochenlisten. Alle Diagramme öffnen die jeweiligen Detaildaten.
Terminbeziehungen zu Kunden/Deals/Leads werden tenantisoliert mitgeladen.

Zuordnung der Terminarten/Angebotsstufen über vier neue Tenant-AppSettings;
fehlende oder mehrdeutige Terminarten bleiben prüfbar. Kein Schemawechsel
oder CRM-Schreibweg. Definitionen/Prüfstand im Regelwerk und Betriebsstand.
Die zuvor beauftragte Kontaktkorrektur b341576 wurde über Release
37920346947 erfolgreich ausgerollt; die neuen Reports gehören zum Folgestand.

## Schlummernde Leads: Kontaktzählung korrigiert (09.10.2026)

Bei bestätigter Teamansicht konnten CRM-Tasks, einschließlich eigener
Wiedervorlagen, bisher als Kundenkontakt gelten und R-07 fälschlich auflösen.
Lokal korrigiert: Aufgaben zählen nicht als Kontakt; generische CRM-Aktivität
ersetzt kein explizites Kontaktdatum. Fehlender Kontakt ist sofort fällig.
Die historische Markerbereinigung erfolgt erst nach vollständigem fehlerfreiem
Import der Kontaktquellen. Details in Regelwerk, Datenmodell und Betriebsstand.
Keine bestätigte vollständige Übereinstimmung mit Zoho Analytics.

## Dashboard-Umstrukturierung (07.10.2026)

Auf Benutzerauftrag ausschließlich Navigation und Darstellung an Screenshot
und Anrufkontext angepasst. Gemeinsame horizontale Leiste mit neun Reitern,
weitere Reports als kompakte zweite Navigation und thematische Untergliederung
der Wiedervorlagen. Vorhandene Funktionen, Regelzuordnungen, Berechnungen,
Berechtigungen, Mandantenlayouts und API-Verträge bleiben erhalten; kein
Backend-/Paketumbau für diese Umstrukturierung. Bestehende Routen bleiben
nutzbar, die Bereichsauswahl steht im Querystring. Details und Abgrenzung:
[Fachanforderungen](01-fachliche-anforderungen.md) und
[Entscheidung](05-offene-punkte-und-entscheidungen.md).

Prüfstatus: native Windows-TypeScript-Prüfung und Vite-Produktionsbuild sowie
zwölf Navigations-/URL-/Theme-Prüfungen bestanden. Chrome-Abnahme mit synthetischen
Daten bestanden: neun Reiter, Tenantpfade, Zurück/Vorwärts, Neuladen, feste
Reportzeiträume, weitere Auswertungen, aufklappbare Regellisten, CRM-Links,
Zurückstellen, Pagination, Suche, Kennzahl-/Diagrammdetails, Escape/Fokus und
390px-Ansicht. Desktop-Vorschau visuell geprüft. Die bekannte Vite-Warnung zum
großen JavaScript-Chunk bleibt bestehen. Kein Deployment dieses Umbaus.

## Bibliotheken und Webhook-Fix 06.10.2026

Sales verwendet Shared **0.1.77** aus GitHub Packages. React **0.1.60** wurde
frisch installiert und ist laut Registry weiterhin die neueste Veröffentlichung.
Tenant-Callback-Fix mit den aktuellen Paketen nativ geprüft: Backend- und
Frontendbuild sowie Webhook-, Report-, Usage- und Integrationsregressionen
bestanden. Remote-Rollout benötigt die interaktive sudo-Eingabe des Operators;
noch keine neue Live-Registrierung oder erfolgreiche Zustellung nachgewiesen.
Details und Rolloutaufruf im [Betriebsstand](09-deployment-und-betriebsstand.md).

## Sicherungsstand 04.10.2026

Auf Benutzerauftrag werden alle offenen Sales-Änderungen lokal committed.
Der Quellstand umfasst die tenantbezogene Zoho-Webhook-Basisadresse mit
erzwungener Tenant-ID im Callback, erweiterte Hook-/Schema-Verarbeitung,
Pipeline-Zuordnung sowie Reportkorrekturen und die lokale Jahreszielpflege.
Die Jahresziele bleiben in der Sales-Datenbank; es erfolgt kein Rückschreiben
nach Zoho. Details stehen in [Datenmodell und Zoho](02-datenmodell-und-zoho.md),
[Regelwerk und KPIs](03-regelwerk-und-kpis.md) und
[Betriebsstand](09-deployment-und-betriebsstand.md).

Die datierten bisherigen Test- und Rolloutnachweise bleiben zeitlich gebunden.
Frühere Angaben „uncommittiert“ beziehen sich auf den damaligen Arbeitslauf;
der aktuelle Git-Stand ist maßgeblich. Dieser Sicherungsauftrag umfasst keinen
Push, kein Deployment und keine Zoho-Live-Neuregistrierung.

## Zuständigkeitsabgleich 03.10.2026

Für den Zeitraum 02.–03.10. wurden im lokalen Sales-Repository keine neuen
Commits gefunden. Vorhandene uncommittierte Zoho-/Report-/Jahreszieländerungen
bleiben ihren bereits dokumentierten Arbeitsständen zugeordnet; ihr Datum
und ein neuer Rollout lassen sich daraus nicht ableiten. Details und Grenzen
stehen im [Betriebsstand](09-deployment-und-betriebsstand.md).

Die zuletzt besprochenen GAEB-/Zeichen-/PDF-Arbeiten gehören ausschließlich in
den [Aufmass-Kontext](../../../../AufmassApp/AufmassApp/docs/ki-kontext.md).
Azure-Loginfehleralarme, Stream-Analytics-Query, Function-Ausgabe und zentrale
Migrationssteuerung gehören in den
[Identity-Platform-Kontext](../../../../IdentityPlattform/docs/ki-kontext.md).
Die im IDE geöffnete `ZohoOptions.cs` ändert diese fachliche Zuordnung nicht.

Dokumentationsabgleich: **19.09.2026**. Zuerst den
[konsolidierten Deployment- und Betriebsstand](09-deployment-und-betriebsstand.md)
lesen. Die folgenden datierten Abschnitte enthalten auch Zwischenstände:
Frühere Angaben zu Commit/Push, Paketen und Rollout gelten nur für den jeweils
datierten Arbeitslauf. Der aktuelle Stand wird lokal gesichert, nicht gepusht
oder erneut deployt. Gemeldete Benutzer-Deployments sind ohne verifizierte
Image-/Quellrevision kein Nachweis für jeden nachfolgenden Fix.

## Zweck

Die SalesPlattform wird ein eigenständiges Dashboard- und Steuerungstool für
Vertriebsteams. Sie liest Daten über CRM-Adapter, synchronisiert sie in eine eigene
tenant-isolierte Datenbank und berechnet dort Prioritäten, Regeln, Ziele und
Auswertungen. Die Anwendung soll einer Vertriebsmitarbeiterin oder einem
Vertriebsmitarbeiter beim Öffnen eine priorisierte Tagesarbeit zeigen und der
Leitung belastbare Steuerungsinformationen geben.

## Aktueller technischer Stand

Jahresziel-Maske (28.09.2026, lokal): In Steuerung können sales-manager und
sales-management EUR-Jahresumsatzziele je Mitarbeiter in der Sales-Datenbank
pflegen. Cockpit verwendet deren Summe. Keine Synchronisierung nach Zoho;
Mandantenbindung, Eingabevalidierung und Konfliktschutz serverseitig.
147 .NET-Prüfungen, TypeScript und Browser-Smoke-Test bestanden; noch kein
Rollout oder produktiver DB-Nachweis. Details in `03-regelwerk-und-kpis.md`.

Manueller Hook-Neuaufbau (20.09.2026, lokal): „Hooks aktualisieren“ startet nach
Bestätigung den bestehenden Plattformjob. Jeder manuelle Lauf ersetzt gültige
Modul-Hooks mit neuen Channels/Tokens; nur geplante Läufe behalten die
36-Stunden-Frist. „Übersicht aktualisieren“ ist separat lesend. Neue Zuordnung
vor alter Deaktivierung speichern, Fehler je Modul isolieren und sicher melden.
Details/Grenzen in `02-datenmodell-und-zoho.md`, Abnahme im Betriebsstand.

Zoho-Diagnoseerweiterung (20.09.2026, lokal): Der manuelle Prüfbutton zeigt nun
auch Feldbedingungen, einen sicheren serverseitigen Token-Hash-Abgleich sowie
lokalen Channel-Status/Ablauf. Unbekannte Filterdaten werden nicht als „keine
Filter“ gewertet. Keine Registrierungsänderungen oder Callback-Proben;
Bereitstellung erfordert Sales-Backend und -Frontend. Prüfstatus im Betriebsstand.

Paketaktualisierung (19.09.2026): Shared **0.1.74** und Common-React **0.1.60**
direkt aus lokalen Windows-Builds in GitHub Packages veröffentlicht und in
Sales integriert. Registry-Restore, beide Builds, Typprüfung und zwölf
Integrationsverträge bestanden. Kein Git-Push/Publish-Workflow oder Rollout.
Details im [Betriebsstand](09-deployment-und-betriebsstand.md).

Zoho-Liveprüfung (19.09.2026, lokal): Unter Import → Hooks und Ereignisse gibt
es „Registrierung bei Zoho prüfen“ für ein gewähltes Modul (Default Calls).
Tenant-Admins lesen damit die bei Zoho gespeicherte Registrierung des lokalen
Channels; Vergleich von URL, Ablauf und Ereignissen, ohne Hook-Änderungen.
`ZohoCRM.notifications.READ` ergänzt die OAuth-Defaults; bestehende Grants
benötigen gegebenenfalls erneutes „Zoho verbinden“. Keine Tokens in der
Antwort. Native Regressionen und Browserprüfung bestanden; noch kein Rollout.
Details und Grenzen in `02-datenmodell-und-zoho.md` und
`09-deployment-und-betriebsstand.md`.

Tagesverbrauch (19.09.2026): Unter API-Verbrauch gibt es ein Diagramm für
7/30/90 UTC-Kalendertage inklusive heute, getrennt nach Provider/Verbindung/
Einheit. Requests, Fehler und geschätzte Credits sind auswählbar; Tageswerte
sind anklickbar und als Tabelle verfügbar. Aggregation erfolgt tenantisoliert
in PostgreSQL, ohne CRM-Aufrufe. 23 Aggregations-/SQL-Vertragstests und Chrome-
Test bestanden; Live-Abnahme dieses Quellstands separat. Keine Paket-/Datenbankmigration.

Mandantenkorrektur Hook-URL (19.09.2026): **Zoho Webhook-URL** (`zoho.webhookUrl`)
ist ein Tenant-AppSetting. Je Kunde sind unterschiedliche Frontend-Hosts möglich.
Registrierung und Übersicht lesen denselben aktuellen Tenant-Wert; ohne
Mandantenwert werden keine Hooks registriert. Es gibt keinen Deployment-Fallback.
Eine geänderte URL erzwingt Neuregistrierung beim nächsten Hook-Job. Das neue
Setting wird beim Start des aktualisierten Backends registriert; dessen Rollout
ist im Rahmen dieses Dokumentationsabgleichs nicht verifiziert.

Hook-Übersicht vom 19.09.2026: CRM-Integration enthält für Tenant-Admins
„Hooks und Ereignisse“ mit konfigurierter Callback-Basis-URL, Modul-Subscriptions
und paginierten Ereignissen. Neue Eingangs-/Dublettenlogs und Import-Joblogs
korrelieren über die Ereignis-ID. Neue Queue-Payloads enthalten keinen Token;
alte werden nicht rückwirkend bereinigt. Keine neue Migration oder Paketversion.
Native Builds, 71 Hook-Prüfungen, 16 Vertragstests und Chrome-Smoke-Test bestanden.
Live-Abnahme separat. Verarbeitung bleibt am Zeitplan von `CRM-Hooks erneuern`;
ein empfangener Hook startet weiterhin keinen sofortigen Import.

Common-Themes vom 19.09.2026: React **0.1.59** ist lokal gebaut, in GitHub Packages
veröffentlicht und in Sales samt Registry-Lockfile integriert. Gemeinsame Auswahl
Hell/Dunkel/System mit Browserpersistenz; Sales-Oberflächen verwenden zentrale
Theme-Variablen. Build, zwölf Integrations-/Navigations-/URL-Tests und Chrome-Test
mit installiertem Paket bestanden. Kein Serverrollout; Details in
`09-deployment-und-betriebsstand.md`. Aufmass-Integration bleibt separat.

Sales-Navigation und Report-Nachweise vom 19.09.2026: Arbeit ist die Startseite
(`/worklist`, App-Root wird lokal darauf normalisiert), Steuerung liegt unter
`/reports`. Beide Bereiche haben eine linke Themennavigation; Meeting Report
gehört zur Arbeit. Kennzahlen und Diagramme öffnen durchsuchbare, paginierte
Nachweistabellen aus demselben API-Snapshot. Quellen/Formeln/Zeiträume und
Importstatus sind sichtbar. Normale Vertriebsrollen dürfen Reports lesen;
persönliche Arbeitslistenfilter und Admin-Schreibrechte bleiben unverändert.
Details und Prüfstatus: `05-offene-punkte-und-entscheidungen.md`, Abschnitt
„Gesprächsentscheidung: Arbeit und Steuerung“. Dies ist eine Sales-Änderung an
Frontend und Backend, ohne neue Shared-Pakete oder Datenbankmigration.
Noch kein produktiver Rolloutnachweis.

## Historische Umsetzungsschritte und Nachweise

Die folgenden Versions-/Rolloutangaben sind datierte Historie. Aktuell:
Shared 0.1.74, React 0.1.60; synthetische .NET-Prüfprogramme liegen unter `tests/`.
Die zentrale SSH-Auswahl und App-isolierte Routingkorrektur sind in der
Plattform dokumentiert; dafür keine Sales-Neuinstallation oder Schlüsselrotation.

Tenant-Login-Korrektur vom 09.09.2026: Die Plattform hat React `0.1.50`
veröffentlicht; Sales verwendet das Registry-Paket in Manifest und Lockfile.
Die App übergibt `applicationRootUrl` separat von der tenantbezogenen
`applicationBaseUrl`. Die gemeinsame Library erkennt `/{tenantId}/...`, hält
OIDC-Callbacks an der App-Root und verhindert wiederholte identische Redirects.
Keine eigene Login-Implementierung und keine Änderung der NuGet-Version.
Alle drei Root-/OIDC-Vertragstests und der Frontend-Build sind bestanden.
Noch nicht ausgerollt; interaktiver Microsoft-Login bleibt live abzunehmen.
Details: `IdentityPlattform/docs/login-tenant-routing.md`.

Deployment-Bereinigung vom 09.09.2026 (noch nicht ausgerollt): Backend-Auth,
Trust und zentrale RabbitMQ-Secret-Verweise kommen aus dem gemeinsamen
Plattform-App-Profil; keine zweiten lokalen Setter und keine Backend-Credentials
im Frontend. Rebuild kombiniert Image/Profil/Restartmarker ohne Scale-0/1-Schleife.
Controller/HPA behalten bestehende Replica-Anzahlen. Zoho-Redirect/Frontend-
Callback stehen als `BackendUrls` in dieser App-Deployment-Datei (local/ax42-1),
nicht als Sonderfall im Plattform-Release. Optionale Zoho-Scopes/Webhook- und
lokale Sales-Mail-Settings bleiben app-eigen. Keine Shared-/React-Änderung hierfür.
Details und einmalige Helm-Replica-Migrationsgrenze:
`IdentityPlattform/docs/deployment-zustaendigkeiten.md`.

Frontend-Session-Korrektur vom 09.09.2026: Die gemeinsame React-Library ist
im Paketmanifest und Lockfile aktualisiert. Token-Erneuerung verändert die
autorisierten Fetch-Callbacks nicht mehr; ungespeicherte Settings bleiben bei
Hintergrund-Aktualisierungen erhalten. Benutzer-/Tenant-Wechsel setzen die
Ansicht weiterhin zurück. Keine eigene Auth-/Renewal-Implementierung in Sales.
Frontend-Build mit dem veröffentlichten Paket bestanden; noch nicht ausgerollt.

HTTPS-Ergänzung vom 09.09.2026: Frontend-nginx und Backend-Kestrel verwenden
intern TLS. Rebuild-/Pipeline-Profile mounten cert-manager-Zertifikate und die
öffentliche CA; Keycloak-/Platform-Backchannels sind HTTPS. Router Edge ist im
Application Router zusammengeführt. Fachliche Tenant-/App-Isolation bleibt;
Ausstellung/Erneuerung und Zertifikatsübersicht gehören zur Plattform, nicht zur
Sales-App. Details: `IdentityPlattform/docs/zertifikate.md`.

Deployment-Vertrag vom 09.09.2026: `appsettings.Deployment.json` definiert
`Frontend.Port=3003` ohne Pfadzusatz (Root `/`) für local/dev und ax42-1/dev. Aufgelöste Origins
ohne abschließenden Slash: `https://127.0.0.1:3003` bzw.
`https://176.9.57.203:3003`. Operator, Tenant-Portal und Aufmass liegen am
jeweiligen Host auf 3000, 3001 und 3002. Tenant-Pfade sind `/{tenantId}/...`;
die installierte Shared-Library übernimmt weiterhin Tenant-Auflösung und Auth.
Eigener Sales-Rollout aus diesem Repository (niemals Plattform/Aufmass mitbauen):
`deploy-all.ps1 -Target local|ax42-1 -Environment dev`, optional
`-ClusterNamePrefix abc`. Prefix verändert Namen, nicht URLs/Ports. Pro
Target/Environment nur eine Installation; kein stiller Cutover.
Plattform zuerst separat bereitstellen. App-Registrierung liefert den HTTPS-Origin;
API/Router/Controller müssen `ApplicationIngress__Contract=registration-v1`
unterstützen. Kein manueller App-URL-Eintrag im Plattform-Deployment und kein
automatischer Plattform-Rebuild. Die neue Solution-Trennung ist offline geprüft,
noch nicht ausgerollt; spätere Live-Nachweise unten betreffen den älteren Code.
Details: Plattform-Repository `docs/solution-deployments.md` und
`docs/deployment-konfiguration.md`.

App-Rebuilds nutzen den geprüften Namespace/Context, öffentliches Runtime-JS
und ein gemountetes Manifest für die Shared-Pflichtregistrierung. Auch direkte
Rebuilds akzeptieren `Environment`/`ClusterNamePrefix` und benötigen die vorherige
deploy-all-Zuordnung. Default-dev verwendet
`https://127.0.0.1:3003`; Zoho-Callbacks werden als
`/api/integrations/zoho/oauth/callback` und `/import` daran angehängt.
Die jeweilige OAuth-Redirect-URL muss extern in Zoho freigegeben werden.
Platform-API und Tenant-Portal kommen ausschließlich aus dem geprüften Plan;
Runtime-JS hat Vorrang vor Build-Werten. Alte URL-Prozessvariablen überschreiben
den Rebuild-Plan nicht. Der Root-URL-Umbau ist am 09.09.2026 lokal über
deploy-all erfolgreich auf `https://127.0.0.1:3003/` ausgerollt. HTML, Modul-JS,
Runtime-URLs, mandantenbezogene Asset-/OIDC-Callback-Pfade und API-Guards
(400 ohne Tenant, 401 ohne Anmeldung) sind geprüft. Remote bleibt noch offen.
Auch der vollständige Folgeaufruf ohne Endpoint-Schalter und anschließend
`rebuild-all.ps1 -Target local -Environment dev` separat sind erfolgreich.
Die registrierten Aufmass-/Plattform-Einstiege bleiben dabei erhalten.
Früherer Nachweis zum vorherigen URL-Stand:
Lokaler Gesamtrollout vom 09.09.2026 über deploy-all erfolgreich; Backend und
Frontend bereit, Manifest registriert. Anschließend separater Sales-Rebuild
mit demselben Profil ebenfalls erfolgreich (jeweils Exitcode 0).

Standalone-Ergänzung vom 09.09.2026: `rebuild-all.ps1 -Target local -Environment dev`
verwendet denselben lokalen Lifecycle-Lock und gepinnten kubectl wie die Plattform,
prüft die API-Bereitschaft vor dem Build und stellt Prozess-PATH/KUBECONFIG danach
wieder her. `-Preview` ist read-only; beide CMD-Launcher/Plattform-Aufrufe benötigen
PowerShell 7 (Skriptminimum 7.2). Remote-Rollouts jetzt über das eigene deploy-all.
HTTPS-Vertrag, Preview und beide Live-Läufe bestanden. Der Rebuild prüft HTML,
Modul-JavaScript und Runtime-URLs mit dem gemeinsamen CI-HTTPS-Prüfer. Node
erhält temporär die öffentliche Dev-CA über `NODE_EXTRA_CA_CERTS`, ohne
TLS-Bypass; Routing-Verzögerungen werden begrenzt wiederholt, Fehler brechen ab.
Entra-Credentials sind eingerichtet. Entra-Keycloak-Callbacks für local/dev
(127.0.0.1) und ax42-1/dev (176.9.57.203) nach Betreiberfreigabe ergänzt und
zurückgelesen; exakte Adressen stehen in der Plattform-Deployment-Dokumentation.
Echter Microsoft-Login bleibt separat abzunehmen, ebenso Zoho-/Tenant-
Fachabläufe. Vorhandene Plattform-PVCs/Zertifikate wurden weiterverwendet.

Stand: 2026-09-02.
Vault-/Service-Kommunikation: 2026-09-08; verbindliche Details in
[`08-vault-und-service-kommunikation.md`](./08-vault-und-service-kommunikation.md).

HTTPS-Root-Quellstand (09.09.2026): Rebuild, Frontend-Dockerfile, Manifest,
Backend- und Zoho-Defaults verwenden die eigene App-Origin mit Pfad `/`.
OIDC-Callbacks liegen unter `/auth/callback`, `/auth/silent-callback` und
`/auth/logout-callback`; Web-Origins enthalten nur die Origin.
Private Kubernetes-Verbindungen verwenden ebenfalls HTTPS; Traefik und
Zertifikate gehören zur Plattform. Direkte Vite-Entwicklung nutzt 3003 mit
`strictPort`, benötigt aber die zentrale HTTPS-/Profilversorgung. Ohne Runtime-JS
müssen Platform-API und Tenant-Portal aus dem Profil als `VITE_*` vorliegen;
die App enthält dafür keine festen Adressen. `tests/Test-LocalHttps.ps1`
prüft den Vertrag ohne Rollout. `node --test tests/RootUrls.test.mjs` prüft die
installierte Tenant-Auflösung für beide Hosts sowie den Runtime-Vorrang.
Shared-/React-Paketstände bleiben unverändert.

Der Release-Workflow kopiert das generierte `deployment-config.js` vor dem
Image-Build nach `frontend/public/assets` und liest App-, Platform-API- und
Tenant-Portal-Build-URLs aus den Release-Values. Produktion übergibt
`vars.PUBLIC_APPLICATION_URL` an das gepinnte Tooling. CI führt zusätzlich die
Root-/Runtime-Tests aus. Beide HTTPS-/Lifecycle-Verträge, sechs Frontend-Tests
über beide Apps und TypeScript-Prüfungen bestanden. Anschließend lokaler Build
und Rollout über deploy-all mit HTTPS-Abnahme bestanden; keine Änderungen in
Azure oder an externen Providerkonten für diese Portumstellung.

- React/Vite-Frontend.
- ASP.NET-Core-Backend mit geschütztem `GET /api/worklist` sowie dem bisherigen
  technischen `GET /api/hello-world`.
- EF-Core-Datenmodell und tenant-isolierte Plattform-Datenbank.
- Registrierung über `backend/manifest.json` in der Identity Platform.
- App-Rollen: `sales-user` / „SalesPlattform Benutzer“, `sales-manager` /
  „Vertriebsleitung“, `sales-management` / „Management/Geschäftsführung“ und
  `sales-backoffice` / „Sales Backoffice“.
- Native Windows-PowerShell- und Docker-Rebuilds über `rebuild-all.ps1` bzw.
  `rebuild-all.cmd`.
- Zoho-OAuth, die Zoho-Token-Erneuerung in der SalesPlattform, tenantbezogene
  Refresh-Tokens im zentralen Vault, Metadatenabruf und der vollständige read-only
  Initialimport der für das Pflichtenheft benötigten CRM-Daten sind umgesetzt.
  Die Identity Platform stellt dafür nur eine provider-neutrale
  Credential-Ablage bereit und enthält keine Zoho-Fachlogik.
- Die Identity Platform besitzt Definition, tenantbezogenen Cron-Zeitplan,
  durable RabbitMQ-Zustellung, Run-/Event-Historie und SignalR-Live-Status der
  Hintergrundjobs. Die gemeinsame Jobdetailansicht zeigt Live-Fortschritt,
  Logs, Fehler und strukturierte JSON-Details; aktive Läufe können dort echt
  abgebrochen werden. Die SalesPlattform registriert ihre
  Implementierungsklassen über `IdentityPlatform.Shared`.
- `crm-full-import` ist durch Tenant-Admins konfigurierbar (Default täglich um
  02:00 Uhr); `crm-incremental-crawl` ist ebenfalls konfigurierbar (Default alle
  15 Minuten). `zoho-schema-cache` hat einen konfigurierbaren Zeitplan mit dem
  Default täglich um 01:00 Uhr. Alle drei Jobs bleiben manuell startbar. Die
  gemeinsame React-Library integriert `/jobs` automatisch als
  tenantadmin-geschützten Headerpunkt.
- Beide Jobs rufen `CrmSynchronizationService` und anschließend den anhand von
  `crm.integration` ausgewählten `ICrmSynchronizationAdapter` auf. Zoho kennt
  weder Plattformjobdefinition noch Zeitplan; die Jobs kennen keine Zoho-API.
- Der Lauf protokolliert zuerst den Synchronisationsplan, danach den aktuellen
  Modulschritt mit gelesenen, geschriebenen, fehlgeschlagenen und noch offenen
  Datensätzen. Die Abschlussdetails enthalten zusätzlich die geschriebenen
  Records als begrenzte strukturierte Stichprobe für die Jobdetailansicht. Der
  Payload ist auf 100 Einträge und insgesamt 128 KiB Roh-JSON begrenzt; Anzahl,
  Auslassungen und Trunkierung werden ausgewiesen. Die vollständigen Rohdaten
  bleiben tenantisoliert in `integration_raw_records` gespeichert.
- E-Mails bleiben Bestandteil desselben CRM-Sync-Laufs. Sie werden als
  Related-List der Elternobjekte Accounts, Leads und Deals gelesen;
  es gibt keinen separaten E-Mail-Sync-Job.
- Nach dem CRM-Sync wird die Arbeitsliste automatisch neu bewertet. Ein
  Vollimport bewertet alle Ziele; ein Incremental-Crawl übergibt nur die
  geänderten kanonischen Datensätze und folgt deren Integration-Links sowie
  Aktivitäts- und CRM-Zuordnungen zu den betroffenen Regelzielen.
- Vollimport und inkrementeller Crawl sind über die zentrale, mandantenbezogene
  Exklusivgruppe `crm-synchronization` gekoppelt und können nicht gleichzeitig
  laufen.
- Die allgemeine CRM-Integration wird über die Application Settings der
  Identity Platform je App/Mandant ausgewählt. Zoho ist aktuell der erste
  auswählbare Provider; seine Client-ID, sein Datacenter und sein Client-Secret
  werden nur eingeblendet, wenn `Zoho CRM` ausgewählt ist. Das Client-Secret ist
  ein ausschließlich in Vault gespeichertes Secret-Setting; Client-ID und
  Datacenter sind normale Werte in der Tenant-Datenbank der App.
- Die CRM-Besitzerzuordnung wird ebenfalls tenantbezogen in den AppSettings
  gespeichert. Die Sales-App bietet dafür unter `Einstellungen` einen
  komfortablen Editor; gespeichert wird die Zuordnung über die stabile
  Plattform-Subject-ID und die `SalesOwner`-ID, mit E-Mail als Anzeige- und
  Fallback-Wert.
- Die Mindestdauer eines qualifizierten Gesprächs wird als
  `sales.callConversationThresholdSeconds` auf der Scope-Ebene `tenantApp`
  gespeichert. Der Standardwert beträgt 20 Sekunden; der Tenant-Admin kann ihn
  appweit zwischen 1 und 3600 Sekunden konfigurieren.
- Die Zeit- und Versuchsschwellen der Arbeitslistenregeln liegen als
  tenantbezogene `sales.rules.*`-App-Einstellungen vor. Die Arbeitsliste lädt
  sie bei jeder Bewertung; die Defaults entsprechen dem Pflichtenheft, unter
  anderem 14 Tage Anruf-Wiedervorlage, 6–10 Versuche für Langläufer, 30 Tage
  Deal-Inaktivität, 90 Tage Renewal-Horizont, 90 Tage Kontakt-Inaktivität und
  1/4 Arbeitsstunden für Lead-Erstreaktion und Eskalation.
- Die Regel- und Timeout-Konfiguration wird nicht in der Sales-App dupliziert.
  Sie ist ausschließlich auf `tenantApp` definiert und wird im Tenant Portal
  über „AppSettings“ der SalesPlattform gepflegt. Die Sales-App liest die
  effektiven Werte nur noch serverseitig für die Regelbewertung.
- Die installierten Paketstände werden ausschließlich aus
  `frontend/package.json`, `frontend/package-lock.json` und den Backend-
  `.csproj`-Dateien gelesen. Die Jobdefinition enthält neben Zeitplan und Aktivierung auch
  `ConcurrencyGroup` und `ConcurrencyScope`; Vollimport und Crawl verwenden
  gemeinsam `crm-synchronization`.
- Interne Platform-API-Aufrufe verwenden die technische Service-Identität aus
  `ServiceAuthentication`. Das Client-Secret wird ausschließlich als
  Kubernetes-Secret `identity-platform-secrets`, Schlüssel
  `PORTALAPP_CLIENT_SECRET`, nach `ServiceAuthentication__ClientSecret`
  injiziert. `IdentityPlatform:RegistrationSecret` bleibt eine zusätzliche
  App-/Bootstrap-Identifikation; es ersetzt nicht den S2S-Token und ist kein
  Verschlüsselungsschlüssel. Die technische Rolle `service-to-service` ist
  keine menschliche Sales-Rolle.
- Der lokale K3d-Rollout vom 2026-09-02 ist verifiziert: Identity-Platform-API
  und Deployment-Controller, Aufmaß-Backend/-Frontend sowie Sales-Backend/-Frontend
  sind jeweils `1/1` bereit. Die laufenden Anwendungstags sind Aufmaß `1.0.0`
  und Sales `0.1.0`. Die Plattformdatenbank enthält die Migration
  `20260902090000_AddApplicationJobConcurrency`.
- Die fachliche Arbeitslisten-Projektion für R-01 bis R-18 ist umgesetzt. Die
  CRM-geführte Auflösung entfernt den lokalen „Erledigt“-Schritt. Neue
  Servicefälle, Angebote, Aufträge und Rechnungen werden im Full- und
  Incremental-Crawl synchronisiert und regelbezogen bewertet.
- Das Report-Dashboard ist als direkt bearbeitbarer Seitenbaum umgesetzt.
  Arbeitsliste, Cockpit, Team-Steuerung, Meeting Report, Analyse,
  Kundenstamm/Karte, Ziele/Pace, Aufräumen, Servicefälle sowie die
  kommerzielle Kette sind eigenständige Report-Komponenten. Tenant-Admins
  können auf der Reportseite Grids, Tabs, Akkordeons, Überschriften und
  Textblöcke hinzufügen, benennen, verschachteln und Reports dazwischen
  platzieren. Das Standardmodell enthält alle Reports; der JSON-Seitenbaum
  bleibt eine interne Implementierungsform.
- Die Report-API liefert eine tenantisolierte, read-only Auswertung aus dem
  kanonischen Sales-Modell. Unmittelbar in jedem Full- und Incremental-Sync
  werden die täglichen KPI-, Pipeline-, Aktivitäts- und Kundenstatus-Snapshots
  aktualisiert und Regelbenachrichtigungen direkt versendet. Dafür gibt es
  keine separaten Sales-Jobs oder eigenen Zeitpläne.

Die Regelbewertung nach dem CRM-Teil ist eine eigene Live-Phase. Der
Plattformfortschritt zeigt die geprüften Regeltreffer, bestehende Vorgänge und
die verbleibende Menge; aktuelle Regelziele und das Speichern der Ergebnisse
werden als Job-Logs protokolliert. CRM-Aufgaben-Abgleich, Kennzahlen und
Benachrichtigungen bleiben bis zum tatsächlichen Abschluss sichtbar.

## Erste fachliche Umsetzung: Arbeitsliste

Die Startansicht ist für `sales-user` eine persönliche und für
`sales-manager` eine tenantweite, jeweils backendseitig gefilterte
Arbeitsliste. `GET /api/worklist?refresh=true` projiziert die aktuellen
CRM-Daten in die vorhandenen `sales_work_items` und sortiert sie nach dem dokumentierten
Prioritätsscore. Umgesetzt sind zunächst R-01 bis R-04 für Anruf-Follow-ups,
R-05 (hängender Deal), R-06 (Vertragsverlängerung), R-07 (fehlender/alter
Kundenkontakt), R-08 (Zuständigkeitswechsel), R-09 (neuer Lead ohne
Erstreaktion), R-10 (Cross-Selling), R-12 (mehrfach verschobener Termin),
R-13/R-14 (Account Care und Deal-Reaktivierung) sowie R-15 bis R-18 für
Servicefälle, Angebote, Aufträge und Rechnungen.

Die Einträge verwenden eine stabile Identität aus Mandant, Regel und Zielobjekt.
`POST /api/worklist/{id}/snooze` schließt die aktuelle Vorgangsinstanz mit dem
Grund `deferred` und erzeugt einen Nachfolger in derselben Vorgangskette. Der
Nachfolger besitzt ein `AvailableFrom` („Bearbeitung beginnen ab“); vor diesem
Zeitpunkt wird er von der Arbeitslisten-API nicht ausgeliefert. Einen
fachlichen Abschluss gibt es nur durch die CRM-Änderung und den folgenden Sync.
Lokale Aktionen erzeugen ein WorkItem-Ereignis und einen Audit-Eintrag. Besitzer werden über die
Benutzer-E-Mail dem CRM-Besitzer zugeordnet; bis zur Zuordnung werden nur
unzugeordnete Vorgänge gezeigt. Bei Anrufen zählen Nichterreichen, Mailbox und
falscher Ansprechpartner als Versuch, aber nicht als echter Kontakt. Eine echte
Gesprächsverbindung (standardmäßig mindestens 20 Sekunden, appweit
konfigurierbar) setzt den Zähler „seit letztem Gespräch“ zurück. Die
Regelbewertung läuft nach jedem Sync; beim
Incremental-Sync werden nur die betroffenen Datensätze und die abhängige
Beziehungskette ausgewertet. Die erste R-09-Variante misst eine verstrichene
Stunde; die vorhandenen Arbeitszeitkalender werden für die Arbeitszeitrechnung
der nächsten Regelengine-Stufe verwendet.

## Zielarchitektur

```text
Zoho CRM / Pipedrive / weitere CRM-Systeme
    -> jeweiliger ICrmSynchronizationAdapter
Identity-Platform-Jobs (voll / incremental / später webhook)
    -> CrmSynchronizationService
    -> Adapter liest, normalisiert und nutzt kanonische Repositories
Kanonisches SalesPlattform-Domainmodell in eigener Datenbank
    -> Regelengine / Berechnungen / Snapshots
React-Ansichten und Arbeitslisten
```

Das jeweils verbundene CRM bleibt führend für Stammdaten und Prozesse. Die
SalesPlattform speichert
zusätzlich Stage-Historie, Aktivitäts- und Deal-Snapshots, Ziele,
Konfigurationen, berechnete Vorgänge und eigene Wiedervorlagen. Ein eventuelles
Rückschreiben ist begrenzt, explizit aktiviert und abschaltbar.

Das Domainmodell bleibt unabhängig vom Anbieter. Zoho ist der erste Adapter;
Pipedrive und weitere Anbieter werden später nach demselben Muster ergänzt.
Details stehen in [`06-integrationsarchitektur.md`](./06-integrationsarchitektur.md).

Zoho-Änderungen können zusätzlich zum Incremental-Crawl über einen
provider-spezifischen Subscription-Adapter eingehen. Der gemeinsame Job
`CRM-Hooks erneuern` (`crm-subscription-maintenance`) ist mit täglich 03:00 Uhr
in `Europe/Berlin` als Standard registriert. Tenant-Admins können seinen
Zeitplan konfigurieren und ihn weiterhin manuell starten. Er erneuert die
Hooks und verarbeitet ausschließlich die von Zoho gemeldeten Datensätze.
Für die fachliche Wirkung werden anschließend die
betroffenen Regeln, CRM-Task-Spiegelung, Kennzahlen und Benachrichtigungen
aktualisiert; ein Hook startet keinen Vollimport.

## Fachliche Hauptansichten

1. Meine Arbeitsliste – tägliche, priorisierte Arbeit.
2. Cockpit – Management-Schnellüberblick.
3. Team-Steuerung – Zielerreichung und Aktivitäten pro Mitarbeiter.
4. Meeting Report – Qualität und Entwicklung der Termine.
5. Analyse – Umsatz, Produkte, Branchen, Regionen, Verlustgründe und Prozesse.
6. Kundenstamm – Karte, Abdeckung und weiße Flecken.
7. Ziele und Pace – Zielverfolgung gegen Zeitanteil.
8. Aufräumen – Dublettenprüfung mit manueller Zusammenführung.
9. Servicefälle – Beschwerden, Supportfälle, Prioritäten und Fristen.
10. Kommerzielle Kette – Angebote, Aufträge und Rechnungs-/Zahlungsstatus.

## Begriffe und Leitregeln

- Ein Deal entspricht genau einem Produkt; dadurch sind Umsätze direkt
  summierbar. Kombinierte Produktangaben gelten als Datenqualitätsauffälligkeit.
- Ein Gespräch zählt ab der appweit konfigurierten Mindestdauer, standardmäßig
  mindestens 20 Sekunden. Nicht erreichte Anrufe bleiben Versuche.
- Wiedervorlagen werden von der SalesPlattform selbst erzeugt und verwaltet;
  sie sind nicht bloß eine Anzeige vorhandener CRM-Aufgaben.
- Besitzerwechsel, Dubletten-Merges und automatische Statusänderungen brauchen
  menschliche Entscheidung gemäß Pflichtenheft.
- Zeit wird in UTC gespeichert und lokal angezeigt. Geschäftsjahr,
  Arbeitszeitfenster, Pipelines und Schwellwerte sind konfigurierbar.

## Umgang mit Anforderungen

Deployment-Stand 08.09.2026: Backend und Frontend auf Image-Tag `0.1.4` neu
gebaut und ausgerollt, jeweils `1/1` bereit. Manifestregistrierung erfolgreich;
Frontend/JavaScript HTTPS 200 und aktive Browser-Adressen HTTPS. CI und der
manuelle Release-Workflow liegen unter `.github/workflows/`; gemeinsame
SSH-/Helm-Implementierung und offene Remote-Bootstrap-Voraussetzungen stehen
in `IdentityPlattform/deploy/cicd/README.md`. `PACKAGES_TOKEN` und geschuetzte
GitHub-Environments sind fuer dieses Repository noch einzurichten. Keine
Remote-Deployments ausgefuehrt und keine Produktionsfreigabe erteilt.

Die Quelle ist `docs/pflichtenheft/Vertriebstool_Spezifikation.md`. Diese
Infodateien sind eine strukturierte Arbeitskopie für KI-Agenten. Sie enthalten
keine Aufforderung, alles sofort zu implementieren. Für eine Änderung gilt:

1. betroffene fachliche Anforderung identifizieren,
2. Auswirkungen auf Datenmodell, Rechte und Sync prüfen,
3. offene Entscheidung dokumentieren,
4. erst danach implementieren und Status aktualisieren.
