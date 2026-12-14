# ApexPost Observability (Week 6 A5)

Structured logging with Serilog, sensitive-data masking, OpenTelemetry tracing and metrics, and a distributed trace from the admin panel through the API to SQL Server.

## Contents

1. [Requirements and where they are met](#1-requirements-and-where-they-are-met)
2. [Architecture](#2-architecture)
3. [Logging conventions](#3-logging-conventions)
4. [What is never logged](#4-what-is-never-logged)
5. [Telemetry: OpenTelemetry](#5-telemetry-opentelemetry)
6. [Distributed tracing: admin panel → API → SQL](#6-distributed-tracing-admin-panel--api--sql)
7. [Configuration](#7-configuration)
8. [Tests](#8-tests)
9. [Running it and capturing the evidence](#9-running-it-and-capturing-the-evidence)
10. [Limitations](#10-limitations)

## 1. Requirements and where they are met

| Requirement (A5) | Implementation | Proof |
|---|---|---|
| Serilog in the API, and in the web front end where relevant | API and admin panel: `builder.AddApexPostObservability(...)` in [ApexPost.Api/Program.cs](src/ApexPost.Api/Program.cs) and [ApexPost.Admin/Program.cs](src/ApexPost.Admin/Program.cs), from [ObservabilityRegistration.cs](src/ApexPost.Observability/ObservabilityRegistration.cs) | `ObservabilityTests` |
| Message templates with properties, never string interpolation | Every log call uses a template, for example `"A staff sign-in was refused for staff ID {StaffId}."` ([StaffTokensController.cs:81](src/ApexPost.Api/Controllers/V2/StaffTokensController.cs#L81)) and the request template in §3 | Code review; the file sink stores each template (`@mt`) with its properties |
| Enrichers: machine, environment, correlation ID, user or courier ID | `WithMachineName`, `WithEnvironmentName`, `Service`, `FromLogContext`; per request `CorrelationId` (W3C trace ID) and `UserId` (courier ID or staff ID) | `FailedSignIn_IsLoggedWithItsStaffIdAndCorrelationId_ButNeverThePassword` |
| `UseSerilogRequestLogging` | `app.UseApexPostRequestLogging()` first in both pipelines | Same test (method, path, status, elapsed, correlation ID) |
| Minimum levels and overrides in configuration | `Serilog:MinimumLevel` in both `appsettings.json` files | §7 |
| At least two sinks | Console and a rolling JSON file (daily, 7 files, 10 MB each) | §7; files under `logs/` |
| No sensitive data in logs, with proof | [SensitiveDataMaskingEnricher.cs](src/ApexPost.Observability/SensitiveDataMaskingEnricher.cs) | 14 masking tests (§8) |
| Telemetry (OpenTelemetry, chosen instead of Application Insights): requests, dependencies (SQL and HTTP), exceptions, a custom metric | ASP.NET Core, HttpClient and SqlClient instrumentation, `RecordException = true`, counter `apexpost.scans.uploaded` | `ScanUpload_RecordsTheCustomSpanAndTheScansUploadedMetric`; screenshots 03, 11, 14, 15 (§9) |
| A trace across components, W3C `traceparent`, the same trace ID in logs and in the trace view, one custom `ActivitySource` span | Admin panel → API → SQL; span `ApexPost.ScanUpload` from `ActivitySource("ApexPost.Api")` | §6; screenshots 02–05, 11, 14, 16 and the log excerpt (§9) |

## 2. Architecture

```
Browser ─▶ ApexPost.Admin ──HTTP + traceparent──▶ ApexPost.Api ──SqlClient──▶ SQL Server
              │ Serilog + OTel                       │ Serilog + OTel
              ▼                                      ▼
        console, logs/apexpost-admin-*.log     console, logs/apexpost-api-*.log
              └────── OTLP (traces, metrics, logs) ───┴──▶ Aspire Dashboard (http://localhost:18888)
```

- **`src/ApexPost.Observability`** (new class library) holds the shared setup, so the API and the panel configure logging and telemetry the same way without duplicated code. It references no other ApexPost project, so the admin panel still has no path to the data layer.
- **`src/ApexPost.Api/Observability/ApiTelemetry.cs`** holds the API's own `ActivitySource` and `Meter`, both named `ApexPost.Api`.
- Telemetry backend: the standalone **.NET Aspire Dashboard** container, which receives OTLP and shows traces, metrics and structured logs. It runs locally and needs no cloud account.

## 3. Logging conventions

| Convention | Rule |
|---|---|
| Templates | Always a message template with named properties (`{StaffId}`, `{TrackingNumber}`); never `$"..."` interpolation, so every value stays a queryable property |
| Request log | One event per request: `HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms`. The path excludes the query string |
| Correlation ID | `CorrelationId` is the W3C trace ID of the request (`Activity.Current.TraceId`). The same 32-hex-digit value is the trace ID in the trace view and the `traceparent` header, so one value finds the logs and the trace. The console line also shows it as `(trace …)` |
| User | `UserId` is the courier ID (`courierId` claim) or the staff ID (`sub`); never a name or e-mail address |
| Common properties | `MachineName`, `EnvironmentName`, `Service` (`ApexPost.Api` or `ApexPost.Admin`), `TraceId`, `SpanId` |
| Levels | `Information` by default; `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore` and `System.Net.Http.HttpClient` at `Warning`, because the request log and the traces already cover them |
| Exceptions | Logged once by the API's exception handler, `logger.LogError(exception, "An unexpected error reached the exception handler.")` ([ApiExceptionHandler.cs:37](src/ApexPost.Api/Errors/ApiExceptionHandler.cs#L37)), with the exception object, not its text in the message; also recorded on the request span (`RecordException`) |

Example (console):

```
[19:05:12 INF] HTTP POST /api/v2/auth/token responded 401 in 182.4 ms (trace 4bf92f3577b34da6a3ce929d0e0e4736)
```

Example (file, compact JSON, one event per line):

```json
{"@t":"2026-12-13T13:35:12.4410000Z","@mt":"HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms","@tr":"4bf92f3577b34da6a3ce929d0e0e4736","@sp":"00f067aa0ba902b7","RequestMethod":"POST","RequestPath":"/api/v2/auth/token","StatusCode":401,"Elapsed":182.4,"CorrelationId":"4bf92f3577b34da6a3ce929d0e0e4736","MachineName":"…","EnvironmentName":"Development","Service":"ApexPost.Api"}
```

These two examples show the format. Real lines from the running API are in [rolling-file-log-excerpt.txt](docs/week6/a5-observability/rolling-file-log-excerpt.txt) (§9).

## 4. What is never logged

[SensitiveDataMaskingEnricher](src/ApexPost.Observability/SensitiveDataMaskingEnricher.cs) runs last in the enrichment chain, before any sink, and replaces values with `***`.

| Masked when the property or field name contains | Why |
|---|---|
| `password`, `passwd`, `secret`, `token`, `apikey`, `authorization`, `cookie`, `signingkey`, `connectionstring` | Credentials and keys |
| `phone`, `email`, `recipientname`, `recipientaddress`, `sendername`, `documentidentifier` | Personal data of recipients, senders and staff |

- Matching ignores case, underscores and hyphens (`api_key`, `X-Api-Key`).
- It also applies inside destructured objects (`{@Request}`), dictionaries (for example a header dictionary) and sequences.
- It works on every sink, including the providers that tests attach.

Further rules, applied in code rather than by masking:

- The request log has no query string and no request or response body.
- Staff sign-in failures log the staff ID only ([StaffTokensController](src/ApexPost.Api/Controllers/V2/StaffTokensController.cs)); the password never reaches a log call.
- The courier client redacts every HTTP header in its logs and never logs tokens ([MOBILE-SECURITY.md](MOBILE-SECURITY.md)).
- The custom span and metric carry tracking numbers and counts only. The metric has no courier tag, so it holds no personal data and its cardinality stays low.

## 5. Telemetry: OpenTelemetry

OpenTelemetry was chosen over Application Insights because it runs fully locally (no Azure subscription) and is vendor-neutral: the same OTLP export could go to Application Insights through the Azure Monitor exporter.

| Signal | Source | Where |
|---|---|---|
| Requests | ASP.NET Core instrumentation (server spans, `http.server.request.duration`) | API and admin panel |
| Dependencies: HTTP | HttpClient instrumentation (client spans; injects `traceparent`) | Admin panel → API |
| Dependencies: SQL | SqlClient instrumentation (`OpenTelemetry.Instrumentation.SqlClient` 1.21.0): one span per command | API → SQL Server |
| Exceptions | `RecordException = true`: an exception event on the request span | Both |
| Custom span | `ApexPost.ScanUpload` from `ActivitySource("ApexPost.Api")`, a child of the request span, with tags `apexpost.tracking_number`, `apexpost.scan.batch_size`, `.accepted`, `.duplicates`, `.rejected` | [ShipmentScansController.Upload](src/ApexPost.Api/Controllers/ShipmentScansController.cs) |
| Custom metric | Counter `apexpost.scans.uploaded` (unit `{scan}`) from `Meter("ApexPost.Api")`, tag `outcome` = accepted, duplicate or rejected: **scans uploaded per batch** | [ApiTelemetry.cs](src/ApexPost.Api/Observability/ApiTelemetry.cs) |

Export is over OTLP for traces, metrics and logs. Serilog forwards each masked event to the logging providers (`writeToProviders: true`), and OpenTelemetry's logging provider exports it, so the dashboard's *Structured logs* page shows the same events with their trace and span IDs (screenshots 01 and 02). Export is switched on only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. The `https` launch profiles of the API and the panel set it to `http://localhost:4317`. Tests and plain runs export nothing.

## 6. Distributed tracing: admin panel → API → SQL

1. The browser asks the panel for a page, for example `/shipments`. The panel's ASP.NET Core instrumentation starts the **root span** and its trace ID.
2. The panel calls the API through the typed client. The HttpClient instrumentation starts a **client span** and adds the W3C header `traceparent: 00-<trace-id>-<span-id>-01` to the request.
3. The API's ASP.NET Core instrumentation reads `traceparent` and continues the **same trace** with a server span.
4. EF Core runs the query; the SqlClient instrumentation records a **SQL span** under the API span.
5. For a scan upload, the API adds the custom **`ApexPost.ScanUpload`** span between the request span and its SQL spans.

The panel's and the API's request logs both carry `CorrelationId` = that trace ID, so searching the logs for the trace ID shown in the dashboard finds the matching events in both services.

To see the `traceparent` header itself, send a request with your own header and look for it in the trace view:

```powershell
$traceId = -join ((1..32) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) })
Invoke-WebRequest https://localhost:7280/api/v2/shipments?pageSize=1 -Headers @{ traceparent = "00-$traceId-0000000000000001-01"; Authorization = "Bearer <token from /dev/token>" }
$traceId   # search for this trace ID in the dashboard and in logs/apexpost-api-*.log
```

## 7. Configuration

Both `appsettings.json` files have a `Serilog` section (the API's is shown; the panel's differs only in the file name and has no EF Core override):

```json
"Serilog": {
  "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File" ],
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning",
      "System.Net.Http.HttpClient": "Warning"
    }
  },
  "WriteTo": [
    { "Name": "Console", "Args": { "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} (trace {TraceId}){NewLine}{Exception}" } },
    { "Name": "File", "Args": { "path": "logs/apexpost-api-.log", "rollingInterval": "Day", "retainedFileCountLimit": 7,
      "fileSizeLimitBytes": 10485760, "rollOnFileSizeLimit": true,
      "formatter": "Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact" } }
  ]
}
```

| Setting | Where | Value |
|---|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `Properties/launchSettings.json` (`https` profile) of the API and the panel | `http://localhost:4317` |
| Service names | Code | `ApexPost.Api`, `ApexPost.Admin` |
| Log files | Relative to the working directory | `logs/` (ignored by Git: `*.log`) |

Packages: `Serilog.AspNetCore` 11.0.1, `Serilog.Enrichers.Environment` 3.0.1, `OpenTelemetry.Extensions.Hosting`, `.Instrumentation.AspNetCore`, `.Instrumentation.Http`, `.Exporter.OpenTelemetryProtocol` and (API only) `.Instrumentation.SqlClient`, all 1.21.0.

`System.Text.Json` is pinned to 11.0.1 in `ApexPost.Observability.csproj`. The Serilog configuration package brought in `System.Text.Json` 11.0.0, which NuGet's audit reports as a high-severity vulnerability (GHSA-jhxf-6qff-p2jg); see [SECURITY-FINDINGS.md](SECURITY-FINDINGS.md) F9.

## 8. Tests

[ObservabilityTests](tests/ApexPost.Api.IntegrationTests/ObservabilityTests.cs), 15 tests in `ApexPost.Api.IntegrationTests`:

| Test | Proves |
|---|---|
| `IsSensitive_RecognisesSecretsAndPersonalData` (12 cases) | Which names are masked, and that identifiers such as `StaffId`, `TrackingNumber` and `RecipientCity` are not |
| `MaskingEnricher_MasksPropertiesDestructuredObjectsAndDictionaries` | A password property, a destructured object with a token and a nested phone number, and a header dictionary with `Authorization` are all masked; other values are kept |
| `FailedSignIn_IsLoggedWithItsStaffIdAndCorrelationId_ButNeverThePassword` | End to end through the API's real Serilog pipeline: a refused sign-in with a known password logs the staff ID, and one structured request event (method, path, 401, elapsed time, 32-hex-digit correlation ID). The password appears in no log event |
| `ScanUpload_RecordsTheCustomSpanAndTheScansUploadedMetric` | A scan upload produces the `ApexPost.ScanUpload` span with its tags, and the counter records the accepted scan |

## 9. Running it and capturing the evidence

1. Start the Aspire Dashboard (Docker):
   ```powershell
   docker run --rm -d --name aspire-dashboard -p 18888:18888 -p 4317:18889 -e DASHBOARD__FRONTEND__AUTHMODE=Unsecured mcr.microsoft.com/dotnet/aspire-dashboard:latest
   ```
   Open <http://localhost:18888>. Unsecured mode is for this local lab only.
2. Restart the API and the admin panel with their `https` profiles (Visual Studio or `dotnet run --launch-profile https`), so they pick up `OTEL_EXPORTER_OTLP_ENDPOINT`.
3. Sign in to the panel as `demo-staff-04`, open **Shipments** and then a shipment's details.
4. Upload a scan as a courier (the commands in [ADMIN-PANEL.md](ADMIN-PANEL.md) or the Swagger UI), so the custom span and metric appear.

### 9.1 Evidence in `docs/week6/a5-observability/`

Captured on 2026-12-13 from the running API, admin panel and Aspire Dashboard.

| File | What is visible | Requirement it proves |
|---|---|---|
| [01-dashboard-structured-logs-request-events.png](docs/week6/a5-observability/01-dashboard-structured-logs-request-events.png) | Dashboard *Structured logs*: 140 events from `ApexPost.Admin` and `ApexPost.Api`, each with the template `HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed…}` and a trace link | Request logging in both services; message templates (not interpolated text); logs exported with their trace |
| [02-dashboard-log-entry-trace-and-span-id.png](docs/week6/a5-observability/02-dashboard-log-entry-trace-and-span-id.png) | One request event from `ApexPost.Api` (category `Serilog.AspNetCore.RequestLoggingMiddleware`) with TraceId `242d68a029ebcc4200a29ad0a798ff02`, SpanId `912e605beba1fe66` and the resource `service.name = ApexPost.Api` | The log event carries the trace and span ID |
| [03-trace-admin-api-sql.png](docs/week6/a5-observability/03-trace-admin-api-sql.png) | Trace `242d68a…`: `GET /shipments/{TrackingNumber}` in `ApexPost.Admin` → two `HTTP GET 200` client spans → `GET api/v{version}/shipments…` in `ApexPost.Api` → `SELECT [t].[TrackingNumber]…` SQL spans; 3 resources, depth 4, 8 spans | **Distributed trace admin panel → API → SQL** |
| [04-trace-api-server-span-details.png](docs/week6/a5-observability/04-trace-api-server-span-details.png) | The API server span `912e605beba1fe66` (Kind Server, GET, 200, route, port 7280) | The same span ID as the log event in 02: **the same trace and span appear in the logs and in the trace view** |
| [05-trace-span-json-trace-parent-ids.png](docs/week6/a5-observability/05-trace-span-json-trace-parent-ids.png) | The OTLP JSON of that span: `traceId 242d68a0…`, `spanId 912e605b…`, `parentSpanId 39fb5472dbe2d16b` | W3C trace context: the API span's parent is the admin panel's client span, so the context arrived through the `traceparent` header |
| [06-metrics-admin-meters-list.png](docs/week6/a5-observability/06-metrics-admin-meters-list.png) | Dashboard *Metrics* for `ApexPost.Admin`: the ASP.NET Core meters and instruments | Metrics exported |
| [07-metric-admin-authentication-duration-graph.png](docs/week6/a5-observability/07-metric-admin-authentication-duration-graph.png) | `aspnetcore.authentication.authenticate.duration` graph | Built-in metric over time |
| [08-metric-admin-authentication-duration-table.png](docs/week6/a5-observability/08-metric-admin-authentication-duration-table.png) | The same metric as a P50/P90/P99 table, filtered by result and the `Cookies` scheme | Metric dimensions |
| [09-metric-admin-counts-table.png](docs/week6/a5-observability/09-metric-admin-counts-table.png) | A counts table (13 → 84) for an `ApexPost.Admin` instrument; the instrument name is scrolled out of view | Metrics over time (supporting only) |
| [10-metric-api-active-requests.png](docs/week6/a5-observability/10-metric-api-active-requests.png) | `ApexPost.Api` instruments and `http.server.active_requests` with its method filters; the table still shows "Loading…" | API metrics exported (supporting only) |
| [rolling-file-log-excerpt.txt](docs/week6/a5-observability/rolling-file-log-excerpt.txt) | Real lines of `src/ApexPost.Api/logs/apexpost-api-20261213.log`: a scan upload sent with `traceparent: 00-2bce61ad23f56ae5c36425ecc3726a31-…-01` and logged with `@tr` and `CorrelationId` = that trace ID, `UserId` = `COURIER-DEMO-07`, `MachineName`, `EnvironmentName`, `Service`; a refused sign-in logged with the staff ID only; 0 occurrences of the probe password and 0 JWT-like strings in both log files | **Rolling file sink; W3C `traceparent` continued by the API; the same trace ID in the header and the log; enrichers; nothing sensitive logged** |

| [11-trace-scan-upload-custom-span-and-sql.png](docs/week6/a5-observability/11-trace-scan-upload-custom-span-and-sql.png) | Trace `2bce61ad23f56ae5c36425ecc3726a31` (the scan upload sent with that `traceparent`): `POST api/v{version}/shipments/…` → **`ApexPost.ScanUpload`** (0.16 s) → `SELECT [t].[TrackingN…`, `SELECT [TrackedShipmentScans]`, `INSERT [TrackedShip…`. The details pane shows the SQL span (`db.system.name microsoft.sql_server`, `db.namespace ApexPostDb`) | **The custom span**, as a child of the request span and the parent of the SQL spans; SQL dependency spans; the trace ID sent in `traceparent` is the trace's ID |
| [12-dashboard-log-entry-correlation-and-user-id.png](docs/week6/a5-observability/12-dashboard-log-entry-correlation-and-user-id.png) | An `ApexPost.Api` request log entry: `CorrelationId 24cf6bb0…`, `UserId demo-staff-04`, `RequestMethod GET`, `RequestPath /api/v2/shipments/APX-90000016`, `StatusCode 200`, `Elapsed 6.9853`, `SourceContext Serilog.AspNetCore.RequestLoggingMiddleware` | Structured properties; correlation ID and user ID enrichers; request logging |
| [13-dashboard-traces-list-admin-and-api.png](docs/week6/a5-observability/13-dashboard-traces-list-admin-and-api.png) | 199 traces; the `ApexPost.Admin` page traces contain spans from both `ApexPost.Admin` and `ApexPost.Api`; the scan-upload traces at 7:48 PM | Every panel page request is one trace across both services |

| [14-scan-upload-span-attributes.png](docs/week6/a5-observability/14-scan-upload-span-attributes.png) | The same trace with **`ApexPost.ScanUpload`** selected (span `b1f1dbbb9ffd63e0`, Kind Internal, 0.16 s): `apexpost.scan.accepted 1`, `apexpost.scan.batch_size 1`, `apexpost.scan.duplicates 0`, `apexpost.scan.rejected 0`, `apexpost.tracking_number APX-90000009` | **The custom span and all five of its attributes** |
| [15-metric-scans-uploaded.png](docs/week6/a5-observability/15-metric-scans-uploaded.png) | Dashboard *Metrics*, resource and meter `ApexPost.Api`: `apexpost.scans.uploaded`, "Scans received in courier upload batches, by outcome.", 1 scan at 8:10:31 PM, filter `outcome` = accepted, duplicate, rejected | **The custom metric** and its `outcome` dimension |
| [16-console-structured-log.png](docs/week6/a5-observability/16-console-structured-log.png) | The API console (content root `src\ApexPost.Api`): `[HH:mm:ss INF] HTTP {method} {path} responded {status} in {ms} ms (trace {id})` for GET, POST and PUT, statuses 200/301/304. The 19:15:43 line carries trace `242d68a029ebcc4200a29ad0a798ff02`, the trace in screenshots 02–05 | **Console sink**, request logging, and the same trace ID in the console and in the trace view |

### 9.2 Coverage

Every A5 item in §1 has visible evidence: structured logs (01, 02, 12, 16), console and rolling-file sinks (16, log excerpt), request logging and enrichers (12, 16, log excerpt), masking (log excerpt; tests in §8), the admin panel → API → SQL trace (03–05, 13), the same trace ID in logs and traces (02, 04, 16), `traceparent` continuation (log excerpt, 11), the custom span with its attributes (11, 14) and the custom metric (15). The automated tests in §8 prove the same behaviour on every test run.

The custom span and the custom metric are also proven by the automated test `ScanUpload_RecordsTheCustomSpanAndTheScansUploadedMetric` (§8), and masking by the masking tests and the log excerpt above.

## 10. Limitations

| Limitation | Effect |
|---|---|
| The dashboard keeps telemetry in memory | Restarting the Aspire Dashboard container clears its traces, metrics and logs; the rolling files keep the logs |
| The Web app (Weeks 2–3) keeps its existing logging | A5 asks for Serilog in the web front end "where relevant"; the admin panel is the front end that calls the API, so it is the one that takes part in the trace |
| Masking is by property name | A secret written into the message text itself, rather than as a property, would not be recognised. The template convention (§3) prevents that |
