# Regelwerk, Priorisierung und KPIs

## Abgleich 02.12.2026: Verteilung unter Obergrenzen

Filter erzeugen Aufgaben unverändert. Wirksame Vorgabe: aktives Zeitraumziel, sonst persönliches Ziel, sonst passende Rollenprofile. Ohne Überschreibung gilt bei mehreren Profilen je Filter die niedrigste Grenze; Branchenzugang ist die Vereinigung. DailyTarget begrenzt sowohl neue Zuweisungen je Berliner Tag als auch gleichzeitig offene Aufgaben; keine neue globale Grenze über verschiedene Filter. Reguläre Verteilung bevorzugt die niedrigste relative Auslastung, Zeitraumempfänger haben bei knappen Aufgaben Vorrang. Beginn/Änderung/Ende eines rollenbezogenen Zeitraumziels löst einmalig Entzug offener verteilbarer Filterzuweisungen und Neuverteilung aus. Keine zusätzlichen Erzeuger oder Eskalationen. Vollständige Zuweisungshistorie ist noch offen; aus dem aktuellen Zuweisungsbestand keine lückenlosen historischen Verteilungs-KPIs ableiten.

## Kontextabgleich 30.11.2026

Verbindliches Artefakt: `backend/RuleArtifacts/task-rules.defaults.json`, Revision `2026-11-29-query-cases-2`, 40 Regeln, 38 aktiv. Keine automatische Defaultanlage oder Migration bei Startup/Deployment. Wiederherstellung benötigt UI-Vorschau und Bestätigung. Verlängerungsfälle sind getrennt (>30 bis 90 Tage bzw. 0 bis 30 Tage).

Fallfelder dürfen positive verknüpfte Quellen referenzieren. Dublettenschutz gilt je Regel/Fall; unterschiedliche Regeln blockieren sich nicht. Erzeugung/Verteilung und Status-/Zuständigkeitsabgleich laufen jeweils alle fünf Minuten. Historische Aussagen zu automatischer Regelmigration und pauschaler Zielreservierung sind überholt.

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


## 29.11.2026: Regelaufgaben zurücksetzen

Administratoren können über den manuellen Job „Regelbasierte Aufgaben zurücksetzen“ alle offenen und geschlossenen Regelaufgaben ihres Mandanten in Sales und die verknüpften CRM-Tasks löschen. Erst nach erfolgreicher CRM-Löschung wird die lokale Aufgabe einschließlich Zuweisungen entfernt. Fehlerhafte Aufgaben bleiben für einen erneuten Lauf erhalten; nicht exportierte Regelaufgaben werden rein lokal gelöscht. Regeln werden nicht geändert: Beim nächsten Erzeugen darf derselbe GenerationKey wieder eine neue Aufgabe erzeugen. Nicht regelbasierte Aufgaben bleiben unberührt.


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

## Kaltakquise ohne vorzeitige Zuweisung (29.11.2026)

Klassische und Graph-Filter erzeugen Nichtbestandskundenaufgaben im Verteilungspool ohne OwnerId. Erneute Graph-Auswertung uebernimmt ebenfalls keinen CRM-Besitzer und ueberschreibt keine spaetere Zuweisung. Bestandskunden und interne Pruefaufgaben behalten ihre bisherige Logik.

## Zusätzliche Spezifikationsreports (09.10.2026, lokal)

Die Reports sind in den vorhandenen Themenbereichen eingebunden; Details und
Abgrenzungen stehen in [11-report-umsetzungsstand.md](11-report-umsetzungsstand.md).
Neu sind insbesondere eigenständige Fünf-Monats-Kontaktlisten, jährliche
Lifetime-Reihen, Stage-History-Conversion, gewichtete Pipeline, Arbeitszeit-
Response, Cross-Selling/Churn, konfigurierbare Cockpit-Ampel sowie Monats-/
Quartalsziele mit korrekter Rundung. Ein Report erzeugt keinen Kundenkontakt.
Formeln/Zeiträume werden in der UI aus derselben Evidence-Antwort angezeigt.


