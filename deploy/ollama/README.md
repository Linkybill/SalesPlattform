# Ollama-Kontext für den Sales-Agenten

Der Dienst muss genügend Kontext für Systemanweisung, Werkzeugschemas, bisherigen
Dialog, aktuellen Auftrag und Werkzeugergebnisse bereitstellen. Alle diese
Nachrichten werden bei jeder Werkzeugiteration übertragen. Bei 4096 Tokens hat
Qwen den Auftrag nach dem Infoabruf im echten Test verloren, obwohl er auf dem
HTTP-Weg vorhanden war.

`60-sales-context.conf` gehört auf dem Ollama-Host nach
`/etc/systemd/system/ollama.service.d/60-sales-context.conf`. Anschließend
`systemctl daemon-reload` und `systemctl restart ollama.service` ausführen.
Die Installation erfolgt über den geschützten Operatorzugang. Das App-Publishing
ändert keine Hostdienste. Bei Modellwechseln explizite `num_ctx`-Modellparameter
prüfen: sie können den Dienststandard überschreiben.

Nach dem ersten Modellaufruf über `/api/ps` prüfen, dass `context_length` mindestens
32768 beträgt. Ein erfolgreicher App-Rollout allein ist dafür kein Nachweis.
Die OpenAI-kompatible Schnittstelle kann `num_ctx` nicht pro Anfrage setzen:
[Ollama-Dokumentation](https://github.com/ollama/ollama/blob/main/docs/api/openai-compatibility.mdx#setting-the-local-context-size).

`tests/SalesStrategy` prüft die serialisierten Nachrichten mit dem echten
OpenAI-Adapter über mehrere SSE-Werkzeugiterationen. Optionaler echter Modelltest:
lokaler, nur an `127.0.0.1:11439` gebundener SSH-Tunnel zum Ollama-Socket;
isolierte PostgreSQL-Testdatenbank über `SALES_CHAT_TEST_POSTGRES` und
`SALES_CHAT_LIVE_PROBE=1`. Der Test verwendet ausschließlich synthetische Daten,
bereitet höchstens Bestätigungskarten vor und führt keine produktiven Änderungen aus.
