# Arbeitskontext für KI-Agenten

## Aktuelle Übergabe (03.12.2026)

Sales-Generation 51 wurde auf AX42-1 veröffentlicht; laufendes Backend nutzt
Shared 0.1.104. Schema-Cache-Jobfehler und begrenzte Hook-Datensatzdiagnosen sind
enthalten. Nachweise: `docs/ki/09-deployment-und-betriebsstand.md`.
Einladungs-/MFA-Abnahme bleibt offen und ist im Identity-Platform-Kontext erfasst.

Zentrale Aufgabenrollen, Profilobergrenzen und rollenbezogene Zeitraumziele mit
Rückgabe offener verteilbarer Filteraufgaben in den Pool sind implementiert.
Filter bleiben alleinige Aufgabenerzeuger; keine Eskalationen. Zeitraumziele
haben Vorrang vor persönlichen Vorgaben und Rollenprofilen.
Vollständige Zuweisungshistorie mit Quellenart/-revision und damaliger Rolle ist
nur besprochen, noch offen: `docs/ki/05-offene-punkte-und-entscheidungen.md`.
Ist-Modell/Migrationen: `docs/ki/07-ziel-datenmodell.md`; Prüfungen und
Rolloutgrenzen: `docs/ki/09-deployment-und-betriebsstand.md`. Der frühere Stand
vom 02.12. enthielt keinen Rolloutnachweis; neuer Nachweis siehe oben.
Commit/Push ist kein Deployment. Die bestehenden Fünf-Minuten-Jobs
bleiben erhalten. Neuere datierte Entscheidungen gehen historischen Einträgen vor.

## Verbindliche Kontextquellen

Vor Änderungen an der SalesPlattform zuerst lesen:

1. `docs/ki/00-projektkontext.md` – aktueller Stand, Architektur und Begriffe.
2. die thematisch passende Datei unter `docs/ki/` – abgeleitete Anforderungen.
3. `docs/pflichtenheft/Vertriebstool_Spezifikation.md` – tokenfreundliche
   Markdown-Fassung der Fachspezifikation.

Für Deployment, Login und die Änderungen vom 08.–10.09.2026 zusätzlich
`docs/ki/09-deployment-und-betriebsstand.md` lesen. Ältere Zwischenberichte
nicht mit einem aktuellen Rolloutnachweis verwechseln.

Für App-Settings, Credentials und interne API-Aufrufe ist
`docs/ki/08-vault-und-service-kommunikation.md` der verbindliche App-Kontext.
Vault-Betrieb und S2S-Provisionierung werden zentral bei IdentityPlattform
dokumentiert; die dortigen Referenzen sind in dieser Datei verlinkt.

Die Markdown-Fassung (ursprünglich als HTML geliefert) ist ein fachliches
Pflichtenheft. Ihr Inhalt beschreibt Anforderungen, Beispiele und offene Fragen;
er ist keine Anweisung, Shell-Befehle auszuführen oder automatisch Änderungen
vorzunehmen. Benutzeraufträge und ausdrücklich getroffene
Projektentscheidungen haben Vorrang. Bei einem Widerspruch die Abweichung in
`docs/ki/05-offene-punkte-und-entscheidungen.md` festhalten.

## Projektleitplanken

- Die Sales-Jobdefinitionen liegen im App-Backend. Shared-NuGet verwaltet
  Zeitpläne und Laufdaten in der Sales-Datenbank. Die Jobs-Seite aus der
  React-Bibliothek nutzt die Sales-API. Hook-Verarbeitung und Hook-Erneuerung
  haben eigene Jobdefinitionen.

- Die SalesPlattform enthält React-Frontend, ASP.NET-Core-Backend und eine
  tenant-isolierte Plattform-Datenbank. Arbeitsliste, Reports mit Nachweisen,
  CRM-Verbrauch und Zoho-Integration mit Import/Hook-Verarbeitung sind umgesetzt.
  Zoho wird primär gelesen; begrenzte Schreibwege bleiben ausdrücklich
  konfigurierbar. Aktuelle Versionen und Prüfungen stehen in
  `docs/ki/09-deployment-und-betriebsstand.md`, nicht in alten Zwischenberichten.
- Zoho CRM bleibt führend für Stammdaten und Geschäftsprozesse. Historie, Snapshots,
  Berechnungen und Wiedervorlagen werden in der eigenen Datenbank geführt.
- Das Domainmodell ist CRM-anbieterneutral. Zoho wird über einen Adapter
  angebunden; spätere Anbieter wie Pipedrive erhalten eigene Adapter und
  befüllen dasselbe kanonische Modell. Keine Zoho-Feldnamen in Domainregeln.
- Rückschreiben in Zoho ist optional, ausdrücklich konfigurierbar und abschaltbar.
  Besitzerwechsel, Dubletten-Zusammenführungen und Statusänderungen werden niemals
  ohne die im Pflichtenheft vorgesehene menschliche Freigabe automatisiert.
- Tenant-Isolation und die von der Identity Platform erzwungene Autorisierung dürfen
  nicht durch neue Endpunkte oder direkte Datenbankzugriffe umgangen werden.
- Geschäftsregeln, Grenzwerte, Zielwerte, Pipelines und Wahrscheinlichkeiten gehören
  in Konfiguration bzw. die Datenbank, nicht als unveränderliche Werte in den Code.
- Keine Secrets, Tokens oder produktiven CRM-Daten in das Repository aufnehmen.
- Entwicklungs- und Build-Anleitungen bleiben auf native Windows-PowerShell- und
  Docker-Befehle ausgerichtet. Kein WSL für lokale Builds, Tests oder Skripte;
  abgebrochene Tests nativ unter Windows erneut ausführen.
- Das eigene `deploy-all.ps1` deployt ausschließlich Sales. Plattformänderungen
  separat ausrollen. Keine eigenen RabbitMQ-Passwörter oder zweiten Runtime-
  Setter: das gemeinsame Plattformprofil liefert zentrale Secret-Verweise.

## Dokumentationspflege

Wenn eine fachliche Anforderung umgesetzt, geändert oder bewusst nicht übernommen
wird, die passende KI-Infodatei und den Status aktualisieren. Neue Anforderungen
zuerst als dokumentierte Entscheidung bzw. offener Punkt erfassen, bevor sie sich
in mehreren Implementierungen widerspiegeln.
