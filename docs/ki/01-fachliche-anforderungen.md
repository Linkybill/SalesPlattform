# Fachliche Anforderungen

## Abgleich 02.12.2026: Aufgabensteuerung

Verbindliche Gesprächsentscheidungen: Nur bestehende Filterregeln erzeugen Aufgaben; Rollen gehören an Mitarbeiter und Profile, nicht an Filter. Profile referenzieren Filter und begrenzen neue Tageszuweisungen sowie offenen Bestand. Zeitraumziele wählen betroffene Rollen und haben Vorrang. Offene verteilbare Filteraufgaben dieser Mitarbeiter gehen bei Prioritätswechsel in den Pool zurück und werden neu verteilt; keine Zurückstellung als eigener Aufgabenstatus. CRM-gebundene Bestandskundenaufgaben und erledigte Aufgaben bleiben ausgenommen. Keine Eskalationslogik beauftragt. Vollständige historische Zuweisungsherkunft ist ein offener Vorschlag, noch nicht implementiert. Aktueller Ablauf: [Rollen und Ansichten](04-rollen-ansichten-und-berechtigungen.md).

## Kontextabgleich 30.11.2026

Regelaufgaben werden durch Sales geführt; Filtertreffer und Fallschlüssel bestimmen ihren Lebenszyklus. Unterschiedliche Regeln dürfen gleichzeitig Aufgaben am selben Ziel erzeugen. Nicht regelbasierte Aufgaben unterstützen feldweisen CRM-Abgleich, Abschluss mit Kommentar und Rückfrage. Der Status-/Zuständigkeitsabgleich läuft alle fünf Minuten auf importierten Daten. Erledigte Aufgaben bleiben historisch erhalten. Details: [Projektkontext](00-projektkontext.md).

## Kuchendiagramme nach Benutzerkorrektur (09.10.2026)

Die Verteilungen für Umsatz nach Branche/Produkt, Erstgespräche, Folgetermine
und offene Angebote werden als Kuchendiagramme mit Prozentangaben und Legende
angezeigt. Klick auf ein Segment oder einen Legendeneintrag öffnet den gleichen
Datennachweis. Diese explizite Entscheidung ersetzt die ursprüngliche Vorgabe
„kein Kreisdiagramm“ für Umsatz nach Branche. Top-Produkte nach Anzahl und
Prozessranglisten behalten Balken. Daten ohne gültige gemeinsame Anteilssumme
zeigen eine Erklärung und ihre Einträge, keine erfundenen Kuchenstücke.

Der Einstieg in Steuerung (/reports ohne Bereich) zeigt den Jahresreport mit
Kennzahlen und Diagrammen. Arbeit bleibt der allgemeine App-Einstieg. Explizite
Bereichslinks einschließlich Cockpit bleiben erhalten; Cockpit verweist direkt
auf die Diagramme. Sichtbarkeit und Rollen des Mandantenlayouts bleiben gültig.

## Struktur nach Screenshot (07.10.2026)

Das Vertriebsdashboard besitzt eine gemeinsame horizontale Reiterleiste:
Auslaufende Produkte, Schlummernde Leads, Wiedervorlagen, Meeting Report,
Monatsreport, Vertriebsteam, Jahresreport, Allgemein - Lifetime und Kundenstamm.
Die ersten vier Bereiche gehören weiterhin zur Arbeit, die übrigen zur
Steuerung. Auf kleinen Bildschirmen ist die Leiste horizontal scrollbar.
Der aktive Reiter ist unterstrichen; eine dezente Trennung markiert den
Übergang zur Steuerung.

Cockpit, Analyse, Ziele/Pace, Aufräumen, Servicefälle und Angebote/Aufträge/
Rechnungen bleiben unter „Weitere Auswertungen“ erreichbar. Wiedervorlagen
gruppieren die bestehenden Regellisten aufklappbar unter Leads, Angebote, Kunden,
Aufträge/Rechnungen und Service. Alle Vorgänge sowie unbekannte Regelarten
bleiben erreichbar. Die Gesamtliste bleibt die Startansicht.

