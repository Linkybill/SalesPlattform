# Vault, App-Settings und Service-Kommunikation

## Kontextabgleich 30.11.2026

Regelaufgabenreset fordert `ZohoCRM.modules.tasks.DELETE`; bestehende OAuth-Verbindungen benötigen gegebenenfalls erneute Autorisierung. Keine Secrets oder Vault-Konfiguration hier geändert.

Jobumbenennung/Fünf-Minuten-Takt liegen ausschließlich in Sales. Shared bleibt unverändert. Die historische Angabe „Plattform behält Scheduling“ gilt nicht für das aktuelle appOwnedJobs-Modell. Unknown blockiert keinen neuen Import; nachfolgende Entscheidung ist verbindlich.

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

## Installationsmodus mit lokaler Datenhaltung (04.11.2026, in Integration)

Bei gesetzter `IdentityPlatform:Installation` liegen Kundendaten, App-Settings,
Jobparameter/-ergebnisse und fachliche Joblogs im Kundensystem. Secretwerte
werden über den lokalen Vault der Installation aufgelöst; kein automatischer
Rückfall auf den zentralen Vault. Der Browser bezieht Jobdetails über den eigenen
App-Router. Die Plattform behält Scheduling, Freigaben und technische IDs/Zustände.
Allgemeine technische Joblogs enthalten in diesem Modus keine fachlichen Meldungen.
Die unten beschriebenen zentralen Vault-/Diagnosepfade gelten für den bisherigen
Deploymentmodus. Ausführung und Live-Abnahme des neuen Installationsmodus sind
gesondert nachzuweisen; maßgeblich ist der Plattform-Implementierungskontext.

Zoho-OAuth-Rücksprünge werden im Installationsmodus aus der geprüften öffentlichen
App-Origin abgeleitet; keine localhost-Vorgabe für Kundeninstallationen. Die
CRM-Laufprüfung verwendet den Shared-Statusclient mit Installation und Tenant.
Ein nicht bestätigbarer Status stoppt die Bereinigung alter Läufe; Zeitablauf
oder fehlende Erreichbarkeit gelten nicht als Beleg für einen verwaisten Import.

Bei kontrollierten Platzierungswechseln bleiben Callback-Adressen, Channel-IDs,
Tokenhashes, Relay-Bestätigungen und Wiederanlaufzustand in
`integration_hook_handoffs`/`integration_hook_handoff_channels` dieser lokalen
Datenbank. Die Plattform erhält nur eine explizite technische Erfolgsquittung
zum vorher authentifizierten Job-/Transition-/Tenant-Kontext. Warnungen oder
allgemeiner Job-Erfolg ersetzen diese Quittung nicht. Weitere Wechsel bleiben
bis zur Quittung gesperrt; eine Reaktivierung mit neuer Leasegeneration beseitigt
keine alte offene Pflicht. Geschäftliche Ergebnisse werden nicht hochgeladen.

## Zusätzliche Report-AppSettings (09.10.2026, lokal)

Normale tenantApp-Einstellungen, keine Secrets:
sales.reports.dormantMonths (5), disinterestStatuses, activeCustomerStatuses,
lostCustomerStatuses sowie attainmentGreen/Red (90/70), winRateGreen/Red
(35/20), coverageGreen/Red (3/2). Namenslisten sind exakt, ohne Beachtung
der Groß-/Kleinschreibung, durch Semikolon getrennt. Schwellen sind im Manifest
deklariert; widersprüchliche Ampelschwellen liefern keine erfundene Bewertung.

sales.reports.locations ist ein JSON-Objekt für ergänzende Standorte.
Schlüssel owner:<interne GUID> bzw. lead:<interne GUID>; Werte mit latitude,
longitude, countryCode, postalCode. Leerer Standard: {}. Kanonische
Kundenkoordinaten bleiben führend; keine CRM-Schreiboperation.
Nur schematisches Beispiel: {"owner:<ID>":{"latitude":0,"longitude":0}}.
Erfolglose-Anruf-Reports verwenden die vorhandenen sales.rules.call*-Grenzen.


