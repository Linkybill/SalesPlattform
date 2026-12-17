# Aufgabenpaket für Luna · Persönlicher Einstieg in die Salesplattform

**13.12.2026 · Phase 1 · lokal umgesetzt, nicht ausgerollt**

Jeder Mitarbeiter mit Sales-Zugriff soll beim Öffnen sofort sehen, was heute ansteht, welche eigenen Kunden lange keinen Kontakt hatten und wie weit das persönliche Monatsziel entfernt ist. Auch die Leitung startet mit der eigenen Arbeit.

## Umsetzungsstand am 13.12.2026

Die drei persönlichen Ansichten sind lokal umgesetzt und im Menü vor die bisherigen Bereiche gesetzt. Die App-Wurzel startet mit „Mein Tag“; die bisherigen Pfade und Funktionen bleiben erhalten. Serverendpunkte begrenzen Kunden, Leads und Kennzahlen auf die aktuelle Mitgliedschaft, den aktiven Mandanten und eindeutige aktive CRM-Besitzerzuordnungen. Die Tagesliste nutzt die vorhandene Aufgabenplanung und das bestehende Feedback-/Zurückstellen-Verhalten.

Backend- und Frontend-Produktionsbuild sind erfolgreich. Erfolgreich ausgeführt wurden `node --test tests/ReportNavigation.test.mjs tests/RootUrls.test.mjs`, `node tests/TaskFeedbackBrowser.mjs`, `node tests/PersonalSalesWorkspaceBrowser.mjs` und `dotnet run --project tests/Reports/Reports.csproj --no-restore`. Letzterer schließt 645 synthetische Report- und Personal-Workspace-Prüfungen ein. Der neue Browserlauf prüft Tagesaktionen und Fortschritt, Kundendetails, Leadtrennung, Pagination, Beispielkennzahlen und 390/1440-Pixel-Layouts. Die vier synthetischen Bildschirmbelege: [Mein Tag](./belege/personal-sales-workspace-2026-12-13/01-mein-tag.png), [Neukunden-Gruppe](./belege/personal-sales-workspace-2026-12-13/02-neukunden-gruppe.png), [Meine Kunden](./belege/personal-sales-workspace-2026-12-13/03-meine-kunden.png) und [Meine Zahlen](./belege/personal-sales-workspace-2026-12-13/04-meine-zahlen.png). Der Browserlauf prüft weder echte Benutzer-/Mandantenwechsel noch die Datenbankberechtigungen im laufenden Backend; dafür ist die isolierte Server-/Rollenabnahme noch offen.

Es wurde nichts ausgerollt und es wurden keine CRM-Daten, produktiven Ziele, Rollen oder Aufgabenregeln verändert. Ein persönliches Monatsziel für gewonnene Abschlüsse und eine Termin-zu-Abschluss-Quote sind in der bestehenden Datenbasis nicht verlässlich verfügbar; die UI weist diese Werte deshalb als nicht verfügbar aus. Die Lead-Berechtigung „Klären“ bleibt ohne Datenabruf gesperrt.

**Mein Tag → Meine Kunden → Meine Zahlen → Meine Aufgaben → Arbeit → Steuerung → …**

## Auftrag und Reihenfolge

Setze die drei persönlichen Ansichten in der gezeigten Reihenfolge um. Alle bisherigen Menüs bleiben dahinter erreichbar. So können Mitarbeiter bei Bedarf weiter mit den vertrauten Listen arbeiten. Über das Zusammenlegen oder Entfernen einzelner Punkte entscheiden wir nach der ersten Nutzung separat.

### Was für Phase 1 feststeht

- „Mein Tag“ ist die neue Startseite. Für alle vier Sales-Rollen gilt dieselbe Reihenfolge. Inhalt und Aktionen richten sich nach der angemeldeten Person, ihrem Mandanten und ihren Rechten.
- „Meine Kunden“ enthält ausschließlich eigene Bestandskunden, aufsteigend nach letztem Kontakt. „Meine Leads“ enthält ausschließlich eigene Leads. Das gilt auch für Suche, Zähler und Detailansichten.
- „Meine Zahlen“ zeigt persönliche Ergebnisse. Bestehende Teamberichte, gespeicherte Layouts, Filter, Aufgabenverteilung und CRM-Prozesse bleiben erhalten.

### In dieser Reihenfolge liefern

| Schritt | Arbeitspakete | Vorführbares Ergebnis |
| --- | --- | --- |
| 1 | L01–L02 | Menü und persönlicher Datenzugriff funktionieren für zwei getrennte Benutzer. |
| 2 | L03–L05 | Ein Mitarbeiter arbeitet seine Tagesliste ab, stellt eine Aufgabe zurück und sieht den aktualisierten Fortschritt. |
| 3 | L06–L07 | Er findet den am längsten unkontaktierten Kunden, öffnet die Akte und wechselt separat zu seinen Leads. |
| 4 | L08–L09 | Er kann Zielstand, Wochenaktivität und Monatsabschlüsse anhand eigener Daten nachvollziehen. |
| 5 | L10 | Abnahme mit Testdaten, Nachweise für Rechte, bisherige Menüs und mobile Nutzung. |

