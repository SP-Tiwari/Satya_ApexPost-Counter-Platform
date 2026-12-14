# Vulnerability demo (Week 6 A2): `week6-vuln-demo` branch only

> **VULNERABILITY DEMO. FOR DEMONSTRATION ONLY. NEVER MERGE THIS BRANCH.**
> It exists only on `week6-vuln-demo`, runs only in Development on localhost, uses
> fictional data and fictional credentials, and is referenced by no ApexPost
> application project. The deliberately vulnerable versions are in commit
> `adffea3`; each later commit fixes one finding.

The Week 6 brief (A2) asks for a clearly labelled demo on a separate branch for any
of the four categories that has no real instance in the application. The review in
`SECURITY-FINDINGS.md` (on `week6-security-admin`) found no real instance of any of
them, so this branch adds one small example per category, shows the scanners
catching it, and then fixes it, one commit per finding.

| ID | Category | Vulnerable code (commit `adffea3`) | Fix | Test that proves the fix |
|---|---|---|---|---|
| D1 | SQL injection | `Controllers/ParcelSearchController.cs`: the city was concatenated into the SQL text | A constant query with the typed parameter `@city` | `D1SqlInjectionTests` |
| D2 | XSS | `Views/Greeting/Index.cshtml`: the name was written with `Html.Raw` | A plain Razor expression, which HTML-encodes the name | `D2CrossSiteScriptingTests` |
| D3 | Insecure storage | `Controllers/RememberedSessionController.cs`: the access token was written to a file in plain text and logged; the password was hashed with unsalted MD5 | The token is encrypted with ASP.NET Core Data Protection and never logged; the password is a salted PBKDF2-SHA256 hash (600,000 iterations) | `D3InsecureStorageTests` |
| D4 | Hardcoded secrets | `DemoSecrets.cs` and `appsettings.json`: a signing key and a database password in source and configuration | `DemoSecrets.cs` removed; the key and the connection string come only from User Secrets or environment variables; the app refuses to start without the key | `D4HardcodedSecretTests` |

## Remediation

### D1 SQL injection
The SQL text is a constant and the city is sent as a separate `nvarchar(50)`
parameter, so SQL Server never parses the input as SQL. The payload
`x' OR '1'='1` is only a city name that matches nothing.

### D2 Cross-site scripting
`@Html.Raw(Model.Name)` became `@Model.Name`. Razor HTML-encodes every `@`
expression, so `<script>` arrives as `&lt;script&gt;` and is shown as text. User
input is never passed to `Html.Raw`.

### D3 Insecure storage
- **Token at rest:** `IDataProtector.Protect` with the purpose
  `ApexPost.VulnDemo.RememberedSession.AccessToken.v1` encrypts and authenticates
  the token; only a protector for that purpose can read it back.
- **Logs:** the message names the staff ID only; neither the token nor the
  password is logged.
- **Password:** `Rfc2898DeriveBytes.Pbkdf2` with SHA-256, 600,000 iterations (the
  Week 2 `StaffPasswordHasher` setting) and a new 16-byte random salt per hash,
  stored as `PBKDF2-SHA256$<iterations>$<salt>$<hash>`.

### D4 Hardcoded secrets
- `DemoSecrets.cs` is removed. The signing key is bound from configuration
  (`DemoSecretOptions`, `VulnDemo:SigningKey`) and validated at startup
  (`ValidateDataAnnotations`, `ValidateOnStart`): without it the app does not start.
- The audit connection string is read from `ConnectionStrings:VulnDemoAudit`;
  without it the endpoint answers 503 instead of using a built-in value.
- `appsettings.json` holds no secret. In Development the values live in User
  Secrets (`UserSecretsId` in the project file), outside the repository.
- The removed values were fictional and never used by any real system, so there
  was nothing to rotate. A real leaked secret would have to be rotated, not only
  deleted.

## Test evidence

| Stage | Demo tests |
|---|---|
| Commit `adffea3` (all four vulnerable) | 10 tests: 2 passed, **8 failed** (the expected failures) |
| After D1 (`07a43c6`) | 10 tests: 3 passed, 7 failed (D2-D4 still vulnerable) |
| After D2, D3 and D4 | 16 tests: **16 passed** |

Tests added with the fixes: `Greeting_EventHandlerInTheName_IsEncoded_NotAnElement`
(D2); `Remember_StoredToken_IsReadableOnlyThroughDataProtection` and
`HashPassword_UsesANewSaltEachTime_AndCanBeVerified` (D3);
`App_WithoutASigningKey_RefusesToStart`,
`AuditTarget_ReadsTheConnectionStringFromConfiguration` and
`AuditTarget_WithoutConfiguration_Returns503_InsteadOfABuiltInValue` (D4).

## Projects

- `demos/ApexPost.VulnDemo`: a minimal ASP.NET Core MVC app. It refuses to start
  outside Development. Its project file turned `TreatWarningsAsErrors` off while
  the vulnerable code had to build; with all four fixes it is on again, as in the
  rest of the repository.
- `demos/ApexPost.VulnDemo.Tests`: xUnit and `WebApplicationFactory`. The tests
  state the secure behaviour, so they failed against the vulnerable code and pass
  after the fixes. Every test host gets a fictional test signing key. D1 runs on a
  disposable SQL Server database created by the shared test helper
  (`tests/Shared`), with its own `VulnDemoParcels` table.

## Commands

```powershell
# Secrets for running the app locally (fictional placeholders; never commit real values)
dotnet user-secrets set "VulnDemo:SigningKey" "<at least 16 characters>" --project demos/ApexPost.VulnDemo
dotnet user-secrets set "ConnectionStrings:VulnDemoAudit" "<connection string>" --project demos/ApexPost.VulnDemo

# Tests (D1 needs the local SQL Server used by the other integration tests)
dotnet test demos/ApexPost.VulnDemo.Tests -c Release

# .NET security analyzers (all security rules on, warnings not treated as errors)
dotnet build ApexPost.slnx -c Release --no-incremental -p:AnalysisModeSecurity=All -p:TreatWarningsAsErrors=false

# SonarQube, under a separate project key so the main ApexPost analysis is untouched
./scripts/run-sonar-analysis.ps1 -ProjectKey ApexPost-VulnDemo -Configuration Release
```