## Kuchendarstellung der Verteilungen (09.10.2026)

Benutzerentscheidung: Umsatz nach Branche/Produkt, Erstgespräche/Folgetermine
und beide offenen Angebotsauswertungen erhalten Kuchendiagramme. Ein Anteil
entspricht dem vorhandenen Kennzahlwert geteilt durch die Summe aller
Diagrammgruppen. Diese Division dient ausschließlich der Darstellung; Werte,
Gruppierung, Zeiträume und Nachweise bleiben serverseitig unverändert.
Sonstige bleibt eine vollständige, aufrufbare Gruppe; Nullwerte bleiben in der
Legende ohne Segment. Keine gemeinsame Anteilssumme bei negativen Werten,
nicht berechenbaren Gruppen oder unterschiedlichen Währungen. Bei Nullsumme
steht eine Erklärung anstelle erfundener Anteile. Keine Migration/Neuimporte
für diese reine Darstellungsänderung erforderlich.

Native Abnahme: TypeScript und neun UI-/Navigationsprüfungen inklusive Anteilen,
Vollkreis, Nullsumme, fehlenden/negativen Werten und Währungen bestanden.
Chrome prüft sechs Kuchen, Segment- und Legendenklicks, Tastatur, Rückkehr des
Fokus, Standard-Report-Einstieg und 390px-Ansicht. Desktop visuell geprüft.

## Ergänzte Reports aus Screenshot-Abgleich (09.10.2026)

- Erstgespräche/Folgetermine nach Branche: aktive, nicht gelöschte Termine
  nach Beginn im Reportzeitraum, alle Status. Exakte Terminarten aus
  sales.reports.firstMeetingTypes und sales.reports.followUpMeetingTypes
  (Semikolonlisten, Großschreibung/äußerer Leerraum ignoriert). Überlappende,
  fehlende oder andere Arten werden in „Terminarten prüfen“ separat gezeigt.
- Branche: Kundenverknüpfung direkt, über Deal oder über Lead mit Kundenbezug.
  Derselbe Termin zählt trotz mehrerer Beziehungen nur einmal. Unterschiedliche
  Branchen ergeben „Mehrere Branchen“, keine Zuordnung „Ohne Branche“.
  Unaufgelöste Kontakte werden nicht zu erfundenen Kunden/Branchen.
- Top-Produkte nach Anzahl: aktive gewonnene Deals mit Abschlussdatum im
  Zeitraum; ersatzweise Änderungsdatum. Ein Deal = ein Produkt. Ranking nach
  Anzahl, nicht Umsatz; fehlende Produkte bleiben enthalten. Top 8 plus
  Sonstige, vollständige Nachweise und Gesamtzahl.
- Offene Angebots-Deals nach Branche: aktueller offener nichtterminaler
  Dealbestand in den konfigurierten sales.reports.offerStageNames, unabhängig
  vom gewählten Abschlusszeitraum.
- Offene Angebotsbelege nach Branche: aktive nicht abgeschlossene CRM-Belege
  nach Ausstellungsdatum, ersatzweise Erstellungsdatum, im gewählten Zeitraum.
  Kundenbezug ersatzweise über verknüpften Deal. Belege und Angebots-Deals
  sind bewusst getrennt; keine Addition oder behauptete Gleichheit.
- Terminvorbereitung: sales.reports.preparationDays (Standard 5, 1–90),
  Kalendertage einschließlich heute mit UTC-Tagesgrenzen. Chronologisch,
  vom Reportzeitraum unabhängig, einschließlich abgesagter/verschobener
  Termine mit Status. Meeting Report zeigt sie standardmäßig.
- Abgesagt, verschoben, durchgeführt und nicht stattgefunden stehen zusätzlich
  als getrennte Zeitraum-/Wochenlisten bereit. Verschoben berücksichtigt
  auch eine protokollierte Verschiebung bei inzwischen anderem Status.