### So ist die Vorlage zu lesen

Quelle ist `Salesplattform.docx` mit vier Abbildungen. Die Überschriften, Bedienelemente und Anordnung sind die Gestaltungsvorlage. Zahlen, Namen, Termine und Farben einzelner Beispiele liefern keine Geschäftsregeln. Bei der gemischten Tabelle in Bild 3 gilt der eindeutige Text zur Trennung. Die Unteransicht „Meine Leads“ und die unten als Vorschlag gekennzeichneten Details sind Arbeitsannahmen für die erste Fassung.

## L01 · Hauptmenü und Startseite

**Ergebnis** — Die drei persönlichen Bereiche stehen im bestehenden Kopf der Anwendung ganz links. Jede alte Adresse öffnet weiterhin ihre bisherige Seite.

| Platz | Menüpunkt | Pfad relativ zur App-Basis | Sichtbarkeit |
| --- | --- | --- | --- |
| 1 | Mein Tag | `/my-day` | Alle Sales-Rollen |
| 2 | Meine Kunden | `/my-customers` | Alle Sales-Rollen |
| 3 | Meine Zahlen | `/my-numbers` | Alle Sales-Rollen |
| 4 | Meine Aufgaben | `/my-tasks` | Wie bisher |
| 5 | Arbeit | `/worklist` | Wie bisher |
| 6 | Steuerung | `/reports` | Wie bisher |
| 7 | Teams | `/teams` | Wie bisher |
| 8 | CRM-Benutzerzuordnung | `/owner-mappings` | Mandantenadmin |
| 9 | Verteilregeln | `/task-goal-profiles` | Wie bisher |
| 10 | Aufgabenfilter | `/task-rules` | Mandantenadmin |
| 11 | Import | `/import` | Mandantenadmin |
| 12 | Usage | `/usage` | Mandantenadmin |
| 13 | Reportseite gestalten | `/settings/dashboard` | Mandantenadmin |
| 14 | Jobs | `/jobs` | Mandantenadmin, Plattform |

Die Pfade sind umgesetzt. Die Plätze beziehen sich auf das vollständige Menü. Bestehende Rollenprüfungen und `tenantAdminOnly` bleiben bestehen. Die Plattform hängt „Jobs“ selbst an. Kein zweiter Eintrag. Den Vertriebschat und seinen Direktlink `/strategy` unverändert lassen.

### Umsetzung und Abnahme

- In `frontend/src/salesRoutes.tsx` die drei Routen voranstellen. `canonicalSalesEntryPath` setzt nur die App-Wurzel auf „Mein Tag“. `resolveSalesRoute` muss insbesondere `/my-tasks` künftig ausdrücklich erkennen. Heute fällt diese Adresse auf den Standard zurück.
- `main.tsx` und `App.tsx` für Root, Mandantenpräfix, Direktaufrufe und Browserhistorie prüfen. Query und Hash erhalten. Auth-Callback, Report-Unterseiten und bisherige Sonderfälle unverändert lassen.
- Genau einen Menüpunkt als aktiv markieren. Auf schmalen Geräten die Reihenfolge auch bei eingeklapptem Menü erhalten. Keine Umgruppierung der alten Punkte in Phase 1.

## L02 · Persönliche Daten und Berechtigungen

**Ergebnis** — Jeder der drei Einstiege zeigt nur Daten der angemeldeten Person im aktiven Mandanten. Der Server prüft diese Grenze vor Suche, Zählung, Sortierung, Seitenwechsel, Detailabruf und jeder Änderung.

### Wer darf was sehen?

| Kontext | Fachliche Auswahl |
| --- | --- |
| Zugang | Bestehende Policy `sales-access` für `sales-user`, `sales-manager`, `sales-management` und `sales-backoffice`. Mandantenadministration allein schaltet keine persönlichen Daten frei. |
| Mein Tag | Aktuelle Mitgliedschaft und ihre persönlichen Zuweisungen. Bereits zulässige Vertretungen kennzeichnen. Keine Übernahme der allgemeinen Arbeitsliste oder des Aufgabenpools. |
| Meine Kunden | Der aktuelle CRM-Besitzer des Kunden ist der Person eindeutig zugeordnet. Eine zugewiesene Aufgabe allein genügt dafür nicht. |
| Meine Leads | Maßgeblich ist der Besitzer des Leads. Eine Verknüpfung zu einem eigenen Kunden erteilt kein Recht auf einen fremden Lead. |
| Meine Zahlen | Nur Datensätze der eigenen CRM-Besitzer je Kennzahl. Keine Teamwerte als Ersatz. Bestehende fachliche Freigaben für Belege und Details respektieren. |

### Besitzerzuordnung für die erste Fassung

