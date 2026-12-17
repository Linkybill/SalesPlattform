# Rollen, Ansichten und Berechtigungen

## 17.12.2026 · Meine Woche und Teamwoche

„Meine Woche“ und „Teamwoche“ stehen als eigene Menüpunkte neben „Mein Tag“
im Hauptmenü und im persönlichen Bereich. Alle fünf Menüpunkte bleiben auch
in beiden Wochenansichten im persönlichen Bereich sichtbar. Die Teamwoche ist
direkt unter `/team-week` erreichbar. Bestehende Links unter `/my-week/team` führen
weiterhin zur Teamwoche. Beide API-Routen erfordern eine Sales-Rolle im aktiven
Mandanten und lösen die aktuelle Plattformmitgliedschaft serverseitig auf.
Die Teamwoche erlaubt die Auswahl unter den aktiven Vertriebsteams der
eigenen Mitgliedschaft. Die Wochenabfrage beschränkt Aufgaben auf die
Mitgliedschaften des gewählten Teams und CRM-Aktivitäten auf deren eindeutig
zugeordnete aktive CRM-Besitzer. Die Filterung nach Mitarbeitenden erfolgt
innerhalb des bereits freigegebenen Teams.

## Abgleich 02.12.2026: Herkunft je Zuweisung bleibt offen

Zentrale Rollenliste und Zuordnung per ID an Mitarbeitern, Profilen sowie Zeitraumzielen sind implementiert. Die Rollenwahl am Zeitraumziel steuert Priorität und einmalige Rückgabe in den Pool. Neu besprochen, noch nicht umgesetzt: pro Zuweisung explizite Quellenart (Rollenprofil/persönliches Ziel/Zeitraumziel/manuell/CRM), Quellen-ID und damalige Revision, damalige Rolle sowie Beginn/Ende und Grund. Aktuell existieren Filtercode, PlanId und Entzugsereignisse; die alte Zuweisungszeile wird beim Zeitraum-Entzug entfernt. Eine vollständige historische Anzeige ist daher nicht vorhanden.

## 01.12.2026: Zeitraumpriorität nach Rollen mit Rückgabe in den Pool

Zeitraumziele benötigen mindestens eine zentrale Aufgabenrolle. SalesTaskPlanRole referenziert Plan und Rolle über tenantgebundene Fremdschlüssel; Rollen mit Zeitraumverwendung sind löschgeschützt. Aktuelle Mitarbeiterrollen bestimmen die Empfänger dynamisch. Überlappende aktive Zeiträume sind für dieselbe Rolle verboten, für getrennte Rollen erlaubt. Alte Ziele ohne Rollen behalten ihren gespeicherten Empfängerkreis bis zur Bearbeitung; keine automatische globale Umdeutung.

Beim nächsten Verteilungsjob nach Beginn oder Änderung gehen alle offenen verteilbaren Filteraufgaben der betroffenen Mitglieder zurück in den Pool: Die Zuweisung wird entfernt, die Aufgabe bleibt mit Inhalt und Verlauf erhalten. Ein Ereignis protokolliert alte Zuweisung, Mitarbeiter, Plan und Anlass. Ausgenommen bleiben CRM-Importaufgaben, CRM-gebundene Kundenaufgaben und abgeschlossene Aufgaben. Auch bisher passende offene Filteraufgaben werden neu verteilt. Tagesabschlüsse bleiben bei der Grenzberechnung erhalten.

SalesTaskPriorityState speichert je Mitglied die angewandte Planrevision. Unveränderte Fünf-Minuten-Läufe entziehen Aufgaben nicht erneut. Änderungen des Zeitraumziels und neue Rollenmitglieder werden nachgezogen. Bei Austritt aus der Zielrolle, Deaktivierung oder nach dem inklusiven Enddatum wird ebenfalls einmal in den Pool zurückgegeben und nach den dann wirksamen Vorgaben verteilt. Mitarbeiter außerhalb der betroffenen Rollen bleiben unverändert. Bei knappen Aufgaben erhalten Zeitraumempfänger Vorrang vor normalen Profil-/Benutzerempfängern. Filter erzeugen Aufgaben weiterhin unabhängig; keine Eskalationen oder neuen Aufgabenauslöser.