Alle Werte und Nachweiszeilen stammen aus derselben Dashboard-Antwort. Keine
neue CRM-Abfrage beim Öffnen. Native Abnahme: 185 Report-Assertions, 25
Kontaktregressionen und 113 zusätzliche Reportprüfungen bestanden, darunter
echte tenantisolierte EF-Datenladung mit Terminbeziehungen. TypeScript, Vite,
sechs Navigationsprüfungen und Chrome mit neuen Diagrammen/Detaildaten,
Terminvorschau, getrennten Statuslisten, Suche/Pagination, Escape/Fokus sowie
390px-Darstellung bestanden. Kein Live-Abgleich der Zoho-Analytics-Zahlen.

## Kontaktmarker und R-07-Fälligkeit (09.10.2026)

Die gemeldete geringe Trefferzahl wurde bei aktiver Team-Arbeitsliste eingegrenzt.
Importierte Tasks, einschließlich eigener CRM-Wiedervorlagen und zukünftiger
Fälligkeiten, zählen nicht als Kundenkontakt. E-Mails und qualifizierte Anrufe
bis zum Berechnungszeitpunkt zählen weiterhin. Die erste Lead-Aktivität wird
nicht durch das bloße Anlegen einer Aufgabe erfüllt. Last_Activity_Time ist
kein Ersatz für ein explizites CRM-Kontaktdatum.

R-07 mit fehlendem Kontaktdatum ist sofort fällig. Als Sortierdatum dient ein
vorhandenes vergangenes Erstellungsdatum, sonst jetzt; es werden keine 90 Tage
auf das Erstellungsdatum addiert. Bei vorhandenem Kontakt gilt unverändert
Kontaktzeitpunkt plus tenantbezogener Inaktivitätsschwelle.

Alte Task-bedingte Kontaktmarker werden nach einem fehlerfreien Vollimport
mit vollständig erfolgreichen Accounts-, Leads-, Calls- und Emails-Modulen
aus echten Aktivitäten und expliziten Quell-Kontaktdaten rekonstruiert. Danach
läuft die bestehende Vollbewertung aller Regeln. Teilimporte oder Fehler
lösen diese Rekonstruktion nicht aus. Deploy und erfolgreicher Vollimport
sind für die Bereinigung bereits betroffener Kunden erforderlich.
Dies ist keine vollständige Nachbildung der Zoho-Analytics-Auswahl (>5 Monate).

## Prioritätsscore

Die einheitliche Arbeitsliste wird absteigend nach folgendem Score sortiert;
bei Gleichstand ist der älteste Vorgang zuerst:

```text
score = basiswert(vorgangsart) + altersbonus + wertbonus
altersbonus = min(tage_ueberfaellig * 0.5, 30)
wertbonus = min(deal_betrag / 10.000, 20)
```

Vorgeschlagene Basiswerte:

| Vorgangsart | Punkte |
|---|---:|
| Vertrag läuft in unter 30 Tagen ab | 100 |
| Offene Lead-Reaktion | 95 |
| Hängender Deal | 80 |
| Vertrag läuft in unter 90 Tagen ab | 70 |
| Wiedervorlage fällig | 60 |
| Besitzerwechsel | 50 |
| Inaktiver Lead | 30 |
| Cross-Selling | 20 |

Basiswerte, Deckelungen und der Divisor sind konfigurierbar. Seit der
Gesprächsentscheidung vom 19.09.2026 bleiben Punkte intern für die Sortierung;
die Oberfläche zeigt nur die verständliche Prioritätsstufe.

### Nachvollziehbare Report-Kennzahlen (19.09.2026)

`SalesReportEvidence` liefert Kennzahlmetadaten und normalisierte Detailzeilen
in derselben Dashboard-Antwort. Das Frontend berechnet Summen/Quoten nicht
erneut und fragt beim Öffnen eines Nachweises nicht erneut das CRM ab.

- Umsatz: aktive gewonnene Deals nach Abschlussdatum, ersatzweise CRM-
  Änderungsdatum. Kein Rechnungsumsatz. Kunden-Lifetime zeigt dieselbe
  Deal-Basis über alle synchronisierten Zeiträume, nicht den optionalen
  CRM-Kunden-Umsatzwert.