Vorschlag für Kunden, Leads und Zahlen ist die explizite, eindeutige Zuordnung zwischen aktiver Mitgliedschaft und aktivem CRM-Besitzer. Mehrere gültige Besitzer derselben Person zulassen. Je Datensatz nur einmal zählen. Inaktive, gelöschte, widersprüchliche oder nur aus Namen vermutete Zuordnungen ausschließen. Reine Vertretungen getrennt behandeln und aus persönlichen Leistungszahlen heraushalten.

`OwnerMappingService.RoutingAsync` und `ResolveOwnerIdsAsync` unterscheiden sich. Letztere Methode kann auch einen E-Mail-Treffer liefern. Für die neuen Ansichten die gewählte Zuordnungsregel zentral und nachprüfbar anwenden. Bestehende Arbeitslistenrechte bleiben unberührt.

### Fehlerfälle zur Abnahme

- Ohne eindeutige Zuordnung erscheint „Keine eindeutige CRM-Zuordnung. Bitte die Mandantenadministration kontaktieren.“ Eigene direkt zugewiesene Aufgaben bleiben verfügbar. Bei Teilausfällen nur gültige Zuordnungen verwenden und die Einschränkung anzeigen.
- Rollen-, Benutzer- und Mandantenwechsel verwerfen alte Antworten, Auswahlen, Entwürfe und zwischengespeicherte Daten. Eine Sitzungsverlängerung derselben Person erhält die Eingaben.
- Geänderte Besitzer, entzogene Zuweisungen und fremde IDs dürfen keine alten Details oder Aktionen mehr freigeben. Manipulierte Filter und Direktlinks mit zwei Benutzern und zwei Mandanten testen.

## L03 · Mein Tag

**Ergebnis** — Beim Einstieg sieht der Mitarbeiter die nächste sinnvolle Aufgabe und den Tagesfortschritt. Das Datum oben rechts stammt aus dem aktuellen Arbeitstag.

*Bild 1 aus Salesplattform.docx · Startansicht mit persönlicher Tagesliste.*

### Aufbau

- Links stehen die Gruppen aus L04. Rechts folgen „X von Y erledigt“, Fortschrittsbalken, „Nächste Aufgabe →“ und die Filter „Alle“, „Bestandskunden“, „Neukunden“, „Überfällig“. Standard ist „Alles heute“ mit „Alle“.
- Jede Karte zeigt Status oder Dringlichkeit als Text, Aufgabenart, Firma oder Lead, Anlass, Kontakt und Fälligkeit, soweit vorhanden. Beispiele für Anlässe sind ein offenes Angebot und das Alter des letzten Kontakts. Die Aktionen stehen direkt darunter.
- Gruppenauswahl und Schnellfilter zusammen anwenden. „Überfällig“ zeigt nur offene Einträge mit überschrittener Fälligkeit. Bestandskunden nach L07 erkennen. „Neukunden“ erfasst Akquise ohne Bestandsbezug. Unklare Fälle bleiben unter „Alle“ sichtbar. Nachfassen ist für beide Klassen möglich.
- „Nächste Aufgabe“ fokussiert die nächste offene, verfügbare Karte in der gefilterten Reihenfolge, auch über Seitengrenzen. Sie löst keine Änderung aus. Ohne Treffer ist die Schaltfläche deaktiviert. Zwischen „Heute nichts offen“ und „Keine Treffer für diesen Filter“ unterscheiden.

## L04 · Aufklappbare Aufgabenlisten

**Ergebnis** — Ein Klick auf eine Gruppe zeigt ihre Unterlisten und die zugehörigen Aufgaben. Die Auswahl ist per Tastatur bedienbar. Screenreader geben den aktiven Eintrag, den Zähler und den aufgeklappten Zustand wieder.

*Bild 2 aus Salesplattform.docx · „Neukunden“ geöffnet, „Leads qualifizieren“ ausgewählt.*

| Reihenfolge | Unterlisten und Zuordnung |
| --- | --- |
| Alles heute | Alle persönlichen Tagesaufgaben, jede Aufgabe genau einmal. Auch bei leerem Tag sichtbar. |
| Neukunden | Inbound-Anfragen → Leads qualifizieren → Reaktivierung → Kaltakquise. |
| Nachfassen | Unterlisten nach Aufgabenfiltern. Vorschläge sind Angebote, Wiedervorlagen und offene Deals. |
| Bestand | Unterlisten nach Aufgabenfiltern. Vorschläge sind Account Care, Verlängerungen und weiterer Bestandskontakt. |
| Klären | Wie im Bild mit Schloss und Hinweis „Lead“. Ohne bestätigte Freigabe gesperrt, ohne Fallzahlen oder Datenabruf. |

### Zuordnung und Zähler