Oberfläche: Rollenauswahl am Zeitraumziel, betroffene Rollen in der Historie und Hinweis auf Neuverteilung. KI-Tageszielwerkzeuge liefern Rollenoptionen, verlangen Rollen-IDs und nennen den Entzug im Vorschlag. Das Speichern ist lokal; Wirkung ab nächstem Verteilungslauf. Backendmutationen und Job teilen die bestehende Planungssperre.

## 01.12.2026: Obergrenzen statt additiver Tagesmengen (lokal)

Die automatische Verteilung nutzt den vorhandenen Wert DailyTarget je Mitarbeiter/Filter sowohl als Maximum neuer Zuweisungen am Berliner Kalendertag als auch als Maximum gleichzeitig offener Aufgaben. Verfügbar = Obergrenze minus Maximum aus heute zugewiesen und aktuell offen. Heutige abgeschlossene Aufgaben verbrauchen weiterhin das Tageskontingent; offene/scheduled/snoozed Aufgaben aus Vortagen verbrauchen offene Kapazität. Regelaufgaben folgen dem lokalen Status, nicht einem veralteten CRM-Abschlussflag. Ein niedrigeres Limit entfernt keine vorhandenen Aufgaben.

Mehrere wirksame Profile mit demselben Filter teilen die niedrigste Obergrenze statt Mengen zu addieren; mindestens ein zugehöriger Branchenfilter muss passen. Null in einem überlappenden Profil sperrt diesen Filter. Zähler beziehen sich auf Mitarbeiter und Filter, unabhängig vom ursprünglichen Profil/Plan. Rollen-/Profilwechsel und persönliche Überschreibungen setzen diese Zähler nicht zurück. Zeitraumziele und persönliche Überschreibungen behalten ihre bisherige Priorität und folgen derselben Grenzberechnung. Unterschiedliche Filter haben unabhängige Grenzen; keine neue globale Grenze oder neue Konfigurationsfelder.

Unter geeigneten Mitarbeitern wird je Filter die geringste relative Auslastung bevorzugt, danach die heutige Zuweisungszahl. Neue Zuweisungen aktualisieren beide Zähler sofort. Filtererzeugung, Priorität und CRM-geführte Bestandskundenzuweisung bleiben erhalten. Keine Eskalationen, zusätzlichen Auslöser oder automatische Änderung von CRM-Besitzern. Manuelle administrative Zuweisungen bleiben ausdrücklich manuell; ihr Bestand zählt beim nächsten automatischen Lauf mit, sofern dem Filter zuordenbar.

## 30.11.2026: Zentral definierte Rollen mit Referenzen

Aufgabenrollen werden in sales_task_roles (Id, TenantId, Name, NormalizedName, Revision) gepflegt. Pro Mandant eindeutige Namen ohne Berücksichtigung der Groß-/Kleinschreibung. Profile und Mitarbeiter speichern RoleId statt Namen; zusammengesetzte Fremdschlüssel mit TenantId erzwingen Mandantentrennung. Umbenennen ändert keine Zuordnung. Verwendete Rollen können weder über die API noch direkt per Datenbank gelöscht werden.

UI: Verteilregeln → Aufgabenrollen zum Anlegen/Umbenennen/Löschen. Auswahlfelder in Profilen und unter Mitarbeiterrollen und persönliche Ziele. Keine freie Rolleneingabe bei Zuordnungen. GET /api/sales-tasks/roles liefert die Liste; POST/PUT/DELETE verlangen Tenant-Administration. Mutation nutzt die Planungssperre, Umbenennen eine Revision. Profil-API verwendet RoleId (null = keine Rolle); die frühere Freitext-Role-Schreibsemantik ist ersetzt. Role im Read-DTO ist nur der aktuelle Anzeigename. Persönliche Overrides, Zeitraumvorrang und dynamische Verteilung bleiben erhalten.

## 30.11.2026: Aufgabenrollen und persönliche Überschreibungen

Die Aufgabenrolle ist eine frei benennbare fachliche Zuordnung, keine Identity-/Berechtigungsrolle. Pro Mitarbeiter und Profil ist eine optionale Rolle möglich (maximal 100 Zeichen, getrimmt, Vergleich ohne Groß-/Kleinschreibung). Profile ohne Rolle bleiben Vorlagen. Alle Profile einer passenden Rolle werden bei jedem Verteilungslauf neu gelesen. Gleiche Filter in mehreren Profilen haben additive Tagesmengen und behalten je Profil ihren Branchenfilter. Bereits am selben Tag über das jeweilige Profil zugewiesene Aufgaben zählen zur Profilmenge.

