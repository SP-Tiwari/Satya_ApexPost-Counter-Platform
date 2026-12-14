# Vulnerability demo (Week 6 A2): `week6-vuln-demo` branch only

> **DELIBERATELY VULNERABLE CODE. FOR DEMONSTRATION ONLY. NEVER MERGE THIS BRANCH.**
> It exists only on `week6-vuln-demo`, runs only in Development on localhost, uses
> fictional data and fictional credentials, and is referenced by no ApexPost
> application project.

The Week 6 brief (A2) asks for a clearly labelled demo on a separate branch for any
of the four categories that has no real instance in the application. The review in
`SECURITY-FINDINGS.md` (on `week6-security-admin`) found no real instance of any of
them, so this branch adds one small example per category, shows the scanners
catching it, and then fixes it, one commit per finding.

| ID | Category | Vulnerable code | Test that proves the fix |
|---|---|---|---|
| D1 | SQL injection | `Controllers/ParcelSearchController.cs`: the city was concatenated into the SQL text. **Fixed**: a constant query with the typed parameter `@city` | `D1SqlInjectionTests` |
| D2 | XSS | `Views/Greeting/Index.cshtml`: the name was written with `Html.Raw`. **Fixed**: a plain Razor expression, which HTML-encodes the name | `D2CrossSiteScriptingTests` |
| D3 | Insecure storage | `Controllers/RememberedSessionController.cs`: the access token was written to a file in plain text and logged; the password was hashed with unsalted MD5. **Fixed**: the token is encrypted with ASP.NET Core Data Protection and never logged; the password is a salted PBKDF2-SHA256 hash (600,000 iterations) | `D3InsecureStorageTests` |
| D4 | Hardcoded secrets | `DemoSecrets.cs` and `appsettings.json`: a signing key and a database password in source and configuration | `D4HardcodedSecretTests` |

Every line that is still vulnerable carries a `DELIBERATELY VULNERABLE` comment.

## Projects

- `demos/ApexPost.VulnDemo`: a minimal ASP.NET Core MVC app. It refuses to start
  outside Development. Its project file sets `TreatWarningsAsErrors` to `false`
  until the last fix, so the vulnerable code builds and the analyzer warnings can
  be recorded.
- `demos/ApexPost.VulnDemo.Tests`: xUnit and `WebApplicationFactory`. The tests
  state the secure behaviour, so they fail against the vulnerable code and pass
  after each fix. D1 runs on a disposable SQL Server database created by the
  shared test helper (`tests/Shared`), with its own `VulnDemoParcels` table.

## Commands

```powershell
# Tests (D1 needs the local SQL Server used by the other integration tests)
dotnet test demos/ApexPost.VulnDemo.Tests -c Release

# .NET security analyzers (all security rules on, warnings not treated as errors)
dotnet build ApexPost.slnx -c Release --no-incremental -p:AnalysisModeSecurity=All -p:TreatWarningsAsErrors=false

# SonarQube, under a separate project key so the main ApexPost analysis is untouched
./scripts/run-sonar-analysis.ps1 -ProjectKey ApexPost-VulnDemo -Configuration Release
```