- Jede Aufgabe hat genau eine Gruppe und Unterliste. Stabile Filtercodes und fachliche Merkmale verwenden. `DEFAULT-COLD-CALL` gehört zu Kaltakquise, `DEFAULT-REACTIVATION` zu Reaktivierung, `MIG-R-16-offer-customer` zu Nachfassen und `DEFAULT-RENEWAL` zu Bestand.
- Für „Inbound-Anfragen“ eine verlässliche Herkunft prüfen. Fehlt sie, bleibt die Aufgabe unter der sachlich passenden Unterliste sichtbar. Für unbekannte Regeln und `crm:unruled` eine Auffangliste „Weitere Aufgaben“ nur bei Bedarf anzeigen.
- Leere Unterlisten und Gruppen ausblenden. Bei entfallener Auswahl auf die übergeordnete Gruppe oder „Alles heute“ wechseln. Auswahl und Aufklappen dürfen keine Aufgabe verändern.
- **Abnahme mit Beispieldaten** — 2 + 4 + 2 + 10 ergeben 18 Neukundenaufgaben. Mit 7 unter „Nachfassen“ und 5 unter „Bestand“ sind es 30. Wiederholte Beziehungen zu derselben Aufgabe erhöhen keinen Zähler. Zwei verschiedene Aufgaben zur selben Firma bleiben zwei Aufgaben.

## L05 · Fortschritt und Aktionen

**Ergebnis** — Tageszähler, Karten und Fortschritt stimmen nach jeder erfolgreichen Aktion und nach erneutem Laden überein.

### Vorschlag für die Tagesberechnung

1. Einen gemeinsamen Stichtag auf dem Server verwenden. Die Aufgabenplanung rechnet in `Europe/Berlin`. Verfügbare offene Aufgaben mit Fälligkeit bis Tagesende, überfällige Altaufgaben und verfügbare Aufgaben ohne Fälligkeit aufnehmen. `AvailableFrom` und `SnoozedUntil` beachten. Noch gesperrte oder erst später fällige Aufgaben auslassen.
2. Heute abgeschlossene Aufgaben derselben Person aus dem jeweils führenden Status ergänzen. Regelaufgaben folgen dem lokalen Abschluss, CRM-Aufgaben dem dafür vorgesehenen Abschlussstand. Stornierungen und Verschiebungen sind keine Abschlüsse.
3. Der Nenner ist offen plus heute erledigt. Die Gruppen zählen dieselbe Tagesmenge. Das Kartenfeld zeigt zunächst offene Aufgaben. Erledigte Aufgaben sind über den Fortschritt einsehbar. Bei Gruppen mit Abschlüssen zusätzlich den offenen Anteil nennen. Filter wirken nur auf die Karten. Bei leerem Tag keinen Prozentwert berechnen.
4. Sortiervorschlag für offene Karten ist `PriorityScore` absteigend, danach früheste Fälligkeit, älteste Zuweisung und stabile ID. Keine neue Bewertungs- oder Verteilregel einführen.

### Bedienung pro Karte

| Aktion | Erwartetes Verhalten |
| --- | --- |
| Anrufen | Nur mit freigegebener, wählbarer Nummer einen geprüften `tel:`-Link anbieten. Fehlt sie, den Grund anzeigen. Der Klick allein zählt weder als Gespräch noch als Erledigung. |
| Erledigt | Bei `canGiveFeedback` den vorhandenen Abschluss mit Pflichtkommentar öffnen. Erst nach erfolgreichem Speichern zählen. Bei Regelaufgaben den vorgesehenen Bearbeitungsweg erklären und, wenn vorhanden, den CRM-Link anbieten. |
| Rückfrage | Bestehende Funktion erhalten. Text ist erforderlich, die Aufgabe bleibt offen. Bei Fehler Text und Anfrage-ID für denselben Versuch erhalten. |
| Morgen | Nur für serverseitig erlaubte, offene Vorgänge. Auf den nächsten Kalendertag um 09.00 Uhr im bestehenden Arbeitskalender zurückstellen. Karte verschwindet heute und erscheint ab dem gespeicherten Zeitpunkt wieder. |

Nach erfolgreichem Speichern Karten, Zähler und Fortschritt gemeinsam aktualisieren. Beim Laden und Speichern einen Status zeigen. Fehler erklären und einen erneuten Versuch ermöglichen. Bei einer offenen Eingabe darf eine Hintergrundprüfung keinen Text verwerfen.

**Abnahme** — Bei 12 von 30 sind 18 offen und 40 % erledigt. Nach einem Abschluss stehen 13 von 30, nach „Morgen“ für eine weitere Karte 13 von 29. Rückfrage und abgelehnte Aktionen ändern nichts. Doppelklick, Wiederholung nach Verbindungsfehler und zwischenzeitlicher Rechteentzug dürfen keine zweite Buchung ergeben.

## L06 · Meine Kunden und Meine Leads

**Ergebnis** — „Meine Kunden“ öffnet direkt die Bestandskundenliste. Der vorgeschlagene zweite Reiter „Meine Leads“ hat eine eigene Liste, URL und Suche. Beide bleiben unter demselben Hauptmenüpunkt.

*Bild 3 aus Salesplattform.docx · Vorlage für Tabelle und Akte. Die gemischten Zeilen und die Beispielsortierung werden korrigiert.*

### Was gegenüber Bild 3 anders ist