Wirksame Vorgaben werden für Verteilung, Mitarbeiterübersicht und eigene Regel-Navigation gemeinsam aufgelöst: Zeitraumziel vor persönlichen Zielen vor Rollenprofilen. Ein persönlicher Plan ersetzt alle Rollenprofile, auch wenn sämtliche Mengen null sind. „Rollenprofile verwenden“ entfernt nur den persönlichen Plan; bestehende Aufgaben bleiben erhalten. Rollenwechsel und Profiländerungen wirken auf künftige Verteilungsläufe.

Adminoberfläche zeigt Rollen an Profilen und Mitarbeitern sowie wirksame Vorgaben mit Herkunft. PUT /api/sales-tasks/employees/{memberId}/role und DELETE /api/sales-tasks/employees/{memberId} prüfen Tenant-Administration und aktuelle Sales-Mitgliedschaft. Daten und Planungssperre bleiben tenantgebunden. Profil-API: ausgelassenes/null Role-Feld erhält eine bestehende Rolle für ältere Clients; leerer String entfernt sie. KI-Profilbearbeitung erhält die Rolle und beschreibt die Wirkung auf erbende Mitarbeiter.

## Kontextabgleich 30.11.2026

Der Aufgabenabgleich verarbeitet auch den importierten Erledigt-Status von CRM-Aufgaben ohne Regelbezug. CRM-Abschlüsse von Regelaufgaben steuern deren lokalen Lebenszyklus nicht; Sales bleibt führend. Admin-Reset und Defaultwiederherstellung sind getrennte ausdrücklich ausgelöste Aktionen. Der normale Abgleich löscht keine Aufgabenhistorie. Der nachfolgende Eintrag beschreibt den neuen Namen und Fünf-Minuten-Takt.

## 30.11.2026: Aufgabenabgleich verständlicher benannt

Der Job `customer-task-ownership` heißt jetzt „Aufgabenstatus und Zuständigkeiten
abgleichen“. Die Beschreibung nennt den Statusabgleich anhand bereits importierter
CRM-Daten sowie die Erzeugung passender Bestandskundenaufgaben. Auf Nutzerwunsch
läuft der feste Zeitplan jetzt alle fünf Minuten (`*/5 * * * *`). Der stündliche
Sicherheitsabgleich und der manuelle Start bleiben erhalten. Jobschlüssel und
Verarbeitungslogik bleiben unverändert. Lokal umgesetzt; noch nicht ausgerollt.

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


Aktuell verbindlich: pro CRM-Benutzer genau ein Plattform-Mapping, auch bei
Vertretungsrollen. Die frühere Kombination aus primärem Mapping plus weiteren
Vertretungen desselben CRM-Benutzers ist aufgehoben. Belegte CRM-Benutzer sind
im Editor gesperrt; Wechsel erfolgen ausschließlich über Bearbeiten des
Originalpaars. Alte Mehrfachzuordnungen werden markiert und müssen durch den
Admin bereinigt werden. Konflikt-Mappings erweitern keine Arbeitslistenrechte.

Aktueller Seitenaufbau: zwei nebeneinanderliegende Listen ohne Mapping
(Plattform links, CRM rechts), darunter alle bestehenden Paare mit Bearbeiten,
Löschen und Neuanlage. Bearbeiten wechselt Benutzer und Rolle über denselben
Admin-Endpoint wie Neuanlage; PreviousPlatformUserEmail/PreviousCrmOwnerId
identifizieren das zu ersetzende Paar. Fehlende/ungültige Ausgangspaare werden
abgewiesen. Vorschläge stehen in der CRM-Auswahl im Dialog, kein separater
Formularstapel. Bestehende Paare bleiben auch bei inaktivem Plattformbenutzer
in der Tabelle bearbeitbar bzw. löschbar.