- Zielerreichung/Pace: Umsatz des aktuellen Geschäftsjahres gegen dessen
  Jahresziele; auch auf Monats-/Lifetime-Seiten ausdrücklich als Jahresbezug
  beschriftet. Fehlende Ziele oder Nenner ergeben „Nicht berechenbar“.
- Pipeline: aktueller offener Bestand außerhalb terminaler Stufen.
  Deckung = Pipeline / verbleibendes Jahresziel als Vielfaches.
- Fehlende Währungen gelten gemäß Benutzerentscheidung vom 28.09.2026 als
  EUR, auch bei bestehenden Importdaten und in den Nachweiszeilen. Die
  Berechnungsbeschreibung nennt diese Annahme. Explizite Währungen bleiben
  erhalten. Fehlende Beträge zählen gemäß Folgeentscheidung vom 28.09.2026
  als 0; vorhandene Beträge gehen vollständig in die Summe ein. Gemischte
  Währungen verhindern weiterhin die Summe.
  Diagramme vergleichen unterschiedliche Währungen nicht über Balkenlängen.
- Wiederkehrende Vertragsbeträge werden nicht mehr fälschlich ARR genannt:
  eine verlässliche Monats-/Jahresbasis fehlt im Quellmodell.
- Neu angelegte Termine werden nach Erstellungsdatum gezählt, unabhängig
  vom Terminbeginn. Kalenderwoche und Terminquoten verwenden den Beginn.
  Quoten-Nachweise zeigen den vollständigen Nenner einschließlich Status.
- Stale-/Renewal-Grenzen kommen aus den Tenant-Einstellungen. Dringende
  Servicefälle werden vollständig gezählt, nicht nur eine Vorschau mit acht.
- Zeiträume verwenden wie bisher UTC und werden so beschriftet; Zeilen-Daten
  stellt der Browser lokal dar. Kalender-/Zeitzonenumbau ist nicht enthalten.
- Importzeitpunkt, Modus, Status und Fehleranzahl des letzten beendeten Laufs
  werden zusätzlich zum Berechnungszeitpunkt angezeigt. Ein Teilimport ist
  ausdrücklich kein Aktualitätsnachweis aller Entitäten.

Die erste produktive Projektion berechnet die Werte für die Arbeitsliste mit
diesen Startwerten. Vertragsenden unter 30 Tagen werden als eigener kritischer
Vorgang geführt; Cross-Selling verwendet 20 Basispunkte. Eine Änderung durch
Praxiswerte muss später über das konfigurierbare Prioritätsprofil erfolgen.

Euro-Standard (28.09.2026): lokal umgesetzt, 132 native Windows-Reportprüfungen
bestanden, einschließlich leerer Währungen, Nachweiszeilen, Zielquoten und
Schutz vor gemischten Währungen. Kein Deployment; kein Neuimport erforderlich.

Fehlende Beträge als 0 (28.09.2026): lokal umgesetzt; 137 native
Windows-Reportprüfungen bestanden, einschließlich gemischter vorhandener und
fehlender Beträge, Pipeline-Stufensummen und Pipeline-Deckung. Kein Deployment.

Zeit- und Versuchsschwellen werden als tenantbezogene App-Einstellungen
(`sales.rules.*`) gepflegt und bei jeder Regelbewertung neu geladen. Die
aktuellen Defaults aus dem Pflichtenheft sind: 14 Tage Anruf-Wiedervorlage,
E-Mail-Aktion beim 5. Versuch mit ebenfalls 14 Tagen Wiedervorlage,
Langläufer ab Versuch 6 bis Versuch 10 mit 30 Tagen Abstand, „nicht
erreichbar“ ab mehr als 10 Versuchen, hängender Deal nach 30 Tagen mit
Cockpit-Eskalation nach 60 Tagen, Renewal innerhalb 90 Tagen mit kritischer
Stufe ab 30 Tagen, überfälliger Kontakt nach 90 Tagen, Lead-Erstreaktion
nach 1 und Eskalation nach 4 Arbeitsstunden sowie dreimal verschobener Termin.
Die Parameter für Account-Care, Deal-Reaktivierung, Mindestwerte und Pace sind
ebenfalls vorbereitet und verwenden die aktuellen Vorgaben als Defaults.
Für die ergänzte CRM-Kette gelten zusätzlich: Servicefall-Reaktion nach 2
Tagen, Angebots-Folgeaktion nach 7 Tagen, Lieferverzug nach 1 Toleranztag und
Rechnungsüberfälligkeit ab dem Fälligkeitstag. Alle Zeitwerte werden in Tagen
als Tenant-App-Einstellungen geführt.

