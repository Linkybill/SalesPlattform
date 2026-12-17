# KI-Infodateien zur SalesPlattform

## Übergabe 02.12.2026

Aktueller Schwerpunkt: zentrale Aufgabenrollen, Profile als Obergrenzen und rollenbezogene Zeitraumpriorität mit Rückgabe in den Pool. Die betreffenden Fach-, Datenmodell-, Rollen-, Architektur- und Betriebsblätter sind abgeglichen. Der zuletzt besprochene vollständige Herkunftsnachweis je Zuweisung ist ausdrücklich **offen**, nicht implementiert. Einstieg: [Projektkontext](00-projektkontext.md), [offener Historienausbau](05-offene-punkte-und-entscheidungen.md), [Datenmodell](07-ziel-datenmodell.md), [Prüfungen/Rolloutgrenzen](09-deployment-und-betriebsstand.md). Datierte ältere Abschnitte bleiben Historie; neuere Entscheidungen haben Vorrang.

## Kontextabgleich 30.11.2026

Alle Themenblätter mit dem lokalen Aufgaben-/CRM-Stand abgeglichen. Neuere datierte Einträge gehen älteren Zwischenständen vor. Einstieg: [Projektkontext](00-projektkontext.md), [offene Schritte](05-offene-punkte-und-entscheidungen.md), [Prüfungen/Betriebsgrenzen](09-deployment-und-betriebsstand.md). [Filtermodell-Migration](10-filtermodell-migration.md) enthält die historische Planung und ihre Ablösung durch explizite Wiederherstellung. Commit/Push ist kein Deploymentnachweis.

Diese Dateien komprimieren das Markdown-Pflichtenheft in arbeitsfähigen
Projektkontext. Sie sollen KI-Agenten und Menschen einen schnellen Einstieg
geben, ersetzen aber nicht die Fachquelle unter `docs/pflichtenheft/`.

| Datei | Zweck |
|---|---|
| [`00-projektkontext.md`](./00-projektkontext.md) | Ziel, Ist-Stand, Architektur und Begriffe |
| [`01-fachliche-anforderungen.md`](./01-fachliche-anforderungen.md) | Ansichten, Nutzergruppen und fachliche Erwartungen |
| [`02-datenmodell-und-zoho.md`](./02-datenmodell-und-zoho.md) | Datenquellen, Synchronisation, Laufprotokoll, geschriebene Records und Datenqualität |
| [`03-regelwerk-und-kpis.md`](./03-regelwerk-und-kpis.md) | Priorisierung, Regeln, Sortierung und KPI-Berechnungen |
| [`04-rollen-ansichten-und-berechtigungen.md`](./04-rollen-ansichten-und-berechtigungen.md) | Sichtbarkeit, Freigaben und Schreibgrenzen |
| [`05-offene-punkte-und-entscheidungen.md`](./05-offene-punkte-und-entscheidungen.md) | Offene Fragen, technische Folgeentscheidungen und Implementierungsstatus |
| [`06-integrationsarchitektur.md`](./06-integrationsarchitektur.md) | Anbieter-neutrales Domainmodell, CRM-Adapter und App-eigene Jobausführung |
| [`07-ziel-datenmodell.md`](./07-ziel-datenmodell.md) | Vollständige Tabellen-, Entitäten- und Importplanung inklusive aktuellem Implementierungsstatus |
| [`08-vault-und-service-kommunikation.md`](./08-vault-und-service-kommunikation.md) | Aktueller Settings-/Credential-Vertrag, Vault-Zuständigkeit und Service-Authentisierung |

| [09-deployment-und-betriebsstand.md](./09-deployment-und-betriebsstand.md) | Rolloutbelege und davon getrennter lokaler Prüfstand |
| [10-report-screenshot-abgleich.md](./10-report-screenshot-abgleich.md) | Ausgangsbefund der Originalscreenshots |
| [11-report-umsetzungsstand.md](./11-report-umsetzungsstand.md) | Reportkatalog, UI-Einstiege, Berechnungen und Datenvoraussetzungen |
| [12-aufgabenpaket-luna-mitarbeiteransichten.md](./12-aufgabenpaket-luna-mitarbeiteransichten.md) | Persönlicher Einstieg: Anforderungen, Umsetzung, lokale Prüfungen, Belege und offene Abnahme |

## Pflegeprinzip

Die Markdown-Fachspezifikation bleibt die kompakte Referenz. Änderungen an den
abgeleiteten Dateien müssen auf eine konkrete Stelle im Pflichtenheft oder auf
eine ausdrücklich dokumentierte Projektentscheidung zurückführbar sein.