Die eigenständige CRM-Benutzerzuordnungsseite liegt in der Hauptnavigation neben
Teams. Plattformbenutzer werden aus der aktiven Tenant-Sales-Benutzerliste
ausgewählt; der neue Listenendpoint prüft Adminrechte vor dem Verzeichniszugriff.
Vorschläge bieten direkte Aktionen für Verantwortung/Vertretung und weiterhin
eine Vorauswahl für mehrere CRM-Benutzer. Such-/Statusfilter und Zähler helfen
beim Abarbeiten. Der bisherige generische AppSettings-Listeneditor entfällt.

## Mehrere CRM-Besitzer je Plattformbenutzer (28.11.2026)

Adminoberfläche bietet Mehrfachauswahl und „Zuordnungen hinzufügen“. Jede Zeile
ist ein Paar aus Plattformbenutzer und CRM-Besitzer; Entfernen widerruft nur dieses
Paar. Auch bereits zugeordnete Plattformbenutzer können weitere Vorschläge erhalten.
Mehrdeutige Namens-/E-Mail-Treffer bleiben ausdrücklich als solche markiert.
Der persönliche Arbeitslistenzugriff umfasst alle gültigen Besitzerzuordnungen,
auch beim Zurückstellen einzelner Vorgänge. Inaktive/gelöschte Besitzer werden
ausgeschlossen. „Meine Aufgaben“ zeigt gespeicherte eigene Zuweisungen sowie
offene Bestandskundenaufgaben für ausdrücklich gemappte Vertretungen (mit Label).
Die Aufgabe bleibt genau einer primär verantwortlichen Mitgliedschaft zugewiesen.
Bei Besitzerwechsel gilt für Arbeitslistenzugriff und Zurückstellen der aktuelle
CRM-Kundenbesitzer statt eines veralteten Besitzers am Vorgang.

Nur Tenant-Admins dürfen Rollen bestätigen und Klärungsfälle unter
`/api/sales-tasks/ownership/issues` lesen. Primäre Zuordnung ersetzt die bisherige
Verantwortung durch eine Vertretung. Ohne primäre verifizierte Mitgliedschaft
bleibt die Aufgabe ohne Empfänger. Manuelle Aufgabenverteilung darf die
Bestandskunden-Zuständigkeit nicht übersteuern. Alt-Mappings erfordern Bestätigung.

## Vorschläge zur CRM-Benutzerzuordnung (28.11.2026, lokal)

Admin-Menü „CRM-Benutzerzuordnung“: Vorschläge zeigen CRM-Besitzer, passende
Plattformbenutzer und Treffergrund. Mehrdeutige Treffer erfordern eine bewusste
Auswahl; es erfolgt keine automatische Speicherung. Bereits gemappte Benutzer
und CRM-Besitzer werden ausgelassen. Wenn das Plattformverzeichnis nicht geladen
werden kann, bleibt die manuelle Eingabe verfügbar und ein Fehler wird angezeigt.
Vorschlagsendpoint prüft zuerst Tenant-Adminrechte über OwnerMappingService,
anschließend verwendet er das tenantgebundene SalesTeamDirectory. Kein Zugriff
auf Benutzer anderer Mandanten und keine Namensheuristik bei Aufgabenzuweisungen.

## Zugewiesene Regeln und Tagesmengen (28.11.2026, lokal)

Profil- und Zieleeditoren zeigen den tenantgebundenen Regelkatalog mit Titeln,
Beschreibungen und je einer Tagesmenge. Null schließt eine Regel von der
automatischen Anwendung aus; inaktive Regeln werden übersprungen. Nur persönliche
Mitarbeiterziele oder aktive Zeitraumziele lösen Anwendung aus. „Meine Aufgaben“
zeigt aktive Regeln des wirksamen Plans sowie alle Regeln mit eigenen Aufgaben.
Unzugewiesene globale Regeln erscheinen dort nicht allein wegen ihrer Aktivierung.
Pflege bleibt Mandantenadministratoren vorbehalten; der lesende Regelkatalog
für Ziele erfordert Sales-Zugriff und enthält keine vollständigen Definitionen.

## Regel-Navigation der persönlichen Aufgaben (28.11.2026, lokal)