## Gespräch und Anrufzähler

Ein Gespräch zählt ab der appweit konfigurierten Mindestdauer, standardmäßig
ab 20 Sekunden. 0 Sekunden bzw. nicht verbunden und jede Dauer unterhalb der
konfigurierten Schwelle zählen als Versuch. Es gibt zwei Zähler:

- Versuche seit dem letzten Gespräch: wird bei einem Gespräch zurückgesetzt und
  steuert die Staffelung.
- Kumulierte Gesamtversuche: bleibt für Auswertungen erhalten.

Der Verbindungsstatus soll Vorrang vor der Dauer haben. Ist ein Anruf technisch
eine Mailbox, braucht die Oberfläche eine Korrekturmöglichkeit. Die Behandlung
eingehender Anrufe ist noch offen.

## Geschäftsregeln R-01 bis R-18

| ID | Auslöser | Ergebnis |
|---|---|---|
| R-01 | Keine Verbindung, Versuche seit Gespräch höchstens 5 | Wiedervorlage in 14 Tagen, gleicher Besitzer, Zähler erhöhen, eigene Liste |
| R-02 | Fünfter Versuch | E-Mail-Vorlage vorschlagen und 14-Tage-Wiedervorlage; „Mail senden“ manuell oder konfigurierbar automatisch markieren |
| R-03 | Versuche 6–10 ohne Gespräch | 30-Tage-Intervall und Kennzeichnung „Langläufer“ |
| R-04 | Mehr als 10 Versuche ohne Gespräch | Status „nicht erreichbar“ nur vorschlagen; keine automatische Statusänderung, Besitzerfreigabe und Bereinigung |
| R-05 | Offener Deal länger als 30 Tage ohne Aktivität | Rot in Besitzerliste; ab 60 Tagen zusätzlich Cockpit-Handlungspunkt |
| R-06 | Vertragsende innerhalb 90 Tagen | Verlängerungsvorgang für Besitzer; unter 30 Tagen höchste Priorität und Management-Hinweis |
| R-07 | Letzter Kontakt älter als 90 Tage oder `NULL` | Reaktivierungsvorgang, älteste zuerst |
| R-08 | Stufe „Agent Wechsel“ oder entsprechende Regel | Besitzerwechsel-Liste mit altem Besitzer, Kontakt und Wert; Leitung entscheidet, kein Auto-Wechsel |
| R-09 | Neuer Lead ohne Aktivität nach 1 Arbeitsstunde | Besitzer benachrichtigen; nach 4 Arbeitsstunden eskalieren; höchste Priorität |
| R-10 | Aktiver Kunde ohne Deal in definierter Produktkategorie | Cross-Selling-Liste; Kategorien und Mindestkundenwert konfigurierbar |
| R-11 | Zielerreichung mehr als 15 Punkte unter Zeitanteil | Team-Flag und Hinweis an die Leitung |
| R-12 | Termin mindestens dreimal verschoben | Verdachtsfall in Arbeitsliste; Deal klären oder als verloren markieren |
| R-13 | Aktiver Kunde mit Umsatzhistorie, aber mehr als 90 Tage ohne Telefon | Account-Care-Liste; Zeitraum und Mindestumsatz konfigurierbar |
| R-14 | Verlorener Deal älter als 90 Tage, Grund Timing/Budget | Reaktivierungsvorschlag an früheren Besitzer |
| R-15 | Offener/dringender Servicefall ohne rechtzeitige Bearbeitung | Servicefall-Vorgang; bei Fristüberschreitung bzw. hoher Priorität eskalieren |
| R-16 | Gesendetes Angebot ohne Entscheidung nach 7 Tagen | Folgekontakt beim Besitzer |
| R-17 | Offener Auftrag nach zugesagtem Liefertermin plus Toleranz | Lieferverzug prüfen und eskalieren |
| R-18 | Offene Rechnung nach Fälligkeit plus Toleranz | Zahlungsstatus prüfen; offener Betrag anzeigen |

