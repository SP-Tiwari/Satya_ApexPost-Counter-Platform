# Week 5 evidence

Saved output of the Week 5 test runs, so each result in the documentation can be checked without rerunning it.

| File | What it shows | Referenced from |
|---|---|---|
| [dotnet-test-full-run.log](dotnet-test-full-run.log) | Raw console output of `dotnet build ApexPost.slnx --no-incremental` and `dotnet test ApexPost.slnx --no-build`, 2026-11-18: 0 warnings, **1,679 passed, 0 failed, 0 skipped** across the nine test projects | README "Final Week 5 test run"; TESTING-STRATEGY.md header |
| [test-results-by-class.txt](test-results-by-class.txt) | The same run's TRX outcome counters per test assembly, and the number of tests in each of the 115 classes and features | TESTING-STRATEGY.md section 2 |
| [baseline-tests-by-class.txt](baseline-tests-by-class.txt) | Every test class at the Week 5 baseline (`e2ca9e4`, end of Week 4): 108 classes, 1,610 tests, all passing. The input of the existing-tests review | TESTING-STRATEGY.md Appendix A |
| [tdd-commit-replay.txt](tdd-commit-replay.txt) | The `RED:`, `GREEN:` and `REFACTOR:` commits checked out one by one: RED fails to compile (`CS1739`), GREEN and REFACTOR pass the same 14 tests | TDD-LOG.md "Git history and how to verify it" |
| [localdb-default-check.txt](localdb-default-check.txt) | The test-database defaults for another machine, run for real: LocalDB, its default data folder, migrations applied, database dropped | TESTING-STRATEGY.md section 6; README "Test environment variables" |

To produce a new log of the full run from the repository root:

```powershell
dotnet build ApexPost.slnx --no-incremental
dotnet test ApexPost.slnx --no-build *> docs/evidence/week5/dotnet-test-full-run.log
```