- Unter `/my-customers` zwei klar getrennte Reiter „Bestandskunden“ und „Meine Leads“ anbieten. Vorschlag für den Direktlink zur Leadliste ist `/my-customers/leads`. Zurück, Vorwärts und Neuladen erhalten die gewählte Liste.
- „Alle“ meint immer die aktive Liste. „Ohne nächsten Schritt“ zeigt und zählt nur Einträge dieser Liste. „Neukunden“ und „Pipeline“ dürfen keine Leads oder reinen Verkaufschancen in den Kundenbestand holen. In Phase 1 entfallen diese beiden gemischten Filter.
- Suche oben rechts nach Firma oder Kontakt. Status, letzter Kontakt und nächster Schritt bilden mit der Firma die vier Spalten. Aktivierte Zeile markieren und die passende Akte darunter öffnen. Beim Listenwechsel Suche, Auswahl, Detailantwort und Seitenposition sauber trennen.

## L07 · Datenregeln für Listen und Akten

**Ergebnis** — Auch ohne offene Aufgabe ist jeder berechtigte Bestandskunde auffindbar. Die Kunden mit dem ältesten Kontakt stehen oben. Beim Öffnen der Akte bleibt der Tabellenkontext erhalten.

### Welche Datensätze gehören hinein?

| Fall | Regel für die Anzeige |
| --- | --- |
| Bestandskunde | Aktiver, nicht gelöschter `SalesCustomer` mit eigenem `OwnerId` und mindestens einem zugehörigen, nicht gelöschten `SalesDeal` mit `Status == "won"`. Wie in `TaskRuleRelations.cs`. Pro Kunde genau eine Zeile, auch bei mehreren Gewinnen und offenen Angeboten. |
| Interessent oder Angebot | Eine Firma mit nur offenen oder verlorenen Deals ist kein Bestandskunde. Ein Angebot darf als Zusatzinformation in der Akte erscheinen. Es bildet keine eigene Kundenzeile. |
| Lead | Nur eigene, aktive und nicht gelöschte `SalesLead`-Datensätze. Bei Verknüpfungen bleibt der Lead eine eigene Entität. Kein automatisch aus einer Firma oder einem Deal erzeugter Lead. Konvertierte Leads entsprechend dem vorhandenen CRM-Status prüfen. |
| Sortierung | Letzten Kontakt aufsteigend sortieren, dann Firmenname und stabile ID. Vorschlag für beide Listen ist „Noch nie kontaktiert“ vor dem ältesten bekannten Datum. Den tatsächlichen Zeitpunkt vor der Seiteneinteilung verwenden. |

### Wie wird eine Akte gebildet?

- Den letzten Kontakt nachvollziehbar aus `LastContactAt` und zulässigen bereits stattgefundenen Terminen ermitteln. Die Kontaktlogik in `SalesSourceReports.cs` abgleichen. Zukünftige oder ausgefallene Termine und vergebliche Anrufe zählen dabei nicht. Relatives Alter und konkretes Datum zugänglich machen.
- Als nächsten Schritt die früheste noch offene, berechtigte Aufgabe oder den nächsten gültigen Termin mit Datum zeigen. Überfälliges hervorheben. Fehlt ein datierter Schritt, „Kein nächster Schritt“ anzeigen und im entsprechenden Filter zählen.
- Für die Auswahl Initialen, Firma, Ansprechpartner, Funktion und „Anrufen“ anbieten, soweit diese Daten vorliegen. „Verlauf“ zeigt die jüngsten Ereignisse zuerst. „Offen“ zeigt Aufgaben, Termine und Angebote mit Datum, Nummer, Betrag und Währung, soweit vorhanden.
- Jede Beziehung in der Akte auf Sichtbarkeit prüfen. `SalesCustomer` besitzt im aktuellen Modell kein eigenes Telefonfeld. Eine Nummer nur über einen eindeutig zugehörigen und lesbaren Kontakt ermitteln. Ohne verlässliche Quelle bleibt „Anrufen“ deaktiviert.

**Abnahme** — „Nie“, vor 61 Tagen, vor 47 Tagen, vor 9 Tagen, gestern. Die Sortierung bleibt auch nach Suche und Seitenwechsel stabil. Ein Kundenwechsel kann keine verspätete Antwort der vorherigen Akte einblenden.

## L08 · Meine Zahlen und Ziel-Pace

**Ergebnis** — Der Mitarbeiter erkennt für den aktuellen Monat, wie viele Abschlüsse erreicht sind, wo er heute stehen sollte und wie viel noch fehlt. Darunter folgen die beiden Reihen aus L09.

*Bild 4 aus Salesplattform.docx · Monatsziel, Soll-Markierung und sechs persönliche Kennzahlen.*

### Berechnungsvorschlag für den aktuellen Monat