Wiedervorlagen erzeugt und verwaltet das Tool selbst. Grenzwerte, Intervalle,
Besitzerlogik und Automatisierungsgrade gehören in die Konfiguration.

### Umsetzungsstand der ersten Arbeitsliste

Aktiv ausgewertet werden R-01 bis R-18. Die Projektion schreibt passende
`SalesWorkItem`-Einträge, Regelruns und Regelauswertungen. Ein
Vorgang wird nicht mehr lokal als fachlich erledigt markiert: Die Auflösung
erfolgt, wenn der nächste CRM-Sync den zugrunde liegenden Zustand nicht mehr
als Treffer liefert. Zurückstellen bleibt eine lokale Arbeitslisten-Funktion
und wird als geschlossene Vorgängerinstanz mit neuem Nachfolger, `AvailableFrom`,
WorkItem-Ketten-ID und Audit protokolliert. R-09 verwendet den konfigurierten
Arbeitszeitkalender und eskaliert nach der konfigurierten Arbeitszeit. R-11
berechnet die Pace je Mitarbeiter aus dem laufenden Geschäftsjahr, R-13 prüft
Umsatzhistorie plus Telefonalter und R-14 prüft verlorene Deals mit Timing-/
Budgetgrund. Alle Regeln laufen nach Full- und Incremental-Crawl; der
Incremental-Crawl erweitert den Scope nur auf betroffene Datensätze und ihre
fachlichen Abhängigkeiten.

R-09 und R-11 erzeugen einen priorisierten Vorgang und zusätzlich eine
idempotente E-Mail-Outbox-Benachrichtigung: R-09 geht zunächst an den Besitzer
und ab der Eskalationsgrenze an die hinterlegten Empfänger der
Vertriebsleitung; R-11 geht an diese Leitungsempfänger. Die Zustellung läuft
über den providerbasierten SMTP-Transport. Die lokalen Defaults zeigen auf
Mailpit (`mailpit:1025`); O365/Graph kann später als weiterer Provider ergänzt
werden. Zustellstatus, Versuche, Sperrfrist und letzter Fehler liegen in
`sales_notifications`.

Anrufe werden als Aktivitäten importiert. Nicht erreicht, Mailbox und falscher
Ansprechpartner bleiben Versuche und setzen den Staffelzähler nicht zurück;
ein qualifiziertes Gespräch beginnt ab der appweit konfigurierten Mindestdauer
(Standard: 20 Sekunden). Die
Incremental-Bewertung folgt nach dem Sync von der Aktivität über Lead,
Kontakt, Kunde oder Deal nur den betroffenen Regelzielen.

## Sortierung

- Eigene Liste: Score absteigend, dann ältester Vorgang.
- Inaktive Leads: letzter Kontakt aufsteigend, `NULL` zuerst.
- Fällige Wiedervorlagen: Fälligkeit aufsteigend, überfällige zuerst.
- Hängende Deals: Tage ohne Aktivität absteigend, dann Betrag absteigend.
- Auslaufende Verträge: Vertragsende aufsteigend.
- Besitzerwechsel: Kundenwert absteigend, dann letzter Kontakt aufsteigend.
- Cross-Selling: historischer Umsatz absteigend.

## Ziel, Pace und Aktivität

### Jahresziele pflegen (28.09.2026)