Abgleich: 19.09.2026. Diese Datei beschreibt die verbindlichen
Anforderungen der SalesPlattform, keine Fehler- oder Datenhistorie.
Paket-Pins am 06.10.2026: Shared 0.1.77 und React 0.1.60 (Registry geprüft).
Die folgende datierte
Diagnoseintegration nennt ihre damaligen Prüf-/Veröffentlichungsstände;
externe CI-Secrets wurden beim aktuellen Dokuabgleich nicht neu abgefragt.

## Ergänzung: zentrale Diagnoseintegration (14.09.2026)

Sales verwendet das zentrale Logging über `AddIdentityPlatform` und die
`IdentityPlatformApplication`-Shell. Kein eigener Logserver/Collector. Technische
Fehler, abgefangene Datenbankausfälle, Job-Logs sowie fehlgeschlagene HTTP-Aufrufe
werden mit App-/Tenant-/Trace-Kontext exportiert. CRM-Datensätze, Mailinhalte,
Settingswerte, Headers und Tokenantworten gehören ausdrücklich nicht ins Log.
Damals waren NuGet **0.1.70** und React **0.1.55** veröffentlicht und regulär referenziert
(Plattform-Publish `34868012893`). Correlation-ID und Span-/Parent-IDs verbinden
Browser-, Router-, Backend- und HTTP-Abhängigkeitsmeldungen.

Lokale Abnahme nach Veröffentlichung: native Windows-Registry-Restores mit
frischen Caches, Backendbuild, Frontend-`npm ci`, Typprüfung und Build bestanden.
Reports, Arbeitslisten, CRM-Integration, Benutzerzuordnung und Usage melden auch
abgefangene UI-Fehler mit technischer Kategorie; keine Fehlermeldungen aus
Responsebodys weiterreichen. Manifest und Lockfile verwenden das reguläre
Registry-Paket; temporäre Testfeeds/Archive sind nicht mehr erforderlich.
Ein Serverrollout bleibt separat nötig. GitHub-CI benötigt noch das fehlende
`PACKAGES_TOKEN`-Secret. Verbindliche Releasefolge und unabhängige Versionsnummern:
`IdentityPlattform/docs/central-logging.md`.

Die Plattform ist für Vault-Betrieb und technische Client-Provisionierung
zuständig. Kanonische Referenzen im benachbarten Plattform-Repository:

- [Vault: Speicherung, Registrierung, Neustart und Recovery](../../../../IdentityPlattform/docs/vault.md)
- [Service-to-Service: Tokenvertrag und Deployment-Credentials](../../../../IdentityPlattform/docs/service-to-service-auth.md)
- [Plattform-KI-Kontext](../../../../IdentityPlattform/docs/ki-kontext.md)

## Settings und Zuständigkeiten

Sales definiert seine eigenen Settings in `backend/manifest.json`. Normale
`tenantApp`- und `appUser`-Werte liegen als JSON in der Tenant-Datenbank der App:
bei Shared tenant-isoliert im gemeinsamen Datenspeicher, bei Dedicated in der
Kundendatenbank. Das Ziel ergibt sich ausschließlich aus dem Plattform-Binding.
Secretwerte aller Scopes werden ausschließlich im zentralen Vault gespeichert.