- Für ein positives persönliches Monatsziel in Abschlüssen den Balken mit Ist geteilt durch Ziel füllen. Die Markierung „Soll heute“ steht beim Anteil der bis einschließlich heute verstrichenen Arbeitstage an allen Arbeitstagen im Monat. Wochenenden und Feiertage gemäß Arbeitskalender berücksichtigen. Resttage ab morgen zählen.
- Die Differenz beider Anteile in Prozentpunkten steuert den Statustext. Bestehende Pace-Schwellen fachlich abgleichen und konfiguriert verwenden. Bei Übererfüllung den Balken begrenzen und die tatsächliche Zahl zeigen. Restabschlüsse sind mindestens null.
- Für die Terminprognose die Restabschlüsse durch die persönliche **Termin-zu-Abschluss-Quote** teilen und auf ganze Termine aufrunden. Nur bei belastbarer, positiver Quote mit bekanntem Zeitraum anzeigen. Die Angebotsquote unten misst einen anderen Übergang.
- Ohne Ziel bleiben die tatsächlichen Abschlüsse sichtbar. „Kein Monatsziel hinterlegt“ ersetzt den Vergleich. Ohne Kalender oder Datenbasis die jeweils fehlende Berechnung erklären. Umsatzvorgaben und Aufgabenlimits bleiben getrennt. Bei erreichtem Ziel entfällt die Prognose.

## L09 · Die sechs persönlichen Kennzahlen

**Ergebnis** — Jede Kachel zeigt den richtigen Zeitraum, eine verständliche Einheit und die Datenbasis. Ein Mitarbeiter kann die Werte über eine kurze Erklärung und berechtigte Einzelnachweise nachvollziehen.

### Aktivität diese Woche

| Kachel | Berechnung und Vergleich |
| --- | --- |
| Anrufe | Eindeutige eigene Anrufaktivitäten der laufenden Kalenderwoche bis jetzt. Vorschlag für „Vorwoche“ ist die vollständige vorherige Kalenderwoche, mit Datumsbereich beschriftet. Mehrere Relationen zu einem Anruf zählen einmal. |
| Gespräche erreicht | Qualifizierte Gespräche aus genau diesen Anrufen. Bestehende Gesprächslogik mit Verbindungsstatus und konfigurierter Mindestdauer verwenden. Erreichbarkeit = erreicht / Anrufe. |
| Termine vereinbart | Eigene, in der Woche neu angelegte Termine nach `SourceCreatedAt`. Maßgeblich ist die Vereinbarung, auch wenn der Termin erst später stattfindet. Verschieben erzeugt keinen zweiten Termin. Persönliches Wochenziel nur mit passender Zielart anzeigen. |

### Pipeline und Ergebnis

| Kachel | Berechnung und Vergleich |
| --- | --- |
| Offene Angebote | Anzahl und Volumen aktuell offener eigener Angebotsbelege gemäß bestehender Statuslogik. Einen offenen Deal in der Angebotsstufe nicht zusätzlich zählen. |
| Abschlüsse Monat | Gewonnene eigene Deals mit Abschlussdatum `ClosingAt` im aktuellen Monat, Anzahl und Summe der Beträge. Dieselbe Anzahl steht oben im Zielbalken. |
| Abschlussquote | „Angebot zu Auftrag“. Vorschlag ist der Anteil der im Monat ausgestellten eigenen Angebote, für die bis heute mindestens ein gültiger Auftrag über `OfferId` nachweisbar ist. Ein Angebot mit zwei Aufträgen zählt einmal. Zeitraum und Bezugsmenge nennen. |

### Einheitliche Regeln

- Zeiten serverseitig gegen lokale Tages-, Wochen- und Monatsgrenzen prüfen. Wochenbeginn ist Montag. Beginn einschließlich, Folgeperiode ausschließlich. Für den ersten Stand die Berliner Geschäftszeit der Aufgabenplanung verwenden. Abweichenden Arbeitskalender bei der Umsetzung abgleichen.
- Ziele aus `SalesTarget` und `SalesTargetPeriod` auf passende Zielart, Besitzer, Gültigkeit und Einheit prüfen. Fehlende Zielarten als Lücke melden. Keine Aufgabenmenge in eine Abschlussvorgabe umrechnen.
- Null ist ein messbarer Wert. Ohne Nenner, bei fehlender Zuordnung oder unvollständiger Datenbasis „Nicht berechenbar“ mit Grund anzeigen. Verschiedene Währungen getrennt ausweisen. Stand der verwendeten Daten anzeigen. Keine produktiven Beispielwerte einbauen.

## Technische Übergabe an Luna

**Umsetzung** — Vorhandene Services nutzen. Persönliche Abfragen auf die aktuelle Mitgliedschaft und ihre zulässigen Besitzer begrenzen. Die in L01 und L06 genannten Pfade sind eingerichtet.

### Tagesliste und Aktionen

