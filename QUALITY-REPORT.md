# ApexPost — Code Quality Report (Week 6, A1)

This report records the SonarQube analysis of the ApexPost solution for Week 6 Part A1: the baseline before any fixes, the quality gate, the fixes and the numbers after them.

**Status: baseline, after and final analyses done (2026-12-13 and 2026-12-14).** Three analyses were run on the SonarQube server with OpenCover coverage: `week6-baseline` (before the fixes), `week6` (after them) and a final `week6` run on 2026-12-14, after the 182 issues still open had been remediated (§11.4). **The final run has 0 open issues and a passed quality gate** (§11.5). Every number below was read from the SonarQube Web API and is saved in [`docs/week6/a1-sonarqube/`](docs/week6/a1-sonarqube/). **The baseline is a current-working-tree baseline, not a clean Week 5 baseline:** it analyses branch `week6-security-admin` with its uncommitted Week 6 work (admin panel, API staff sign-in, demo seeder), because no commit separating that work was made before the analysis (§3).

## Contents

1. [Assignment requirements (A1)](#1-assignment-requirements-a1)
2. [SonarQube server and project](#2-sonarqube-server-and-project)
3. [Analysed code](#3-analysed-code)
4. [Quality gate](#4-quality-gate)
5. [Test projects and coverage (coverlet, OpenCover)](#5-test-projects-and-coverage-coverlet-opencover)
6. [Exclusions](#6-exclusions)
7. [Commands](#7-commands)
8. [Test execution results](#8-test-execution-results)
9. [Baseline metrics](#9-baseline-metrics)
10. [Baseline findings](#10-baseline-findings)
11. [Fixes and after numbers](#11-fixes-and-after-numbers)
12. [Known limitations and accepted risks](#12-known-limitations-and-accepted-risks)
13. [Pending items](#13-pending-items)
14. [Evidence](#14-evidence)
15. [Reproducing the analysis](#15-reproducing-the-analysis)
16. [Requirement traceability](#16-requirement-traceability)

## 1. Assignment requirements (A1)

From the Week 6 assignment, A1 "SonarQube code quality and quality gate" (12 marks):

| # | Requirement | Where it is addressed |
|---|---|---|
| R1 | Run SonarQube Community Edition locally (Docker) or SonarCloud against the whole solution | [§2](#2-sonarqube-server-and-project), [§7](#7-commands) |
| R2 | Import test coverage from the Week 5 suite, coverlet in OpenCover format | [§5](#5-test-projects-and-coverage-coverlet-opencover) |
| R3 | Record a baseline before any fixes: quality gate result; bugs, vulnerabilities, security hotspots and code smells; coverage and duplications; technical debt and debt ratio | [§9](#9-baseline-metrics), [§10](#10-baseline-findings) |
| R4 | Define or customise a quality gate (the assignment's examples: new code coverage ≥ 70 %, no new Critical or Blocker issues, every security hotspot reviewed) | [§4](#4-quality-gate) |
| R5 | Fix issues and re-run: at least three code smells; one method with high cognitive complexity refactored below the threshold with tests still green; every Critical or Blocker issue fixed or justified as a false positive | [§11](#11-fixes-and-after-numbers) |
| R6 | Show before and after numbers; explain any suppressed rule and why | [§11](#11-fixes-and-after-numbers) |
| R7 | Deliverable: QUALITY-REPORT.md with the baseline, the quality gate definition, the fixes, the after numbers and screenshots; screenshots of the Sonar dashboard before and after and of the quality gate in `docs/week6/` | This file, [§14](#14-evidence) |

The assignment also requires that the Week 5 test suite stays green.

## 2. SonarQube server and project

| Item | Value | How it was checked |
|---|---|---|
| Server | SonarQube Community Build 26.11.0.134175, Docker container `week6-sonarqube` (image `sonarqube:community`), `http://localhost:9000` | `docker ps`; `GET /api/system/status` returned `UP` (no authentication needed) |
| Database | Embedded (evaluation use only, as the server's banner states) | Server UI banner |
| Project | Key `ApexPost`, public | Scanner configuration of the last analysis (`.sonarqube/out/ScannerEngineInput.json`: `sonar.projectKey=ApexPost`); projects page |
| Other project on the server | One more project, whose quality gate is Failed | Projects page (2 projects). Its key has not been read from the server yet |
| Scanner | SonarScanner for .NET 12.1.0 (`dotnet-sonarscanner` global tool) | `dotnet tool list -g` |
| Edition limits | Community: one branch per project (the analysis of any Git branch updates the same project) | SonarQube Community edition |

The `ApexPost` project and its earlier analyses are kept. Nothing is deleted or reset; new analyses are added to its history.

## 3. Analysed code

| Analysis | Commit | Notes |
|---|---|---|
| Earlier analysis (2026-12-12, about 23:51 local time) | `1528dbc` on `week5-review-fixes` | Before Week 6. Coverage was imported from a Visual Studio coverage file (`sonar.cs.vscoveragexml.reportsPaths=coverage.xml`), not from coverlet |
| `week6-baseline` (2026-12-13, 18:11 local) | Working tree of `week6-security-admin` (HEAD `0eb4889`, plus uncommitted Week 6 work) | Before any A1 fix. Includes the M0.5 coverage configuration and the Week 6 admin panel, API staff sign-in and demo seeder, so it is **not** a clean Week 5 baseline. The Week 5 code itself is unchanged (`git diff 1528dbc 0eb4889` is empty) |
| `week6` (2026-12-13, 18:26 local) | Same working tree after the A1 fixes (§11) and the A2 fix F1–F3 | The "after" analysis. New code is measured against `week6-baseline` (*Previous version*) |
| Final `week6` run (2026-12-14, 07:53 local) | Same working tree after the remediation of the 182 remaining open issues (§11.4), with the Week 6 work added since the `week6` analysis | Same version `week6`; new code is still *Previous version* (§4.2). Coverage rerun, not reused |

## 4. Quality gate

### 4.1 Conditions as reported before M0.5

The custom gate's conditions, as first reported from the SonarQube UI, before the server API had been queried. They are kept here as the starting point; the gate actually applied was then read from the server API and confirmed in §4.2.

| Scope | Metric | Operator | Value |
|---|---|---|---|
| New code | Issues | greater than | 0 |
| New code | Security Hotspots Reviewed | less than | 100 % |
| New code | Coverage | less than | 80 % |
| New code | Duplicated Lines (%) | greater than | 3 % |
| Overall | Coverage | less than | 80 % |
| Overall | Duplicated Lines (%) | greater than | 3 % |
| Overall | Maintainability Issues | greater than | 0 |
| Overall | Maintainability Rating | worse than | A |
| Overall | Reliability Issues | greater than | 0 |
| Overall | Reliability Rating | worse than | A |
| Overall | Security Hotspots Reviewed | less than | 0 % |
| Overall | Security Issues | greater than | 0 |

**This gate is not the one applied to `ApexPost` today.** The `ApexPost` dashboard shows the gate as **Passed** with a Reliability rating of D and 21 reliability issues, which the conditions above would fail. `ApexPost` is therefore on another gate (most likely the built-in *Sonar way*, which checks new code only). The second project on the server, shown as Failed, is likely the one using this custom gate.

### 4.2 Applied quality gate: `Apex`

**Confirmed on the server (2026-12-13):** the gate `Apex` is the server's default gate, and its conditions, read with `GET /api/qualitygates/show?name=Apex`, are exactly the ten below. `ApexPost` is evaluated by it: `GET /api/qualitygates/project_status?projectKey=ApexPost` returns these conditions for both analyses (§9, §11). New code is *Previous version* (`GET /api/new_code_periods/show?project=ApexPost` returns `PREVIOUS_VERSION`). The two hotspot conditions are not listed in the project status because the project has no security hotspot to review.

| Scope | Metric | Condition (fails when) | Reason |
|---|---|---|---|
| New code | Issues | > 0 | No new issue of any severity. Stricter than the assignment's "no new Critical or Blocker issues" |
| New code | Security Hotspots Reviewed | < 100 % | The assignment's "every security hotspot reviewed", for new code |
| New code | Coverage | < 80 % | Stricter than the assignment's example of 70 %. The Week 6 admin panel is new code and is held to this |
| New code | Duplicated Lines (%) | > 3 % | Keeps copy-paste out of new code |
| Overall | Coverage | < 80 % | Keeps the Week 5 test investment from eroding |
| Overall | Duplicated Lines (%) | > 3 % | Same, for the whole code base |
| Overall | Maintainability Rating | worse than A | Bounds technical debt by the debt ratio instead of a raw count |
| Overall | Reliability Rating | worse than A | No open bug above the lowest severity |
| Overall | Security Hotspots Reviewed | < 100 % | "Every security hotspot reviewed", for the whole code base |
| Overall | Security Issues | > 0 | No open vulnerability |

Changes from §4.1, with the reason for each:

| Change | Reason |
|---|---|
| Removed *Overall Maintainability Issues > 0* | The assignment does not ask for zero existing issues. Hundreds of existing code smells would fail the gate permanently, so the gate would say nothing about new work. The Maintainability Rating condition still bounds the debt, and *New Issues > 0* stops new smells |
| Removed *Overall Reliability Issues > 0* | Same reason. The Reliability Rating condition (A) still requires every reliability issue above the lowest severity to be fixed |
| *Overall Security Hotspots Reviewed* changed from < 0 % to < 100 % | "Less than 0 %" can never fail, so it enforced nothing. 100 % is the assignment's "every security hotspot reviewed" |

New code is defined as **Previous version**: the baseline ran as version `week6-baseline` and the analysis after the fixes as `week6`, so every change made in the fix milestone counts as new code.

## 5. Test projects and coverage (coverlet, OpenCover)

All nine test projects of the solution contribute to coverage. None is left out.

| Test project | Level | Tests in the baseline run |
|---|---|---:|
| `ApexPost.Domain.Tests` | Unit | 286 |
| `ApexPost.Application.Tests` | Unit (Moq) | 162 |
| `ApexPost.Infrastructure.Tests` | Integration (SQL Server) | 247 |
| `ApexPost.Api.IntegrationTests` | Integration (WebApplicationFactory, SQL Server) | 337 |
| `ApexPost.Web.IntegrationTests` | Integration (WebApplicationFactory, SQL Server) | 303 |
| `ApexPost.Courier.Offline.Tests` | Unit and integration (Couchbase Lite) | 88 |
| `ApexPost.Courier.Sync.Tests` | Unit | 215 |
| `ApexPost.Courier.Console.Tests` | Unit | 15 |
| `ApexPost.Specs` | BDD (Reqnroll) | 26 |

Configuration:

| Item | Value |
|---|---|
| Collector | `coverlet.collector` 10.1.1, the VSTest data collector ("XPlat Code Coverage"), referenced by each of the nine test project files (and by `tests/ApexPost.Admin.Tests`, added in Week 6 M1, after the baseline's code). The test projects use xUnit 2.9.3 on VSTest (`Microsoft.NET.Test.Sdk` 17.14.1), the runner this collector is made for. Version 10.1.1 was released on 2026-11-15 |
| Settings | [`tests/coverage.runsettings`](tests/coverage.runsettings): `Format` = `opencover`; `ExcludeByAttribute` = `GeneratedCodeAttribute`, `CompilerGeneratedAttribute`, `ExcludeFromCodeCoverageAttribute` |
| Output | One report per test project: `TestResults/coverage/<guid>/coverage.opencover.xml` (`TestResults/` is ignored by Git) |
| Import | `sonar.cs.opencover.reportsPaths=TestResults/coverage/*/coverage.opencover.xml`. The pattern is one folder deep on purpose: the TRX logger keeps copies of each report deeper down (`<run>/In/<machine>/`), and those copies are not imported a second time |
| Previous import (replaced) | `sonar.cs.vscoveragexml.reportsPaths=coverage.xml` (Visual Studio coverage format from `dotnet-coverage`) |

`[GeneratedCode]` marks the NSwag client (`src/ApexPost.Client/Generated/ApexPostApiClient.cs`), so it is not instrumented. No handwritten class is excluded from coverage by the collector.

## 6. Exclusions

| Property | Pattern | What it covers | Reason |
|---|---|---|---|
| `sonar.exclusions` | `**/obj/**` | Razor view classes (`*.cshtml.g.cs`), Regex source-generator output (`RegexGenerator.g.cs`), Reqnroll's generated feature classes, assembly info | Generated at build time, not source code. The earlier analysis reported issues in them, for example CS0164 in `RegexGenerator.g.cs` and CS0219/CS4014 attributed to the `.feature` files |
| `sonar.exclusions` | `**/bin/**` | Build output copies | Not source code |
| `sonar.exclusions` | `**/wwwroot/lib/**` | Third-party front-end libraries copied into the web projects: Bootstrap in `src/ApexPost.Admin/wwwroot/lib/` and Bootstrap, jQuery, jQuery Validation and jQuery Validation Unobtrusive in `src/ApexPost.Web/wwwroot/lib/` | Vendor code that is not maintained in this repository; its minified CSS would otherwise count as issues and duplication |
| `sonar.coverage.exclusions`, `sonar.cpd.exclusions` | `src/ApexPost.Client/Generated/**` | The NSwag client | Generated from `contracts/v2.json` and never edited by hand. Excluded from **coverage and duplication only**; its issues are still analysed (SonarQube already skips files marked `<auto-generated>`) |
| `sonar.coverage.exclusions`, `sonar.cpd.exclusions` | `**/Migrations/**` | EF Core migrations in `src/ApexPost.Infrastructure/Persistence/Sql/Migrations` | Generated by `dotnet ef`. Designer files repeat the model for each migration, which would count as duplication. Excluded from **coverage and duplication only**; issues are still analysed, except rule CA1861 (below) |

**Analyzer exception in the migrations folder (added 2026-12-14).** [`src/ApexPost.Infrastructure/Persistence/Sql/Migrations/.editorconfig`](src/ApexPost.Infrastructure/Persistence/Sql/Migrations/.editorconfig) sets `dotnet_diagnostic.CA1861.severity = none` for the `*.cs` files in that folder, and nothing else.

| Item | Value |
|---|---|
| Scope | Rule CA1861 only, in `src/ApexPost.Infrastructure/Persistence/Sql/Migrations/` only. Every other rule still applies to the migrations, and CA1861 still applies everywhere else |
| Mechanism | An analyzer severity setting, not a SonarQube exclusion: the analyzer no longer reports CA1861 in those files, so SonarQube has nothing to import |
| Reason | CA1861 asks for `static readonly` fields instead of constant array arguments in code that is called repeatedly. The generated `Up` and `Down` methods pass constant arrays such as column lists, and each migration runs once per database, so the change would gain nothing and would mean editing files that `dotnet ef` generates |
| Issues covered | 12: six in `20261031085407_InitialCreate.cs` and six in `20261031141512_AddPerformanceIndexes.cs` |
| Check | A local control build with the file left out reports exactly these 12 issues and no other issue in the folder; with the file it reports none |

The `*.Designer.cs` files and `ApexPostDbContextModelSnapshot.cs` carry EF Core's `<auto-generated>` header, which the analyzers skip by themselves, as before.

Not excluded: all handwritten production code in `src/` (including `Program.cs` files, controllers and views) and all handwritten test code in `tests/`. SonarScanner for .NET classifies the nine test projects as test code by itself, so their code is analysed with the test rules and does not count as coverable code.

## 7. Commands

All steps are in [`scripts/run-sonar-analysis.ps1`](scripts/run-sonar-analysis.ps1). The recorded analyses:

```powershell
./scripts/run-sonar-analysis.ps1 -Version week6-baseline -Configuration Release -SkipFrontEndAnalysis   # before the fixes
./scripts/run-sonar-analysis.ps1 -Version week6 -Configuration Release -SkipFrontEndAnalysis            # after the fixes
./scripts/run-sonar-analysis.ps1 -Version week6 -Configuration Release -SkipFrontEndAnalysis            # final run (2026-12-14), after §11.4; no -ReuseCoverage
```

What the script runs, in this order:

```powershell
dotnet build ApexPost.slnx --no-incremental -c Release
dotnet test ApexPost.slnx --no-build -c Release --settings tests/coverage.runsettings --collect "XPlat Code Coverage" `
  --results-directory TestResults/coverage --logger trx
dotnet sonarscanner begin /k:ApexPost /v:<version> /d:sonar.host.url=http://localhost:9000 /d:sonar.token=<from SONAR_TOKEN> `
  /d:sonar.cs.opencover.reportsPaths=TestResults/coverage/*/coverage.opencover.xml `
  /d:sonar.exclusions=**/obj/**,**/bin/**,**/wwwroot/lib/**[,**/*.js,**/*.css] `
  /d:sonar.coverage.exclusions=src/ApexPost.Client/Generated/**,**/Migrations/** `
  /d:sonar.cpd.exclusions=src/ApexPost.Client/Generated/**,**/Migrations/**
dotnet build ApexPost.slnx --no-incremental -c Release
dotnet sonarscanner end /d:sonar.token=<from SONAR_TOKEN>
```

| Option | Why it exists |
|---|---|
| Tests before `begin` | With the .NET 11 SDK, a `dotnet test` run between `begin` and `end` re-evaluated the scanner's MSBuild targets and removed the project data the build had written to `.sonarqube/out`. `end` then failed with "SonarQube was unable to collect the required information about your projects". Running the tests first fixed it; the coverage reports are the same |
| `-Configuration Release` | The API and the admin panel were running from Visual Studio, which locks the Debug output. Release builds into separate folders |
| `-SkipFrontEndAnalysis` | SonarQube analyses JavaScript and CSS with a Node.js bridge, which failed on this machine (`Cannot find module './package-….json'` in `.sonarqube/out/.sonar/.sonartmp`). The switch leaves out the five handwritten JS/CSS files (`site.js`, `transaction-create.js`, `site.css`, `_Layout.cshtml.css`, the admin panel's `app.css`); all C# and Razor code is analysed |
| `-ReuseCoverage` | Imports the reports already in `TestResults/coverage` without rerunning the tests. Used once, for a retry of the baseline right after a run whose tests had passed and before any code changed |

The token comes from the `SONAR_TOKEN` environment variable (process scope, then user scope). It is never printed, logged or written to a file; after each run the log was checked and did not contain it.

## 8. Test execution results

| Run | Build | Tests | Coverage reports | Record |
|---|---|---|---|---|
| M0.5, `-TestsOnly`, HEAD `0eb4889` | 0 warnings, 0 errors | **1,679 passed**, 0 failed | 9 | [`baseline-test-run.txt`](docs/week6/a1-sonarqube/baseline-test-run.txt) |
| `week6-baseline` (Release) | 0 warnings, 0 errors | **1,795 passed**, 0 failed, 0 skipped | 10 | [`week6-baseline-test-run.log`](docs/week6/a1-sonarqube/week6-baseline-test-run.log) |
| `week6`, after the fixes (Release) | 0 warnings, 0 errors | **1,800 passed**, 0 failed, 0 skipped (5 new A2 tests) | 10 | [`week6-after-test-run.log`](docs/week6/a1-sonarqube/week6-after-test-run.log) |
| Final `week6` run (Release, 2026-12-14) | 0 warnings, 0 errors | **1,815 passed**, 0 failed, 0 skipped (Week 6 tests added since the `week6` analysis; the §11.4 remediation removed none) | 10 | [`week6-final-test-run.log`](docs/week6/a1-sonarqube/week6-final-test-run.log) |

| Final Week 6 run (Release, 2026-12-14 18:45 UTC, all Week 6 work, no coverage collection) | 0 warnings, 0 errors | **1,831 passed**, 0 failed, 0 skipped | — | [`week6-final-test-run.txt`](docs/week6/week6-final-test-run.txt) |

The Week 5 suite stays green: every one of its tests is in the 1,800, in the 1,815 of the final analysis run and in the 1,831 of the final Week 6 run (which adds the A3 security-validation and later admin panel tests).

In the final run, the scanner's own build (between `begin` and `end`) reported 6 warnings and 0 errors. They are the six issues marked *False positive* (§11.2): SonarAnalyzer still raises them during the build, and the server keeps them resolved.

**Local coverage cross-check (M0.5).** The nine M0.5 reports merged with ReportGenerator 5.6.0 gave line coverage 93.3 % and branch coverage 79.5 % ([`baseline-coverage-summary.txt`](docs/week6/a1-sonarqube/baseline-coverage-summary.txt)). SonarQube combines lines and conditions into its own coverage figure, so the numbers differ.

## 9. Baseline metrics

From the `week6-baseline` analysis, read with `GET /api/measures/component` and `GET /api/qualitygates/project_status` ([`week6-baseline-analysis.txt`](docs/week6/a1-sonarqube/week6-baseline-analysis.txt)):

| Metric | Baseline |
|---|---|
| **Quality gate** | **Failed** (`ERROR`): *New Issues* 12 > 0, and *Reliability Rating* D (4) worse than A |
| Lines of code | 19,240 |
| Bugs / vulnerabilities / security hotspots / code smells | 1 / **0** / **0** / 220 |
| Issues by quality | Maintainability 203, Reliability 18, Security 0 |
| Issues by severity | Blocker 8, High 5, Medium 54, Low 34 |
| Ratings | Maintainability A, Reliability **D**, Security A |
| Coverage (overall / new code) | **90.3 %** (line coverage 93.0 %) / 87.1 % |
| Duplications | 1.0 % (11 blocks) |
| Technical debt / debt ratio | 774 min (about 12.9 h) / 0.1 % |
| Cognitive complexity (total) | 1,419 |

## 10. Baseline findings

| Group | Issues | Notes |
|---|---|---|
| Blocker | 8 × S2699 "add at least one assertion" | Seven Domain rule tests and one Courier.Offline test that check "does not throw" by simply calling the method |
| High | S3776 cognitive complexity ×3: [TransactionsController.cs:114](src/ApexPost.Web/Controllers/TransactionsController.cs#L114) (65), the Web [Program.cs](src/ApexPost.Web/Program.cs) top level (84 at the baseline; 86 from the `week6` analysis on, after the Week 6 startup changes), [MixedBasketApplicationService.cs:302](src/ApexPost.Application/Services/MixedBasketApplicationService.cs#L302) (27); S1994 loop without a stop condition at [SqlUnitOfWork.cs:25](src/ApexPost.Infrastructure/Persistence/Sql/SqlUnitOfWork.cs#L25); S8949 token not passed to `Task.Run` at [SyncCoordinator.cs:95](src/ApexPost.Courier.Sync/SyncCoordinator.cs#L95) | |
| Reliability (18) | S6966 ×12 (synchronous call in async code: `app.Run`, `Console.Error.WriteLine`, `TextWriter.WriteLine`, `RenderSection`), S6964 ×5 (value-type property on a form model), S8949 ×1 | S8949 is the only High one; it alone sets the rating to D |
| New code (12) | S1075 ×2, S6966, S1118 and ASP0027 on the admin panel's `public partial class Program`, S1192 ("Mumbai" ×4), CA1873, CA1826 ×3, SYSLIB1045, CA1859 | All in the Week 6 code; they fail *New Issues > 0* |
| Security | None | 0 vulnerabilities and 0 hotspots (A2 in [SECURITY-FINDINGS.md](SECURITY-FINDINGS.md)) |

## 11. Fixes and after numbers

### 11.1 Fixes

| # | Rule | Location | Fix | Proof |
|---|---|---|---|---|
| 1 | **S3776** cognitive complexity 27 > 15 | [MixedBasketApplicationService.cs](src/ApexPost.Application/Services/MixedBasketApplicationService.cs) `ProcessAsync` | Extracted `ValidateRequest` (identifiers, empty basket, request attributes, numeric limits, document pair) and `AddShippingLines` (pricing, weight limit, currency check). Removed the `shippingItems` list, which was filled but never read. Behaviour unchanged | Issue gone in `week6`; `CounterBasketApplicationServiceTests`, `TransactionApplicationServiceTests`, `UnitOfWorkBoundaryTests` and the SQL sale tests green (1,800 passed) |
| 2 | **S2699** ×8 (Blocker) | [MoneyOrderIdentityVerificationRuleTests.cs](tests/ApexPost.Domain.Tests/Rules/MoneyOrderIdentityVerificationRuleTests.cs), [ShippingWeightLimitRuleTests.cs](tests/ApexPost.Domain.Tests/Rules/ShippingWeightLimitRuleTests.cs), [CourierDatabaseTests.cs](tests/ApexPost.Courier.Offline.Tests/CourierDatabaseTests.cs) | `var exception = Record.Exception(...); Assert.Null(exception);` makes the "does not throw" check explicit | Blocker issues 8 → 0 |
| 3 | **S1994** (High) | [SqlUnitOfWork.cs:25](src/ApexPost.Infrastructure/Persistence/Sql/SqlUnitOfWork.cs#L25) | The retry loop is now bounded by `attempt <= MaximumAttempts`, followed by `UnreachableException` (every attempt returns or throws) | Concurrency retry tests green |
| 4 | **S6966** ×12 | `app.Run()` in the API, Web and admin `Program.cs`; console writes in the courier console, harness and client demo; `RenderSection` in [_Layout.cshtml](src/ApexPost.Web/Views/Shared/_Layout.cshtml) | `await app.RunAsync()`, `await ...WriteLineAsync(...)`, `@await RenderSectionAsync(...)` | Reliability issues 18 → 6 |
| 5 | **S1118 + ASP0027** (code smells) | Admin [Program.cs](src/ApexPost.Admin/Program.cs) | Removed `public partial class Program;`: since ASP.NET Core 10 the generated `Program` is public, and the 82 admin tests still start it with `WebApplicationFactory<Program>` | Admin tests green |
| 6 | **S1192** (code smell) | [DemoTrackedShipmentData.cs](src/ApexPost.Infrastructure/Persistence/DemoTrackedShipmentData.cs) | `Mumbai` constant instead of four literals | Demo data tests green |
| 7 | **S1075** ×2 (code smells) | [StaffSession.cs:27](src/ApexPost.Admin/Authentication/StaffSession.cs#L27), [RedirectToLogin.razor](src/ApexPost.Admin/Components/Shared/RedirectToLogin.razor) | Interpolated `$"/{relativePath}"` instead of concatenating a `"/"` literal | Session-expiry tests green |
| 8 | CA1826 ×3, SYSLIB1045, CA1859, CA1873 (code smells) | Admin and demo-seeder tests; Web `Program.cs` | Indexers instead of `Last()`/`LastOrDefault()`; `[GeneratedRegex]`; precise return type; `IsEnabled` check before a log call with a boxed argument | New-code issues 12 → 0 |

### 11.2 Justified, not changed

| Rule | Location | Decision | Reason |
|---|---|---|---|
| **S8949** (High, reliability) | [SyncCoordinator.cs:99](src/ApexPost.Courier.Sync/SyncCoordinator.cs#L99) | **False positive.** The fix was tried and reverted | Passing the shutdown token to `Task.Run` made a run cancelled before it started a cancelled task; `DisposeAsync` awaits that task after cancelling and threw `TaskCanceledException`. Four tests failed (`SyncCoordinatorTests.RepeatedOrFlappingEvents_AreDebounced`, `SyncIfOnline_SyncsOnlyWhenTheNetworkIsAvailable`, two `CourierConsoleTests`). The token already goes to `RunAsync`, which handles cancellation; a code comment now explains this |
| S6964 ×5 (Medium, reliability) | [CreateTransactionViewModel.cs](src/ApexPost.Web/Models/CreateTransactionViewModel.cs) lines 8, 16, 25, 49; [AdministrationViewModels.cs:27](src/ApexPost.Web/Models/AdministrationViewModels.cs#L27) | **False positive** | The rule targets JSON API models. These are HTML form models: the `bool` properties are checkboxes, where "not posted" deliberately means `false`, and `TransactionId` is a hidden field that the server generates and validates. Making them nullable or `required` would change form binding without adding safety |
| S3776 (High) | [TransactionsController.cs:114](src/ApexPost.Web/Controllers/TransactionsController.cs#L114) (65), Web [Program.cs](src/ApexPost.Web/Program.cs) top level (86) | **Accepted debt** (Week 2–3 code) | One complex method was refactored as required (#1). The controller action and the composition root need a larger, separately tested refactoring, recorded in §12. **Update (2026-12-14, §11.4):** `TransactionsController.Create` was refactored; the Web `Program.cs` top level is suppressed with a written justification, not refactored |

At the `week6` analysis, no rule was suppressed with `#pragma`, `[SuppressMessage]` or a rule exclusion. The final remediation (§11.4) changes this: it adds 50 `[SuppressMessage]` suppressions, each with a written justification, and the CA1861 exception for the migrations folder (§6). The six false positives above have since been marked *False positive* in the SonarQube UI with the reasons from this table (§15, step 1). They are not fixed in code, and they stay resolved after the final run.

### 11.3 Before and after

| Metric | `week6-baseline` | `week6` | Change |
|---|---|---|---|
| Quality gate | Failed: New Issues 12, Reliability D | **Failed: Reliability D only** (New Issues 0) | New-code condition now passes |
| New-code issues | 12 | **0** | −12 |
| Blocker issues | 8 | **0** | −8 |
| High issues | 5 | 3 | −2 (the remaining three are justified in §11.2) |
| Medium / Low issues | 54 / 34 | 41 / 31 | −13 / −3 |
| Code smells | 220 | **187** | −33 |
| Reliability issues | 18 | 6 | −12 |
| Bugs / vulnerabilities / security hotspots | 1 / 0 / 0 | 1 / 0 / 0 | — |
| Technical debt | 774 min | **554 min** | −220 min (−28 %) |
| Debt ratio | 0.1 % | 0.1 % | — |
| Coverage (overall / new code) | 90.3 % / 87.1 % | 90.3 % / 82.6 % | Overall unchanged; new code above the 80 % gate |
| Duplications (overall / new code) | 1.0 % | 1.1 % / 2.27 % | Within the 3 % gate |
| Lines of code | 19,240 | 19,257 | +17 |
| Tests | 1,795 passed | 1,800 passed | +5 |

Source: [`week6-after-analysis.txt`](docs/week6/a1-sonarqube/week6-after-analysis.txt). The reliability rating stays D because SonarQube counts the open S8949 issue (High). Once the six justified issues are marked *False positive* (§15, step 1), the rating is computed without them and the gate's last failing condition can pass. That status change is made in the UI and recorded in the screenshots. **Update:** the six issues are marked, and after the final run the reliability rating is A and the gate passes (§11.5).

### 11.4 Remediation of the remaining 182 open issues (2026-12-14)

After the `week6` analysis and the six *False positive* markings, 182 issues were open, all of them maintainability issues: 2 High, 36 Medium, 31 Low and 113 Info. Each one was handled in one of three ways:

| Disposition | Issues | What it means |
|---|---:|---|
| Fixed in code | **120** | The code was changed so that the rule is satisfied |
| Suppressed in code, with a written justification | **50** | The code is unchanged. A `[SuppressMessage]` attribute records the reason in its `Justification`; the scope of each is in the table below |
| CA1861 switched off in the migrations folder only | **12** | The migration files are unchanged; see §6 |
| **Total** | **182** | |

After the final run, SonarQube shows all 182 as *Fixed* (status closed). It does this for every issue that is no longer reported, so for the 62 suppressed or switched-off issues *Fixed* does not mean the code was changed. The six *False positive* issues are not among the 182 and are unchanged.

**Fixed in code (120):**

| Rules | Issues | Change |
|---|---:|---|
| S3928 ×2, CA2208, S1144, S1172, CA2254 | 6 | Defects: exceptions named a parameter that was not in scope (`ShipmentScanDocument`, `StockAdjustmentApplicationService`); an unused constant (`SqlScreenQueryService`); an unused parameter (`TransactionsController`); a log message template that varied between calls (`SyncCoordinator`). Exception types, messages and check order unchanged |
| S3776 | 1 | `TransactionsController.Create` (cognitive complexity 65) split into `ReadGoodsLines`, `ReadShipping`, `ReadMoneyOrder` and `ProcessBasketAsync`. Validation order and responses unchanged; the 310 Web tests pass |
| S107 | 2 | `AdministrationApplicationService`: the two 8-parameter overloads, called only by their command-object versions, were merged into those versions |
| SYSLIB1045 | 24 | Test regular expressions source-generated with `[GeneratedRegex]`; the shared ones are in `tests/ApexPost.Web.IntegrationTests/HtmlPatterns.cs` |
| CA1859 | 24 | Concrete return and parameter types for private and internal members |
| CA1873 | 9 | `ILogger.IsEnabled` check before log calls whose arguments cost something to build |
| S6667 | 3 | The caught exception is passed to the log call (`DpapiTokenStore` ×2, `SyncCoordinator`); the token store's exceptions name the file and the I/O error, never the token |
| S3358 ×6, S3267 ×5 | 11 | Nested ternaries rewritten; loops replaced with LINQ (including two Razor loops in `Administration/Index.cshtml`) |
| Web:S6819 ×5, Web:S5255 ×4 | 9 | Razor accessibility, `Transactions/Create.cshtml` and `Shared/_Layout.cshtml`: `<p role="status">` became `<output>`; the two `<aside>` panels are labelled by their headings (`aria-labelledby`); `<main>` has an `aria-label` and no redundant `role`. All nine are closed as *Fixed* by the final run |
| ASP0015 ×4, ASP0027 ×2, S1118 ×2 | 8 | Typed header properties (`Headers.XFrameOptions` and others); `public partial class Program` removed from the API and Web hosts, as in §11.1 #5 |
| S3993 ×4, CA1512 ×3, S1192 ×3 | 10 | `[AttributeUsage]` on the validation attributes; `ArgumentOutOfRangeException.ThrowIfNegativeOrZero`; constants instead of repeated literals (`StaffClaimTypes.StaffId` in the Web project, a column-type constant in `MappingExtensions`) |
| xUnit2032 ×2, xUnit1045 ×2 | 4 | `Assert.IsType<T>(…, exactMatch: false)`; `MemberData(…, DisableDiscoveryEnumeration = true)` for theory data that cannot be serialized. Every data row still runs (the API suite has 367 tests before and after) |
| CA1826 ×2, CA1865, S3236, S4136 ×2, CA1861 ×3 (tests) | 9 | Indexers and `Count` instead of LINQ calls; a `char` overload; an explicit null check; overloads placed together; `static readonly` arrays in three tests |

No test was removed and no assertion was weakened. Each assertion that changed was replaced by an equivalent one.

**Suppressed in code with a written justification (50):**

| Rule | Issues | Location | Scope | Justification |
|---|---:|---|---|---|
| CA1822 (15) and S2325 (14) | 29 | Eleven Domain classes: `BranchAuditorReportService`, `DailySalesReportService`, `LowStockReportService`, `ShippingVolumeReportService`, `LowStockNotificationRule`, `ShipmentStatusTransitionRule`, `TransactionAccessRule`, `TransactionProcessingRule`, `TransactionVoidRefundRule`, `SaleProcessingService`, `SaleReversalService` | Class | Domain rules and services are instance objects by design: callers hold them as fields or create them with `new`. Making their members static would change every caller for no behavioural gain (`DesignJustifications.StatelessDomainObject`) |
| S107 | 9 | Constructors of `ApexPostSnapshot`, `MixedBasketApplicationService` (and its `ProcessAsync`), `StockAdjustmentApplicationService`, `TransactionApplicationService`, `TransactionBasketSnapshot` and `TransactionLineItem`; `TransactionBasket.Reconstitute`; `CourierConsole` | Member; class for `CourierConsole`, whose constructor is a primary constructor | Each parameter is a separate dependency, setting or stored column; a parameter object would only repeat them |
| CA1822 | 8 | Probe controllers in the Web tests (`AuditActionFilterTests`, `ProblemDetailsExceptionHandlingTests` ×5, `ValidationActionFilterTests` ×2) | The probe controller class | MVC only discovers instance methods as controller actions |
| S1075 | 2 | `ApiDocumentTransformer` contact URL; the trailing `"/"` in `CourierSyncRegistration` | Member | The contact URL is the API contract's published value (also in `contracts/v1.json` and `v2.json`); `/` is URL syntax that ends the configured base path |
| S2094 | 1 | `DomainNotification` | Type | Empty base record of the notification hierarchy; a record can only derive from a record |
| S3776 | 1 | Web `Program.cs` top level (86) | Assembly-level attribute targeting only the generated `Main` method | Composition root: independent configuration switches in startup order, not nested logic |

**Checks:** a Release build with 0 warnings and 0 errors; the full test suite passing, 1,815 tests (§8); the final analysis, with 0 open issues (§11.5).

### 11.5 Before and after: final run

| Metric | `week6` (2026-12-13) | Final `week6` run (2026-12-14) | Change |
|---|---|---|---|
| Quality gate | Failed: Reliability D | **Passed**, all eight conditions OK | Passes |
| Open issues | 182 after the six *False positive* markings | **0** | −182 (120 fixed in code, 50 suppressed, 12 CA1861 in migrations; §11.4) |
| Code smells / bugs / vulnerabilities / security hotspots | 187 / 1 / 0 / 0 | **0 / 0 / 0 / 0** | |
| Issues by severity (Blocker / High / Medium / Low) | 0 / 3 / 41 / 31 | 0 / 0 / 0 / 0 | |
| Ratings (Security / Reliability / Maintainability) | A / D / A | **A / A / A** | Reliability D → A |
| *False positive* issues | 0 (to be marked) | 6, unchanged by the final run | Not fixed in code (§11.2) |
| Technical debt / debt ratio | 554 min / 0.1 % | 0 min / 0.0 % | −554 min |
| Coverage (overall / new code) | 90.3 % / 82.6 % | **90.2 %** / **84.7 %** | Both above the 80 % gate |
| Duplications (overall / new code) | 1.1 % / 2.27 % | **1.1 %** / **0.34 %** | Within the 3 % gate |
| Lines of code | 19,257 | 19,584 | +327, including Week 6 work added between the two runs |
| Cognitive complexity (total) | 1,421 | 1,417 | −4 |
| Tests | 1,800 passed | **1,815 passed**, 0 failed | +15 |

Quality gate conditions in the final run: new-code coverage 84.7 % (≥ 80 %), overall coverage 90.2 % (≥ 80 %), new-code duplication 0.34 % (≤ 3 %), overall duplication 1.1 % (≤ 3 %), new issues 0, maintainability rating A, reliability rating A, security issues 0.

Source: [`week6-final-analysis.txt`](docs/week6/a1-sonarqube/week6-final-analysis.txt) and [`week6-final-test-run.log`](docs/week6/a1-sonarqube/week6-final-test-run.log).

## 12. Known limitations and accepted risks

| Item | Effect |
|---|---|
| Baseline includes Week 6 work | The baseline analyses the working tree with the uncommitted admin panel, API sign-in and demo seeder (§3). It is honest about the state at that moment, but it is not a clean Week 5 baseline |
| JavaScript and CSS not analysed | Five small handwritten files are excluded because of the Node.js bridge failure (§7) |
| Two S3776 methods remain | `TransactionsController.Create` (65) and the Web `Program.cs` top level (86) are Week 2–3 code. Refactoring them safely needs more time than this milestone had. **Update (2026-12-14):** `TransactionsController.Create` was refactored (§11.4). The Web `Program.cs` top level is suppressed with a justification; splitting it into extension methods is still possible |
| Suppressed rather than changed | 50 issues are suppressed in code with written justifications (§11.4). The CA1822/S2325 suppressions on eleven Domain classes, and S107 on `CourierConsole`, are class-level, so they also cover members added later |
| New logging calls without tests | The 9 `IsEnabled` checks and the 3 log calls that now pass the caught exception (§11.4) are not asserted by tests. The shutdown-cancellation log in `SyncCoordinator` now includes the exception at Information level |
| Razor accessibility checked by SonarQube only | The 9 Razor fixes were confirmed by the server analysis, not by a browser or screen-reader test |
| Embedded database, Community edition | Evaluation database in the container; one branch per project, so every Git branch updates the same `ApexPost` project |
| Coverage needs SQL Server | Five test projects use a disposable SQL Server database |

## 13. Pending items

| Item | Who | Action |
|---|---|---|
| Mark the six justified issues as *False positive* | User (SonarQube UI; the analysis token cannot change issues) | §15, step 1. **Done:** all six are resolved as *False positive* and stay so after the final run (§11.5) |
| Screenshots | User | §14, including the overview after the final run. **Done:** all listed in §14, including the final overall and new-code views |

## 14. Evidence

| Evidence | Location |
|---|---|
| Baseline metrics, gate result and issue lists | [`week6-baseline-analysis.txt`](docs/week6/a1-sonarqube/week6-baseline-analysis.txt) |
| After metrics, gate result and issue lists | [`week6-after-analysis.txt`](docs/week6/a1-sonarqube/week6-after-analysis.txt) |
| Final-run metrics, gate result, status of the 182 issues and the *False positive* list | [`week6-final-analysis.txt`](docs/week6/a1-sonarqube/week6-final-analysis.txt) |
| Test runs with coverage | [`week6-baseline-test-run.log`](docs/week6/a1-sonarqube/week6-baseline-test-run.log), [`week6-after-test-run.log`](docs/week6/a1-sonarqube/week6-after-test-run.log), [`week6-final-test-run.log`](docs/week6/a1-sonarqube/week6-final-test-run.log), [`baseline-test-run.txt`](docs/week6/a1-sonarqube/baseline-test-run.txt) |
| Local merged coverage summary (M0.5) | [`baseline-coverage-summary.txt`](docs/week6/a1-sonarqube/baseline-coverage-summary.txt) |
| Screenshots | The SonarQube UI on 2026-12-14, after the final run; listed below |

Screenshots in [`docs/week6/a1-sonarqube/`](docs/week6/a1-sonarqube/). Each one shows the server's own record; none was recreated from current values.

| Screenshot | What is visible | Proves |
|---|---|---|
| [01-overview-week6-baseline.png](docs/week6/a1-sonarqube/01-overview-week6-baseline.png) | *Activity* page of `ApexPost`: `week6-baseline`, December 13, 2026, 6:10 PM, **Quality gate Failed**, version `week6-baseline`; above it, under `week6`, a *Quality gate Passed* event on December 13, 10:11 PM; the *Issues* graph falling from about 225 | The baseline analysis and its failed gate (R3) |
| [01b-activity-baseline-failed-and-week6-gate-passed.png](docs/week6/a1-sonarqube/01b-activity-baseline-failed-and-week6-gate-passed.png) | *Activity* page: `week6-baseline` (December 13, 2026, 6:10 PM, **Quality gate Failed**, version `week6-baseline`) and, under `week6`, the *Quality gate Passed* event (December 13, 10:11 PM), with the *Issues* graph falling | The baseline's failed gate and the later passed gate on one page (R3, R4) |
| [01a-activity-baseline-and-earlier-analysis.png](docs/week6/a1-sonarqube/01a-activity-baseline-and-earlier-analysis.png) | *Activity* page with the *Issues* graph: `week6-baseline` (December 13, 6:10 PM, Failed) and the earlier, pre-Week 6 analysis (December 12, 11:55 PM, Passed, version not provided) | Supporting: the analysis before the baseline (§3) |
| [02-quality-gate-apex.png](docs/week6/a1-sonarqube/02-quality-gate-apex.png) | Gate `Apex` (*Default*): the six overall conditions: coverage < 80 %, duplicated lines > 3 %, maintainability rating worse than A, reliability rating worse than A, security hotspots reviewed < 100 %, security issues > 0 | The gate and its overall conditions (R4, §4.2) |
| [02a-quality-gate-overall.png](docs/week6/a1-sonarqube/02a-quality-gate-overall.png) | The *Conditions on Overall Code* heading with the first five overall conditions | Supporting: that those conditions are the overall-code section |
| [02b-quality-gate-new-code.png](docs/week6/a1-sonarqube/02b-quality-gate-new-code.png) | *Conditions on New Code*: issues > 0, security hotspots reviewed < 100 %, coverage < 80 %, duplicated lines > 3 % | The four new-code conditions (R4, §4.2) |
| [04-measures-before-after.png](docs/week6/a1-sonarqube/04-measures-before-after.png) | *Activity* page, coverage graph, from December 13 to December 14; the timeline lists `week6` (December 14, 7:52 AM, the final run), the *Quality gate Passed* event (December 13, 10:11 PM) and `week6-baseline` (December 13, 6:10 PM, Failed). The graph's legend and values are not in view | The sequence of analyses from the baseline to the final run |
| [04a-maintainability-issues-closed.png](docs/week6/a1-sonarqube/04a-maintainability-issues-closed.png) | Overview: *Maintainability issues closed* (last 30 days) 220; *MTTR for newly introduced maintainability issues* 2.5 days; the closed-issues graph on December 13 | Supporting: the issues closed by the fixes |
| [05-false-positives.png](docs/week6/a1-sonarqube/05-false-positives.png) | *Issues* filtered to *False positive*: status counts Open **0**, Fixed 233, Confirmed 0, Accepted 0, False positive **6**; S8949 (`SyncCoordinator.cs` L99, High) and an S6964 issue (`AdministrationViewModels.cs`) shown as *False positive* | The six false positives and 0 open issues (§11.2, §11.5) |
| [05a-false-positive-justification.png](docs/week6/a1-sonarqube/05a-false-positive-justification.png) | S8949 opened, status *False positive*, with its recorded reason (December 13, 2026, 10:08 PM, Administrator): the token goes to `RunAsync`, and passing it to `Task.Run` broke four tests and was reverted | That the false positive is justified (§11.2) |
| [06a-overview-final-overall-code.png](docs/week6/a1-sonarqube/06a-overview-final-overall-code.png) | Project overview, version `week6`, last analysis "2 hours ago" (the final run): **Quality gate Passed**, "All conditions passed"; overall code: duplications **1.1 %**, coverage **90.2 %**; the *Issues* tile shows 6, which matches the six false positives (the server reports 0 open issues) | The final gate result and overall measures (§11.5) |
| [06b-projects-final.png](docs/week6/a1-sonarqube/06b-projects-final.png) | *Projects* list: `ApexPost` **Passed**, last analysis 2 hours ago; security **A** (0), reliability **A** (0), maintainability **A** (0); coverage **90.2 %**; duplications **1.1 %** | The final ratings A / A / A (§11.5) |
| [06-overview-week6-final.png](docs/week6/a1-sonarqube/06-overview-week6-final.png) | *Summary*, *New code* view, version `week6`, last analysis "3 hours ago" (the final run): new issues **0**, accepted issues 0, coverage **84.7 %** on 341 new lines, duplications **0.34 %** on 1.2k new lines, security hotspots 0 | The final new-code result: the same values as `new_violations = 0`, `new_coverage = 84.7` and `new_duplicated_lines_density = 0.338` in [`week6-final-analysis.txt`](docs/week6/a1-sonarqube/week6-final-analysis.txt) (§11.5) |

These screenshots are all of the `ApexPost` project. Its final run has **0 new issues**. The one new-code issue reported elsewhere in Week 6, S6934 in `SignatureController.cs`, belongs to the separate `ApexPost-VulnDemo` project of the vulnerability demo. There it is new code measured against the demo's own *before* analysis, although no issue was created after its earlier *after* analysis ([SECURITY-FINDINGS.md §6](SECURITY-FINDINGS.md#6-vulnerable-demo-branch), [`sonar-after.txt`](docs/week6/a2-vuln-demo/sonar-after.txt)).

Not captured as a screenshot: the first `week6` analysis (2026-12-13, 18:26) with its failed gate. It is recorded in [`week6-after-analysis.txt`](docs/week6/a1-sonarqube/week6-after-analysis.txt).

## 15. Reproducing the analysis

1. **False positives** (UI, project `ApexPost` → *Issues*): for S8949 in `SyncCoordinator.cs` and the five S6964 issues, choose *False positive* and paste the reason from §11.2. Then rerun step 3 or reopen the overview, so the reliability rating is recomputed.
2. **Token:** *My Account → Security → Generate Tokens*, then store it for your Windows user without putting it in a file: `[Environment]::SetEnvironmentVariable('SONAR_TOKEN', '<token>', 'User')`.
3. **Analysis:** `./scripts/run-sonar-analysis.ps1 -Version week6 -Configuration Release -SkipFrontEndAnalysis`.

## 16. Requirement traceability

| Requirement | Implementation | Documentation | Evidence | Status |
|---|---|---|---|---|
| R1 SonarQube against the whole solution | `week6-sonarqube` container; `scripts/run-sonar-analysis.ps1` analyses `ApexPost.slnx` | §2, §7 | The analysis files; `ANALYSIS SUCCESSFUL` in every run | Done |
| R2 Coverage from the Week 5 suite, coverlet OpenCover | `coverlet.collector` in the test projects; `tests/coverage.runsettings`; `sonar.cs.opencover.reportsPaths` | §5 | 10 OpenCover reports per run; coverage 90.3 % on the server (90.2 % in the final run) | Done |
| R3 Baseline before any fixes | `week6-baseline` | §3, §9, §10 | `week6-baseline-analysis.txt` | Done (current-working-tree baseline) |
| R4 Quality gate | Default gate `Apex`, ten conditions, *Previous version* | §4 | `/api/qualitygates/show` and `project_status` output; screenshots `02`, `02a`, `02b`, `01b` (§14) | Done |
| R5 Fixes: ≥3 code smells, one cognitive-complexity refactoring, Critical/Blocker fixed or justified | §11.1 #1–#8; §11.4 | §11 | `week6-after-analysis.txt`: Blocker 0, new-code issues 0. `week6-final-analysis.txt`: 0 open issues, gate passed | Done |
| R6 Before and after, suppressed rules | §11.3, §11.5; no rule suppressed at `week6`. The final remediation's 50 suppressions are explained in §11.4, the CA1861 migrations exception in §6 | §6, §11 | The analysis files | Done |
| R7 Report and screenshots | This file | All | Text evidence and the screenshots listed in §14 | Done |
| Week 5 suite stays green | — | §8 | 1,800 passed; 1,815 passed in the final analysis run; 1,831 passed in the final Week 6 run | Done |