Unter Steuerung öffnet „Jahresziel festlegen“ für Vertriebsleitung und
Geschäftsführung die Ziele des aktuellen Geschäftsjahres je CRM-Mitarbeiter.
EUR-Beträge werden über GET/PUT `/api/reports/annual-targets` ausschließlich in
`sales_targets` gespeichert; keine Zoho-Aufrufe oder Rücksynchronisierung.
Die Summe der Mitarbeiterziele ist das Cockpit-Jahresziel. Leere Eingaben
entfernen das jeweilige Jahresumsatzziel; 0 ist ein explizites Nullziel.
Monats-/Quartalsziele werden nicht verändert. Ohne konfiguriertes offenes
Geschäftsjahr wird beim Speichern das laufende Kalenderjahr angelegt, sofern
es keine bestehenden Geschäftsjahre überschneidet.

Serverseitige Rollenprüfung, mandantenisolierte Plattform-DB-Sessions,
Dezimalvalidierung und ein Formular-Revisionsvergleich schützen die Eingaben.
Serialisierbare Transaktionen verhindern doppelte Jahresziele bei parallelem
Anlegen. Bestehende doppelte Ziele oder Fremdwährungen blockieren die Maske,
statt still überschrieben zu werden. Nach dem Speichern lädt die UI die
Reports neu. Kein Schemawechsel erforderlich.

Lokal geprüft: 147 native .NET-Assertions für Reportprojektion, Rollen und
Eingaben; TypeScript-Prüfung und Chrome-Smoke-Test inklusive Speichern,
Wiederöffnen und Abbrechen der Zielmaske bestanden. Browser nutzt synthetische
API-Antworten; produktive DB-Persistenz und Rollout sind nicht live abgenommen.

```text
zeitanteil = vergangene_tage_im_gj / gesamttage_im_gj * 100
zielerreichung = umsatz_ytd / jahresziel * 100
pace = zielerreichung - zeitanteil
```

| Pace | Status |
|---:|---|
| ab +5 | Vor Plan |
| -5 bis +5 | Im Plan |
| -15 bis unter -5 | Rückstand |
| unter -15 | Kritisch, R-11 |

## KPI-Katalog

### Cockpit

1. Gewonnener Umsatz: `SUM(amount)` für gewonnen im Geschäftsjahr; Ampel grün
   über 90 % Ziel, rot unter 70 %.
2. Win Rate: gewonnen / (gewonnen + verloren) × 100; grün über 35 %, rot unter
   20 %.
3. Pipeline-Deckung: offene Pipeline / (Jahresziel − Umsatz YTD); grün über 3×,
   rot unter 2×.
4. Sales Cycle: Durchschnitt `closing_date - created_date` gewonnener Deals,
   Vergleich zum Vorquartal.
5. ARR: `SUM(amount / laufzeit_jahre)` bei aktivem Vertrag.
6. Neu vs. Bestand: Neukunde, wenn es der erste gewonnene Deal des Accounts ist.
7. Hängende Deals: offene Deals mit mehr als 30 Tagen seit letzter Aktivität;
   rot ab 10 Deals oder 100 T€.
8. Auslaufende Verträge: Anzahl und Summe bei Vertragsende in 90 Tagen; gelb
   bei 90 Tagen, rot bei 30 Tagen.

### Funnel und Team

- Conversion je Stufe aus der Stage-Historie.
- Pipeline je Stufe, je Pipeline getrennt.
- Gewichtete Pipeline über konfigurierbare Stufenwahrscheinlichkeiten.
- Verweildauer je Stufe.
- Verlustgründe inklusive Anteil ohne Grund.
- Termine und Anrufe je Mitarbeiter und Zeitraum.
- Touchpoints bis Abschluss je Pipeline.
- Lead-Response-Zeit nur in Arbeitszeit.
- Zielerreichung zusammen mit Pace.

### Analyse

Umsatz nach Branche, Produkt und Region, Churn Rate, durchschnittliche Zahl
verschiedener Produktkategorien je aktivem Account sowie die Cross-Selling-
Matrix. Branchen und Produkte werden auf Top 8 plus „Sonstige“ reduziert,
Regionen auf zweistellige PLZ-Bereiche gruppiert.
