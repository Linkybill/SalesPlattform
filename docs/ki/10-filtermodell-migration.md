# Einheitliches Filtermodell – Arbeitsstand 29.11.2026

## Kontextabgleich 30.11.2026

Die folgende Altregelplanung ist historisch. Aktuell keine automatische Standardfiltermigration: 40 Definitionen (38 aktiv) ausschließlich über „Defaults wiederherstellen“ mit Vorschau/Bestätigung. Schema-2-Fallfelder unterstützen positive verknüpfte Quellen; unterschiedliche Regeln bearbeiten dasselbe Ziel unabhängig. Maßgeblich: [Regelwerk](03-regelwerk-und-kpis.md) und [Betriebsstand](09-deployment-und-betriebsstand.md).

## Auftrag

Alle fachlichen Quellen sollen für Aufgabenfilter kombinierbar sein. Der bisherige
Mechanismus unterstützt nur Kunde/Deal/Lead als kombinierte Filterquellen und
Vertrag zusätzlich als Aufgabenquelle. Die lokale Arbeitsfassung überführt R-01 bis R-18 in gespeicherte Filter;
der bisherige fest programmierte Generator wurde aus WorklistService entfernt.
Das ist noch kein ausgerollter oder funktional geprüfter Stand.

Ziel: dieselben Quell-, Feld- und Beziehungskataloge für Editor, KI, Vorschau und
Erzeugung. Bedingungen einer gebundenen Quelle treffen denselben Datensatz;
Verknüpfungen sind explizit und dürfen keine zufälligen mandantenweiten Treffer
produzieren. Kundenbezogene Aufgaben behalten die feste Bestand-/Akquisetrennung.
Mitarbeiterprüfungen haben keinen Kundenstatus und sind keine Akquiseaufgaben.

## Vollständige Altregel-Zuordnung

| Altregel | Benötigte Quelldaten / Kriterien |
| --- | --- |
| R-01 | Lead: Anrufversuche seit Gespräch, letzter Anruf, Folgeintervall |
| R-02 | Lead: fünfter Versuch, E-Mail-Folgeintervall, Freigabe |
| R-03 | Lead: Versuchsbereich, Langläuferintervall |
| R-04 | Lead: Versuchsschwelle, Erreichbarkeitsprüfung ohne Statusschreibzugriff |
| R-05 | Deal: offen, letzte Aktivität/Erstellung, Inaktivität/Eskalation |
| R-06 | Vertrag: offen, Vertragsende, Horizont/kritische Frist |
| R-07 | Kunde und Lead: Kontakt fehlt/zu alt |
| R-08 | Kunde/Deal/Zuständigkeitsantrag: Besitzeralter, Kontaktpause, Stufe, offener Antrag |
| R-09 | Lead und Arbeitskalender: fehlende Erstaktivität, vergangene Arbeitsstunden |
| R-10 | Kunde, gewonnene Deals, Verträge, Produkte/Kategorien: fehlende Produktkategorie |
| R-11 | CRM-Benutzer, Umsatzziele, Geschäftsjahr, gewonnene Deals: Zielabweichung |
| R-12 | Termin: offen, Anzahl Verschiebungen |
| R-13 | Kunde: Umsatzhistorie, letzter Telefonkontakt |
| R-14 | Deal: verloren, Verlustgrund Timing/Budget, Alter |
| R-15 | Servicefall: offen, Dringlichkeit, Fälligkeit oder Eröffnungsalter |
| R-16 | Angebot: offen, Versandalter |
| R-17 | Auftrag: offen, nicht geliefert, zugesagter Termin überschritten |
| R-18 | Rechnung: offen, positiver Restbetrag, Fälligkeit/Schonfrist |

## Erhaltungsbedingungen

- Bestehende Aufgaben, Historie, Zuweisungen und Wiedervorlagen nicht löschen.
- Keine parallele Alt-/Neuerzeugung; Migration braucht stabile Herkunft und Fallidentität.
- Bestehende Einstellungen und Deaktivierungen übernehmen; Migration wiederholbar.
- Mengenprofile referenzieren stabile Filtercodes.
- Freigaben für CRM-Schreibaktionen bleiben erhalten.
- Derzeit keine Build-/Testausführung und kein Deployment auf Benutzerwunsch.

Status: Quell-/Beziehungskatalog, Graph-Auswertung und Altregel-Migration lokal
implementiert, noch ohne Build oder funktionale Testausführung. Die Auswertung
lädt mandantenisolierte Daten in einen Graphen; sie ist kein frei formulierbarer
SQL-Editor. Skalierung, vollständige fachliche Gleichwertigkeit und die Bedienung
aller Eskalationsoptionen sind noch zu prüfen. Kein Deployment erfolgt.
