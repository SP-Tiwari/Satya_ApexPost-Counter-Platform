# AI usage note (Week 9)

<!-- Draft. The project owner reviews, corrects and completes every section before submission; the declaration at the end is the owner's own. Delete these comments when the note is complete. -->

The Week 9 assignment asks for this note: which tool was used, what for, and what was changed.

## Tools

| Tool | Version or model | Used through | Period |
|---|---|---|---|
| Claude Code (Anthropic) | Claude Opus 5.5 | The Claude Code extension in Visual Studio Code, on the development VM | Week 9, 2026-12-26 to 2026-12-27 |
| _(any other tool the owner used, for example a chat assistant for writing prompts)_ | | | |

## What the AI tool did

Facts from the Week 9 work on branch `week9-branch-ops`:

- **Analysis and planning:** read the assignment and the existing code, and proposed the milestones (M0–M4), which the owner approved.
- **Code:** wrote the Week 9 changes to `src/ApexPost.Branch`: the CommunityToolkit.Mvvm migration, compiled bindings, Shell routes, the theme system and Settings, and use cases UC1–UC7 with their pages, ViewModels, converters, behaviors and permission handling.
- **Gap fixes after the audit:** with the owner's approval, implemented the `label` route, the tracking-number input restriction, the StringFormat import progress, the coordinates converter and photo placeholder, and the count of rejected duplicates in the dispatch bag; documented why scanner reuse for `purpose=intake` and `purpose=bag` was left out.
- **Package check:** checked ZXing.Net.Maui.Controls 0.10.4 against .NET 10 MAUI before it was added (D1 library preference given by the owner).
- **Testing on Windows:** drove the Windows app through UI Automation scripts, checked each step against the API's request log, found defects and fixed them (recorded in WEEK9-DESIGN.md §12), captured the Windows screenshots and the build and API logs in `docs/week9/`, and ran the full test suite.
- **Documentation:** wrote WEEK9-DESIGN.md, the Week 9 sections of README.md, the Week 9 rows of API-COVERAGE-MATRIX.md, `samples/shipments.csv`, and the structure of DECISIONS.md (headings and table columns).
- **DECISIONS.md, with the owner:** explained each decision's options and technical factors; checked the owner's answers for D1–D3 against the code and the rubric, and recorded them in short sentences close to the owner's wording, which the owner then reviewed and corrected; filled the factual tables of D4–D8 from the app and the Windows tests, and the D7 and D8 choices the owner had stated. The owner's own reasoning, trade-offs and measurements are marked "(owner to write)" or "Pending (Android)".

## What the AI tool did not do

- DECISIONS.md content: _(owner to confirm: written by the owner)_
- The measurements for D1–D4, the handwritten signed summary, the personal evidence (own label, handwritten parcel label, trainer's code) and the screen recording: _(owner to confirm)_
- Android testing on the physical phone: _(owner to confirm)_

## What the owner reviewed and changed

_(Owner to complete: the decisions made, for example the milestone plan, D1 preference, D7 bag rules and D8 Windows fallbacks; what was reviewed; what was changed, rejected or corrected, and why.)_

## Declaration

_(Owner's own statement, in their own words, with name and date.)_
