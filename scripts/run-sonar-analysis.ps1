<#
.SYNOPSIS
Builds and tests the whole solution with OpenCover coverage, then analyses it in SonarQube.

.DESCRIPTION
Week 6 A1. Runs the steps of a SonarScanner for .NET analysis of the existing
ApexPost project:
  1. dotnet build ApexPost.slnx, then dotnet test with coverlet.collector
     writing OpenCover reports (tests/coverage.runsettings) to TestResults/coverage
  2. dotnet sonarscanner begin  (project key, version, coverage path, exclusions)
  3. dotnet build ApexPost.slnx --no-incremental
  4. dotnet sonarscanner end    (uploads the analysis and the coverage)

The tests run before "begin", not between "begin" and "end": with the .NET 11
SDK, a dotnet test run inside the analysis re-evaluates the scanner's MSBuild
targets and removes the project data the build wrote to .sonarqube/out, so
"end" fails with "SonarQube was unable to collect the required information
about your projects". Coverage is the same either way, because it comes from
the reports written in step 1.

-ReuseCoverage skips step 1 and imports the reports already in
TestResults/coverage. Use it only when the code has not changed since they
were written.

The token is read from the SONAR_TOKEN environment variable (process, then
user scope). It is never printed, logged or written to a file.

-TestsOnly runs the build and the coverage test run without SonarQube, so the
OpenCover reports can be checked without a token.

The full test suite needs the SQL Server test instance described in README.md
(LocalDB by default).

.EXAMPLE
./scripts/run-sonar-analysis.ps1 -Version week5-baseline
./scripts/run-sonar-analysis.ps1 -Version week6
./scripts/run-sonar-analysis.ps1 -TestsOnly
./scripts/run-sonar-analysis.ps1 -Version week6 -Configuration Release
./scripts/run-sonar-analysis.ps1 -Version week6 -Configuration Release -ReuseCoverage
#>
[CmdletBinding()]
param(
	[string]$Version = 'week6',
	[string]$HostUrl = 'http://localhost:9000',
	[string]$ProjectKey = 'ApexPost',
	# Release builds into separate folders, so the analysis also works while the
	# apps run from Visual Studio, which locks the Debug output.
	[ValidateSet('Debug', 'Release')]
	[string]$Configuration = 'Debug',
	[switch]$TestsOnly,
	[switch]$ReuseCoverage,
	# Leaves the five handwritten JavaScript and CSS files out of the analysis.
	# SonarQube analyses them with a Node.js bridge, which fails on this
	# machine (MODULE_NOT_FOUND in .sonarqube/out/.sonar/.sonartmp); the C#
	# and Razor analysis does not need it.
	[switch]$SkipFrontEndAnalysis
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$solution = Join-Path $root 'ApexPost.slnx'
$coverageDirectory = Join-Path $root 'TestResults\coverage'
$testLog = Join-Path $coverageDirectory 'test-run.log'

# Generated output is not source code. obj/ holds the Razor, Regex
# source-generator and Reqnroll output; bin/ holds build copies.
$exclusions = '**/obj/**,**/bin/**,**/wwwroot/lib/**'
if ($SkipFrontEndAnalysis) { $exclusions += ',**/*.js,**/*.css' }
# The NSwag client (src/ApexPost.Client/Generated) and the EF Core migrations
# are tool-generated: they are left out of coverage and duplication only, so
# their issues are still reported.
$generatedForMetrics = 'src/ApexPost.Client/Generated/**,**/Migrations/**'

function Invoke-Step {
	param([string]$Name, [scriptblock]$Command)

	# Windows PowerShell turns each stderr line of a native command into an
	# error record; with 'Stop' the first one would end the script before the
	# command finishes. The exit code decides success instead.
	Write-Host "==> $Name"
	$ErrorActionPreference = 'Continue'
	& $Command
	if ($LASTEXITCODE -ne 0) { throw "$Name failed with exit code $LASTEXITCODE." }
}

$token = $null
if (-not $TestsOnly) {
	$token = $env:SONAR_TOKEN
	if ([string]::IsNullOrWhiteSpace($token)) {
		$token = [Environment]::GetEnvironmentVariable('SONAR_TOKEN', 'User')
	}
	if ([string]::IsNullOrWhiteSpace($token)) {
		throw "SONAR_TOKEN is not set. Create a token in SonarQube (My Account > Security) and run: " +
			"[Environment]::SetEnvironmentVariable('SONAR_TOKEN', '<token>', 'User')"
	}
}

Push-Location $root
try {
	if (-not $ReuseCoverage) {
		if (Test-Path $coverageDirectory) { Remove-Item -Recurse -Force $coverageDirectory }
		New-Item -ItemType Directory -Force -Path $coverageDirectory | Out-Null

		Invoke-Step 'Build' { dotnet build $solution --no-incremental -c $Configuration }

		Invoke-Step 'Tests with OpenCover coverage' {
			dotnet test $solution --no-build -c $Configuration `
				--settings (Join-Path $root 'tests\coverage.runsettings') `
				--collect 'XPlat Code Coverage' `
				--results-directory $coverageDirectory `
				--logger 'trx' 2>&1 | ForEach-Object { "$_" } | Tee-Object -FilePath $testLog
		}
	}

	# One report per test project, in a GUID folder directly under the results
	# directory. The TRX logger keeps copies deeper down (<run>\In\<machine>);
	# the one-level pattern skips them so each report is imported once.
	$reports = @(Get-ChildItem $coverageDirectory -Directory |
		ForEach-Object { Join-Path $_.FullName 'coverage.opencover.xml' } |
		Where-Object { Test-Path $_ })
	Write-Host "OpenCover reports: $($reports.Count)"
	if ($reports.Count -eq 0) { throw 'No OpenCover report was written.' }

	if (-not $TestsOnly) {
		Invoke-Step 'SonarScanner begin' {
			dotnet sonarscanner begin `
				/k:$ProjectKey `
				/v:$Version `
				/d:sonar.host.url=$HostUrl `
				/d:sonar.token=$token `
				/d:sonar.cs.opencover.reportsPaths=TestResults/coverage/*/coverage.opencover.xml `
				/d:sonar.exclusions=$exclusions `
				/d:sonar.coverage.exclusions=$generatedForMetrics `
				/d:sonar.cpd.exclusions=$generatedForMetrics
		}

		Invoke-Step 'Build for analysis' { dotnet build $solution --no-incremental -c $Configuration }

		Invoke-Step 'SonarScanner end' { dotnet sonarscanner end /d:sonar.token=$token }
	}
}
finally {
	Pop-Location
}
