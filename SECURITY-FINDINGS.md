# ApexPost Security Findings (Week 6 A2 and A3)

Static analysis (SAST), dependency scanning and the manual review of the four required categories: SQL injection, XSS, insecure storage and hardcoded secrets. The labelled vulnerability demo on the separate branch `week6-vuln-demo` is in [§6](#6-vulnerable-demo-branch), and the Burp Suite dynamic tests (A3) in [§7](#7-burp-testing-a3). [§9](#9-security-validation-sql-injection-csrf-xss-and-cors) is a separate validation of the real application for SQL injection, CSRF, XSS and CORS.

## Contents

1. [Tools and scope](#1-tools-and-scope)
2. [Results summary](#2-results-summary)
3. [Findings table](#3-findings-table)
4. [Category review](#4-category-review)
5. [Secrets in Git history](#5-secrets-in-git-history)
6. [Vulnerable demo branch](#6-vulnerable-demo-branch)
7. [Burp testing (A3)](#7-burp-testing-a3)
8. [Evidence](#8-evidence)
9. [Security validation: SQL injection, CSRF, XSS and CORS](#9-security-validation-sql-injection-csrf-xss-and-cors)

## 1. Tools and scope

The whole solution was scanned: the API, the Web app, the admin panel, Application / Domain / Infrastructure and the courier client. All scans ran on the working tree of branch `week6-security-admin` on 2026-12-13.

| # | Tool | Command or source | Raw output |
|---|---|---|---|
| T1 | SonarQube Community Build 26.11 (security rules and security hotspots) | `./scripts/run-sonar-analysis.ps1 -Version week6-baseline -Configuration Release -SkipFrontEndAnalysis` ([QUALITY-REPORT.md](QUALITY-REPORT.md)) | [week6-baseline-analysis.txt](docs/week6/a1-sonarqube/week6-baseline-analysis.txt) |
| T2 | .NET security analyzers (CA2100, CA3xxx, CA5xxx), all rules of the Security category enabled | `dotnet build ApexPost.slnx -c Release --no-incremental -p:AnalysisModeSecurity=All -p:TreatWarningsAsErrors=false` | [security-analyzers.txt](docs/week6/a2-security/security-analyzers.txt) |
| T3 | NuGet vulnerability audit | `dotnet list ApexPost.slnx package --vulnerable --include-transitive` | [vulnerable-packages.txt](docs/week6/a2-security/vulnerable-packages.txt) |
| T4 | Manual code review and Git history search | `git grep` and `git log --all -G` with secret patterns (§5) | This document |

## 2. Results summary

| Tool | Result |
|---|---|
| T1 SonarQube | **0 vulnerabilities, 0 security hotspots**, security rating A (`software_quality_security_issues = 0`) |
| T2 .NET analyzers | 18 warnings in 3 rules, 15 unique locations: CA5395 ×3 (production), CA5394 ×2 (production), CA2100 ×10 (test code only) |
| T3 NuGet audit | **0 vulnerable packages** in all 23 projects, including transitive dependencies, at the time of the scan. Adding the A5 logging packages later brought in a vulnerable `System.Text.Json` 11.0.0, which the restore audit caught and the pin fixed (F9) |
| T4 Manual review | No SQL injection, XSS, plaintext token storage or committed secret found. Details in §4 and §5 |

## 3. Findings table

| ID | Tool | Category | File and line | Severity | Status | Fix and fix commit | Reasoning |
|---|---|---|---|---|---|---|---|
| F1 | T2 CA5395 | Request forgery / HTTP verbs | [HomeController.cs:9](src/ApexPost.Web/Controllers/HomeController.cs#L9) `Index` | Low | Fixed | `[HttpGet]` on the action. Commit: not yet committed (part of the final Week 6 commit) | An action without a verb attribute answers every method. These actions only read, so they should accept GET only; a POST now gets 405 |
| F2 | T2 CA5395 | Request forgery / HTTP verbs | [HomeController.cs:30](src/ApexPost.Web/Controllers/HomeController.cs#L30) `Privacy` | Low | Fixed | `[HttpGet]`. Commit: as F1 | As F1 |
| F3 | T2 CA5395 | Request forgery / HTTP verbs | [HomeController.cs:36](src/ApexPost.Web/Controllers/HomeController.cs#L36) `Error` | Low | Fixed | `[HttpGet]`. Commit: as F1 | As F1. The Web app's exception handler uses `IExceptionHandler` without a re-execute path (`app.UseExceptionHandler()`, [Program.cs](src/ApexPost.Web/Program.cs)), so `Error` is never re-run with a POST |
| F4 | T2 CA5394 | Insecure randomness | [SqlUnitOfWork.cs:55](src/ApexPost.Infrastructure/Persistence/Sql/SqlUnitOfWork.cs#L55) | Info | False positive | None | `Random.Shared` only spreads the delay between concurrency retries (back-off jitter). No security decision depends on it; cryptographic randomness would add cost and nothing else |
| F5 | T2 CA5394 | Insecure randomness | [ShipmentClientDemo.cs:18](src/ApexPost.Client.Consumer/ShipmentClientDemo.cs#L18) | Info | False positive | None | Picks a fictional demo tracking number in the console demo; not a secret, token or identifier anyone relies on |
| F6 | T2 CA2100 | SQL injection | Test helpers: [DisposableSqlDatabase.cs:200](tests/Shared/DisposableSqlDatabase.cs#L200), [SqlScriptTests.cs:515, 708, 715, 727](tests/ApexPost.Infrastructure.Tests/Sql/SqlScriptTests.cs#L708), [IndexDefinitionTests.cs:223, 226](tests/ApexPost.Infrastructure.Tests/Sql/IndexDefinitionTests.cs#L223), [SqlPersistenceTests.cs:777](tests/ApexPost.Infrastructure.Tests/Sql/SqlPersistenceTests.cs#L777), two `TransactionsController*Tests.cs` helpers | Info | Accepted risk (test code only) | None | The SQL text comes from the repository's own scripts and constants, and database names are generated by the tests and restricted to `ApexPost_Test_<guid>`. No user input reaches them and they never run in production. The production code has no CA2100 finding |
| F7 | T4 | Hardcoded secret (history) | Commit `7012f34`, `SqlTestSettingsTests.cs` | Info | False positive | None | `Password=fictional-secret` is a deliberately fake value in a test that proves SQL logins are refused; it was never a credential |
| F9 | T3 NuGet audit (`NU1903` during restore) | Vulnerable dependency | `src/ApexPost.Observability/ApexPost.Observability.csproj`: transitive `System.Text.Json` 11.0.0 via `Serilog.Settings.Configuration` → `Microsoft.Extensions.DependencyModel` 11.0.0 | High (GHSA-jhxf-6qff-p2jg) | Fixed | `System.Text.Json` pinned to 11.0.1 in the same project. Commit `0b3241e` | Found when the A5 logging packages were added; the zero-warning build turned it into an error, so it could not slip in. The restore is clean after the pin, and `ObservabilityTests` pass |
| F8 | T4 | Hardcoded secret (history) | Commit `faf6a39`, `docs/evidence/week4-part-d/demo-video-script.md` | Info | False positive | None | `$env:PartnerApiKeys__DemoVideo = $partnerKey` assigns a variable generated at run time; no key value is in the file |

Every Critical or Blocker *security* issue: none was reported by any tool. The SonarQube quality fixes (code smells, reliability, cognitive complexity) are in [QUALITY-REPORT.md](QUALITY-REPORT.md#11-fixes-and-after-numbers).

## 4. Category review

### 4.1 SQL injection

| Where | Why it is safe | Evidence |
|---|---|---|
| All repositories | EF Core LINQ only; queries are parameterised by EF Core | No `FromSqlRaw`, `ExecuteSqlRaw` or `SqlQueryRaw` anywhere in `src/` (`git grep`) |
| Stored procedures | [SqlStoredProcedures.cs:24-65](src/ApexPost.Infrastructure/Persistence/Sql/SqlStoredProcedures.cs#L24-L65) passes typed `SqlParameter`s (`SqlDbType.Date`, `Int`, `NVarChar(501)`, `VarChar`) through `Database.SqlQuery` with an interpolated `FormattableString`, which EF Core sends as parameters | `SqlPersistenceTests`, `SqlScriptTests` (stored procedure tests on SQL Server) |
| Filters and search (API, Web, admin panel) | Values are bound to LINQ predicates or sent to the API as query parameters by the typed client | API integration tests for the shipment list filters |

### 4.2 XSS

| Where | Why it is safe | Evidence |
|---|---|---|
| Razor views (Web) and Razor components (admin panel) | Razor HTML-encodes every `@` expression. There is no `Html.Raw` and no `MarkupString` anywhere in `src/` | `git grep -n "Html.Raw\|MarkupString" src` returns nothing |
| Admin panel showing API data | Data from the API is rendered as text | `ShipmentPagesTests.Details_EncodesTheApisData` (a recipient named `<script>alert('x')</script>` is encoded), `NotFound_EncodesTheTrackingNumberFromTheAddress` |
| API error messages | ProblemDetails are JSON (`application/problem+json`), never HTML | API ProblemDetails tests |
| Browser defence in depth | The admin panel's Content Security Policy allows scripts from its own origin only, so an injected inline script cannot run | `SecurityHeadersMiddleware`, `ShipmentPagesTests` security header test |

### 4.3 Insecure storage

| Data | Protection | Evidence |
|---|---|---|
| Staff passwords | PBKDF2-SHA256 with a random salt per staff member ([StaffPasswordHasher.cs:16](src/ApexPost.Application/Security/StaffPasswordHasher.cs#L16)); only hashes are stored, in a separate credential table | `StaffPasswordHashingTests` |
| Admin panel session | The API token is a claim inside the encrypted, HttpOnly, Secure, SameSite=Strict `__Host-ApexPostAdmin` cookie, never in browser storage ([ADMIN-PANEL.md §4.2](ADMIN-PANEL.md#42-the-session-cookie)) | `AuthenticationTests.SignIn_WithValidCredentials_IssuesTheSecureSessionCookie_AndReturnsToTheRequestedPage` (the token does not appear in the cookie) |
| Courier access token | DPAPI encryption, current-user scope ([MOBILE-SECURITY.md](MOBILE-SECURITY.md)) | `DpapiTokenStoreTests.TheFile_HoldsNoPlaintextToken` |
| Money-order identity documents | Only a fixed mask is stored, never the document number | `SqlPersistenceTests.Sale_StoresOnlyTheFixedDocumentMask` |
| Logs | Tokens are redacted in the courier client's HTTP logs; the API logs a failed sign-in with the staff ID only, never the password | `AuthHeaderHandlerTests.NoLogMessage_ContainsTheToken_EvenAtTraceLevel`; [OBSERVABILITY.md](OBSERVABILITY.md) for the API and admin panel logs |

### 4.4 Hardcoded secrets

| Where | Result |
|---|---|
| `appsettings*.json` of the API, Web app and admin panel | No connection string, key or password. The API's committed settings hold only the JWT issuer and audiences (not secret) |
| Connection strings, JWT signing key, demo staff password, partner API keys | Kept in User Secrets (`dotnet user-secrets`) or environment variables, as documented in [README.md](README.md) and [SECURITY.md](SECURITY.md) |
| `.gitignore` | Ignores `.env`, `.env.*`, `*.log`, `/.sonarqube/` and coverage output |
| Git history | No real secret was ever committed (§5), so nothing needed rotating |

## 5. Secrets in Git history

Commands (values are never printed):

```bash
git log --all --format="%h %ad %s" --date=short -G '(Password|Pwd)=[^;"<{ ]{3,}|"(SigningKey|ApiKey|Secret|Key)"\s*:\s*"[A-Za-z0-9+/=]{16,}"|PartnerApiKeys__' -- '*.json' '*.config' '*.ps1' '*.cs' '*.md' ':!contracts/*'
git grep -n -I -E '(Password|Pwd)=[^;"<{ ]{3,}' -- ':!*.md'
git grep -n -I -E '"(Value|Key|ApiKey|SigningKey|Secret)"\s*:\s*"[A-Za-z0-9+/=]{20,}"'
```

Two commits matched, both harmless (F7, F8). The only match in the current tracked files is the same fictional test value in `SqlTestSettingsTests.cs:230`. The local JWT signing key exposed during this week's work was in User Secrets, outside the repository, and was replaced with `dotnet user-jwts key --reset`.

## 6. Vulnerable demo branch

The brief asks for a clearly labelled demo on a separate branch `week6-vuln-demo` for any category with no real instance. All four categories have no real instance in the application (§4), so the branch adds one deliberately vulnerable example of each, shows the scanners catching it, and fixes it, one commit per finding. **The branch is never merged** into `week6-security-admin` or `master`.

**These are demo findings, not findings in ApexPost.** The code lives only in `demos/ApexPost.VulnDemo` on that branch, a minimal app that no ApexPost project references, runs in Development on localhost only and uses fictional data and credentials. Its results say nothing about the production code; the real application is reviewed in §4 and validated in §9.

| Item | Value |
|---|---|
| Branch | `week6-vuln-demo`, from `0b3241e` of `week6-security-admin` |
| Vulnerable versions | Commit `adffea3`, every vulnerable line marked `DELIBERATELY VULNERABLE` |
| Tests | `demos/ApexPost.VulnDemo.Tests`: they state the secure behaviour, so they fail against the vulnerable code (2 of 10 passed at `adffea3`) and pass after the fixes (16 of 16 at `8b1badd`) |
| SonarQube | A separate project, `ApexPost-VulnDemo`, so the main `ApexPost` analysis is not changed. Before: [sonar-before.txt](docs/week6/a2-vuln-demo/sonar-before.txt); after: [sonar-after.txt](docs/week6/a2-vuln-demo/sonar-after.txt) |

| ID | Category | Vulnerable code (`adffea3`) | Detected before the fix | Fix | Fix commit | Tests (after) | SonarQube after |
|---|---|---|---|---|---|---|---|
| D1 | SQL injection | `ParcelSearchController.cs:21`: the city concatenated into the SQL text | SonarQube **S2077** (Security Medium); .NET analyzers **CA2100**, **CA3001**; test `Search_InjectionPayload…` (`x' OR '1'='1` returned all 3 rows) | A constant query with the typed parameter `@city` (`nvarchar(50)`) | `07a43c6` | `D1SqlInjectionTests` 2/2 | S2077 closed as Fixed |
| D2 | XSS | `Views/Greeting/Index.cshtml`: `@Html.Raw(Model.Name)` | **Not detected by SonarQube or the .NET analyzers**; caught by the test `Greeting_ScriptInTheName…` | A plain Razor expression, which HTML-encodes the name | `bb40ec3` | `D2CrossSiteScriptingTests` 3/3 (`<script>` and an `<img onerror>` payload) | No issue before or after; the evidence is the tests |
| D3 | Insecure storage | `RememberedSessionController.cs`: the token in a plain-text file and in the log; the password as unsalted MD5 | SonarQube **S4790** (Security High) and **CA5351** for MD5; the token file and the token in the log **not detected by any scanner**, caught by the tests | The token encrypted with ASP.NET Core Data Protection and never logged; the password a salted PBKDF2-SHA256 hash, 600,000 iterations | `8ce34c2` | `D3InsecureStorageTests` 5/5 | S4790 closed as Fixed |
| D4 | Hardcoded secrets | `DemoSecrets.cs` and `appsettings.json`: a signing key and a database password | SonarQube **S6703** ×2 (Security Blocker) and **S2068** ×2 (Security Medium) for the password; the signing key **not detected**, caught by the tests | `DemoSecrets.cs` removed; the key is bound from configuration and validated at startup; the audit connection string comes from configuration only (503 if missing); User Secrets in Development. The values were fictional, so nothing had to be rotated | `8b1badd` | `D4HardcodedSecretTests` 6/6 | All four closed as Fixed |

**SonarQube before and after** (`ApexPost-VulnDemo`; details and production-code issues in the two evidence files):

| Measure | Before (`adffea3`) | After (`8b1badd`) |
|---|---|---|
| Security issues | 6 (rating E) | **0 (rating A)** |
| Demo issues | 11 | 4 (S6934 route-attribute code smells, present before as well) |
| Quality gate | Failed: security issues 6; reliability D | Failed: reliability D; new issues 1 |

The quality gate still fails after the fixes, for two reasons unrelated to the four findings, and neither was suppressed nor was the gate changed:
- **Reliability D:** S8949 in the production `SyncCoordinator.cs:99`, already a justified false positive in the main project (QUALITY-REPORT.md), open again here because this is a separate project.
- **One new issue:** an S6934 code smell that SonarQube re-created when the D4 fix rewrote `SignatureController`.

**Open item on the demo branch:** under coverage collection, `D4HardcodedSecretTests.DemoAssembly_DeclaresNoSecretConstant` fails, because it reflects over every type in the assembly, including the hit-tracker type that coverlet injects. Without coverage it passes. The fix, limiting the reflection to the `ApexPost.VulnDemo` namespace, needs one more commit on `week6-vuln-demo` and is not applied yet ([sonar-after.txt](docs/week6/a2-vuln-demo/sonar-after.txt), "Limitations").

**Correction (2026-12-14): the open item above is resolved** by commit `2ca7db3` on `week6-vuln-demo`, which changes test code only.
- **Cause:** coverlet adds a hit-tracker type, `ApexPost.VulnDemo_<guid>`, in its own namespace. The test reported that type's constant as a secret.
- **Corrected test scope:** the test now checks the demo's own types, meaning the `ApexPost.VulnDemo` namespaces plus the global namespace. The global namespace holds `Program`, which uses top-level statements, so the namespace-only filter proposed above would have skipped it.
- **Guard:** the test also checks that it scanned `Program` and `SignatureController`.
- **Secret rule:** unchanged.

The demo tests now pass 16 of 16 with coverage collection, as well as without it. A mutation check, with two constants planted in a throwaway copy, still failed under coverage and named exactly the two planted constants.

A final SonarQube analysis of `2ca7db3` ran with normal coverage collection, without `-ReuseCoverage`. All 1,725 tests passed. The results match the after column above:
- security issues: 0;
- quality gate: fails on the same two conditions;
- coverage: 88.6 %.

Details are in the "FINAL ANALYSIS" section of [sonar-after.txt](docs/week6/a2-vuln-demo/sonar-after.txt).

## 7. Burp testing (A3)

**Setup.** Burp Suite Community Edition v2026.11.3 (temporary project), its built-in browser, Intercept off. Only the local apps were tested: the API (`https://localhost:7280`), the Web app (`https://localhost:7034`) and the admin panel (`https://localhost:7300`), run with their `https` launch profiles in Development from the working tree of `week6-security-admin`, against the local `ApexPostDb` with its fictional demo data. Run on 2026-12-14 (17:20–18:32 UTC). Tools: **Proxy → HTTP history** (tests 08, 10, 11, 13, 19, 20), **Repeater** (01–07, 12–18) and **Decoder** (02a). Tokens, passwords and session cookies are blacked out in the screenshots; everything else is as Burp showed it.

**Result: no vulnerability found**, so no fix or re-test was needed. Sign-in for the setup: `POST /api/v2/auth/token` as `demo-staff-04` returned an Admin token ([00](docs/week6/a3-burp/00-setup-admin-token-issued.png)).

| # | Area | Request | Expected | Actual | Result | Evidence |
|---|---|---|---|---|---|---|
| 01 | SQL injection (control) | API `GET /api/v2/shipments?city=Pune`, Admin bearer token | 200, Pune's 4 shipments | 200, `totalCount` 4 (`APX-90000001`, `-10`, `-20`, `-28`) | Baseline | [01](docs/week6/a3-burp/01-sqli-api-city-control.png), [01b](docs/week6/a3-burp/01b-sqli-api-city-control-totalcount.png) |
| 02 | SQL injection | Same, `city=Pune' OR '1'='1`, URL-encoded with Decoder | 200, 0 shipments (not 28), no SQL error | 200, `"items":[]`, `totalCount` 0 | PASS | [02a](docs/week6/a3-burp/02a-sqli-decoder-url-encode-payload.png), [02b](docs/week6/a3-burp/02b-sqli-api-city-or-true.png) |
| 03 | SQL injection | Same, `city=Pune'--` | 200, 0 (4 would mean the comment cut the query) | 200, `totalCount` 0 | PASS | [03](docs/week6/a3-burp/03-sqli-api-city-comment.png) |
| 04 | SQL injection | Same, `city='` | 200, no database error text | 200, `totalCount` 0, no error | PASS | [04](docs/week6/a3-burp/04-sqli-api-city-single-quote.png) |
| 05 | SQL injection (time-based) | Same, `city=x'; WAITFOR DELAY '0:0:5'--` | No 5-second delay | 200, `totalCount` 0; 15 ms in Burp, 10.2 ms in the API's request log (17:45:59.953 UTC) | PASS | [05](docs/week6/a3-burp/05-sqli-api-city-time-delay.png) |
| 06 | SQL injection (sign-in bypass) | API `POST /api/v2/auth/token`, `{"staffId":"demo-staff-04' --","password":"x"}` | 401, no token | 401, "The staff ID or password is incorrect.", no `accessToken` | PASS | [06](docs/week6/a3-burp/06-sqli-api-signin-comment-bypass.png) |
| 07 | SQL injection (sign-in bypass) | Same, `' OR '1'='1` as staff ID and password | 401, no token | 401, no `accessToken` | PASS | [07](docs/week6/a3-burp/07-sqli-api-signin-or-true-bypass.png) |
| 08 | SQL injection (sign-in bypass) | Web `POST /Account/SignIn`, `StaffId=demo-staff-04' --`, `Password=x` | 401, no session cookie | 401, sign-in form redisplayed, no `Set-Cookie` | PASS | [08](docs/week6/a3-burp/08-sqli-web-signin-comment-bypass.png) |
| 09 | SQL injection (admin panel → API → SQL) | Admin `GET /shipments?city=Pune`, then `?city=Pune' OR '1'='1` | 4, then 0 | 4 shipments, then "No shipments match these filters", 0, with the filter shown as text | PASS | [09a](docs/week6/a3-burp/09a-sqli-admin-city-control.png), [09b](docs/week6/a3-burp/09b-sqli-admin-city-or-true.png) |
| 10 | XSS (reflected, filter) | Admin `GET /shipments?city=<script>alert(1)</script>` | No script runs; payload encoded | No alert; the response has `value="&lt;script&gt;alert(1)&lt;/script&gt;"` | PASS | [10a](docs/week6/a3-burp/10a-xss-admin-city-filter-page.png), [10b](docs/week6/a3-burp/10b-xss-admin-city-filter-encoded.png) |
| 11 | XSS (reflected, form) | Web sign-in with staff ID `"><script>alert('xss')</script>` | No script runs; payload encoded | No alert; 401; `value="&quot;&gt;&lt;script&gt;alert(&#x27;xss&#x27;)&lt;/script&gt;"` | PASS | [11a](docs/week6/a3-burp/11a-xss-web-signin-page.png), [11b](docs/week6/a3-burp/11b-xss-web-signin-request.png), [11c](docs/week6/a3-burp/11c-xss-web-signin-response-encoded.png) |
| 12 | XSS (request body) | API `POST /api/v2/shipments`, Admin token, `<script>alert(1)</script>` as tracking number and recipient name | Rejected, nothing stored | 400 `application/problem+json`, `TrackingNumber` error, payload not echoed | PASS | [12](docs/week6/a3-burp/12-xss-api-body-rejected.png) |
| 13 | CSRF | Test 08's request replayed in Repeater without `__RequestVerificationToken` in the form (antiforgery cookie still sent) | 400 | 400, empty body | PASS | [13](docs/week6/a3-burp/13-csrf-web-post-without-token.png) |
| 14 | CORS | Web `GET /health` with `Origin: https://evil.example` | No `Access-Control-Allow-*` header | 200; no `Access-Control-Allow-Origin` or `-Credentials` | PASS | [14](docs/week6/a3-burp/14-cors-web-foreign-origin.png) |
| 15 | Authentication: missing JWT | API `GET /api/v2/shipments?city=Pune` without `Authorization` | 401 | 401, `WWW-Authenticate: Bearer` | PASS | [15](docs/week6/a3-burp/15-auth-api-missing-jwt.png) |
| 16 | Authentication: tampered JWT | Same, with the token's last 5 characters changed to `AAAAA` | 401, invalid token | 401, `WWW-Authenticate: Bearer error="invalid_token", error_description="The signature key was not found"` | PASS (see limitations) | [16](docs/week6/a3-burp/16-auth-api-tampered-jwt.png) |
| 17 | Authentication: wrong partner key | API `GET /api/v2/partner/shipments/APX-90000001`, `X-Api-Key: wrong-key-123` | Refused, no data | **500** "The partner API is not configured.", no data | Refused, but **not** the 401 key check (see limitations) | [17](docs/week6/a3-burp/17-auth-api-partner-wrong-key.png) |
| 18 | Authorization: role escalation | `demo-staff-01` (Counter Clerk, API role `Staff`) signs in, then `POST /api/v2/shipments` with the Test 12 body | 403 (the body is invalid on purpose: a passed role check would give 400, never 201) | Token with `"role":"Staff"`; then 403, nothing created | PASS | [18a](docs/week6/a3-burp/18a-authz-staff-token-role.png), [18b](docs/week6/a3-burp/18b-authz-staff-create-forbidden.png) |
| 19 | Authorization: IDOR | Web, signed in as `demo-staff-01` (branch DM01): `GET /Transactions/00000000-0000-0000-0000-000000000001` (DM01), then `…0002` (DM02) | Own branch shown; other branch refused, no data | 200, then **404** with an empty body; the Web log has the same two requests (correlation ID `c82bbc67556a4e7ea6da8fc85cf67c9f`) | PASS (see limitations) | [19](docs/week6/a3-burp/19-authz-web-idor-other-branch.png) |
| 20 | Security headers and cookie flags | Web `POST /Account/SignIn` that succeeded (302) | Cookie `secure`, `httponly`, `samesite=lax`; CSP, `nosniff`, `X-Frame-Options` | `.AspNetCore.Cookies` with `secure; samesite=lax; httponly`; `Content-Security-Policy: default-src 'self'; frame-ancestors 'none'; …`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`. No `Strict-Transport-Security` | PASS (HSTS: see limitations) | [20](docs/week6/a3-burp/20-headers-web-signin-cookie-flags.png) |

**Limitations.**
- **Test 17** is not a successful 401 authentication test. No partner key is configured on this machine, so the API refuses every partner request with 500 "The partner API is not configured." The route failed closed and returned no data, but the wrong-key check itself was not reached. The 401 for a missing or wrong key is covered by the automated tests `Partner_WithAMissingOrInvalidKey_Returns401ProblemDetails` and `Partner_WithNoKeyConfigured_Returns500ProblemDetails` ([SecurityTests.cs](tests/ApexPost.Api.IntegrationTests/SecurityTests.cs)).
- **Test 16:** the tampered token was also past its expiry (issued 17:20:56 UTC, valid 1 hour with 1 minute of clock skew, sent at 18:22:11 UTC). The rejection the API reported was the signature failure, which it checks before the lifetime.
- **Test 19:** the other branch's transaction returned 404, not a 302 to Access Denied. The transaction service already scopes reads to the staff member's branch, so it behaves as if the ID did not exist; no data was returned. The `SameBranchOnly` policy is a second check behind it.
- **Test 20:** HSTS is not sent in Development, by design (`UseHsts` runs only outside Development in all three apps). The production behaviour is covered by the automated test `Hsts_IsSentOutsideDevelopmentOnly` ([SecurityTests.cs](tests/ApexPost.Api.IntegrationTests/SecurityTests.cs)).
- Not performed with Burp: a stored-XSS test (it would have created a record) and a separate expired-token test.

## 8. Evidence

| File | Content |
|---|---|
| [docs/week6/a2-security/vulnerable-packages.txt](docs/week6/a2-security/vulnerable-packages.txt) | T3 raw output |
| [docs/week6/a2-security/security-analyzers.txt](docs/week6/a2-security/security-analyzers.txt) | T2 unique warnings |
| [docs/week6/a1-sonarqube/week6-baseline-analysis.txt](docs/week6/a1-sonarqube/week6-baseline-analysis.txt) | T1 metrics and issue lists |
| [docs/week6/a2-vuln-demo/sonar-before.txt](docs/week6/a2-vuln-demo/sonar-before.txt) | Vulnerability demo, SonarQube before the fixes (§6) |
| [docs/week6/a2-vuln-demo/sonar-after.txt](docs/week6/a2-vuln-demo/sonar-after.txt) | Vulnerability demo, SonarQube after the fixes, compared with before (§6) |
| [docs/week6/a3-burp/](docs/week6/a3-burp/) | The 28 Burp screenshots of §7 |
| [docs/week6/week6-final-test-run.txt](docs/week6/week6-final-test-run.txt) | Final full test run (2026-12-14): 1,831 passed, 0 failed, 0 skipped, including the §9 security tests |

## 9. Security validation: SQL injection, CSRF, XSS and CORS

A separate check of the **real application** (API, Web app and admin panel on `week6-security-admin`), not the demo branch. Each area was reviewed in the code and verified with automated tests against the real pipeline (in-memory test hosts on a disposable SQL Server database), with fictional data only. Five focused test groups were added for it; the existing tests that already cover an area are listed with it. The live Burp tests against the running apps are in A3 (§7, tests 01–14) and confirm the same results.

| Area | Result | Confirmed vulnerabilities |
|---|---|---|
| SQL injection | **PASS** | None |
| CSRF | **PASS** | None |
| XSS | **PASS** (one hardening note) | None |
| CORS | **PASS** (one hardening note) | None |

### 9.1 SQL injection

| Inspected | Finding |
|---|---|
| Raw SQL APIs in `src/` (`FromSqlRaw`, `ExecuteSqlRaw`, `SqlQueryRaw`, `SqlCommand`, `CommandText`, string-built SQL) | None. The only raw SQL is the three stored procedure calls in [SqlStoredProcedures.cs:24-29, 41-44, 57-67](src/ApexPost.Infrastructure/Persistence/Sql/SqlStoredProcedures.cs#L24-L67), which pass typed `SqlParameter` objects through `Database.SqlQuery` with an interpolated `FormattableString`, so EF Core sends them as parameters |
| User-controlled filters | The shipment list's `status` and free-text `city` (up to 100 characters) reach SQL Server only as LINQ comparisons ([SqlTrackedShipmentRepository.cs:44, 48](src/ApexPost.Infrastructure/Persistence/Sql/SqlTrackedShipmentRepository.cs#L44-L48)). Endpoints: `GET /api/v2/shipments` and `/api/v1/shipments`; the admin panel's list calls the same endpoint. The Web app's screens use EF Core LINQ (`SqlScreenQueryService`, the repositories) |
| Dynamic SQL in the database | None in `sql/procedures/` (no `sp_executesql` or `EXEC(@sql)`); `StoredProcedureScripts.cs` builds `EXEC` text only from scripts embedded in the assembly, at migration time, never from input |
| Verification | **New:** `SqlInjectionTests` (API, 5 tests): `x' OR '1'='1`, `x' OR 1=1 --`, `Pune' --` and `Pune'; DELETE FROM TrackedShipments; --` in `?city=` each return 0 shipments and leave both stored shipments in place, while `city=Pune` still finds its shipment. Existing: `ScanQueryTests` (`' OR 1=1 --` in the courier store's SQL++ query), the stored procedure tests in `SqlPersistenceTests` |
| False positives | F6 (CA2100 in test helpers, §3) |

### 9.2 CSRF

| Inspected | Finding |
|---|---|
| Web app (cookie authentication) | The staff cookie is HttpOnly, Secure and SameSite=Lax ([Program.cs:77-83](src/ApexPost.Web/Program.cs#L77-L83)). All 11 state-changing actions are POST and carry `[ValidateAntiForgeryToken]`: [AccountController.cs:35, 124](src/ApexPost.Web/Controllers/AccountController.cs#L35) (sign-in, sign-out), [AdministrationController.cs:24-56](src/ApexPost.Web/Controllers/AdministrationController.cs#L24) (5 actions), [StockController.cs:38](src/ApexPost.Web/Controllers/StockController.cs#L38), [TransactionsController.cs:112, 493, 508](src/ApexPost.Web/Controllers/TransactionsController.cs#L112) (sale, void, refund). No `[IgnoreAntiforgeryToken]`. Every GET action only reads (F1-F3 gave the last three their `[HttpGet]`), so SameSite=Lax top-level GET navigations change nothing |
| Admin panel (cookie authentication) | `__Host-ApexPostAdmin` cookie, HttpOnly, Secure, **SameSite=Strict** ([Program.cs:33-39](src/ApexPost.Admin/Program.cs#L33-L39)); `app.UseAntiforgery()` ([Program.cs:69](src/ApexPost.Admin/Program.cs#L69)) validates every form post (sign-in, create, edit: `EditForm` with a `FormName`); sign-out is a POST that checks the token ([Program.cs:83-89](src/ApexPost.Admin/Program.cs#L83-L89)). Delete runs in the Interactive Server circuit, which another site cannot open with the Strict cookie |
| API | Not applicable: the API uses no cookies. It authenticates with a bearer token in the `Authorization` header or the partner key in `X-Api-Key` ([JwtAuthentication.cs](src/ApexPost.Api/Security/JwtAuthentication.cs), [PartnerApiKeyMiddleware.cs:34](src/ApexPost.Api/Security/PartnerApiKeyMiddleware.cs#L34)), which a browser never attaches to a cross-site request by itself |
| Verification | **New:** `SecurityValidationTests.Csrf_EveryStateChangingActionValidatesTheAntiforgeryToken` (Web: finds the 11 POST actions by reflection and fails if one lacks the attribute or ignores the token); `ShipmentPagesTests.Create_WithoutTheAntiforgeryToken_IsRefused_WithoutCallingTheApi` (admin panel: a signed-in administrator's create without the token gets 400 and the API is not called). Existing: `TransactionsControllerTests` (sign-in, sign-out, create, status change without the token), `StockControllerTests.Adjust_RequiresAntiforgeryToken`, `MoneyOrdersControllerTests.Sale_RequiresAntiforgeryToken`, `AuthenticationTests` (admin sign-in and sign-out without the token) |

### 9.3 XSS

| Inspected | Finding |
|---|---|
| Unsafe rendering | No `Html.Raw` and no `MarkupString` in `src/`. Razor (Web) and Razor components (admin panel) HTML-encode every expression. No `innerHTML`, `insertAdjacentHTML`, `document.write` or `eval` in the handwritten `site.js`; no JSON or user data in inline scripts; no HTML built in C# responses |
| `HtmlString` helpers | [UiHtmlHelperExtensions.cs](src/ApexPost.Web/Ui/UiHtmlHelperExtensions.cs) builds the icon and status-badge markup and encodes the values it outputs (`HtmlEncoder.Default`) |
| Content Security Policy | Web: `default-src 'self'` ([SecurityHeadersMiddleware.cs:21-25](src/ApexPost.Web/Middleware/SecurityHeadersMiddleware.cs#L21-L25)); admin panel: `script-src 'self'` ([SecurityHeadersMiddleware.cs:15-16](src/ApexPost.Admin/Security/SecurityHeadersMiddleware.cs#L15-L16)); both send `X-Content-Type-Options: nosniff`. API errors are JSON Problem Details, never HTML |
| Verification | **New:** `SecurityValidationTests.Xss_SignInRedisplay_EncodesTheSubmittedStaffId` (Web: the staff ID `"><script>alert('xss')</script>` is written back into the redisplayed sign-in form as `&quot;&gt;&lt;script&gt;…`, never as markup). Existing: `ShipmentPagesTests.Details_EncodesTheApisData` and `NotFound_EncodesTheTrackingNumberFromTheAddress` (admin panel), `TransactionsControllerErrorMappingTests` (encoded error messages) |
| Hardening note (not a vulnerability) | `StatusBadge`'s optional `tone` argument is written into the `class` attribute without encoding ([UiHtmlHelperExtensions.cs:24-30](src/ApexPost.Web/Ui/UiHtmlHelperExtensions.cs#L24-L30)). All four callers pass a literal (`Views/Home/Index.cshtml:79, 293-295`), so no user data reaches it. Encoding it as well would keep a future caller safe; not changed in this validation |

### 9.4 CORS

| Inspected | Finding |
|---|---|
| Web app | One policy, `ParcelTracking`, for the partner tracking widget ([Program.cs:92-120](src/ApexPost.Web/Program.cs#L92-L120)): exact origins from `ParcelTracking:AllowedOrigins` only, **GET** only, the `Accept` header only, **no credentials**. Startup refuses a wildcard, a path, credentials, a query or a fragment in an origin. The committed configuration allows **no** origin (`appsettings.json`: `"AllowedOrigins": []`) |
| API and admin panel | No CORS policy is registered, so browsers allow only same-origin calls. That matches their clients: the admin panel calls the API from its server, and the courier client is a desktop app |
| Verification | **New:** `SecurityValidationTests` (Web): startup refuses `*`, `https://*.example.test` and an origin with a path; a configured origin gets no `Access-Control-Allow-Credentials` on the cookie-protected `/Transactions`; a preflight for POST is not approved. Existing: `PartnerSecurityEndpointsTests` (the configured origin is allowed without credentials, an unconfigured origin gets no CORS header, the preflight allows GET only), `CounterScreensIntegrationTests.ParcelStatus_AllowsTheConfiguredWidgetOrigin` |
| Hardening note (not a vulnerability) | `app.UseCors("ParcelTracking")` ([Program.cs:616](src/ApexPost.Web/Program.cs#L616)) applies the policy to every endpoint, not only to the partner endpoints. A configured origin could therefore read any response that needs no cookie, such as `/health`, which is public anyway; it can never read a signed-in page (no credentials). Applying the policy only to the partner endpoints with `[EnableCors]` would narrow it; not changed in this validation |

**Limitations.** The validation covers the code paths above with automated tests and code review; it is not a penetration test. The A3 Burp tests (§7) repeated the injection, XSS, CSRF, CORS and header checks against the running apps on 2026-12-14 and found no vulnerability.