`/api/sales-tasks/mine/overview` liefert persönliche Aufgaben und die Navigation
zusammen. Die normale Sales-Berechtigung genügt; die Aufgaben bleiben auf die
aktuelle Mitgliedschaft begrenzt. Die Regelprojektion enthält nur Code, Titel,
Beschreibung und persönliche Anzahl, keine Filterdefinitionen oder fremden
Aufgaben. Aufgaben derselben Kategorie können zu unterschiedlichen Regeln
gehören. Umbenennungen verwenden den aktuellen Titel; inaktive Regeln mit
Bestand und aktive Regeln ohne Bestand bleiben sichtbar. Fehlende Definitionen
lassen bestehende Aufgaben nicht verschwinden. Die Tabelle behält den Typ als
zusätzliche fachliche Information. Historische Kategorie-Navigation unten ist
durch diese Regeltitel-Navigation abgelöst.

## Regelaufbau mit dem KI-Agenten (28.11.2026, lokal)

Bei aktiviertem Vertriebschat können Mandantenadministratoren Regeln in
natürlicher Sprache beschreiben. Ein neuer Beispieltext weist auf Pipeline-
Regeln hin. Der Agent kann Optionen nachschlagen und Treffer prüfen; fachliche
Mehrdeutigkeiten werden geklärt. Speichern, Aktivieren und Deaktivieren werden
jeweils als konkrete Änderung zur bestehenden Benutzerbestätigung angeboten.
Für normale Sales-Benutzer bleiben diese Adminwerkzeuge serverseitig gesperrt.
Eine Modellantwort allein speichert oder aktiviert keine Regel.

## Standardregeln im Editor (28.11.2026, lokal)

Die vier Kategorie-Defaults erscheinen als „Standardregel“ mit fachlicher
Beschreibung und aufklappbarer gespeicherter JSON-Definition. Titel,
Beschreibung und Filter sind bearbeitbar; Speichern deaktiviert bis zur
erneuten Vorschau/Aktivierung. Die Quelle „Bestehende Arbeitsvorgänge“ bietet
zusätzliche Filter für Vorgangstyp, Quellregel, Zieltyp, Vorgänger,
Folgeschritte und Freigabe. Ihre Vorschau nennt Zuordnungskandidaten und
behauptet keine Erzeugung neuer Aufgaben. Die Erstbefüllung erhält bereits
bestehende Einstellungen und wird nur im autorisierten Mandanten ausgeführt.

## Aufgabenregeln (28.11.2026, lokal)

Navigation und Seite sind für Mandantenadministratoren vorgesehen. Sämtliche
API-Aufrufe einschließlich Katalog und Vorschau prüfen serverseitig die
aktuelle Mandantenadministration über den bestehenden Plattform-Endpunkt.
Ein Sales-Manager-Rollenclaim allein reicht nicht. Die Vorschau ist lesend;
Aktivieren verlangt zusätzlich einen gültigen, zehn Minuten lang nutzbaren
Nachweis für genau Regelversion, Konfiguration, Benutzer und Mandant.
Neue/überarbeitete Regeln bleiben bis zur separaten Aktivierung inaktiv.
Der Editor zeigt Pipeline und Stufe der Beispiele sowie die erfüllten
Bedingungsgruppen. Die mobile Ansicht stapelt die Eingaben.

## Erklärungen der Aufgabenkategorien (28.11.2026, lokal)

Unter der Profilübersicht erläutert ein für alle Leser sichtbarer Bereich die
vier Kategorien fachlich und mit aufklappbaren technischen Bedingungen.
Erklärt werden auch Tagesmengen, Branchenfilter, Planvorrang, Verfügbarkeit,
Priorisierung und die Abweichung zwischen Tagesziel und sichtbarem Bestand.
„Meine Aufgaben“ zeigt dieselbe Kategorieerklärung zum ausgewählten Filter.
Die Beschreibungen entsprechen der Kandidatenauswahl in
`SalesTaskPlanningService.CandidatesAsync`; keine Änderung der Geschäftsregeln.

## Kategorien in Meine Aufgaben (28.11.2026, lokal)

Links innerhalb der Aufgabenansicht stehen „Alle Aufgaben“ und die Typen des
Zielprofilkatalogs als Filter mit Anzahl in Klammern. Die Auswahl filtert die
persönliche Liste und wird hervorgehoben; Kategorien ohne Aufgaben zeigen null
und einen Leerzustand. Gezählt werden offene und heute in Zoho erledigte
Aufgaben aus derselben API-Antwort. Aktualisieren, Fensterfokus und das bestehende
Minutenintervall aktualisieren Liste und Zähler gemeinsam. Auf schmalen Geräten
stehen die Filter über der Liste. Keine API- oder Berechtigungsänderung.

