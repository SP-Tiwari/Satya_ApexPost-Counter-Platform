# ApexPost Debugging Log (Week 6 A4)

Three investigations, one for each A4 technique. Each records the symptom, the hypothesis, the tools, the evidence, the root cause, the fix and the regression test. The evidence is in [docs/week6/debugging/](docs/week6/debugging/).

## Contents

1. [Requirements and where they are met](#1-requirements-and-where-they-are-met)
2. [Environment](#2-environment)
3. [Investigation 1: conditional breakpoint and tracepoint](#3-investigation-1-conditional-breakpoint-and-tracepoint)
4. [Investigation 2: Diagnostic Tools memory snapshots](#4-investigation-2-diagnostic-tools-memory-snapshots)
5. [Investigation 3: memory dump analysis](#5-investigation-3-memory-dump-analysis)
6. [Evidence index](#6-evidence-index)

## 1. Requirements and where they are met

| Requirement (A4) | Investigation | Fix | Regression test | Evidence |
|---|---|---|---|---|
| Conditional breakpoint, tracepoint or hit count, for a bug that appears only for certain data | 1: scans rejected when the URL's tracking number is lowercase | [TrackedShipmentApplicationService.cs](src/ApexPost.Application/Services/TrackedShipmentApplicationService.cs), `UploadOnceAsync` | `ScanUploadTests.Upload_LowercaseTrackingNumberInTheRoute_AcceptsTheScan` | 01a–01d |
| Visual Studio Diagnostic Tools (memory snapshots) for a performance or allocation issue | 2: the shipment list loads every scan to show only the latest | [SqlTrackedShipmentRepository.cs](src/ApexPost.Infrastructure/Persistence/Sql/SqlTrackedShipmentRepository.cs), `GetPageAsync` | `ShipmentListTests.List_LoadsOnlyTheLatestScanOfEachShipment` | 02a, 02b, 02d |
| Memory dump of the running API, analysed with `dotnet-dump` (`dumpheap -stat`, `gcroot`) to find a leak | 3: a static cache that never shrinks (lab reproduction) | Lab leak removed | `MemoryRetentionTests.ApiAssembly_HasNoStaticFieldHoldingAGrowableCollection` | 03a, 03b |
| Dump files are never committed | 3 | Dumps written outside the repository and deleted after analysis | – | 03a |

## 2. Environment

- Visual Studio Community, Debug configuration, startup project `ApexPost.Api`, launch profile `https` (`https://localhost:7280`).
- .NET 10, SQL Server (the developer database from User Secrets; the integration tests use a disposable SQL Server database).
- Requests were sent with a Development courier token for the fictional courier `COURIER-DEMO-07`, from `POST /dev/token`. No token appears in any evidence file.
- Data: the fictional demo shipments `APX-90000001` to `APX-90000026`.
- `dotnet-dump` 10.0.750501.

## 3. Investigation 1: conditional breakpoint and tracepoint

**Symptom.** `POST /api/v1/shipments/apx-90000001/scans`, with a valid scan for `APX-90000001`, returned 200 but stored nothing:

```json
{"accepted":0,"duplicatesSkipped":0,"rejected":1,
 "rejections":[{"scanId":"scan::3f1c2a9e-7b4d-4e8a-9c21-5d6e7f8a9b01","reason":"The scan is for APX-90000001, not apx-90000001."}]}
```

The same scan sent with the uppercase URL is accepted. The bug appears only for one kind of data: a tracking number in the URL whose letters are not uppercase.

**Hypothesis.** Three layers disagree about case:
- the route constraint `regex(^APX-\d{8}$)` ([ShipmentRoutes.cs](src/ApexPost.Api/Controllers/ShipmentRoutes.cs)) matches without regard to case, as ASP.NET Core route regexes do;
- the `TrackingNumber` column uses SQL Server's default case-insensitive collation, so `FindAsync("apx-90000001")` finds the shipment;
- `RejectionReason` then compares the scan's tracking number with the route value using `StringComparison.Ordinal`.

Swagger UI applies the OpenAPI pattern case-sensitively in the browser and refuses the lowercase value, so the request was sent directly to the API.

**Tools.**
- A conditional breakpoint in `TrackedShipmentApplicationService.RejectionReason` (line 259 at the time), condition `!string.Equals(scan.TrackingNumber, trackingNumber, StringComparison.Ordinal)`, so it stops only on a mismatch.
- A tracepoint at line 256 with *Continue code execution*, message `RejectionReason: scan {scan.ScanId} body={scan.TrackingNumber} route={trackingNumber}`.
- Locals and Call Stack at the stop.

**Evidence.**
- [01a](docs/week6/debugging/01a-conditional-breakpoint-condition.png): the breakpoint's condition.
- [01b](docs/week6/debugging/01b-breakpoint-hit-locals-callstack.png): stopped on the condition (`→ true`). Locals show `scan.TrackingNumber = "APX-90000001"` and `trackingNumber = "apx-90000001"`, and `CourierId = "COURIER-DEMO-07"`. The Call Stack runs from `PartnerApiKeyMiddleware` through `ShipmentScansController.Upload`, `UploadScansAsync`, `SqlUnitOfWork.ExecuteInTransaction` and `UploadOnceAsync` to `RejectionReason`: the shipment was found, and the request reached the comparison.
- [01c](docs/week6/debugging/01c-tracepoint-output.png): the tracepoint (red diamond, line 256) logged `RejectionReason: scan "scan::3f1c…" body="APX-90000001" route="apx-90000001"` in the Output window without stopping.

**Root cause.** The service compared each scan with the tracking number as typed in the URL. The route and the database had already accepted that value without regard to case, so a correct scan was rejected because of letter case alone.

**Fix.** `UploadOnceAsync` compares each scan with the stored `shipment.TrackingNumber`, the canonical value, instead of the route value. The scan's own tracking number must still match exactly, so a lowercase number in the request body is still rejected. No validation was weakened.

**Regression test.** `Upload_LowercaseTrackingNumberInTheRoute_AcceptsTheScan` in [ScanUploadTests.cs](tests/ApexPost.Api.IntegrationTests/ScanUploadTests.cs), against SQL Server. It failed before the fix (`Accepted = 0, Rejected = 1`) and passes after it. The full API suite passed (368 tests at that point). See [01d](docs/week6/debugging/01d-regression-test-before-after.txt).

## 4. Investigation 2: Diagnostic Tools memory snapshots

**Symptom.** `GET /api/v2/shipments` returns at most one scan per shipment (`latestScan`), and `GET /api/v1/shipments` returns none. The repository's `GetPageAsync` used `.Include(shipment => shipment.Scans)`, which loads each shipment's whole scan history.

**Hypothesis.** Every list request loads, and then throws away, every scan except the latest one, so the allocation grows with scan history rather than with page size.

**Tools.**
- Diagnostic Tools → Memory Usage: snapshot #3, taken once the API was warm, as a baseline; then snapshot #4, taken while paused at a breakpoint after `GetPageAsync` returned, at line 63 of [V2/ShipmentsController.cs](src/ApexPost.Api/Controllers/V2/ShipmentsController.cs).
- A Watch window on the loaded page.

The first pair of snapshots (#1 and #2) mostly measured first-request start-up (+67,899 objects), so a warm baseline was used.

**Evidence.**
- [02a](docs/week6/debugging/02a-diagnostic-tools-snapshots.png): paused in `List` at line 63; snapshot #4 has 1,969 more objects (+135 KB) than the warm baseline #3, all held during one list request.
- [02b-diagnostic-tools-snapshots](docs/week6/debugging/02b-diagnostic-tools-snapshots.png): snapshots #1 to #3 before the list request. #2 is +67,899 objects (first-request start-up) and #3 −108, so #3 is the warm baseline.
- [02b-snapshot-diff](docs/week6/debugging/02b-snapshot-diff.png) and [02b1-snapshot-diff](docs/week6/debugging/02b1-snapshot-diff.png): snapshot #4 compared with baseline #3 ("Compare With Baseline: Snapshot #3"). The type view totals a Count Diff of +1,870 and a Size Diff of +127,056 bytes; the second view is the same comparison scrolled to the unchanged types and the reference pane.
- [02b](docs/week6/debugging/02b-watch-scans-loaded.png), at the same stop:

| Watch expression | Value |
|---|---|
| `page.Items.Count` | 28 shipments |
| `page.Items.Sum(s => s.Scans.Count)` | 54 scans loaded |
| `page.Items.Count(s => s.LatestScan != null)` | 21 scans used |

33 of the 54 scan objects (61%) were loaded only to be discarded. With the demo data the absolute cost is small; it grows with every scan a shipment receives, for up to 50 shipments per page.

**Root cause.** The list query reused the full `Include` from the single-shipment query, although a list needs only the latest scan.

**Fix.** `GetPageAsync` uses a filtered include that loads one scan per shipment: scan time descending, then scan ID descending in the `Latin1_General_BIN2` collation, `Take(1)`. The binary collation orders scan IDs by ordinal, the same order `TrackedShipment.LatestScan` uses, so the chosen scan is the same even when two scans share a time. The column's case-insensitive collation could choose a different one.

**Regression test.** `List_LoadsOnlyTheLatestScanOfEachShipment` in [ShipmentListTests.cs](tests/ApexPost.Api.IntegrationTests/ShipmentListTests.cs), against SQL Server. It uploads three scans, two with the same time, and checks that the list loads exactly one scan and that it is the one `LatestScan` picks from the full history. It failed before the fix ("The collection contained 3 items") and passes after it. API (369), Infrastructure (264) and admin panel (82) suites passed. See [02d](docs/week6/debugging/02d-regression-test-before-after.txt).

## 5. Investigation 3: memory dump analysis

> **Lab exercise.** The API had no static cache that grows (its singletons are `TimeProvider`, `NoSignedInStaff` and `AccessTokenIssuer`), so, as A4 allows, a leak was reproduced on purpose. It was added for this investigation only, ran in Development only, and was removed as the fix. It was never a production defect.

**The reproduced defect.** A temporary `LabScanHistoryCache` in `src/ApexPost.Api/Lab/`, called from a Development-only middleware, "remembered" every `GET …/scans` request in a `static Dictionary<string, LabScanHistoryEntry>` keyed by `HttpContext.TraceIdentifier`. Each entry held a 32 KB payload.

**Symptom.** The API's memory grows with every scan-history request and never falls back.

**Hypothesis.** Something long-lived holds a reference to per-request objects, so the garbage collector can never release them.

**Tools.** `dotnet-dump collect --type Heap` against the running API (PID 14880), twice: after 100 requests and after 400. Then `dotnet-dump analyze` with `dumpheap -stat`, `dumpheap -type`, `dumpobj` and `gcroot`. The dump files were written outside the repository and deleted after the analysis.

**Evidence.** All from [03a](docs/week6/debugging/03a-dump-analysis.txt):

| Measure | Dump 1 (100 requests) | Dump 2 (400 requests) |
|---|---|---|
| `LabScanHistoryEntry` objects | 100 | 400 |
| `System.Byte[]` | 6,274,116 bytes | 17,213,811 bytes |
| All objects on the heap | 345,001 | 248,057 |

Ordinary garbage was collected between the dumps (97,000 fewer objects), yet the heap grew by 7.2 MB. `Byte[]` grew by 10.9 MB, matching 300 requests × 32 KB, and there is exactly one entry per request served.

`gcroot` on one entry shows a single path from the runtime's static-field storage:

```text
-> System.Object[]                                   (static field storage)
-> Dictionary<String, LabScanHistoryEntry>           (LabScanHistoryCache.Entries)
-> Dictionary<String, LabScanHistoryEntry>+Entry[]
-> ApexPost.Api.Lab.LabScanHistoryEntry
```

**Root cause.** A static, unbounded dictionary, keyed by a value that is new on every request. Nothing is ever read back or removed, and the static field roots every entry for the life of the process.

**Fix.** The lab cache and its middleware were removed. Per-request data belongs in request-scoped services. A real cache needs a size limit and expiry, for example `IMemoryCache` with `SizeLimit`.

**Regression test.** `ApiAssembly_HasNoStaticFieldHoldingAGrowableCollection` in [MemoryRetentionTests.cs](tests/ApexPost.Api.IntegrationTests/MemoryRetentionTests.cs) fails if any `ApexPost` type in the API assembly declares a static field of a growable collection type (`List<>`, `Dictionary<,>`, `ConcurrentDictionary<,>` and others). It failed with the leak present (`["ApexPost.Api.Lab.LabScanHistoryCache.Entries"]`) and passes after the fix. The full API suite (370) passed. See [03b](docs/week6/debugging/03b-regression-test-before-after.txt).

## 6. Evidence index

| File | Shows |
|---|---|
| [01a-conditional-breakpoint-condition.png](docs/week6/debugging/01a-conditional-breakpoint-condition.png) | Breakpoint Settings with the conditional expression |
| [01b-breakpoint-hit-locals-callstack.png](docs/week6/debugging/01b-breakpoint-hit-locals-callstack.png) | Stopped on the condition, with Locals and Call Stack |
| [01c-tracepoint-output.png](docs/week6/debugging/01c-tracepoint-output.png) | The tracepoint and its Output message |
| [01d-regression-test-before-after.txt](docs/week6/debugging/01d-regression-test-before-after.txt) | Investigation 1 test, red then green |
| [02a-diagnostic-tools-snapshots.png](docs/week6/debugging/02a-diagnostic-tools-snapshots.png) | Memory Usage snapshots, paused in the list request |
| [02b-watch-scans-loaded.png](docs/week6/debugging/02b-watch-scans-loaded.png) | Watch: 28 shipments, 54 scans loaded, 21 used |
| [02b-diagnostic-tools-snapshots.png](docs/week6/debugging/02b-diagnostic-tools-snapshots.png) | Snapshots #1 to #3 and the warm baseline #3 |
| [02b-snapshot-diff.png](docs/week6/debugging/02b-snapshot-diff.png) | Snapshot #4 compared with baseline #3: +1,870 objects, +127,056 bytes |
| [02b1-snapshot-diff.png](docs/week6/debugging/02b1-snapshot-diff.png) | The same comparison, scrolled to the unchanged types and the reference pane |
| [02c-after-fix-watch.png](docs/week6/debugging/02c-after-fix-watch.png) | Despite its name, the same debugging session as 02b (process 12524, snapshot #4, line 63) with the same **pre-fix** values: 28 shipments, 54 scans loaded, 21 used. It is not after-fix evidence; the fix is proven by the regression test (02d) |
| [02d-regression-test-before-after.txt](docs/week6/debugging/02d-regression-test-before-after.txt) | Investigation 2 test, red then green |
| [03a-dump-analysis.txt](docs/week6/debugging/03a-dump-analysis.txt) | `dotnet-dump` collect, `dumpheap`, `dumpobj` and `gcroot` output |
| [03b-regression-test-before-after.txt](docs/week6/debugging/03b-regression-test-before-after.txt) | Investigation 3 test, red then green |