- `backend/Services/SalesTaskPlanningService.cs` und `SalesTaskPlanningEndpoints.cs` liefern bereits `GET /api/sales-tasks/mine/overview`. `MineAsync` enthält auch geplante und zurückgestellte Einträge. Für „Mein Tag“ eine eigene Projektion mit Verfügbarkeit, Priorität, Gruppe, Unterliste, Kundenklasse, Aktionsrechten und Tageszählern erstellen. Der bestehende Aufruf für „Meine Aufgaben“ behält seine Bedeutung.
- `frontend/src/MySalesTasksPage.tsx` enthält Karten, Suche und Kommentardialog. Gemeinsam nutzbare Teile herauslösen. Für Abschluss und Rückfrage `POST /api/sales-tasks/mine/{id}/feedback` und `SalesTaskFeedback.cs` beibehalten. `requestId`, `action` und `text` wie bisher verwenden. Ein erfolgreicher lokaler Vermerk bestätigt noch keine CRM-Übertragung.
- **Achtung bei „Morgen“** — Die ausgegebene `id` ist die Zuweisung. `WorkItemId` ist mit `JsonIgnore` ausgeblendet. `POST /api/worklist/{workItemId}/snooze` erwartet die Vorgangs-ID und prüft Arbeitslistenrechte. Vorschlag ist `POST /api/sales-tasks/mine/{id}/snooze` mit erneuter Prüfung der eigenen Zuweisung und der zulässigen Aktion. Vorgang serverseitig auflösen, Zeitberechnung, Ereignis und Audit aus `WorklistService.cs` wiederverwenden. Bei verweigerter Aktion keine Ersatzmutation ausführen.

### Listen, Akten und Zahlen

| Vorgeschlagene persönliche Abfrage | Antwort |
| --- | --- |
| `GET /api/me/customers` und `GET /api/me/leads` | Getrennte, serverseitig gefilterte Seiten mit Suche, Gesamtzahl und Anzahl ohne nächsten Schritt. |
| Jeweils `GET …/{id}` | Nur lesbare Akte mit Kontakt, Verlauf und offenen Vorgängen. Keine Einzelabfrage pro Tabellenzeile. |
| `GET /api/me/numbers` | Stichtag, Datenstand, Zeiträume, Ist, Ziel, Einheiten, Berechnungsgrundlagen und Gründe für fehlende Werte. |

`SalesReportService.cs`, `SalesProcessReports.cs` und `SalesReportEvidence.cs` fachlich wiederverwenden. `/api/reports/dashboard` liefert breitere Daten als die persönliche Sicht. Keine Mandantenberichte im Browser nachträglich auf Personen einschränken. Daten aus der lokalen Sales-Datenbank lesen. Bestehende Jobs, Mandanteneinstellungen und CRM-Schreibwege bleiben unverändert.

### Offene fachliche Entscheidungen

1. Welche Berechtigung meint „Lead“ bei „Klären“? Bis zur Zuordnung bleibt der Eintrag gesperrt. Weder Aufgabenrolle noch CRM-Objekt „Lead“ als Berechtigung verwenden.
2. Welcher verbindliche Herkunftswert kennzeichnet „Inbound“? Aktuell dient `SalesLead.Source` als Kennzeichen; sonstige Fälle bleiben über ihre Regel/als „Weitere Aufgaben“ auffindbar. Die Zuordnung der gespeicherten Regeln zu Nachfassen und Bestand fachlich bestätigen.
3. Wo werden Monatsziel in Abschlüssen, Terminwochenziel und die historische Terminquote gepflegt? Die Oberfläche zeigt vorhandene, eindeutig passende Ziele. Ohne passende Zielart bzw. belastbare Quote erklärt sie, warum Zielvergleich oder Terminprognose nicht verfügbar sind.

## L10 · Abnahme und Lieferumfang

**Ergebnis** — Luna liefert die Änderungen mit reproduzierbaren Prüfungen, Screenshots der vier Vorlagenzustände und einer kurzen Liste der offenen fachlichen Entscheidungen. Nur synthetische Testdaten verwenden.

### Abnahmeszenarien