| Setting / Credential | Scope | Speicherung und Zweck |
| --- | --- | --- |
| `crm.integration` | `tenantApp` | Normales Setting; Auswahl `none` oder `zoho` |
| `zoho.datacenter` | `tenantApp` | Normales Setting; Standard `eu` |
| `zoho.clientId` | `tenantApp` | Normales Setting; Client-ID der Zoho-Anwendung |
| `zoho.webhookUrl` | `tenantApp` | Normales Setting; öffentliche Callback-Basis-URL des jeweiligen Mandanten; erforderlich für Zoho-Hooks |
| `zoho.webhookDiagnostic` | `tenantApp` | Boolean, standardmäßig false; ohne Ablauf einschaltbarer Testmodus ohne Channel-/Tokenprüfung, seit Auftrag 19.10. mit normaler Queue/Verarbeitung gültiger Ereignisse; keine Secrets im Log oder Queue-Payload |
| `zoho.clientSecret` | `tenantApp` | `secret: true`; Client-Secret in Vault |
| `integration.zoho.default.refresh-token` | `tenantApp` | Internes Credential ohne Manifest-Editor; nach erfolgreichem OAuth vom Zoho-Adapter in Vault gespeichert |

Client-ID und Datacenter sind keine Secrets. Der Tenant-Admin pflegt die
Zoho-Konfiguration im Tenant Portal unter **SalesPlattform → AppSettings**.
Unter **Zoho Webhook-URL** wird der für diesen Kunden eingerichtete Sales-Einstieg
mit `/api/integrations/zoho/webhook` eingetragen. Verschiedene Kunden dürfen
unterschiedliche Frontend-Hosts verwenden. Übersicht und Hook-Job lesen bei jedem
Aufruf denselben aktuellen Tenant-App-Wert, unabhängig von OAuth und ohne Neustart.
Ein fehlender oder ungültiger Wert wird nicht durch eine Deployment-URL ersetzt.
Die Tenant-ID wird auf jüngsten Benutzerauftrag vom 17.10.2026 wieder als
Queryparameter `tenant_id` ergänzt. Der zwischenzeitliche Pfad-Versuch ist für
neue Registrierungen abgelöst. Der vorhandene Router unterstützt beide Formen.
Die Basisadresse im Setting bleibt unverändert und enthält keinen Tenant.
Nach Änderung den Job
„CRM-Hooks erneuern“ starten; bereits gültige Subscriptions mit anderer URL
werden dabei ersetzt. Das Setting richtet weder DNS noch Routing oder TLS ein.
Die Zoho-Felder werden bei `crm.integration = zoho` eingeblendet. Das
Secret-Passwortfeld setzt einen neuen Wert; gespeicherte Secretwerte werden
in normalen Settings-Antworten nicht zurückgegeben.

Die Zoho-OAuth-Verbindung wird anschließend in der Sales-Ansicht
**CRM-Integration → Zoho verbinden** aufgebaut. Codeaustausch, Provider-URLs,
Token-Erneuerung und CRM-Aufrufe bleiben vollständig im Zoho-Adapter des
Sales-Backends. Die Plattform stellt nur den generischen Secret-Speicher
bereit und implementiert keine Zoho-Fachlogik.

`ZohoConnectionStore` speichert in `integration_connections` nur
Verbindungsmetadaten wie Provider, Aktivierung, API-Domain und Zeitpunkte.
Client-Secret und Refresh-Token werden nicht in der Sales-Datenbank abgelegt.
Es gibt keinen app-eigenen `TokenProtectionKey`, keine Secret-DB-Verschlüsselung
und keinen daraus abgeleiteten Schlüssel aus `RegistrationSecret`.

## Report-Zuordnung (09.10.2026)

Vier normale tenantApp-Settings in backend/manifest.json:
sales.reports.firstMeetingTypes, sales.reports.followUpMeetingTypes und
sales.reports.offerStageNames als Semikolonlisten exakter Anzeigenamen sowie
sales.reports.preparationDays (Standard 5). Pflege im Tenant Portal unter
SalesPlattform → AppSettings → Reports · Zuordnung. Keine Secrets, keine
AppUser-Overrides, keine CRM-Schreibvorgänge. Ein leerer Listenwert deaktiviert
die betreffende Gruppe. Änderungen werden mit der nächsten Reportabfrage
verwendet. Neue Manifest-Einträge werden beim Backend-Rollout registriert.

## Kommunikationsweg