## Vertriebschat (27.11.2026, lokal)

Der aktivierte Vertriebsassistent ist auf den Sales-Seiten über den Tab
„Vertriebschat“ unten rechts erreichbar. An seiner Stelle öffnet sich das
angedockte Chatfenster. Es bleibt beim Scrollen verankert und passt sich
kleinen Bildschirmen an. Minimieren und
interne Seitenwechsel erhalten den Gesprächszustand im laufenden Appbaum;
Mandanten-/Benutzerwechsel setzen ihn zurück. Die bisherige Assistentenroute
zeigt weiterhin die Vertriebsauswertung und öffnet das Chatfenster.
Frontend-Produktionsbuild bestanden; noch kein Rollout oder visueller Browsercheck.


## Jobverwaltung

Die gemeinsame Jobs-Seite und die Sales-API `/api/app-jobs` verlangen
serverseitig bestätigte Administration des aktiven Mandanten. Die Berechtigung
umfasst Zeitpläne, manuelle Starts, Abbruch und Laufhistorie des Mandanten.

## Aufgabenzielprofile (26.11.2026)

Sales-Zugriff erlaubt das Lesen des festen Typkatalogs und der tenantgebundenen
Profile. Anlegen und Bearbeiten verlangen dieselbe serverseitig bestätigte
Mandantenadministration wie Teams. Ein sales-manager-Claim allein genügt nicht.
Die Oberfläche bietet anderen Benutzern ausschließlich die Übersicht an.

## Teamverwaltung (26.11.2026)

Die Teamübersicht ist mit regulärem Sales-Zugriff lesbar. Anlegen, Umbenennen und
Ändern der Mitglieder verlangen serverseitig die bestätigte Mandantenadministration.
Das Mitgliederverzeichnis ist ebenfalls nur dort zugänglich. Teammitgliedschaft
vergibt keine App-Rollen und erweitert keine Sicht auf CRM-Daten oder Arbeitslisten.
Auswählbar sind ausschließlich aktive Mitglieder des aktuellen Mandanten mit
Sales-Zugriff. Weitere fachliche Teamrechte bleiben eine spätere Entscheidung.

## Nutzergruppen

Das Pflichtenheft unterscheidet fachlich:

- Vertrieb / Besitzer eines Vorgangs,
- Vertriebsleitung,
- Management bzw. Geschäftsführung,
- Backoffice für die Bereinigung.

Technisch gibt es die Identity-Platform-App-Rollen `sales-user` für den
Vertrieb, `sales-manager` für die Vertriebsleitung, `sales-management` für
Management/Geschäftsführung und `sales-backoffice` für das Backoffice.

## Ansichtsmatrix

| Ansicht | Vertrieb | Vertriebsleitung | Management/GF | Backoffice |
|---|---|---|---|---|
| Meine Arbeitsliste | eigene, Team umschaltbar | alle Vorgänge des Tenants sowie eigene | nach Freigabe | nach Aufgabe |
| Cockpit | ja, lesen | ja | ja | nein |
| Team-Steuerung | ja, lesen | ja | ja | nein |
| Meeting Report | ja, lesen | ja | ja | nein |
| Analyse | ja, lesen | ja | ja | nein |
| Kundenstamm/Karte | ja, lesen | ja | ja | nein |
| Ziele und Pace | teamweit sichtbar | ja | ja | nein |
| Aufräumen | nein | ja | ja | ja |

Die Vertriebsleitung erhält für die erste Arbeitsliste eine serverseitig
erzwungene tenantweite Ansicht. Normale Vertriebsbenutzer bleiben auf ihren
CRM-Besitzer und nicht zugeordnete Vorgänge begrenzt.

Die erweiterte Report-Lesesicht ist die ausdrückliche Gesprächsentscheidung
vom 19.09.2026. Sie gilt innerhalb des aktiven Tenants, auch für die zugehörigen
Datensatznachweise. Sie erweitert weder Arbeitslisten-Schreibrechte noch
Layout-/Benutzerverwaltung oder Bereinigungsaktionen. Kennzahlnachweise werden
serverseitig mit denselben Rollenfreigaben wie die Reports projiziert.