| Nr. | Testfall | Erwartetes Ergebnis |
| --- | --- | --- |
| 01 | Mitarbeiter und Mandantenadmin mit Sales-Zugriff öffnen die App über Root und Mandantenpfad. | Beide starten auf „Mein Tag“. Die bisher erlaubten Menüs folgen ab Platz 4. Alte Links, Chat, Jobs und Zurück/Vorwärts funktionieren. |
| 02 | A und B haben je eigene Kunden, Leads, Aufgaben und Abschlüsse. A ist zusätzlich Manager. | A sieht in allen drei neuen Ansichten nur eigene Daten. B und ein fremder Mandant bleiben auch in Zählern und Direktabrufen ausgeschlossen. Alte Teamberichte funktionieren weiter. |
| 03 | A hat zwei gültige Besitzer, eine widersprüchliche Zuordnung und danach keine. | Gültige Daten erscheinen einmal. Der Konflikt gibt keine Daten frei. Ohne gültige Zuordnung erscheint der Hinweis aus L02. |
| 04 | „Leads qualifizieren“ aus L04 öffnen. Danach eine eigene CRM-Aufgabe ohne Regel abschließen. | 4 Leadaufgaben. Fortschritt folgt L05. Rückfragen bleiben offen. Fehlgeschlagene Aktionen behalten den Entwurf. Regelaufgaben lassen sich nicht manuell abschließen. |
| 05 | „Morgen“ wählen, neu laden und den Testzeitpunkt auf den Folgetag setzen. | Heute ausgeblendet, ab dem gespeicherten Zeitpunkt einmal sichtbar. Kein zusätzlicher Abschluss. Auch über Monatswechsel und Zeitumstellung prüfen. |
| 06 | Kunde mit zwei Gewinnen, Interessent, Lead und fremder Kunde haben denselben Suchbegriff. | Ein Bestandskunde und separat ein eigener Lead. Keine zweite Zeile durch mehrere Deals. Ältester Kontakt zuerst. Folgeaktion, Verlauf und Leerzustand stimmen. |
| 07 | 84 Anrufe, 31 Gespräche, 3 von 6 Abschlüssen, 12 von 20 Arbeitstagen verstrichen. | Gerundet 37 % Erreichbarkeit, 50 % Zielerreichung, Soll 60 %, Abstand −10 Prozentpunkte, 3 Abschlüsse in 8 Arbeitstagen offen. |
| 08 | 3 Angebote, 2 Aufträge zum selben Angebot. Terminquote fehlt. | Angebotsquote rund 33 %. Keine Terminprognose. Mit separat belegter Terminquote von exakt einem Drittel ergeben 3 Restabschlüsse rund 9 Termine. |
| 09 | 390 und 1440 Pixel Breite, beide Farbschemata, Tastatur, langsame Antwort und Benutzerwechsel. | Mobil stehen Gruppen über den Karten und Kennzahlen untereinander. Aktionen bleiben erreichbar. Fokus und Status sind ohne Farbe erkennbar. Ein Tokenwechsel erhält Eingaben, ein Benutzerwechsel löscht sie. |

### Nachweise vor Übergabe

- `tests/ReportNavigation.test.mjs` auf die neue Startseite und die vollständige Reihenfolge erweitern. `tests/RootUrls.test.mjs`, `tests/TaskFeedbackBrowser.mjs` und `tests/PersonalSalesWorkspaceBrowser.mjs` als Regression ausführen. Browserfälle für Tagesliste, getrennte Akten und Zahlen aufnehmen.
- Unter Windows `npm --prefix frontend run build` ausführen. Prüffälle in `tests/TaskGoalProfiles`, `tests/TaskRules` und `tests/Reports` ergänzen. Jeweils mit `dotnet run --project` und Projektpfad starten. Ergebnisse und offene Datenlücken protokollieren.
- Nach Umsetzung den Status in `docs/ki` aktualisieren. Abnahme, Veröffentlichung und spätere Menübereinigung getrennt festhalten. Keine automatische Änderung produktiver Einstellungen.

### Lokaler Prüfnachweis und Grenzen

- Backend: `dotnet build backend/SalesPlattform.Backend.csproj --no-restore` erfolgreich, 0 Fehler; NU1903 bleibt als Paketwarnung zu `Microsoft.Bcl.Cryptography` 10.0.2 bestehen.
- Frontend: `npm run build` in `frontend` erfolgreich; Vite meldet den bestehenden Größenhinweis für den JavaScript-Chunk über 500 kB.
- Navigation: 13 Prüfungen in `ReportNavigation.test.mjs` und `RootUrls.test.mjs` bestanden. Bestehende Aufgabenrückmeldung: nativer Browserlauf bestanden.
- Persönliche Ansichten: nativer Browserlauf mit synthetischen Antworten bestanden; die vier PNG-Belege sind in `docs/ki/belege/personal-sales-workspace-2026-12-13/`.
- Die Abnahmeszenarien mit zwei echten Memberships, Rollen-/Mandantenwechsel und gegensätzlichen CRM-Besitzerzuordnungen sind noch nicht im isolierten Backend-/Datenbanklauf nachgewiesen. Die Browserfixture simuliert den Client-API-Vertrag; sie ersetzt diese Rechteabnahme nicht.
- Die vorhandene `TaskGoalProfiles`-Suite scheitert bereits beim ersten Profilspeichern, weil ihre Testfixture die vorausgesetzten gespeicherten Aufgabenregeln nicht anlegt. Die `TaskRules`-Suite konnte nicht starten, da die erforderliche lokale PostgreSQL-Testdatenbank unter `127.0.0.1:55441` nicht erreichbar war. Keine dieser beiden Suiten wird als bestanden gewertet.
- `dotnet restore` meldet die vorhandene Sicherheitswarnung NU1903 für `Microsoft.Bcl.Cryptography` 10.0.2. Diese Umsetzung ändert keine Paketversion.
- Der vorhandene Arbeitskalender wird für Feiertage und Soll-Arbeitstage verwendet; Kalenderzeitzone und Aufgabenplanung sind derzeit auf Berliner Geschäftszeit ausgerichtet.
- Kein Deployment. Menübereinigung bleibt wie vereinbart ein eigener späterer Auftrag.