```text
Tenant-Portal-Browser
  -> eigene Portal-/Platform-API
     -> Application Router -> Sales-App-Settings-Backend
        -> normales Setting: Tenant-Datenbank
        -> Secret: S2S -> Platform API -> Vault

Sales-Zoho-Adapter
  -> IApplicationSettingsSecretStore -> S2S -> Platform API -> Vault
  -> Zoho-OAuth / Zoho-CRM mit den serverseitig aufgelösten Credentials
```

Der Browser kommuniziert weder direkt mit Vault noch mit einem fremden
App-Backend. Sales verwendet `IApplicationSettingsSecretStore` aus
`IdentityPlatform.Shared`, keine eigene Vault-Verbindung. Der gemeinsame
Adapter transportiert GET/PUT/DELETE zum token-geschützten `/api`-Endpunkt der Platform
API mit App-Key, Tenant, Setting und Scope. Nur die Platform API besitzt die
Vault-Kubernetes-Auth und verwendet ihren `IPlatformSecretStore` direkt.

Der dedizierte Service-Secret-GET darf den Wert an das berechtigte Backend
liefern. Normale Settings-Antworten bleiben maskiert; Zoho-Tokens werden nie
an das Frontend geliefert, mit der ausdrücklich beauftragten Ausnahme des
Webhook-Verification-Tokens für den Tenant-Admin-Postman-Export vom 16.10.2026
(siehe Entscheidungen). OAuth-Access-/Refresh-Tokens bleiben im Backend.
Secret-Bodies, Tokenantworten und Credentials
dürfen nicht protokolliert oder ins Repository aufgenommen werden.
Für den ausdrücklich angeforderten Zoho-Supportmitschnitt vom 21.10.2026
protokolliert ausschließlich ein manueller Hook-Neuaufbau die Callback-URL
als Teil einer redigierten Kopie des ausgehenden Registrierungsbodys in den
tenantgeschützten Jobdetails. Die sichtbare Job-Meldung und der zentrale
Logexport beginnen mit dem API-Pfad und nennen Modul, Channel-ID und API-Ziel.
Die Callback-Adresse einschließlich Tenant-Query steht im redigierten JSON-Body
der aufklappbaren Jobdetails.
Webhook-Verification-Token und OAuth-Header bleiben aus den Jobdetails ausgeschlossen.

Die Sales-Backend-Konfiguration filtert technische `Information`-Meldungen der
Kategorien `Microsoft`, `System.Net.Http.HttpClient`,
`IdentityPlatform.Dependency` und `IdentityPlatform.Shared.Jobs.PlatformJobWorker`.
Warnungen und Fehler dieser Quellen bleiben sichtbar. Eigene Sales-Infoeinträge
wie `POST /crm/v8/actions/watch` bleiben in den zentralen Logs; die vollständigen
Job-Ereignisse werden weiter in der Job-Historie gespeichert. Damit wird die
automatische Spiegelung von Job-Infoeinträgen ins zentrale Log vermieden.
`IdentityPlatform.Request` bleibt auf Info-Stufe für die zentrale
HTTP-Requestübersicht.

## Service-Identität und fachliche Rollen

Service-to-Service-HTTP-Aufrufe verwenden Keycloak-Client-Credentials aus
`ServiceAuthentication`. Im aktuellen Plattformvertrag sind Client-ID und
Audience `portalapp`, die technische Realm-Rolle heißt `service-to-service`.
Die gemeinsame Service-Identität ist noch keine individuelle Identität je
App-Workload. Endpunkte müssen ihre App-/Tenant-/Benutzerprüfungen beibehalten.

Bei benutzerbezogenen Aufrufen bleibt `Authorization: Bearer ...` der
Benutzer-Token. Der separate Header
`X-Identity-Platform-Service-Authorization` trägt den technischen Token.
Ein Service-Account ersetzt weder Tenant-Admin noch fachliche Sales-Rollen.
Menschen erhalten keine Rolle `service-to-service`.