Dies ist ausschließlich eine Änderung von Navigation und Darstellung. Die
Routen `/worklist` und `/reports` bleiben erhalten; der gewählte Bereich steht
als `section` im Querystring, einschließlich Tenantpfad, Zurück/Vorwärts und
Neuladen. Die fachlichen Zuordnungen, Zeiträume, Berechnungen, Filter,
Sortierung, CRM-Links, Zurückstellen, Nachweise und Layoutbearbeitung bleiben
erhalten. Die Anruftranskripte liefern Kontext, keine Freigabe für zusätzliche
Funktionen. Diese Entscheidung ersetzt die linke Hauptnavigation im folgenden
älteren Gesprächsstand. Native Prüfungen und Browser-Abnahme werden im
Projektkontext nachgewiesen.

## Aktuelle Gesprächsentscheidung (19.09.2026)

Die Navigation trennt **Arbeit** (Startseite) und **Steuerung**. Unter Arbeit
stehen links Auslaufende Produkte (R-06), Schlummernde Leads (R-07/13/14),
Wiedervorlagen (übrige Vorgangsregeln) und Meeting Report (mit R-12 als
Unterpunkt). Alle vorhandenen Regeln bleiben erreichbar; die Gesamtliste
bleibt zusätzlich verfügbar. Es gibt keine neue fachliche Regelbewertung
durch diese Gruppierung und keine sichtbaren numerischen Prioritätspunkte.

Steuerung gliedert die Reports links in Cockpit, Monat, Vertriebsteam, Jahr,
Lifetime, Analyse, Kundenstamm, Ziele/Pace, Aufräumen, Service und kommerzielle
Kette. Der Meeting Report bleibt vollständig unter Arbeit. Monats-, Jahres-
und Lifetime-Seiten verwenden denselben Kennzahlenkatalog mit festem Zeitraum;
es sind keine separat gepflegten Berechnungen. Operative Handlungspunkte gehören
in die Arbeit; das Cockpit zeigt die entsprechenden Kennzahlen mit Nachweisen.

Kacheln, Zahlen in Team-/Zieltabellen und Diagrammbalken öffnen ihre konkreten
Datensätze im Modal. Quelle, Zeitraum, Formel und fehlende Voraussetzungen
werden angegeben. Tabellen sind durchsuchbar und paginiert. Diese Entscheidung
ersetzt widersprechende ältere Vorgaben unten (Score-Anzeige, gemeinsame lange
Reportseite und auf Leitung begrenzte Report-Lesesicht).

## Produktprinzipien

- Die Anwendung kennt den Vertriebsprozess und reduziert aktive Suche.
- Beim Einstieg sieht der Vertrieb eine einzige priorisierte Arbeitsliste.
- Die Plattform erinnert, priorisiert und misst; das CRM bleibt führendes System.
- Die Kernansichten sind auf wenige entscheidungsrelevante Informationen
  begrenzt. Verteilungen werden meist auf Top 8 plus „Sonstige“ begrenzt.

## Arbeitsliste

Die persönliche Startansicht vereinigt mindestens:

- fällige Wiedervorlagen,
- hängende Deals,
- auslaufende Verträge,
- inaktive bzw. reaktivierbare Leads,
- Besitzerwechsel,
- Cross-Selling-Chancen.

Standardmäßig zeigt sie eigene Vorgänge. Eine Teamansicht ist umschaltbar.
Jeder Eintrag zeigt mindestens Vorgangsart, Kunde, Kontext, Prioritätsstufe,
Fälligkeit bzw. Alter, Wert und nächste Aktion. Die Sortierung ist in
`03-regelwerk-und-kpis.md` festgelegt.

## Cockpit

Das Cockpit muss in etwa 30 Sekunden beantworten, ob Handlungsbedarf besteht:

- Statusampel,
- acht Kern-KPIs,
- Funnel,
- anklickbare Hinweise auf hängende Deals und auslaufende Verträge;
  die ausführlichen operativen Vorgänge stehen unter Arbeit.

Jede Kachel ist klickbar. Handlungspunkte stammen insbesondere aus hängenden
Deals, auslaufenden Verträgen und Zielabweichungen.

## Team-Steuerung

Zielerreichung und Aktivität stehen nebeneinander. Das Ranking wird nach
Zielerreichung in Prozent, nicht nach absolutem Umsatz sortiert. Sichtbar sind
unter anderem Termine nach Typ sowie erreichte und nicht erreichte Anrufe je
Mitarbeiter. Viele Kennenlerntermine ohne Übergang zu Angeboten können einen
Coaching-Hinweis begründen.

