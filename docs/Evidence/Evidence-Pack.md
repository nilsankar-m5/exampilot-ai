# ExamPilot AI Codex Evidence Pack

## Project

ExamPilot AI is a local-first Windows desktop project by H Nilsankar Singha of Nilsankar's Lab. The planned initial version is `1.0.0`. It brings subject materials, optional document-grounded AI learning, multiple-choice practice and cumulative performance tracking together for competitive exam preparation. Reading and saved practice are intended to work offline.

## GeeksforGeeks × OpenAI submission requirements

1. [GitHub repository](https://github.com/nilsankar-m5/exampilot-ai).
2. One Codex Evidence Pack in a supported format, at most 10 MB. Include complete Codex prompts and responses, follow-ups, session timing, model, reasoning effort, token usage and capabilities used, where available.
3. [Runnable release](https://github.com/nilsankar-m5/exampilot-ai/releases/latest), planned as a self-contained Windows x64 distribution through GitHub Releases.

This Markdown file is the working evidence record. Confirm the accepted upload format and verify the repository and release links before submission. Preserve complete session exports separately as they become available and exclude sensitive information from the submission. Record unavailable metrics as “Not available.”

## M0 manual setup

The developer identified the initial setup as manual. Git history confirms that `32d707b` (`chore: initialize ExamPilot AI project and design references`, dated 2026-12-23) established the project baseline. At the start of M0.7, local `main` was clean and tracked `origin/main`, `origin` pointed to the project on GitHub and the repository-local Git identity was configured for `nilsankar-m5`. The existing WPF project declared `net10.0-windows`.

## M0.7 Codex activity

Codex used PowerShell and Git to inspect the repository and project file, and edited `README.md` and this record. The user authorized the documentation commit and push to `origin/main`. Complete interaction records belong in the session export. Exact model, reasoning effort, session timing and token usage are currently marked Not available.

M0.7 commit `1017a6106f6fde2beeda36749b778a2847277b09` was pushed to GitHub. A direct check of `refs/heads/main` matched the local commit and the working tree was clean at completion.

## M1 application foundation

**Date** 2026-12-23 (UTC). **Starting commit** `1017a6106f6fde2beeda36749b778a2847277b09` on `main`, clean and tracking `origin/main`.

### Implementation

- Confirmed all 14 approved reference files exist and inspected the Home and About references for the M1 shell. Added shared Slate and Indigo WPF resources, Inter with Segoe UI fallback, a collapsible sidebar that follows the Windows animation setting, and an owned About dialog with assembly version and developer website.
- Added CommunityToolkit.Mvvm navigation and commands. Home is the initial destination. The remaining sidebar destinations provide placeholders for later milestones, and deferred Home actions are disabled where applicable.
- Added startup initialization for `Documents/ExamPilot AI/Data/exampilot.db` using the Windows Documents folder. The first transactional migration creates `app_settings` and sets schema version 1. SQLite uses WAL and connection-level foreign-key enforcement. Later feature tables can be introduced with their corresponding migrations.
- Updated the WPF scaffold, solution, and added the theme, views, view model, SQLite initializer, and xUnit test project.

### Dependency review

- [CommunityToolkit.Mvvm 8.4.2](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) and [Microsoft.Data.Sqlite 10.0.15](https://www.nuget.org/packages/Microsoft.Data.Sqlite/10.0.15) supply compatible assets and use MIT terms.
- The resolved [SQLitePCLRaw bundle 2.1.13](https://www.nuget.org/packages/SQLitePCLRaw.bundle_e_sqlite3/2.1.13) and its Native SQLite package use Apache-2.0 packaging terms. The [SQLite engine](https://sqlite.org/copyright.html) is public domain. Preserve applicable upstream copyright and license notices with distributed binaries.
- The test project uses [xunit.v3 3.2.2](https://www.nuget.org/packages/xunit.v3/3.2.2) and [xunit.runner.visualstudio 3.1.5](https://www.nuget.org/packages/xunit.runner.visualstudio/3.1.5) under Apache-2.0, and [Microsoft.NET.Test.Sdk 18.0.1](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.0.1) under MIT.

### Verification

| Command | Observed result |
| --- | --- |
| `dotnet --info` | Windows x64, installed SDK 11.0.100, .NET and Windows Desktop 10.0.15 available. The WPF target remained `net10.0-windows`. |
| `dotnet restore ExamPilotAI.slnx --packages .\obj\packages --disable-build-servers` | Both projects restored. |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Succeeded with 0 warnings and 0 errors. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 6 passed, 0 failed, 0 skipped. Covered initial SQLite migration, data preservation on reinitialization, newer-schema rejection, WAL and foreign keys, navigation, sidebar state, and WPF Home and About smoke testing. |
| `git diff --check` | Passed. Git reported line-ending normalization notices. |

The default sandbox blocked .NET telemetry registry access, and MSBuild could not complete there. Restore, build and test succeeded with telemetry disabled and approved SDK access. Enabling WPF for the smoke tests changed the implicit imports. An explicit `System.IO` import resolved the compile error, and the asynchronous smoke test now passes the xUnit cancellation token.

The initial implementation proceeded to manual review and two UI refinement rounds. The final acceptance is recorded below.

### Codex session evidence

Codex used PowerShell, Git, local image inspection, NuGet source lookup, file editing and .NET build and test tools. Session ID, exact start and end times, duration, model, reasoning effort and selection rationale, and input, output and total token usage are Not available in this record. Preserve the full interaction export with the final evidence.

**User prompt**

```text
Read AGENTS.md and follow all project instructions.

M1 — Application Foundation is approved for implementation.

Implement the WPF and MVVM foundation, approved design
system, collapsible sidebar, navigation, About modal
and SQLite initialization.

Use the existing .NET 10 WPF scaffold and UI references
in docs/UI/.

Verify package compatibility, build the application
and run relevant tests.

Update Evidence-Pack.md with actual implementation
and verification results.

Do not commit or push until I complete manual verification
and provide approval.

Do not implement M2 or subsequent milestones.
Do not introduce unapproved features.

Conserve Codex usage and provide a concise completion report.
```

### M1 UI refinement

The developer reported successful manual verification of the initial application launch, navigation, About modal and collapsed sidebar.

- Reworked the sidebar header into one row with an outlined book, the app name and a toggle with three progressively shorter lines. The compact sidebar retains the book and toggle, centers indigo outline navigation icons and shows destination tooltips. The existing width animation and rounded selection remain in use, with About anchored at the bottom.
- Adjusted the Home card padding, headings, upload area and spacing against the approved Home reference. The upload area continues to indicate that file import is pending. About now shares the sidebar's book geometry.
- Updated the shell regression test to exercise collapse and re-expansion and verify the compact icons, tooltips and shared book geometry. No dependency changes were required.
- `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` succeeded with 0 warnings and 0 errors. `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` passed all 6 tests with 0 failures and 0 skips.

Codex used PowerShell, Git, file editing, and .NET build and test tools for this refinement. Session ID, exact timing, model, reasoning effort and token usage are Not available in this record.

**User prompt**

```text
Read AGENTS.md and continue M1 UI refinement.

Manual verification confirmed application launch,
navigation, About modal and collapsed sidebar.

Apply the following corrections:

1. Sidebar header:
   - Place a book-outline logo, ExamPilot AI branding,
     and modern hamburger icon in the same horizontal row.
   - Position the hamburger after the application name.
   - Use three progressively shorter horizontal lines.

2. Navigation:
   - Replace existing glyphs with consistent WPF vector
     outline icons using the approved indigo accent.
   - Improve menu spacing, alignment and typography.
   - Preserve rounded selection highlighting.
   - Keep About at the bottom.

3. Collapsed sidebar:
   - Retain the logo, toggle and navigation icons.
   - Provide tooltips for icon-only navigation.
   - Preserve smooth animation.

4. Home:
   - Refine card proportions, typography, upload area
     and spacing according to the approved UI references.

5. About:
   - Replace the generic symbol with the same book logo.

Preserve the existing Slate and Indigo palette.
Reuse shared styles and vector geometry.
Do not introduce unnecessary dependencies.
Do not implement M2 functionality.

Build and run relevant regression tests.
Record actual corrections and results in Evidence-Pack.md.

Do not commit or push until manual approval.
Stop after reporting the results concisely.
Conserve Codex usage.
```

### Final M1 corrections

- Set the compact sidebar to 64 WPF DIPs. The shared book logo and toggle stack and center above the navigation. All six destination icons and the About icon center in the compact rail. The expanded header retains its horizontal layout and the sidebar retains its width animation.
- Changed the project version and displayed About version to `1.0.0`, and updated the version in README and AGENTS.md. The built executable reported file version `1.0.0.0` and product version `1.0.0` with the existing Git base revision as build metadata.
- The first layout regression run measured a one-DIP offset in the collapsed navigation. A dedicated compact list template removed the default inset. The regression test now confirms the 64-DIP width, icon centers, header arrangement in both states, and About version.
- `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` succeeded with 0 warnings and 0 errors. `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` passed all 6 tests with 0 failures and 0 skips.

Codex used PowerShell, Git, file editing, and .NET build and test tools. Session ID, exact timing, model, reasoning effort and token usage are Not available in this record.

**User prompt**

```text
Read AGENTS.md and apply the final M1 corrections.

1. Collapsed sidebar:
   - Reduce its width to approximately 64 WPF DIPs.
   - Center the book logo at the top.
   - Place the hamburger below the logo.
   - Center all navigation icons.
   - Preserve the expanded sidebar design and animation.

2. Application version:
   - Change 0.1.0 to 1.0.0.
   - Update About, project version metadata, README
     and AGENTS.md consistently.

Run the build and relevant regression tests.
Update the Evidence Pack with actual results.

Do not commit, push or start M2.
Wait for manual verification and approval.
Conserve Codex usage.
```

### M1 manual acceptance and Git approval

The developer confirmed manual verification and accepted the expanded sidebar, 64-DIP collapsed sidebar, navigation, About modal, and version `1.0.0`. The developer authorized committing the reviewed M1 changes and pushing to `origin/main` with the message `feat: complete M1 application foundation and UI refinement`. The accepted build and six passing tests above are the verification baseline for this documentation and Git review.

Both UI refinement prompts and their observed implementation and verification results are recorded above. Full session exports and any interface-only usage metrics remain pending for submission. The M1 implementation commit was `7a8b8f5f757acc985afe0873e982e5facd177738`. A direct GitHub branch check matched local `main` and the working tree was clean at M1 completion.

## M2 study workspace and storage

**Starting commit** `7a8b8f5f757acc985afe0873e982e5facd177738` on clean `main` tracking `origin/main`.

- Added subject creation, editing and confirmed deletion, subject cards, material lists and offline reading with PDF page selection. Home browsing and drag-and-drop let the user choose an existing or new subject. Try Sample opens the bundled two-page PDF through the normal import path. Download Sample PDF copies it to a new file without overwriting an existing destination.
- Added PDF, plain-text file, pasted-text and explicit public URL imports. PDF imports enforce 25 MiB and 300 pages. Plain text and HTML are limited to 2 MiB. PDF extraction stores real page numbers and reports documents with no extractable text. Public URL import uses bounded, direct GET requests, checks redirects, connects only to validated public IP addresses, and stores HTML as untrusted source bytes plus extracted reading text.
- Migrated SQLite schema version 1 to 2 transactionally. Managed source bytes live in SQLite alongside separate page text and indexed chunks so import and subject deletion commit together. SHA-256 detects duplicate content within a subject. FTS5 ranks up to five subject-scoped passages with stable chunk IDs and PDF page references. Chunk sizing uses approximately four characters per token.
- Added Storage Settings with the current folder, Explorer integration and local folder migration. SQLite's backup API captures a consistent snapshot. Integrity and foreign-key checks precede publishing the migrated copy and switching the location pointer. The previous library is preserved, and the app serializes storage use through a per-user lease. Backup and restore UI remains outside M2.
- Verified compatible runtime assets and upstream license terms for [PdfPig 0.1.16](https://www.nuget.org/packages/PdfPig/0.1.16) under Apache-2.0 and [HtmlAgilityPack 1.13.1](https://www.nuget.org/packages/HtmlAgilityPack/1.13.1) under MIT. The existing [bundled SQLite provider](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/custom-versions) includes FTS5, verified by the integration tests. ReportLab was used only to author the sample PDF from original project content.

### M2 verification

| Command | Observed result |
| --- | --- |
| `dotnet restore ExamPilotAI.slnx --packages .\obj\packages --disable-build-servers` | Restored both projects with the new application dependencies. |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build succeeded with 0 warnings and 0 errors. App version remained `1.0.0`. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | Final run passed 14 tests, with 0 failed and 0 skipped. Coverage included version 1 migration, restart persistence, SHA-256 deduplication, FTS5, storage relocation and source retention, invalid and textless PDFs, export safety, mocked URL access and redirect failures, malformed HTML, and WPF sample reading and page switching. |
| `pdftoppm -r 85 -png samples/SampleStudyMaterial.pdf obj/exampilot-sample-m2` | Rendered two pages, both inspected visually. Poppler reported display-font notices for Symbol and ArialUnicode, with no visible layout defect on either page. PdfPig extracted both pages in the automated suite. |
| `git diff --check` | Passed. Git reported line-ending normalization notices. |

The first WPF smoke run failed to find the reader content, and a focused rerun showed empty page text. Updating the page selector to ignore initialization-time empty selection resolved the failure. The final test checks that Try Sample displays the first page and can switch to the second.

Codex verified URL behavior with mocked HTTP responses and address validation. The developer approved M2 implementation and manual verification upon handoff. No per-scenario manual results were provided. Scanned PDFs require extractable text, and the reader displays extracted text with page references.

Codex used PowerShell, Git, local UI reference inspection, official dependency lookup, file editing, .NET build and test tools, and PDF generation and rendering. Session ID, exact session timing, model, reasoning effort, rationale and token usage are Not available in this record. Preserve the complete interaction export for submission.

### M2 manual acceptance and Git approval

The developer authorized the reviewed M2 implementation and evidence commit, `feat: complete M2 study workspace and persistent storage`, and its push to `origin/main`. The build and 14 passing tests above are the verification baseline for this documentation and Git review. The bundled original sample is the only study document in the M2 commit scope. The completion report records the implementation hash and GitHub synchronization result.

The first staged whitespace check treated the sample PDF as text and flagged its PDF cross-reference padding. The sample is now marked binary in Git to preserve the verified PDF bytes across checkouts.

## M3 AI provider integration

**Starting commit** `fb7940973b92ee83f889c743ae4b9f03f40474b9` on clean `main` tracking `origin/main`. M2 was approved and its GitHub branch was verified at the same revision.

### Implementation and decisions

- Added one streaming provider interface with Ollama, OpenAI, Gemini and custom OpenAI-compatible adapters. Ollama defaults to `http://localhost:11434`, discovers installed models through `/api/tags`, excludes cloud models indicated by Ollama metadata or naming, and checks the selected model through `/api/show` before generation. Refresh and restart leave selection explicit. Custom endpoints without model discovery can validate a manually entered ID through a streaming request.
- OpenAI and custom use Chat Completions server-sent events. Gemini uses `streamGenerateContent` with server-sent events and filters discovered models by text-generation support. Ollama uses newline-delimited JSON. Requests use the configured provider only, have bounded validation and stream sizes, and do not include web tools. The adapters expose provider-specific JSON output options for future callers. M3 validates streaming text with a short fixed prompt and sends no study material.
- Added separate Connect and Disconnect actions, cancellation and automatic diagnostics for endpoint access, authentication, model availability, text response, streaming and total validation latency. Reports exclude endpoint strings, API keys, provider error bodies, and model output. Disconnect clears the active session and cancels its requests while preserving the validated settings.
- Used Windows DPAPI current-user protection from the existing Windows Desktop framework. The application keeps settings and encrypted keys under Local AppData, outside the study database. A saved key is tied to its provider and normalized endpoint. The custom API requires HTTPS for a key unless it is on loopback. Reset API Key is separate and preserves the rest of the profile.
- Followed the approved AI Connection reference for the settings and diagnostics cards. Home shows the validated provider and model, links to AI Settings while connected, and enables Start AI Learning only after validation. That action displays availability information without sending another AI request because the learning workspace belongs to M4. Version remains `1.0.0`.

### Provider references

- [Ollama model list](https://docs.ollama.com/api/tags), [Ollama chat](https://docs.ollama.com/api/chat), [Ollama remote-model metadata](https://raw.githubusercontent.com/ollama/ollama/main/api/types.go).
- [OpenAI model list](https://developers.openai.com/api/reference/resources/models/methods/list), [OpenAI Chat Completions](https://developers.openai.com/api/reference/resources/chat), [Gemini model list](https://aistudio.google.com/api-reference/models/list-models), [Gemini generation API](https://aistudio.google.com/api-reference/generate-content).
- [Windows ProtectedData and DPAPI](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata?view=windowsdesktop-10.0).

### M3 verification

| Command | Observed result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Succeeded with 0 warnings and 0 errors. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 23 passed, 0 failed, 0 skipped. Covered all four mocked provider paths, explicit selection, custom discovery fallback, authentication and streaming errors, connection cancellation, active-stream cancellation, DPAPI persistence and key reset, and the WPF connection and Home state flow. Existing study tests passed. |
| `git diff --check` | Passed. Git reported line-ending normalization notices. |

Automated tests used mocked HTTP handlers and disposable local test storage. They covered OpenAI, Google Gemini, and custom OpenAI-compatible endpoints without live cloud requests, real provider keys, or paid credits. Live verification for those three provider paths remains outstanding. Custom API compatibility depends on the endpoint implementing OpenAI-style chat streaming.

### Live Ollama verification and M3 approval

The developer reported successful live Ollama verification using the installed model `qwen3.5:4b` and **10397 ms** total validation latency. By the connector's acceptance checks, a successful Ollama validation establishes endpoint reachability, a validated model, a readable response, and verified streaming. The Ollama path requires no API key. The model and measured latency came from the developer's live run.

The developer approved M3 and authorized the commit `feat: complete M3 AI provider integration` and push to `origin/main`. The successful build and 23 passing tests above remained the automation baseline for this review. The completion report records the implementation hash and GitHub synchronization result.

Codex used PowerShell, Git, local reference image inspection, official API documentation, file editing, and .NET build and test tools. Session ID, exact timing, model, reasoning effort, rationale and token usage are Not available in this record. Preserve the complete interaction export for submission.