Die fachlichen Rollen bleiben `sales-user`, `sales-manager`,
`sales-management` und `sales-backoffice`, tenant-scoped gemäß dem
[Rollenvertrag](./04-rollen-ansichten-und-berechtigungen.md). Technische
Keycloak-Provisionierung erfolgt ausschließlich beim Start der Platform API;
sie darf den gemeinsamen Benutzer-Client-Scope `roles` nicht einschränken.
Router-Trust und `RegistrationSecret` sind zusätzliche, getrennte Verträge,
kein Ersatz für S2S-OAuth oder fachliche Autorisierung.

Das Laufzeit-Client-Secret wird aus dem Kubernetes-Secret
`identity-platform-secrets`, Schlüssel `PORTALAPP_CLIENT_SECRET`, als
`ServiceAuthentication__ClientSecret` injiziert. Es gehört zur
Deployment-Konfiguration, nicht zu den Zoho-App-Settings. Bei einer Rotation
müssen Plattform-Provisionierung und alle konsumierenden Workloads denselben
Wert bekommen und neu gestartet werden. Paket-Credentials wie
`GITHUB_PACKAGES_TOKEN` sind hiervon vollständig unabhängig.

Seit der Deployment-Bereinigung kommen diese Backend-Werte ausschließlich aus
dem gemeinsamen Runtime-Profil (`deploy/app-runtime.mjs` in der Plattform).
Die App erzeugt oder rotiert keine RabbitMQ-Zugangsdaten und betreibt keinen
eigenen Broker. Kubernetes-Secret-Verweise bleiben `valueFrom.secretKeyRef`;
keine zusätzlichen literalen `value`-Setter für dieselbe Variable. Frontends
erhalten keine Backend-/RabbitMQ-/Registrierungs-Credentials. App-eigene
Zoho- und fachliche Mail-Settings bleiben davon getrennt.

## Registrierung und Betriebspflichten

- `IdentityPlatform.Shared` registriert das Manifest bei jedem Sales-Backend-
  Start. Die Platform API stellt dabei die Vault-Policy/-Rolle ausschließlich
  für die gerade registrierende App sicher, auch bei unverändertem Manifest.
- Der App-Host startet erst nach erfolgreicher Registrierung weiter. Bei
  vorübergehend nicht verfügbarem Vault bleibt die Registrierung blockiert
  und wird wiederholt. Settings-Lese-/Schreibaufrufe provisionieren keine Rollen.
- Nach einem vollständigen Vault-Reset benötigt Sales seine eigene erneute
  Registrierung. Ein AufmassApp-Neustart schaltet Sales nicht frei. Gelöschte
  Secretwerte werden durch Registrierung nicht rekonstruiert.
- Ein normaler Plattform-/App-Neustart mit erhaltenem Vault-Datenspeicher
  erhält die Secrets. Init, Unseal, Sicherung und Recovery gehören ausschließlich
  zum Plattform-Lifecycle; die Sales-Skripte führen keinen Vault-Bootstrap aus.
- Weder Vault-Instanz noch Schlüsseldienst oder Unseal-Material gehören auf
  jeden App-Server. Betriebsdetails werden nur in der Plattform gepflegt.
- Paketstände stehen in den `.csproj`- und `package*.json`-Dateien. Shared-
  Änderungen benötigen zuerst eine veröffentlichte neue NuGet-Version und
  danach ein Consumer-Update. API-only-Provisionierung und Dokumentation
  benötigen keinen neuen Shared-/React-Paketstand.

Maßgebliche Sales-Dateien: `backend/manifest.json`,
`backend/Integrations/Zoho/ZohoConfigurationService.cs` und
`backend/Integrations/Zoho/ZohoConnectionStore.cs`.

PLZ-Flächenansicht: sales.reports.postalAreas enthält eine GeoJSON-
FeatureCollection mit Polygon/MultiPolygon, properties.countryCode und
properties.postalPrefix. Kein externer Upload von Kundendaten. Fehlende,
leere oder ungültige Grenzkonfiguration aktiviert keine erfundenen Flächen.
