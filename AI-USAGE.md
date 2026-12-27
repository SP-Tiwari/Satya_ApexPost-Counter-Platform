# AI usage note (Week 9)

**Status: draft. Not final until the project owner has reviewed and approved it.**

Two AI tools were used in Week 9: Claude Code and ChatGPT. This note says what each tool did and what the project owner did. `OWNER CONFIRMATION REQUIRED` marks a statement that the project files, the Git history and the Claude Code session record cannot prove.

## Tools

| Tool | Version or model | Used through | Period |
|---|---|---|---|
| Claude Code (Anthropic) | Claude Opus 5.5 `OWNER CONFIRMATION REQUIRED` | The Claude Code extension in Visual Studio Code, on the development VM | 2026-12-26 to 2026-12-27 |
| Claude Code (Anthropic) | Claude Opus 5.6 | The Claude Code extension in Visual Studio Code, on the owner's laptop | 2026-12-27 |
| ChatGPT (OpenAI) | `OWNER CONFIRMATION REQUIRED` | `OWNER CONFIRMATION REQUIRED` (website or app) | `OWNER CONFIRMATION REQUIRED` |

## 1. What Claude Code did

- **Planning:** read the assignment and the existing code, and proposed the milestones M0 to M4.
- **Code:** wrote the Week 9 code in `src/ApexPost.Branch`: the MVVM Toolkit migration, compiled bindings, Shell routes, themes, Settings, and use cases UC1 to UC7.
- **Fixes:** found and fixed defects after the owner approved them. Examples: five layout problems, the label codes, a comma in a weight, the 30-second age limit for a location, and the camera's temporary photo copies. WEEK9-DESIGN.md §7 and §12 list the fixes.
- **Library check:** checked ZXing.Net.Maui.Controls 0.10.4 before it was added.
- **Windows testing:** used UI Automation scripts to operate the Windows app, compared the results with the API log, found defects, took screenshots and ran the test suites.
- **Phone testing:** operated the Branch app on the owner's Samsung Galaxy M35 over USB for many tests, and took screenshots. It covered coordinates and distances where needed.
- **Measuring app:** wrote a small separate app, not in the repository, that showed the times, file sizes and location accuracy for D1 to D3.
- **Screen recording:** started and stopped the recording, cut it and covered the coordinates.
- **Data repair:** restored the demo shipment APX-90000002, which had been deleted by accident, after the owner approved it.
- **Documentation:** wrote WEEK9-DESIGN.md, the Week 9 parts of README.md and API-COVERAGE-MATRIX.md, `samples/shipments.csv`, and the drafts of this note.
- **DECISIONS.md:**
  - wrote the structure, the fact tables and the notes about how the tests were done;
  - wrote the first text of D1 to D3 from the owner's answers; most of it was replaced later, but some sentences remain, for example the paragraph about the owner's priority in D2;
  - wrote the short choice lines of D4, D7 and D8 from what the owner had said;
  - asked the owner questions for D1 to D8, explained the facts, and sometimes gave hints or an example of a possible answer;
  - checked the answers against the code and the measurements, and entered them;
  - corrected grammar, joined or shortened some sentences, and left out claims that were not measured or not true.

## 2. What ChatGPT did

This section comes from the owner's own statement. The ChatGPT conversations are not part of the project files.

- Helped the owner to understand the assignment and the decisions D1 to D8.
- Explained technical concepts, design choices and trade-offs.
- Gave example answers and suggested wording for the decisions. Some of this wording was used in the answers in DECISIONS.md. Which answers: `OWNER CONFIRMATION REQUIRED`
- Prepared prompts and instructions for Claude Code.
- Reviewed Claude Code's responses and helped to find factual or technical problems.

## 3. What the project owner did

Supported by the project files or the session record:

- **Decisions and approvals:** approved the fixes made on the laptop before the code was changed, set the limits for the work (for example no API or database changes), and asked for the old-location problem to be investigated before any change.
- **Phone work:** connected and prepared the phone, signed in, held the phone for the camera scans, and wrote and photographed a parcel label.
- **D1 measurements:** made three timed scans of a QR code on the laptop screen. Paper was not tested, because there was no printer.
- **D2 measurements:** took the photos for the file sizes, and compared a torn box in a full-size photo and in the app's smaller photo.
- **D3 measurements:** made the indoor and outdoor location tries. The owner reported going outside and walking around 500 metres for the outdoor tries.
- **Photo defect:** repeated the test of the camera's leftover photo copy on the phone, before and after the fix.
- **Recording:** used the app for the screen recording.
- **Answers for D1 to D8:** gave the answers that were entered in DECISIONS.md, with help from both AI tools as described above.

To be confirmed by the owner:

- Approved the milestones and the decisions made on the development VM. `OWNER CONFIRMATION REQUIRED`
- Reviewed and corrected the suggestions of both AI tools. What was changed or rejected, and why: `OWNER CONFIRMATION REQUIRED`
- Read and reviewed the Week 9 code. `OWNER CONFIRMATION REQUIRED`
- Read DECISIONS.md completely and confirmed that it gives the owner's own decisions. `OWNER CONFIRMATION REQUIRED`

## Who wrote DECISIONS.md

DECISIONS.md was not written by the owner alone. The owner made the measurements and gave the answers. Claude Code and ChatGPT both helped with explanations and with some of the wording.

## Not done

- The signed handwritten summary is not in the project yet.
- The trainer's personal code was not tested, because the owner has not received a code.

## Declaration

_(To be written by the owner, with name, signature and date.)_