## Meeting Report

Termine sind Frühindikatoren für zukünftigen Umsatz. Wöchentlich werden
angelegte, geplante, stattgefundene, abgesagte, verschobene und versäumte
Termine betrachtet. Abgeleitete Quoten:

- Durchführungsquote = stattgefunden / geplant × 100; Ziel über 80 %.
- No-Show-Quote = nicht erschienen / geplant × 100; Ziel unter 5 %.
- Verschiebequote = verschoben / geplant × 100; Ziel unter 15 %.
- Termin-zu-Angebot = Angebote / stattgefundene Termine × 100; je Pipeline.

Dreimal verschobene Termine werden als eigener Verdachtszustand behandelt und
von Regel R-12 in die Arbeitsliste gegeben.

## Analyse

Die Analyse umfasst mindestens:

- Umsatz nach Produkt, Branche und Region: absteigend, Top 8 plus aufklappbare
  Sammelposition.
- Umsatz nach Branche als Balken, nicht als unlesbares Kreisdiagramm.
- Regionen als Karte und Rangliste auf zweistelligem PLZ-Bereich.
- Verlustgründe als Balken mit kumulierter Linie und Anteil ohne Angabe.
- Verweildauer je Prozessstufe, getrennt nach Pipeline.
- Cross-Selling-Matrix Kunde × Kategorie; leere Zellen sind Chancen.

Die Ebenen Monat, Jahr und Lifetime müssen in der Oberfläche immer erkennbar
sein. Lifetime ist eine Entwicklungssicht: Jahresumsatz, Produkt- und
Branchenmix, Kundenbestand, gewonnene/verlorene Abschlüsse, Telefon- und
Terminaktivität, Dealwert sowie Mitarbeiterentwicklung. Zeitreihen sollen je
nach Fragestellung absolut und prozentual darstellbar sein.

## Kundenstamm und Karte

Die Karte startet im deutschsprachigen Raum, kann weltweit herauszoomen und
verortet über Land plus Postleitzahl auf Ortsebene. Sie unterstützt Punkte,
Bündelung bei hoher Dichte und Einfärbung von PLZ-Bereichen. Punktgröße kann
den Umsatz darstellen. Filter umfassen Betreuer, Branche, Produkt,
Kundenstatus, Kontaktalter und Umsatzschwellwert.

Neben der Karte werden PLZ-Ranglisten, Länder-/Regionenvergleich,
Verkaufsgebiete, weiße Flecken mit vorhandenen Leads sowie die mittlere
Entfernung zwischen Betreuer und Kunden ausgewertet. Nicht verortbare Kunden
müssen sichtbar gezählt werden; fehlendes Land oder fehlende PLZ ist eine
Datenqualitätsauffälligkeit.

## Ziele und Pace

Pro Mitarbeiter und Geschäftsjahr gibt es ein Gesamtziel. Es wird standardmäßig
gleichmäßig auf Quartal und Monat verteilt; saisonale Gewichte sind optional
und müssen 100 % ergeben. Ziele liegen im Tool, nicht im CRM oder im Code.
Alle Mitarbeiter sehen alle Ziele und Zielerreichungen.

Aktivitätsziele ergänzen das Umsatzziel: erreichte Gespräche pro Woche, neue
Termine pro Monat, versendete Angebote pro Monat und neue Pipeline-Deals pro
Monat. Für faire Vergleiche werden Zielerreichung, Pace und Aktivität gemeinsam
gezeigt.

## Dubletten und Aufräumen

Die Dublettenprüfung schlägt nur Verdachtsfälle vor. Zusammenführungen sind
niemals automatisch. Treffer werden nebeneinander mit Unterschieden gezeigt;
Leitfelder wählt ein Mensch. Deals, Aktivitäten und Termine werden übertragen,
nicht still gelöscht. Jeder Merge, auch bei aktivem CRM-Rückschreiben, muss im
CRM erfolgen und danach synchronisiert werden. „Kein Duplikat“ bleibt dauerhaft
gespeichert; alle Entscheidungen werden protokolliert.