Die erste Arbeitslisten-API setzt diesen Grundsatz serverseitig um. Ein CRM-
Besitzer wird über die E-Mail des authentifizierten Plattform-Benutzers gesucht;
ein Benutzer ohne Zuordnung erhält nur nicht zugeordnete Vorgänge und eine
transparente Hinweismeldung. Ein Benutzer kann fremde, besitzerbezogene
Vorgänge auch über eine direkt bekannte ID nicht erledigen oder zurückstellen.
Eine explizite tenantbezogene Zuordnung in der Sales-App hat Vorrang vor dem
E-Mail-Fallback. Sie wird ausschließlich durch Tenant-Administratoren gepflegt
und verbindet die stabile Plattform-Subject-ID mit einer synchronisierten
`SalesOwner`-ID. Die Vertriebsleitung benötigt für die tenantweite Ansicht kein
persönliches Mapping.

## Direkt bearbeitbare Reportseite

Die fachlichen Reports sind eigenständige Komponenten in einem gemeinsamen
Seitenbaum. Tenant-Admins bearbeiten die Seite direkt über den Button
„Layout bearbeiten“: Sie können Grid, Tabs, Akkordeon, Überschrift und
Text hinzufügen, bei Tabs/Akkordeons Abschnitte anlegen und benennen und jeden
Report an beliebiger Stelle platzieren. Die Sales-App speichert den Baum als
internes JSON über `PUT /api/reports/layout`; es gibt dafür keine rohe
Webpart- oder Layout-Einstellung im Mandantenportal. Das Defaultmodell enthält
alle Reports, einschließlich Servicefälle sowie Angebote/Aufträge/Rechnungen.

Die normale Ansicht filtert den bestehenden Seitenbaum auf das gewählte
Thema (seit 07.10.2026 horizontale Reiter und „Weitere Auswertungen“).
Container, Begleittexte, Sichtbarkeit und Rollenfreigabe bleiben erhalten;
ausgeblendete Vorfahren können nicht über die Navigation umgangen werden.
Gespeicherte Layouts werden nicht automatisch überschrieben. Der Editor zeigt
weiterhin den gesamten Baum; ausgeblendete Reports werden als solche erklärt.

Die Serverantwort enthält für jeden Report die effektive Rollenfreigabe. Ein
nicht freigegebener Report wird nicht gerendert. Die UI-Komposition ersetzt
keine Backend-Autorisierung.

## Schreib- und Freigabegrenzen

- Wiedervorlagen entstehen und ändern sich in der SalesPlattform.
- Ein vorgeschlagener Besitzerwechsel wird nur nach Entscheidung der Leitung
  ausgeführt und mit altem Besitzer, neuem Besitzer, Zeitpunkt und Regel
  protokolliert.
- Die Plattform ändert Deal-, Lead- oder Kundenstatus nicht automatisch, wenn
  das Pflichtenheft eine Freigabe verlangt.
- Dubletten werden niemals automatisch zusammengeführt. „Kein Duplikat“ ist
  eine persistente Entscheidung.
- Bei aktiviertem Zoho-Rückschreiben wird ein Merge im CRM vollzogen; die
  Plattform synchronisiert anschließend.
- Erledigte Wiedervorlagen, protokollierte Anrufe und Besitzerwechsel sind die
  ausdrücklich genannten optionalen Rückschreibefälle.

## Identität und Mandantentrennung

Jeder geschützte Backend-Endpunkt muss die Identity Platform verwenden. Die
Tenant-ID wird aus dem authentifizierten Kontext genommen; Datenzugriffe müssen
tenant-isoliert sein. Keine Funktion darf Daten allein anhand einer vom Client
übergebenen Tenant-ID freigeben.

## Sichtbarkeit als Sicherheitsanforderung

Filter in der Oberfläche sind keine ausreichende Zugriffskontrolle. Besitzer-
und Rollenfilter müssen im Backend bzw. Datenzugriff durchgesetzt werden. Die
spätere Teamansicht braucht daher eine explizite Berechtigung und darf nicht
aus einer persönlichen Liste durch bloßes Entfernen eines UI-Filters entstehen.
