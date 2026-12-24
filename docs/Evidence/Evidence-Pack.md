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

## M4 AI Learning Engine

**Date** 2026-12-23 UTC. **Starting commit** `0087a4925ef8c652a5dc305f170701fecbe11ce4` on clean `main` tracking `origin/main`. M3 was approved and its GitHub branch was verified at this revision.

### Implementation decisions

- Built the WPF AI Learning workspace and MCQ settings from references 07 and 08. The workspace supports streamed chat, a growing composer, Enter and Shift+Enter, stopping, copy, confirmed clearing, and scroll following that pauses when the reader scrolls upward. The primary actions are Generate MCQs, Q&A and Quick Summary. Successful text responses expose Explain Further and Generate MCQs.
- Independent PDF and text attachments are copied into SQLite and can be combined with selected My Subjects materials. Attachment removal unlinks that copy from the current conversation while preserving originals. FTS5 retrieval is restricted to the current attachments and returns up to five passages. Summary and MCQ requests select representative sections across attached documents. The app maps citation keys to verified filenames and available PDF page numbers and suppresses unknown citation markers.
- M4 reuses the validated provider session and cancellation token. System instructions and bounded user context are sent separately. The prompt labels document and history text as untrusted, and the request contains no web tools. The provider disclosure identifies what context a generation sends. The context budget uses available Ollama and Gemini metadata and an estimated fallback cap of 8192 tokens, with room reserved for generated output. [Ollama chat API](https://docs.ollama.com/api/chat) · [OpenAI Chat Completions message roles](https://developers.openai.com/api/reference/resources/chat) · [Gemini system instructions](https://aistudio.google.com/api-reference/generate-content#request-body).
- SQLite migration 3 adds conversations, attachments, source snapshots and separate saved summaries and question sets. Streaming text is checkpointed and partial responses are finalized on Stop or connection cancellation. History and read-only saved results are available offline. Clear Chat removes the current transcript while preserving attachments, saved summaries, and saved question sets.
- MCQ settings support 5, 10, 20 or 30 questions and Easy, Medium, Hard or Mixed difficulty, defaulting to 10 and Mixed. Structured responses must match the count and schema, have four distinct options and one zero-based answer index, cite a supplied chunk, and avoid duplicates within the response and across saved questions. Mixed sets must contain at least two difficulty levels. The app allows one corrective attempt, commits only valid sets, and lets a reader flag questionable items. Structural validation cannot establish factual correctness.

### Verification

| Command | Observed result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build succeeded with 0 warnings and 0 errors. Version remained `1.0.0`. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | Final run passed 33 tests, with 0 failed and 0 skipped. Coverage included migration from schema 2, selected-source FTS5, context bounds, streaming cancellation with persisted partials, citation filtering, MCQ contracts and corrective retry, flags, and offline history. The WPF smoke test opened the workspace, sent a mocked request and reopened the conversation offline. |
| `git diff --check` | Passed. Git reported line-ending normalization notices. |

The first shell regression matched hidden ListBoxes introduced by the learning view. The smoke test now locates the sidebar by its automation name and verifies the learning route. Expanding that smoke test exposed a missing dispatcher synchronization context in its STA harness. After the harness was corrected, the focused WPF test and full suite passed.

Live M4 Ollama verification and manual UI review remain pending. Tests used mocked provider responses and disposable local storage. No live provider request or paid credit was used during M4 verification. Practice, scoring, performance reports and question-bank workflows remain outside M4. M4 is uncommitted pending approval.

Codex used PowerShell, Git, local reference image inspection, official API documentation, file editing, and .NET build and test tools. Session ID, exact session timing, model, reasoning effort, rationale and token usage are Not available in this record. Preserve the complete interaction export for submission.

### Structured offline study follow-up — planning only

**Date** 2026-12-23 UTC. Codex inspected the current M4 working tree against `0087a4925ef8c652a5dc305f170701fecbe11ce4`, the five supplied SmartStudyReference images, and both rendered pages of the replacement sample PDF. The references show chapter-count cards, a subject outline, topic reading and flashcard and cloze flows. The replacement PDF already exists at `samples/SampleStudyMaterial.pdf` in the working tree and contains two chapters and three topics with explicit numbered headings. Poppler `pdfinfo` and `pdftoppm` worked. `pdftotext` was unavailable, so the sample structure was verified visually.

**Findings.** Subject cards already have Open Subject and count materials. The workspace lists materials, and the reader loads extracted pages. The current schema has no chapter, topic or personal-note layer. Try Sample finds a subject by the display name “Sample Study”, imports by byte hash within that subject, and opens the page reader. Download uses the same embedded resource. On a rebuilt application the working-tree replacement can therefore coexist with the previous sample under the same display-name match. The composer sends its current context-disclosure text to two UI placements, and AI Connection already explains cloud and custom transfer.

**Proposed sequence.**

1. Add an additive, transactional schema migration after M4 schema 3 for ordered chapters, topics, immutable source-span mappings and personal notes. Preserve IDs and rows for materials, chunks and learning records. Use stable page positions and offsets with filename snapshots. Build missing outlines lazily or in resumable batches without replacing user-edited structure.
2. Add an independent deterministic outline parser. Prioritize anchored Chapter, Unit and Topic labels, then conservative numbering and text or layout cues. Preserve untouched source bytes and extracted page text. Group uncertain headings or content under an editable fallback and retain the raw reader for search hits and hard-to-parse material. Build subject cards and tabs, expandable topics and confirmed removal, then the topic reader with notes, collapsed contents, sequential navigation and focus mode.
3. Seed the replacement sample by stable bundle key and version with a transaction and approved two-chapter, three-topic fixture. Use byte digest to reconcile recognized legacy samples while preserving older copies and study history. Keep one embedded download source and no-overwrite export behavior.
4. Shorten the composer notice to “AI can make mistakes. Verify important information.” Put detailed transfer information in AI Connection and require a first-use confirmation before a cloud or hosted endpoint receives study content. Scope acknowledgment to the provider and endpoint, and gate sending and retry paths without persisting prompts or credentials in the acknowledgment.
5. After approval of the practice scope, persist source-linked Flashcard, Fill-in-the-Blank and Q&A candidates, with editable drafts and accepted items. Use explicit definitions, verbatim single-span clozes, and existing Q&A pairs or prompts with an exact answer passage, respectively. Preserve an immutable excerpt, tie edits to source evidence, and discard ambiguous candidates. Use reveal or self-check for open answers, and conservative normalized matching for clozes. Practice Studio, scored attempts, bookmarks and analytics remain M5 work.

**Verification plan.** Test v3 migration, parser boundaries and fallback, restart persistence, sample repeat/upgrade/collision and byte-identical download, confirmed material removal and historical citations, and deterministic candidates and review rules. Manually check offline topic navigation, notes, focus mode, small-window layout, and cloud first-use accept and cancel paths. Material removal retention and whether pre-M5 practice authoring or editing is authorized need a decision before implementation.

Codex used PowerShell, Git, local reference image inspection, PDF metadata checks, PDF rendering and file editing. No build, regression tests, provider requests, commit or push were run for this planning task. Exact session ID, start and end time, duration, Codex model, reasoning effort and selection rationale, and token usage are Not available.

### M4-R1 Structured Study Foundation

**Date** 2026-12-23 UTC. Branch `main` tracked `origin/main` at `0087a4925ef8c652a5dc305f170701fecbe11ce4`. The working tree already contained M4 implementation, the replacement sample, and the additional references. The developer approved the R1 implementation scope.

- The offline parser uses anchored Chapter, Unit and Topic labels, constrained continuation lines, and conservative dotted numbering and Markdown headings. It writes ordered chapters, topics and source spans against existing extracted page text. Existing material bytes, filenames, page numbers, and chunk IDs are kept. Unstructured material has a fallback chapter and topic. The existing subject workspace displays the outline and allows title edits and adding a topic from a source page. Import and the legacy page reader still work.
- The transactional schema 3 → 4 migration adds outlines, chapters, topics, page spans, a topic-note table, sample registration, removal timestamps, and citation excerpts. New imports save their outline alongside their original material. Existing materials are backfilled per material when their subject is opened. Once an outline exists, repeat processing leaves its IDs, structure, and manual edits in place. The migration preserves settings, learning records, and existing database IDs. DPAPI credentials remain in the existing separate settings store.
- Try Sample uses the normal PDF extraction and outline pipeline for the supplied management PDF, matching the two chapters and three topics seen in the asset. Bundle key `exampilot.study-sample` at version 2 is recorded transactionally. A uniquely matching legacy subject is identified by the old sample metadata and byte digest, with its previous material retained. A subject with only a matching name is left alone. Try Sample opens the existing subject workspace with the current sample outline first. Download exports the same embedded bytes without overwriting an existing file.
- Material removal functions are service-level. Removing marks a subject material inactive while retaining its copied bytes, pages and history. Confirmed deletion clears only the SQLite managed-copy BLOB and also makes the material inactive. Reading, search, attachment selection, and retrieval exclude inactive subject materials. Prior messages referencing them stay available offline and are excluded from automatic AI context and contextual actions. Previous source snapshots gain available excerpts during migration. This is logical BLOB removal. Extracted text, citation excerpts and prior backups can still exist. Original files are never accessed by the removal operations.

**Modified files.** The migration and persistence are in `StudyDatabase.cs`, `AddStructuredStudy.cs`, `StructuredStudy.cs`, `StudyRepository.cs`, `StudyRepository.Structured.cs`, `StudyRepository.Sample.cs` and `LearningRepository.cs`. Parsing and seeding are in `StudyOutlineParser.cs` and `BundledStudySample.cs`. Integration touches `StudyViewModel.cs`, `LearningViewModel.cs`, `StudyView.xaml` and its code-behind, and the small `StudyOutlineEntryWindow`. Regression changes are in `StructuredStudyTests.cs`, `StudyDatabaseTests.cs`, `StudyWorkspaceTests.cs`, `LearningEngineTests.cs` and `ShellViewTests.cs`. No new application dependencies were added.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build succeeded with 0 warnings and 0 errors. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 39 passed, 0 failed, 0 skipped. Covered schema 3 → 4, multiline headings, source spans, multi-material fallback and manual edits across restart, sample repeat and legacy upgrade, byte-identical export, removal and historical citations, plus prior regressions. |
| `git diff --check` | Passed with Git line-ending notices. |

The first full test run passed 37 tests and failed two. A schema-2 fixture was calling the new schema-4 import path, and a SQLite length assertion compared boxed integers of different types. The fixture now seeds the old schema directly and the assertion matches SQLite's integer type. The final full suite passed.

Manual review remains pending for the outline editor, existing-library backfill and sample navigation. Scanned PDFs still require extractable text, and uncertain headings may need manual review. Material removal has no UI in R1, and the topic-note schema is prepared for later use. M4 and R1 remain uncommitted. Codex used PowerShell, Git, file editing, and .NET build and test tools. Exact start/end times, duration, session ID, model, reasoning effort, selection rationale and token usage are Not available.

### M4-R2 Study Workspace UI Transformation

**Date** 2026-12-23 UTC. The developer reported that R1 manually passed chapter and topic detection, chapter expansion and collapse, repeated Try Sample without duplicates, existing material preservation, and persistence after restart. The manual sample download and disconnected-AI checks remain pending. M4-R2 manual review is also pending.

- My Subjects now uses responsive cards with remarks, chapter counts, and an Open Subject action. The subject workspace defaults to Units & Topics, with Study Notes and Practice beside it. Numbered chapter cards expand to reveal topics. Learners can study, add, rename, or delete outline entries. A new topic can stand alone or link to a page of active subject material. Search, drag-and-drop, and Upload Files, Paste Text, and Import URL remain available.
- The topic reader shows the chapter title, selected topic, source filename and page, and Previous and Next Topic controls that span chapters and stop at the subject's boundaries. Chapter contents can collapse and stack above the reader at narrower widths. Focus mode hides the contents and tab headers and provides an exit control. My Notes supports explicit save and also saves drafts when leaving a topic or closing the app. The raw page reader is available from Study Notes and search results.
- SQLite schema 4 → 5 rebuilds the four outline tables in a transaction and copies chapter IDs, topic IDs, source spans, and existing notes. Chapters now belong to a subject and can exist without an imported material. Source spans continue to reference existing material pages. Material IDs, chunk IDs, sample registration, and learning history stay in their existing tables. Chapter counts include backfilled active outlines. AI settings and credentials remain in their existing separate stores.
- Study Notes shows active and removed materials. Remove from Subject keeps the stored copy and excludes the material from active study and AI retrieval. Delete Stored Copy clears the managed SQLite BLOB after confirmation. Original external files, learning history, and citation excerpts are preserved. Extracted text, historical excerpts, and backups may still exist.
- Try Sample uses the existing stable bundle registration to open the standard study workspace. The management sample keeps its two chapters and three topics. The recognized old PDF remains available from Study Notes and is excluded from the active management outline. Reopening the sample respects an earlier user removal. Practice and Practise link to the existing Saved Learning view, which can review saved sets offline. New offline practice generation and the AI composer changes are deferred.

**Design references reviewed.** `05 My Subjects.png`, `06 Financial Management.png`, and `07 Financial Management.png` informed cards, the subject outline, and the reader. `09 Flashcards.png` and `10 Fill in the Blanks.png` informed where later practice fits. All are under `docs/UI/SmartStudyReference/`. The ExamPilot Slate and Indigo theme, shell, and version `1.0.0` are preserved.

**R2 files.** `ExamPilotAI/Views/StudyView.xaml`, `StudyView.xaml.cs`, `StudyOutlineEntryWindow.xaml`, and `StudyOutlineEntryWindow.xaml.cs`; `ExamPilotAI/ViewModels/StudyViewModel.cs`, `StudyViewModel.Topic.cs`, and `MainViewModel.cs`; `ExamPilotAI/MainWindow.xaml.cs`; `ExamPilotAI/Models/StudyMaterial.cs` and `StructuredStudy.cs`; `ExamPilotAI/Data/StudyDatabase.cs`, `Migrations/AddSubjectChapters.cs`, `Repositories/StudyRepository.cs`, and `Repositories/StudyRepository.Structured.cs`; `tests/ExamPilotAI.Tests/StudyReaderTests.cs`, `StructuredStudyTests.cs`, `StudyDatabaseTests.cs`, and `ShellViewTests.cs`; this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build succeeded with 0 warnings and 0 errors. Reported build elapsed time was 6.69 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | Final run passed 42 tests, with 0 failed and 0 skipped. Reported test duration was 1 s. Covered v4 migration with preserved notes and IDs, outline edits, navigation and boundaries, notes after reopen, confirmed removal and historical citations, clean and legacy sample initialization, byte-identical export, and WPF paths through the reader, Notes, and offline Saved Learning using mocked provider responses. |
| `git diff --check` | Passed. Git reported line-ending normalization notices. |

The first build attempt was blocked by the .NET CLI telemetry lookup in the Windows registry. Setting `DOTNET_CLI_TELEMETRY_OPTOUT=1` and running with Windows SDK access allowed the build and full suite to pass. No paid or live provider calls were used. The working tree includes prior pending M4 and R1 changes. No commit or push was made.

**Manual verification checklist**

- At normal and narrow window widths, check subject card layout, chapter counts, the Add Subject button, tab labels, and scrolling.
- With AI disconnected, open a subject, expand a chapter, select a topic, check filename and page labels, move across chapters, verify disabled boundary buttons, and enter and exit focus mode. Use search and Study Notes to open the raw page reader.
- Create and rename a chapter and topic, link a source page, and cancel then confirm a deletion using disposable entries. Save a personal note, restart, and reopen the same topic.
- Import via the Add Material menu and drag-and-drop. Using a disposable external file, cancel and then confirm each removal action. Check that the original file and saved learning references remain available and that the removed material no longer appears in active search or AI retrieval.
- Run Try Sample on a fresh and a legacy library. Repeat it to check duplicates. Verify the management outline shows two chapters and three topics and that the retained old PDF is in Study Notes. Download the sample to a new path and open it separately. Check Practice and Practise link to saved content while disconnected.

Codex used PowerShell, Git, local reference image inspection, file editing, and .NET build and test tools. Exact session ID, start and end time, duration, model, reasoning effort, selection rationale, and token usage are Not available. Preserve the original interaction export for submission.

### M4-R2 Study Workspace Visual and Usability Audit

**Date** 2026-12-23 UTC. This was an audit and planning session. The requested `docs/UI/CurrentReview/` directory was absent in the checkout. Codex rendered six substitute snapshots from the existing R2 Windows build using a disposable library with the bundled management sample and two synthetic subjects. The renders were kept in the Codex visualization directory. The five files in `docs/UI/SmartStudyReference/` were inspected. The My Subjects, Financial Management workspace, and Financial Management reader references supplied the visual baseline. Flashcards and Fill in the Blanks were reviewed for deferred scope.

| Area | Observed issue and source | Recommended correction |
| --- | --- | --- |
| My Subjects | The two-column layout and bottom-right actions are in place. The first row starts immediately after the subtitle. Cards have shallow vertical spacing, and the outlined Open Subject button reads like a utility action. `SubjectList` has no persistent gap after the subtitle when the pending-import panel collapses. A wrapping remarks block in a `UniformGrid` can make all rows grow with one long entry. | Establish matching page gutters, a deliberate heading-to-grid gap, and consistent card padding and gutters. Make Open Subject the strongest action inside each card. Use a compact metadata row and a bounded remarks preview with the full text available in the workspace. |
| Subject header, chapters and topics | Edit and Delete occupy their own row above the tabs. Inside the expanded card, the source filename and four chapter actions push topics down. Each topic spends another line on three similar outlined controls. Inactive tabs look like bare labels. The view uses stacked `WrapPanel` action rows, thin dividers, and a separate row for Add Chapter. | Put subject maintenance in a keyboard-accessible secondary menu. Group tabs and the outline in a coherent surface. Give chapters and topics separate title and metadata lines with compact right-aligned Study actions. Move edit/delete to secondary menus, preserve confirmation, and place Add Chapter in the outline header or in the compact toolbar at narrow widths. |
| Search | The blank full-width field and separate button look disconnected. The field has an automation name but no visible description of what it searches. Its generic `StudyField` uses the page background and a square border. The binding searches subject material passages and opens results in the raw reader. | Use one rounded search group with a visible “Search study materials” label or cue, a search icon, and an aligned action. Keep the Enter binding and screen-reader name. Present results and empty feedback with the search group. Preserve passage-search behavior. |
| Reader typography and text flow | The captured sample body is bold and has abrupt short lines even in the wide card. WPF reported 16-DIP `SemiBold [Inherited]` on the body at all four reader sizes. The selected-tab template sets weight at `TabItem` level, and the body `TextBlock` has no explicit weight. It renders each source span as one string with 25-DIP line height. Forced PDF line breaks survive wider layouts and line height alone gives every line the same rhythm. | Apply selected weight to the header presenter, and set reader prose explicitly to regular. Give chapter, topic, source metadata and prose distinct tones and weights. Lay out paragraphs with deliberate gaps. Reflow extraction wraps only where there is enough evidence to preserve lists, headings, and intentional line breaks. Keep extracted text and source offsets intact. |
| Reader proportions, navigation and whitespace | At default size the 204-DIP contents card wraps the two sample titles and ends well above the reading card. At wide size the centered `MaxWidth=1200` grid shifts off the chapter title's left edge, and the fixed contents width leaves an oversized right card. Back, Hide Contents and Focus sit before the title as equally styled buttons. Previous and Next have different natural widths and sit at opposite ends of a growing footer. | Put the title and back link on the same alignment as the reader frame. Use a bounded proportional contents column with a consistent gutter and aligned panel tops, and cap the prose measure independently of the viewport. Give Contents and Focus a quiet control group. Use a consistent footer and matched navigation targets with clear enabled, disabled and focus states. Keep the existing selected topic highlight. |
| Resize and scrolling | The 924 × 701 client render stacks contents above the reader. At the 644 × 381 minimum the toolbar wraps, the chapter title uses two lines, and the article sits below the first viewport. The 570/665-DIP conditions switch layout abruptly. The shell has 32-DIP side gutters, a 228-DIP expanded sidebar and page scrolling, while chapter contents can add a second scroll region up to 320 DIPs high. | Base the switch on the minimum usable article and contents widths. At narrow widths offer a compact, accessible collapsed-contents control and tighten gutters. Keep reading, topic selection and navigation reachable by keyboard. Review outer and inner scrolling with a long chapter before changing the shell. |

**Proposed files.** `ExamPilotAI/Views/StudyView.xaml` for cards, tabs, actions, search and reader layouts. `ExamPilotAI/Themes/SlateIndigo.xaml` for reusable study-specific typography, input and button styles that preserve existing palette and Inter fallback. `ExamPilotAI/Views/StudyView.xaml.cs` for width and scroll behavior, and `ExamPilotAI/MainWindow.xaml` only if the study view needs a shell gutter or scroll-host adjustment. `tests/ExamPilotAI.Tests/ShellViewTests.cs` for verification of focus, navigation and binding changes.

**Implementation sequence after approval.** First fix effective typography and establish consistent gutters, tabs and action hierarchy. Then redesign the outline rows and search. Next align the reader and adjust the contents panel, article measure and narrow layout. Build and run targeted WPF regressions, then compare fresh screenshots at minimum, near both breakpoints, default and wide sizes with the sidebar expanded and collapsed. Include keyboard focus order, long labels, PDF versus pasted text, and navigation at the first and last topic.

**Scope and verification.** Practice and Practise currently route to Saved Learning. Offline generation of flashcards, fill-in-the-blanks and Q&A is deferred to M4-R3. The reference's broader navigation does not define changes to the ExamPilot shell. The visual session did not verify manual sample download, disconnected-AI workflows, or R2 approval. No application code, tests, or supplied references were changed. No solution build, regression run, commit, push, M4-R3, or M5 work was performed.

**Available metrics.** Six captures inspected. Client render sizes were 1124 × 701 for subjects, outline, and the default reader, then 924 × 701, 644 × 381, and 1534 × 861 for the reader. The temporary capture harness required dispatcher synchronization and emitted assembly-reference warnings during compilation. The final render run succeeded. Codex used PowerShell, Git, source and local image inspection, a temporary WPF rendering harness, and Markdown editing. Exact session ID, start and end time, session duration, model, reasoning effort, rationale, and token usage are Not available.

### M4-R2 Study Workspace Visual Refinements

**Date** 2026-12-23 UTC. The developer approved the preceding visual refinement plan. The existing ExamPilot shell, Slate and Indigo palette, and version `1.0.0` were used.

- My Subjects has consistent card gutters and padding, a bounded remarks preview, and primary Open Subject buttons. The subject outline uses compact chapter and topic rows with right-aligned Study actions. Secondary subject, chapter, and topic menus keep existing editing and confirmation flows. Search has a labeled, rounded group, a visible focus outline, in-place empty results, and the existing Enter binding and passage results.
- The reader uses explicit regular-weight 17-DIP prose, 27-DIP line spacing, separate paragraph gaps, and muted source labels. A display-only formatter groups blank-line-delimited paragraphs and joins likely PDF extraction wraps when a sufficiently long line continues in lowercase. Lists, indentation, marked headings, and ambiguous breaks are treated conservatively. Pasted text retains its authored single line breaks. The formatter never updates the source record, the SQLite data, or citation offsets. Some PDF line breaks remain visible where their intent cannot be determined.
- The contents column scales between 224 and 288 DIPs in wide layouts. The chapter title, contents card, reader, tabs, and equal-width navigation buttons share the same layout. The prose measure is capped at 660 DIPs. Narrow layouts tuck contents behind a compact control with its full accessible name. At the minimum height, the first lines of the article appear onscreen and the remainder scrolls. Focus mode hides the chapter contents and tabs and exposes Exit Focus Mode.

**Visual comparison.** The final Windows build was rendered with a disposable SQLite library and the bundled sample. Nine captures are in the local Codex visualization folder `M4-R2-refined`. Subjects, outline, normal reader, and focus mode use 1124 × 701 client pixels. Narrow closed and open contents use 924 × 701. Minimum captures with expanded and collapsed sidebars use 644 × 381. The wide reader uses 1534 × 861. The cards now follow the reference action hierarchy, the outline matches the reference's compact rows and right-side actions, and the reader matches the reference's paired panes and article-aligned navigation. Short sample content leaves open space below the reader. The minimum-size expanded sidebar leaves less text per line, and on-demand contents preserves space for reading.

**Files edited.** `ExamPilotAI/Views/StudyView.xaml`, `StudyView.xaml.cs`, and `StudyParagraphsConverter.cs`; `ExamPilotAI/Themes/SlateIndigo.xaml`; `ExamPilotAI/ViewModels/StudyViewModel.cs`; `tests/ExamPilotAI.Tests/ShellViewTests.cs` and `StudyReaderTests.cs`; this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build passed with 0 warnings and 0 errors. Reported elapsed time was 6.69 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 43 passed, 0 failed, 0 skipped. Reported duration was 2 s. Coverage included keyboard traversal from search input to action, opening a chapter menu through its WPF automation peer, regular reading weight and PDF reflow, focus mode entry and exit, width changes, sidebar expansion and collapse, and existing study, persistence and mocked AI paths. |
| `git diff --check` | Passed with existing line-ending normalization notices. |

The first integration run passed 43 tests and emitted one xUnit analyzer warning. The assertion was corrected. The temporary capture harness emitted assembly-reference warnings and completed all nine renders. No live AI requests or paid API calls were made. Manual visual approval remains pending, including physical keyboard review on the user's display. The prior manual sample-download and disconnected-AI checks remain pending. No commit, push, M4-R3 or M5 work was performed.

Codex used PowerShell, Git, WPF source and screenshot inspection, file editing, a temporary WPF rendering harness, and .NET build and test tools. Exact session ID, start and end time, session duration, model, reasoning effort, rationale, and token usage are Not available.

### M4-R2 Reading Workspace Width Follow-up

**Date** 2026-12-23 UTC. The reader now shares the Subject Workspace's shell margins and uses the available width. WPF star columns allocate one quarter to Chapter Contents and three quarters to the article on wide windows. The reading tabs, card, and navigation use the same column placement and expand across both columns when contents are hidden, including in focus mode. Narrow windows retain the stacked, on-demand contents layout, and prose stays capped at 660 DIPs.

Paragraph spacing increased to 16 DIPs. The display formatter also separates likely sentences at existing hard breaks in PDF prose when the following line starts with a capital. Authored text breaks, list formatting, source text, and citation offsets are preserved. Ambiguous PDF breaks retain their original line layout.

**Verification.** The final build with `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` passed with 0 warnings and 0 errors in 7.34 s. The full suite with `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` passed 43 tests, with 0 failed and 0 skipped, in a reported 2 s. The WPF regression checks the reader fills its viewport, the article receives approximately 75% of the width, prose stays within its measure, and the width expands with contents hidden or focus enabled. The formatter regression covers PDF paragraph separation and preservation of pasted text breaks.

Four captures at 1920 × 1009 were generated from the maximized build using a disposable study library. The Subject Workspace and Reading Workspace use matching outer margins. The reader takes the full available space with contents hidden, and focus mode preserves that width. The captures are in the local Codex visualization folder `M4-R2-wide-reader`. The temporary renderer emitted assembly-reference warnings and completed all captures.

**Files edited.** `ExamPilotAI/Views/StudyView.xaml`, `StudyView.xaml.cs`, and `StudyParagraphsConverter.cs`; `tests/ExamPilotAI.Tests/ShellViewTests.cs` and `StudyReaderTests.cs`; this Evidence Pack. No schema, theme, or provider changes were needed. No commit or push was made. Manual review remains pending.

Codex used PowerShell, Git, WPF source and screenshot inspection, file editing, the temporary WPF capture harness, and .NET validation tools. Exact session ID, start and end time, session duration, model, reasoning effort, rationale, and token usage are Not available.

### M4-R2 Manual Visual Approval

**Date** 2026-12-23 UTC. The project owner reported completing the manual visual check and approved the M4-R2 refinement. This approval does not separately report results for the earlier manual sample-download or disconnected-AI checklist items.

### M4-R3 Offline Practice Engine and AI Composer

**Date** 2026-12-23 UTC. The project owner authorized offline practice and the composer privacy changes. M5 remains deferred.

- Subject Workspace → Practice selects a chapter and optional topic, with an all-saved-items option. Reading Workspace → Practise uses the selected topic. Flashcards reveal definitions, fill-in-the-blanks checks the missing term with case-insensitive whitespace normalization, and Question & Answer reveals a source answer for learner self-check. Previous and Next navigate saved items, and Saved Learning still opens the existing AI-generated content. Practice generation and review use local code and SQLite without an AI connection or network.
- The deterministic generator uses explicit definitions, supported subject–verb facts, and labeled Q&A pairs. Cloze generation replaces only the definition term. It rejects unclear terms and conflicting candidates, suppresses duplicates, and skips passages outside its supported patterns. Each item retains the source filename, available page, and an exact excerpt. Generated items are drafts. Learners can reveal and mark them reviewed, edit and save them as reviewed, add items backed by an excerpt selected from the study text, and delete saved items after confirmation.
- The additive SQLite schema 5 → 6 migration creates `offline_practice_items` and scope, prompt, and original-generation indexes. It links subject, chapter, topic, and source material and preserves the source snapshot. Keeping the original generation key prevents repeat generation from replacing an edited question. Removing a source material hides associated items from active practice while retaining their records. The migration does not rebuild existing tables and leaves AI-generated questions, notes, conversations, and separate AI settings and credentials in place.
- The composer now shows “AI can make mistakes. Verify important information.” AI Connection explains what is sent, including the distinction between the diagnostic prompt and learning requests. First use of OpenAI, Gemini, custom endpoints, and non-loopback Ollama requires explicit acknowledgment before sending study data. The normalized provider destination is remembered for the app session and acknowledgment resets when the provider or endpoint changes. Declining leaves the composer and history intact. Hosted requests and corrective retries use the same approved connection. Local loopback Ollama continues through the existing streaming and cancellation paths.

**Design and sample.** Reviewed `09 Flashcards.png` and `10 Fill in the Blanks.png` in `docs/UI/SmartStudyReference/` for the mode selector, practice card, answer controls, and navigation. Five captures from the Windows build are in the local Codex visualization folder `M4-R3-offline-practice`, including the subject entry, flashcard, cloze, topic entry, and revealed Q&A. The client sizes were 1124 × 701 and 924 × 701. The existing management sample went through bundled PDF extraction, structured outline processing, and the same practice generator used for any import. The sample test verified two chapters, three topics, and source-backed drafts in all three modes without a provider.

**Files edited.** `ExamPilotAI/Data/StudyDatabase.cs`, `Data/Migrations/AddOfflinePractice.cs`, `Data/Repositories/OfflinePracticeRepository.cs`, `Data/Repositories/StudyRepository.Structured.cs`, `Models/OfflinePractice.cs`, `Services/Settings/StudyStorage.cs`, `Services/Study/OfflinePracticeGenerator.cs`, `ViewModels/OfflinePracticeViewModel.cs`, `ViewModels/StudyViewModel.cs`, `Views/OfflinePracticeView.xaml` and its code-behind, `Views/StudyView.xaml` and its code-behind, `Services/AI/AiConnection.cs`, `Services/AI/HostedStudyConsent.cs`, `ViewModels/AiConnectionViewModel.cs`, `ViewModels/LearningViewModel.cs`, `Views/AiConnectionView.xaml`, `Views/LearningView.xaml` and its code-behind; `tests/ExamPilotAI.Tests/OfflinePracticeTests.cs`, `HostedStudyConsentTests.cs`, `StudyDatabaseTests.cs`, and `ShellViewTests.cs`; this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build passed with 0 warnings and 0 errors. Reported elapsed time was 7.99 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 47 passed, 0 failed, 0 skipped. Reported duration was 2 s. Covered generation, ambiguity rejection, cloze checking and Q&A self-check, duplicate handling, editing, persistence and restart, scope, sample generation, inactive sources, migration, both WPF practice entry points, and mocked hosted request acceptance, cancellation and endpoint renewal. |
| `git diff --check` | Passed with Git line-ending normalization notices. |

The first regression run exposed cloze drafts for terms with conflicting definitions. The generator now excludes these candidates. A subsequent WPF fixture selected a topic without supported flashcard prompts and waited for a reveal control. The fixture now uses the sample's definition topic. The separate screenshot harness emitted assembly-reference warnings and completed all five captures. No live or paid provider requests were used.

**Limitations and manual verification.** Generation is intentionally conservative and may produce no items for a selected passage. Cloze checks exact wording after case and whitespace normalization. Q&A review is a learner self-check for the current visit. Authored answers must occur in the chosen source excerpt. Scored attempt history, bookmarks, weakness tracking, and performance analytics remain M5 work.

- With AI disconnected, open Practice from a subject and Practise from a topic. Generate the three modes on the management sample, compare revealed answers with their excerpts, and exercise Previous and Next at their boundaries.
- Add a source-backed item, edit and review a draft, restart, and verify the saved wording and review state. Repeat generation and check for duplicates. Confirm deletion on a disposable item.
- With an authorized hosted provider, confirm the first learning request shows the destination and disclosure. Decline and check that the input and history are retained. Accept on retry, then change the endpoint and verify acknowledgment is requested again. Check that loopback Ollama still streams and cancels normally.

Codex used PowerShell, Git, local reference and WPF capture inspection, file editing, and .NET verification tools. Exact session ID, start/end times, session duration, model, reasoning effort, selection rationale, and token usage are Not available. No commit or push was made. M4-R3 manual approval is pending.

### M4-R3 Practice Schema Repair

**Date** 2026-12-23 UTC. The project owner reported SQLite Error 1, `no such column: i.source_material_id`, from `OfflinePracticeRepository.List` during Home → Try Sample. A read-only check of the configured library confirmed `user_version=6` and no `source_material_id` column in `offline_practice_items`. The inspection read only schema metadata and found no nonempty WAL. The developer's library was left untouched.

**Root cause.** The early M4-R3 migration created the practice table without the material link. A later revision added that column to the schema-6 creation SQL while retaining version 6. Libraries initialized by the early version therefore skipped the revised creation SQL. The repository's list and insert statements both reference the missing column. The edit, review, and delete statements use columns present in both schema variants.

**Correction.** A transactional schema 6 → 7 migration checks the actual table and adds the nullable foreign key only where missing. It links legacy practice rows when their subject, topic, filename, page, and excerpt identify one material. Unresolved rows retain their original snapshot and remain unlinked. Fresh libraries and libraries with the column already present advance normally. The repair runs through `StudyStorage.Open` on launch and retains practice IDs, edits, review status, generation keys, and learning history. Separate AI settings and protected credentials are untouched. No reset or manual database deletion is required.

**Files edited.** `ExamPilotAI/Data/StudyDatabase.cs`, `Data/Migrations/AddPracticeSourceMaterial.cs`, `tests/ExamPilotAI.Tests/PracticeMigrationFixture.cs`, `StudyDatabaseTests.cs`, `ShellViewTests.cs`, `OfflinePracticeTests.cs`, and this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build passed with 0 warnings and 0 errors. Reported elapsed time was 2.29 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | Final full run passed 48 tests, with 0 failed and 0 skipped. Reported duration was 3 s. |
| Migration regression | Built a version-5 library, applied the early version-6 schema, and asserted the exact reported repository exception before repair. Startup reopened that fixture successfully, preserving edited and unlinked practice rows, notes, conversations, a saved summary, and synthetic DPAPI-protected AI settings. Fresh initialization and direct version-5 upgrades were also verified. |
| WPF and sample regression | The shell opened the repaired version-6 fixture through normal startup, clicked Home → Try Sample, entered Subject Workspace → Practice and Reading Workspace → Practise, and generated and revealed answers in all three modes while disconnected. |
| `git diff --check` | Passed with Git line-ending normalization notices. |

The first full run passed the migration regressions but hit a Windows file lock during disposal of a separate practice test fixture. The test now initializes each mode before opening its scope, avoiding redundant background reads during fixture cleanup. The final full suite passed. Manual approval remains pending.

Codex used PowerShell, Git, read-only SQLite schema inspection, file editing, and .NET build and test tools. Exact session ID, start/end times, session duration, model, reasoning effort, selection rationale, and token usage are Not available. No commit, push, or M5 work was performed.

### M4-R3 Offline Practice Usability Refinement

**Date** 2026-12-23 UTC. The project owner requested automatic question loading and a simpler practice interface. Manual approval is pending.

- Flashcards, Fill in the Blanks, and Question & Answer now open saved questions automatically. When an active chapter or topic has no items in the selected mode, practice uses the existing deterministic offline generator. The repository rechecks the selection under a write transaction before inserting drafts, so concurrent openings reuse saved rows. The all-saved-items view browses the library without generating across the subject. Selections without suitable questions show a prompt to try another mode or topic.
- Offline Practice now sits inside a Slate and Indigo card with distinct mode tabs, one question at a time, a question counter, and consistent Previous and Next Question controls. Add, Edit, Delete, and Mark Reviewed are available through a keyboard-accessible Manage menu. The answer and source excerpt appear only after Reveal Answer. Changing the question, mode, or topic clears the input, feedback, and reveal state. Saved AI Learning remains a separate route. The existing 25:75 reading layout is preserved.
- The additive schema 7 → 8 migration creates `offline_practice_dismissals`. Deleting a generated question saves its original generation key and removes the question in one transaction. Automatic generation will not restore that deleted draft, including after restart. Existing practice rows, review states, source references, study history, and AI settings keep their existing storage.

**Files edited.** `ExamPilotAI/Data/StudyDatabase.cs`, `Data/Migrations/AddPracticeDismissals.cs`, `Data/Repositories/OfflinePracticeRepository.cs`, `ViewModels/OfflinePracticeViewModel.cs`, `ViewModels/StudyViewModel.cs`, `Views/OfflinePracticeView.xaml` and its code-behind, `tests/ExamPilotAI.Tests/OfflinePracticeTests.cs`, `ShellViewTests.cs`, `StudyDatabaseTests.cs`, and this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build passed with 0 warnings and 0 errors. Reported elapsed time was 7.18 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 49 passed, 0 failed, 0 skipped. Reported duration was 3 s. Covered fresh and migrated libraries, automatic loading and generation in all three modes, concurrent duplicate prevention, retained edits, topic switching, feedback and reveal resets, keyboard menu invocation, and deleted drafts remaining absent after restart. |
| `git diff --check` | Passed. |

Four screenshots were captured from the final Windows build with a disposable offline library. The subject-level Flashcards and cloze feedback captures use a 1124 × 701 client area. The topic-level Q&A captures before and after reveal use 924 × 701. They are in the local Codex visualization folder `M4-R3-practice-usability`. The capture harness initially used the old visual root and was corrected. It emitted separate assembly-reference warnings and completed all four final captures.

Codex used PowerShell, Git, WPF screenshot inspection, file editing, and .NET verification tools. Exact session ID, start and end times, session duration, model, reasoning effort, rationale, and token usage are Not available. No live AI calls, commit, push, or M5 work were performed.

### M4 Manual Approval and Finalization

**Date** 2026-12-23 UTC. The project owner stated that the M4-R3 offline practice refinements were manually checked and approved, and authorized finalizing and publishing M4, including M4-R1, M4-R2, and M4-R3. Earlier R1 manual results and the explicit R2 visual approval are recorded above. This approval did not supply separate results for the sample download, a disconnected-AI checklist run, or a live hosted-provider test.

The finalization review covered the pending implementation, test fixtures, the five supplied UI references, and the bundled management PDF. The migration chain was reviewed through schema 8. It covers local AI learning history, structured study and notes, the offline practice tables, repair of the missing material link in early schema-6 libraries, and suppression of deliberately deleted drafts. The migration review and earlier regressions cover preserving existing records, including practice edits and learning history. The preceding clean build and 49-test full-suite run were used as implementation evidence. This finalization updates documentation only and did not repeat the build or tests. The README now describes the implemented workflows, Windows run commands, storage, and privacy.

Codex used PowerShell, Git, repository and staged content inspection, asset metadata review, and Markdown editing. Exact session ID, start and end times, duration, model, reasoning effort, selection rationale, and token usage are Not available. M5 was not started.

**Publication record.** The implementation was committed as `d2556cf46441979f01ee6b1b5b281c4064493449` with the approved message `feat: complete AI learning and offline study engines`. The 70 staged files included six approved binary assets. The staged review found no credential patterns, personal filesystem paths, databases, temporary files, or build outputs. Both the working-tree and staged whitespace checks passed. The push to `origin main` succeeded, and a direct GitHub branch lookup matched the implementation commit. This record is stored in a separate documentation commit so the implementation hash can be cited.

## M5 Practice and Performance — Proposed Implementation Plan

**Date** 2026-12-23 UTC. The project owner requested planning only after accepting and publishing M4. The checkout was clean at `b7106f8` before the planning edit. Approval is pending for the design and proposed scoring and recommendation rules below.

### Starting point and workflow

- Schema 8 already persists validated AI MCQs in `question_sets` and `questions`. Each question has a stable ID, options, answer key, explanation, difficulty, AI topic label, flag, and a source key scoped to its generation. `generation_sources` provides subject/material or independent-document linkage, filename, page and, where stored, an excerpt. Saved Learning displays questions and supports flagging. The current Performance Report navigation shows a placeholder. The application has no scored attempt store, bookmarks, or performance aggregation.
- Reuse the existing MCQ generation settings, source attachment workflow, validation, streaming, provider selection, and hosted consent. Keep the existing 5/10/20/30 counts and difficulty choices. Offer **Practise Set** and **Question Bank** from Saved Learning. Give Subject Workspace → Practice and Reading Workspace → Practise a compact **Saved MCQs** entry scoped to the current subject or resolvable topic. Opening these routes only reads local data. MCQ generation stays an explicit action in AI Learning. The M4-R3 Flashcards, Fill in the Blanks, and Q&A continue to load or generate locally as they do today. Their self-checks and cloze feedback stay outside scored MCQ reports.
- The question bank reads the existing question rows and sets without cloning or regenerating them. Offer search and filters for subject, topic, set, difficulty, and bookmarked questions. Use the question ID for bookmarks and keep the current questionable-item flag separate. Hide flagged questions and questions with confirmed removed sources from new scored selections by default. Preserve access to their saved content and completed results. Show an explicit unassigned source or unmapped topic where reliable categorization is missing.
- Open practice with one question and four keyboard-accessible radio options. Provide Previous, Next, a wrapping question navigator, Clear Answer, a bookmark toggle, and Finish Practice. Use textual and visual answered/current/bookmarked states. Hide the correct answer, explanation, and answer-revealing excerpt until results. Confirm finish with the unanswered count. Open the saved result with correct, incorrect, and unanswered counts, per-question review, explanations, available source citations, and a Performance Report link. Retaking creates a new attempt.

### Persistence, scoring, and reporting

| Proposed additive schema 8 → 9 | Purpose |
| --- | --- |
| `practice_sessions` | Store a durable attempt identity, UTC start/finish timestamps, status and elapsed milliseconds. An interrupted draft can resume. Completed attempts are immutable, and a retry of the same finish operation returns the saved result. |
| `practice_answers` | One ordered row per presented question, including unanswered rows. Store the nullable selection, original question reference, and immutable snapshots of prompt, options in presented order, answer key, explanation, provenance and report labels. Keep snapshots if original references disappear. Use a unique attempt/position and attempt/question key so a question appears once per attempt. |
| `bookmarks` | Store at most one bookmark per question ID with its UTC timestamp. Toggle it independently of answering and scoring. |
| Durable report scope keys and indexes | Resolve subject per question through its saved citation. Map a topic only when the cited material and available page or excerpt evidence identify one outline topic consistent with the saved topic label. Keep unmapped cases explicit. Historical scope keys and labels must survive renames and deletions and must never attach to a reused row ID. Index attempt date/status, report scope, and question lookups. |

Create the attempt and ordered snapshots in a transaction. Persist answer and elapsed checkpoints for drafts. Finish in a transaction guarded by the attempt state, with scoring derived from that attempt's snapshotted answer key. Leave the completed attempt readable if material, topic, subject, or chat history is later removed. Run schema changes with the existing foreign-key and WAL startup conventions. Existing MCQs are immediately reusable through the bank. No retrospective attempts or scores are created, and the migration leaves earlier migrations, study data, and separate AI settings and credentials intact.

**Proposed scoring and timing.** Score is correct ÷ presented, with unanswered questions earning zero points and no negative marking. Accuracy is correct ÷ answered and shows “No answers yet” when the denominator is zero. Aggregate raw counts before rounding. Measure elapsed time with a monotonic clock while the practice view is active. Checkpoint on navigation away, minimize, and ordinary close, and resume without adding downtime. Show elapsed time in results and history. There is no countdown in practice. Keep elapsed totals at session level to avoid attributing an entire mixed-subject session to each topic.

**Proposed reports and recommendations.** Show completed attempts, answered/correct/incorrect/unanswered counts, accuracy, bookmarks, elapsed time and chronological trends. Offer subject and topic filters and per-question review with source links where available. Count mixed sets per answer for subject and topic metrics. For the initial “Topics to revisit” and “Strong topics” rules, require at least five distinct answered, unflagged questions across at least two completed attempts in a reliably mapped topic. Use the latest answered result per question for classification so repeated attempts on one question cannot dominate. Propose below 60% as “Revisit” and at least 80% as “Strong”, showing the denominator and “More practice needed” when evidence is thin. Keep these thresholds provisional until approval. Recommend reviewing the source topic, opening matching offline practice, retrying saved or bookmarked MCQs, or gathering more evidence. SQL aggregation and deterministic C# rules produce all scores, reports, and guidance without AI calls.

### Design, components, and delivery sequence

The eight references inspected under `docs/UI/` include `05 — Reading Workspace.png`, `07 — AI Learning.png`, `08 — MCQ Generation Settings.png`, `09 — MCQ Practice.png`, `10 — Practice Results.png`, `11 — Performance Report.png`, and the SmartStudyReference Flashcards and Fill in the Blanks screens. Use the practice reference's single question card and compact navigator, the results reference's summary and review sections, and the report reference's totals, topic progress, revisit list and history. Keep the approved sidebar, Slate and Indigo styling, reading proportions, data-driven labels, and narrow-window scroll and keyboard behavior. Use WPF progress bars and an accessible trend list before considering a new chart dependency.

1. Add a migration in `Data/Migrations/`, wire it through `Data/StudyDatabase.cs`, and extend `Services/Settings/StudyStorage.cs` to expose the same library to practice. Add practice and report models, a `QuestionBankRepository` over existing questions and sources, a transactional `PracticeRepository`, and local scoring, duration, scope resolution, and recommendation services.
2. Add question bank, MCQ practice, results and performance view models and WPF views. Wire navigation through `MainViewModel.cs` and `MainWindow.xaml`. Add scoped entry actions to `LearningView.xaml`, `LearningViewModel.cs` and the existing study/practice views. Keep the current composer and offline practice flows accessible. Reuse `Themes/SlateIndigo.xaml` styles.
3. Add query, scoring and persistence regressions, then run the full Windows build and suite and review the screens against the supplied references. Question authoring/import, AI-generated feedback and other separately gated features need their own approval.

### Proposed verification

- Verify fresh and schema-8 upgrades, reopens, and rollback on migration failure. Confirm prior questions, flags, source snapshots, offline practice items, notes, chats, summaries and protected AI settings are preserved. Test bookmark toggles and filter combinations across restart.
- Verify one answer per question, changes and clears, invalid indices, all blank and mixed results, accuracy denominators, bookmark independence, idempotent finish, retakes, resume, and immutable historical results after source removal. Use an injected clock to test hidden/minimized time, UTC clock changes, and restart.
- Verify weighted accuracy, mixed-subject grouping, unresolved and deleted-source attribution, chronological ordering, sparse or flagged evidence, threshold boundaries, repeat-question handling, and deterministic recommendations. Confirm routine practice and reporting make no provider calls.
- Manually exercise Saved Learning → Practise Set, both study entry points, keyboard selection and jump navigation, finish/cancel, bookmark restart, results and history, and narrow/wide layouts with AI disconnected. Keep the existing mocked generation, consent, and offline-practice regressions.

**Session evidence.** Codex inspected Git status, local C#/XAML and migrations, eight supplied UI images, and the M4 evidence, and edited this Evidence Pack. No application code, migration, build, tests, provider calls, commit, or push was performed. Session ID, exact start and end times, duration, model, reasoning effort, selection rationale, and token usage are Not available.

### M5 Practice and Performance Implementation

**Date** 2026-12-23 UTC. The project owner approved the M5 plan above. Implementation and automated verification are complete. Manual verification and approval remain pending.

- The local Question Bank reads the existing validated MCQs and offers search, subject/topic/set/difficulty filters, and persistent bookmarks. Saved Learning can open or practise a set, and both existing study practice entry points can open scoped saved MCQs. Flagged questions and unavailable sources stay out of new scored selections. The existing AI generation, consent, and offline Flashcards, Fill in the Blanks, and Q&A flows were preserved.
- The practice view provides four single-choice answers, answer clearing, previous/next and numbered navigation, bookmarking, and finish confirmation with an unanswered count. A draft can be resumed offline. Retakes start a new attempt. Correct answers, explanations, and source excerpts appear in the completed results and can be reviewed from history. Available linked topics open in the existing reader.
- The additive SQLite schema 8 → 9 migration adds `practice_sessions`, `practice_answers`, `bookmarks`, and durable `practice_scopes`. The attempt stores ordered question and provenance snapshots. SQLite guards and repository state checks prevent completed attempts from being overwritten. Repeating Finish returns the existing result. The migration preserves existing learning records and AI settings. A deliberate schema collision in a disposable version-8 fixture verified transaction rollback.
- Scoring and reporting use C# and SQLite. The completed score counts correct answers out of presented questions, while accuracy counts correct answers out of answered questions. A monotonic clock checkpoints at answer changes, periodically, and when leaving or deactivating the practice view. Elapsed time appears only in results and history. Subject totals and topic breakdowns use question-level attribution. The report excludes flagged questions from topic classification and requires five distinct answered questions across two completed attempts. It uses each question's latest answered result for the 60% and 80% thresholds and shows “More practice needed” for sparse evidence. Recommendations can open matching offline practice or saved MCQs.

**Design and known limits.** The new views follow the approved MCQ settings, practice, results, and performance references and use the existing Slate and Indigo resources. Four captures at 1124 × 701 show the bank, MCQ practice, results, and report. They were rendered with synthetic attempts in a disposable library and are in the local Codex visualization folder `M5-practice-performance`. A screenshot check exposed a workspace visibility binding on the wrong data context. The binding was corrected and the shell regression now checks that the practice overlay is hidden at startup. The capture harness emitted assembly-reference warnings separately from the application build and completed all four final captures. Legacy questions without a reliable outline match remain unmapped, and mixed-subject elapsed time is reported per attempt. Bank practice starts with at most 30 matching questions.

**Files.** The change adds `AddScoredPractice.cs`, `PracticeRepository.cs`, `QuestionBankRepository.cs`, `ScoredPractice.cs`, `PracticeClock.cs`, `PracticeReport.cs`, `PracticeCenterViewModel.cs`, `PracticeCenterView.xaml` and its code-behind, and `ScoredPracticeTests.cs`. It updates the database and storage wiring, shell and study navigation, Saved Learning and offline practice links, `StudyDatabaseTests.cs`, `ShellViewTests.cs`, and this Evidence Pack.

| Verification | Actual result |
| --- | --- |
| `dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers` | Final build passed with 0 warnings and 0 errors. Reported elapsed time was 8.21 s. |
| `dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers` | 53 passed, 0 failed, 0 skipped. Reported duration was 3 s. Covered schema upgrades and rollback, offline bank and bookmark persistence, answer changes and clearing, unanswered and blank attempts, idempotent finish, retakes, immutable snapshots after subject removal, elapsed timing, sparse and repeated evidence, flagged questions, and the WPF Saved Learning → Practice → Results → Report route while disconnected. Existing study and mocked AI regressions also passed. |
| `git diff --check` | Passed. |

**Manual verification checklist.** On a library with saved MCQs, disconnect AI and open Practice from Saved Learning and both study entry points. Check filtering, keyboard answer selection, bookmark persistence, finishing with unanswered questions, answer review, and a retake that leaves the first result intact. Minimize and resume or reopen a draft and check that elapsed time excludes downtime. Compare early and established topic reports, and check the layout with the sidebar expanded and collapsed.

Codex used PowerShell, Git, file editing, WPF source and screenshot inspection, a temporary rendering harness, and the .NET build and test tools. Exact session ID, start and end times, duration, model, reasoning effort, rationale, and token usage are Not available. No live provider calls, commit, push, or M6 work was performed.

### M5 Resumption and Regression Verification

2026-12-24 UTC. The owner reported a usage-limit interruption after 16 minutes and 4 seconds in the previous session. The working tree retained the implementation and previous verification record. Review found the approved M5 functionality in place with manual review outstanding. Only this Evidence Pack was edited during resumption.

PowerShell and Git inspection confirmed the existing pending files. The solution build with dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers succeeded with 0 warnings and 0 errors in 3.87 s. The full run with dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 53 tests, 0 failed and 0 skipped in 4 s. Version 8 to 9 preservation and rollback fixtures passed. The disconnected WPF regression exercised Saved Learning, practice, results and the report. Git diff --check passed with line-ending notices.

Manual verification remains pending for the checklist above. No live provider calls, commit, push or M6 work occurred. Current session ID, exact duration, model, effort and token metrics are Not available.

### M5 shared Slate and Indigo refinement

Owner requested readable dropdowns, action text and control states across the light application theme. Updated Themes/SlateIndigo.xaml, AI Connection, Offline Practice, Practice Center, Study, Learning and About XAML and ShellViewTests. Shared rounded #DCE3F5 selectors include editable input, chevrons and popup rows. Secondary actions use #344579, primary buttons retain white captions, and focus, hover, press and disabled states have separate cues.

PowerShell, Git, XAML editing, Python sRGB calculations and .NET verification. Registry access blocked initial CLI startup and the sandbox canceled compilation. With telemetry disabled and build execution approved, the first regression run passed 52/53. A hidden ComboBox editor broke the raw reader test's single TextBox assumption. Scoped it to visible fields and checked the installed model template, background and popup opening.

dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers succeeded in 3.18 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 53/53 in 4 s, zero skipped. Fourteen palette text/background pairs ranged from 4.83 to 9.24 to one. Rendered state review and manual approval pending. Session ID, duration, model, effort and token metrics: Not available. No commit or push.

### M5 — Independent AI Learning requests

Owner requested stateless academic questions with local history and explicit selected-response context. LearningEngine now retrieves against the current prompt alone. LearningPrompt omits the conversation field for all providers. Explain Further passes the selected answer explicitly. Updated AI Connection and Learning confirmation disclosures. Streaming, cancellation and endpoint consent remain in place.

PowerShell, Git, Python editing and .NET verification. LearningEngineTests captured a second mocked request, checked exclusion of the previous prompt, reply and history field and confirmed four messages persisted locally. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers succeeded in 7.98 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 54/54 in 4 s with zero skipped. Live provider and manual approval pending. Session ID, duration, model, effort and tokens: Not available. No commit or push.

### M5 AI Learning refinement proposal — approval pending

Owner requested optional real web search, simpler references, streaming Markdown and independent questions. Inspection found LearningView binds Body as plain text, Copy uses Body, LearningEngine.Display adds the fallback banner, LearningPrompt carries request and sourceData, and CanGenerate requires AI. PublicUrlImporter already checks network destinations.

1. Place Web Search beside Attach File, off on startup/new chat. Separate cancellable search and results from AI connectivity. Preview an editable current-question query before sending. OFF makes zero research calls. Never append documents, history or credentials to queries. Disclose search operator and upstream exposure even with local AI. Keep endpoint consent. Restrict initial scope to questions.
2. Recommend configurable SearXNG JSON for broad search (requires a working instance, public JSON often disabled). MediaWiki search offers keyless encyclopedia-only coverage. Avoid silent fallback. Validate public HTTPS destinations using shared importer safeguards, bound results and treat snippets as untrusted. Map citation IDs to returned titles and URLs locally, persist per-turn links additively, open only on click. Links establish provenance, not truth.
3. Remove automatic knowledge banner, retain concise study/web references and privacy, accuracy and search failure cues. Evaluate Markdig with pipe tables after compatibility/license review. Map safe syntax to native WPF FlowDocument, disable HTML and remote images, throttle streaming refresh and finalize partial answers. Preserve raw copy and local history. Keep MCQ JSON separate.
4. Mock network tests for OFF, disconnected search, cancellation, unsafe links, fabricated IDs, consent, independent prompts and selected-answer actions. Check streaming, copying, tables, code, restart and resizing. Build and run full suite after approval.

Planning only. Git status, PowerShell file/search inspection and public SearXNG and MediaWiki documentation review. Only Evidence Pack edited. No build, tests, commit, push or M6. Session metrics and transcript export unavailable.

### M5 — Wikipedia and AI Learning presentation

Owner approved keyless Wikipedia, compact privacy disclosure and Markdown. Added explicit reviewed English Wikipedia queries beside Attach File with a default-off toggle reset on session load and question submission. Search uses the public-address transport independently of AI. Results use page IDs, preview snippets and feed only the current question through existing passage budgeting and local generation_sources storage. No schema change. Hosted consent remains separate. AI Connection details moved to a dialog. Removed the automatic fallback banner. Markdig 0.41.3 (BSD-2-Clause) parses Markdown for native WPF documents with HTML disabled. Copy retains response text.

Git, PowerShell, Python editing, package metadata review, NuGet and .NET. Initial unsupported WPF property, UTF-8 editing issue, stale XAML attribute and cancellation analyzer warning corrected. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers succeeded with zero warnings/errors in 7.92 s. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 55/55, zero skipped in 4 s. Includes mocked Wikipedia query encoding, snippet and page link checks, WPF table/list rendering, new chat reset and banner removal. No live search or provider verification. Manual review pending for offline search access through Learning History, query review, links, privacy dialog, streaming, Stop and Copy. English snippets may be incomplete. Session metrics unavailable. No commit, push or M6.

### M5 — Approved composer, optional SearXNG and answer filtering

Owner approved compact composer, selector, source cards, reasoning suppression and academic replies. LearningView and LearningViewModel now offer Off by default, Wikipedia Search and Web Search. Query review and compact results appear above the input, separate from provider connectivity. New sessions reset mode. Endpoint/query changes invalidate results. SearxSearch posts only the reviewed query and JSON format to an explicit public HTTPS instance using existing network restrictions, cancellation, bounded responses and no automatic fallback. Source links require confirmation. Updated MarkdownAnswer, privacy and consent copy. LearningEngine retains per-question source selection and local storage. LearningPrompt addresses greetings and general academics. AiConnection applies AnswerFilter per stream before display and persistence, withholding split, nested and unclosed reasoning tags. Unmarked reasoning cannot reliably be distinguished. Existing records retained.

PowerShell, Git, Python editing and .NET. Mock HTTP and WPF coverage in PublicUrlImporterTests, LearningEngineTests and ShellViewTests. Initial 55/57 exposed text encoding corruption in citation assertions, corrected UTF-8 and verified 57/57. Added loopback rejection through the UI, exposing uncaught InvalidDataException (56/57). Handled invalid endpoint responses and reran dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers (6.52 s, 0 warnings/errors) and dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers (57 passed, 0 failed/skipped, 4 s).

Manual approval pending. Check resizing and keyboard entry, disconnected searches via Learning History, source previews, endpoint availability, browser confirmation, hosted consent, streamed replies, Stop, copy and reopened history. No live provider or public search calls tested. Public JSON support and throttling vary. Session duration, model, effort and token figures unavailable. No commit, push or M6.

### M5 — Single-question research and Send

Owner approved one question and one Send action. LearningView, code-behind and LearningViewModel use the trimmed current question for the explicitly selected service, stop on cancellation, errors or no matches, and show results only without an active AI session. No provider fallback. Connected questions use current snippets through hosted consent and the existing streaming and local history pipeline. LearningPrompt requests grounded answers and includes supplied research links beneath the answer even if uncited. AI Connection view and view model host the optional in-memory SearXNG endpoint. Privacy dialog updated. ShellViewTests now exercise Send with an invalid destination and chat reset.

PowerShell, Git, Python and .NET. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 8.63 s with zero warnings and errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s, zero skipped. git diff --check clean. Live search and AI calls unverified. Manual approval pending for offline results, endpoint configuration, Stop during both stages, consent, citations and reopened history. Session metrics unavailable. No commit, push or M6.

### M5 — Wikipedia only

Owner approved Off and Wikipedia Search only. Removed SearXNG service, configuration, selector entry, endpoint-specific test and composer disclosure. Retained accuracy reminder. Updated AI Connection disclosure and added default-No Wikipedia consent before first search per learning view model session, independent of hosted AI confirmation. Shell regression checks refusal, empty results and retained question. Single Send, streaming, local storage and source rendering retained. No schema changes.

PowerShell, Git, Python and .NET. Source search found no remaining SearXNG configuration in application or tests. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 8.09 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 56/56 in 4 s, zero skipped. Live Wikipedia and provider checks and manual approval pending. Session metrics unavailable. No commit, push or M6.

### M5 finalization — owner approved

The project owner confirmed manual verification and approval of M5 and AI Learning refinements. This supersedes earlier pending approval notes. Final scope includes persistent scored MCQ sets, bookmarks, immutable attempts, elapsed time, deterministic reports and topic guidance alongside offline study. Shared control states, independent questions, streaming Markdown, marked reasoning filtering, privacy consent and Wikipedia-only optional research included. README updated. Last full build passed with zero warnings/errors and 56 tests passed. Approval is owner reported. No additional live calls claimed.

PowerShell, Python and Git. Verified main and repository-specific identity, and confirmed GitHub main matched local b7106f8 before publication after retrying sandbox DNS failure. Publication hash belongs in a subsequent record. Session metrics unavailable. M6 pending.

Staged review covered 41 files with only C#, XAML, project and Markdown extensions. Pattern checks found no apparent credentials, private user paths or personal email addresses. No local databases, private materials, temporary files or build outputs identified. Git diff --cached --check passed. Initial sandbox index access failed and staging succeeded with approved execution.

Publication verified. git push origin main advanced b7106f8 to 12a54633739aee379263e6f0889e0642cf77fba4. git rev-parse HEAD and git ls-remote origin refs/heads/main returned that same SHA. git status -sb showed main tracking origin/main without pending files. Recorded in the follow-up documentation commit per AGENTS.md.

### M6 — Integration and Quality Assurance, pending owner verification

Owner authorized confirmed reset and integration checks. Read AGENTS and M5 publication evidence, verified main, origin and clean baseline. PowerShell, Git, Python edits and .NET. MainWindow XAML and code, MainViewModel and StudyViewModel replace the unavailable page with an explicit default-No confirmation, busy/save checks and close after success to discard old view state. StudyStorage performs a logical reset of the active SQLite library only. Completion guards are temporarily suspended and restored inside the same write transaction. Settings and file paths are outside deletion scope. No schema change, key reset or file deletion. Previous library locations and exported files remain separate.

StudyDatabaseTests uses temporary storage, a forced trigger failure, completed practice, chat, subject, settings and external sentinel. Verified rollback, retention guard after failure, repeated successful reset, reopened integrity and preservation. Initial build MC4007 rejected a Click handler inside a style template. Replaced with a bound command. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 7.97 s with 0 warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s with zero skipped. Includes WPF shell, schema migration and rollback, offline restart and retakes, consent, mocked providers and cancellation. git diff --check passed.

Remaining gates: disposable-library manual cancellation and successful reset after relocation, real credential preservation, disconnected restart, display scaling and keyboard review, live provider and search checks, large dataset timing and memory measurements. Suite duration is not an application benchmark. No release clearance claimed. Session metrics unavailable. No commit, push or M7.

### M6 — Direct Wikipedia Send

Owner authorized removing the session prompt. LearningView and LearningViewModel now start the selected Wikipedia lookup directly on Send. AI Connection privacy details retain question and IP disclosure and remove obsolete confirmation wording. Hosted consent remains independent. ShellViewTests exercised default Off, selected Send with one mocked query, empty results retaining input and new chat reset. Existing mocked Wikipedia parsing and hosted consent tests passed. No live calls.

PowerShell, Python and .NET. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 7.95 s, zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s, zero skipped. Session metrics unavailable. Manual review pending. No commit, push or M7.

### M6 — In-place reset and window chrome

Owner requested Home after reset, direct Wikipedia and native window behavior. MainWindow explicitly called Close after successful deletion to discard stale state. Replaced that path with fresh study, learning, practice and shell models on the same storage and AI connection. Timer and closing guards consult current models. Weak provider subscription avoids retaining previous learning state. Confirmation, save/busy checks and database transaction retained. Existing direct Wikipedia flow and Off default verified through ShellViewTests. Added WPF WindowChrome header with native SystemCommands, no transparent window or new package.

PowerShell, Python, Git and .NET. Initial test insertion missed the file line ending. First build passed but 56/57 tests passed due to duplicate brand label. Changed header to page title and added shell checks for chrome, maximize/normal state, reset returning Home, empty subject and message state and retained AI object. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers succeeded 8.44 s zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 8 s zero skipped. State assertions do not measure taskbar bounds. Manual verification pending for confirmation, drag, edge resizing, Snap, shortcuts, taskbar, rounded corners and mixed DPI monitors. Wikipedia mocked. Session metrics unavailable. No commit, push or M7.

### M6 — Native title bar restored

Owner requested removal of custom chrome only. MainWindow XAML and code now use Windows caption controls again. ShellViewTests assert native SingleBorderWindow with no WindowChrome and retain maximize/restore, Home after reset and direct mocked Wikipedia checks. Python compared sidebar markup with HEAD ignoring line endings and found it identical. Automated sidebar checks passed. Visual review on a physical display pending.

PowerShell, Python, Git and .NET. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 7.90 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s, zero skipped. Session metrics unavailable. Manual approval pending. No commit, push or M7.

### M6 — Approved logo

Owner requested application, native caption, taskbar, sidebar and About branding. ExamPilotAI.csproj links the supplied Assests/logo.png as Assets/logo.png. PowerShell System.Drawing generated Assets/ExamPilotAI.ico with high-quality bicubic downsampling. Python confirmed all ten PNG frames (16, 20, 24, 32, 40, 48, 64, 96, 128 and 256 pixels) embedded in the Debug executable. MainWindow and AboutWindow use explicit icon resources and 32/64 DIP PNG branding. ShellViewTests check icon loading and sidebar alignment.

Initial test run 56/57 due to test host resource lookup. Assembly-qualified WPF URIs corrected it. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 6.91 s without warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s, zero skipped. Git diff --check passed. Manual small-size, taskbar and DPI review pending. Session metrics unavailable. No commit, push or M7.

### M6 — Shared cursor behavior

Owner requested consistent pointers without layout changes. App.xaml.cs uses shared WPF QueryCursor class handlers across keyed styles and popup controls. Enabled buttons, navigation and choice items, hyperlinks, menus and selectors request Hand. Text editors request IBeam and disabled controls Arrow. Native window chrome untouched. ShellViewTests exercised enabled, disabled and re-enabled button cursor queries.

PowerShell, Python and .NET. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 8.45 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 4 s, zero skipped. Physical hover and manual approval pending. Session metrics unavailable. No commit, push or M7.

## M6 final quality audit — NOT READY, owner review pending

Owner requested M1–M6 workflow, security, repository and evidence audit before M7. PowerShell, Git, Python inspection and README edits, .NET CLI. Local main at 456b019, existing M6 working changes retained. dotnet clean ExamPilotAI.slnx --disable-build-servers -v:q succeeded. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed 8.34 s, zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers passed 57/57 in 5 s, none skipped. Debug Windows build using restored packages. git diff --check passed. No paid calls. No failure in this run.

- M1: WPF shell integration covers startup, navigation, sidebar, About, logo, cursor transitions and native window state. State checks alone do not verify taskbar clearance.
- M2: isolated workspace, reader and outline tests cover subjects, bundled PDF import and reuse, invalid files, chapters, notes, reopening, storage migration and external original preservation. Public URL tests cover redirects, private destinations and size limits.
- M3: mocked provider tests cover selection, failure redaction, streaming, cancellation and destination-specific consent. Settings store uses Windows DPAPI CurrentUser for keys. No claim of live parity.
- M4: offline sample practice and saved edits, independent prompts, partial response persistence, verified citations, local history, mocked Wikipedia and new chat Off covered. README incorrectly described first-use Wikipedia consent. Corrected direct sharing on Send and documented reset boundaries and M6 status.
- M5: offline saved MCQ resume, retake, bookmark persistence, scoring, history, report thresholds and elapsed clock covered. Shell exercises scored results and report.
- M6: fresh SQLite, representative prior versions, newer schema rejection, missing column repair and v9 rollback covered. Temporary reset fixture checks forced rollback and repeat reset. Shell calls storage reset and refresh directly and asserts same visible window at Home. Actual confirmation dialog clicks remain manual.

Repository review: tracked and nonignored inventory identified bundled sample PDF and two pending branding assets. No obvious tracked build outputs or private library files. Targeted text pattern review found no obvious secret or private user path. Limited scan, no full-history guarantee. Ensure supplied Assests/logo.png and Assets/ExamPilotAI.ico are included when authorized.

Evidence inventory covers M0 through M6. Local history matches baseline 32d707b, documentation 1017a61, M1 7a8b8f5, M2 fb79409, M3 0087a49, M4 d2556cf, M5 12a5463 and publication record 456b019. Earlier approvals, failures and fixes retained. Later entries often summarize interactions. Complete prompt/response exports and interface-only metrics remain incomplete. Model, effort, session timing and tokens for this audit: Not available. No inferred owner approval.

Open gates: verify reset cancel/confirm and restart on relocated disposable storage with settings and keys, interrupted relocation, physical DPI and keyboard accessibility, live Wikipedia and authorized provider behavior, and representative large-library performance. Record outcomes before sign-off. No commit, push, packaging or M7.

### M6 final integration follow-up — technical checks complete, owner sign-off pending

Owner requested reset, relocation, synthetic measurements, WPF and available live probes before M7. Git, PowerShell, Python fixture edits, WPF UI Automation, .NET CLI and temporary adapter probes. Only generated temporary libraries and synthetic credentials used for destructive operations.

- ShellViewTests now invoke the actual reset button via UI Automation. The responder targets the test shell's enabled popup. No retained the model and nonempty subject count. Yes returned the same visible shell to Home with empty subjects/messages and the same AI object. WPF navigation, focus traversal, resize, maximize and restore passed. Additional 125% and 150% layout transforms checked sidebar bounds, toggle visibility and keyboard focus. These simulate scaling, not monitor DPI transitions.
- StudyDatabaseTests locked the disposable location pointer against replacement after relocating. Initial assertion expected IOException but Windows raised UnauthorizedAccessException. Both are handled by the existing application. Corrected the fixture, verified restart using the prior active library, successful retry into a fresh folder, reset and another storage reopen with empty subjects, retained destination and synthetic DPAPI key recovered from a new settings store. A published copy may remain at an interrupted destination. Do not assume it was erased or automatically reuse that folder. No real power cut or full process relaunch tested.
- Separate live probes removed before final clean. Wikipedia adapter returned 4 pages for Photosynthesis (951 ms test). Loopback Ollama listed 17 models and a local non-cloud model streamed 58 characters for a synthetic short request (4 s test). No paid requests or owner library prompts. These verify transport, not answer quality.
- Final Windows Debug run: dotnet clean ExamPilotAI.slnx --disable-build-servers -v:q succeeded. dotnet build ExamPilotAI.slnx --no-restore --disable-build-servers passed in 8.32 s with zero warnings/errors. dotnet test ExamPilotAI.slnx --no-build --no-restore --disable-build-servers --logger console;verbosity=detailed passed 59/59 in 13.3052 s, including two new isolated tests.
- Single-run Stopwatch observations under suite load. Shell fixture 100 subjects and 300 synthetic documents: sample PDF import 30 ms, library open through Home layout 417 ms with WPF already initialized. ScoredPracticeTests fixture 200 additional documents with 20,000 generated example sentences, 100 completed five-question attempts: text creation/import 3174 ms, library reopen and subject listing 6 ms, full-text resources query 5 ms (5 capped matches), history/scopes and report computation 5 ms. No cold OS startup, large PDF stress, memory profile or percentile claim.

No confirmed release-blocking application defect found. Production code unchanged. Physical mixed-DPI, taskbar/Snap, visual clarity, fresh-process restart and true power interruption remain manual verification gaps. Historical exports and missing session model, effort, duration and token metrics remain unavailable. Technical recommendation READY for owner decision only. No commit, push, release or M7.

### M6 finalization — owner approved

The owner explicitly approved M6 and authorized publication to origin main. Approval supersedes the pending decision above. It does not establish that outstanding physical checks were performed. Final clean Debug build 8.32 s, zero warnings/errors, 59/59 passed in 13.3052 s. Live Wikipedia and local Ollama checks and single-run measurements remain as recorded above. Retain the failed destination copy caution, physical mixed-DPI/Snap/taskbar and visual review, fresh process and power loss limitations. Historical session exports and unavailable model, reasoning effort, timing and token records remain unavailable.

PowerShell, Python and Git review of the pending source, project, tests, README, evidence and supplied branding assets found no apparent exposed credentials, private study data or unintended build outputs. Credential fixtures are synthetic. Verified repository-local identity and live origin main baseline before publication. No additional build or manual results claimed. Owner requested no M7 work.

M6 publication verified. git diff --cached --check passed. Implementation commit 46a36d344226da43d0b0258150e233a8b3d955c9 (18 files) pushed to origin main. Local HEAD, origin/main and git ls-remote origin refs/heads/main matched with a clean working tree. Hash recorded in this subsequent documentation commit per AGENTS.md.

## M7 — 1.0.0 Windows x64 local release candidate | owner review pending

Owner authorized creation and verification of the self-contained distribution. Owner reserved Git operations, publication and competition submission for later approval. This local record supplements earlier M0–M6 sections. It does not establish a public release.

### Lifecycle and provenance

Local git log references: M0 32d707b and 1017a61, M1 7a8b8f5, M2 fb79409, M3 0087a49, M4 d2556cf, M5 12a5463 and M6 46a36d3. Earlier pending decisions are historical. M6 was approved by the owner. Baseline HEAD: 75b6e9432080de88d5182970139197da1d686515. No M7 commit exists.

### Build, distribution and verification

PowerShell, Git, Python, .NET and local Windows process inspection. Source tree clean before staging local artifacts. No application changes. Release build command dotnet build ExamPilotAI.slnx -c Release --disable-build-servers passed in 9.62 seconds, 0 warnings and 0 errors. dotnet test ExamPilotAI.slnx -c Release --no-build --disable-build-servers passed 59/59, 0 skipped in 11 seconds. Includes isolated persistence, practice, reset, sample PDF, mocked providers and WPF workflows. No new live provider tests.

dotnet publish ExamPilotAI/ExamPilotAI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=None -o artifacts/M7/ExamPilotAI-1.0.0-win-x64 --disable-build-servers succeeded. Includes .NET Core and Windows Desktop runtime packs 10.0.16. Kept runtime directories intact. Included startup instructions, unsigned SmartScreen guidance, plain-text guide, sample PDF and offline practice text, dependency inventory and license notices. Obtained Apache license and Markdig license texts from public sources. Updated README status and distribution guidance. First staging script failed because Samples did not yet exist. Created it and reran the outstanding steps.

ZIP: ExamPilotAI-1.0.0-win-x64.zip (69987569 bytes). SHA-256: 9ae75adf2aa1420cba8f2296880f5ffaf08e9bbbdffdf4c7b3bb21b7f050d6f6. External .zip.sha256 generated by Python and verified with Get-FileHash. All 419 entries passed ZIP integrity and byte comparison to extraction. No .db, .log, .user or .pdb entries found.

Protected-context launch prechecks stopped before startup to avoid using existing settings. A separate test context with no configured library pointer or AI settings used a temporary exclusively created pointer to a disposable database. Launched extracted ExamPilotAI.exe from a separate folder containing spaces via Start-Process outside Visual Studio with restricted PATH, DOTNET_ROOT set to a nonexistent folder and multilevel lookup disabled. Observed responsive ExamPilot AI window, hostfxr, CoreCLR and native SQLite loaded from extraction, disposable database 303104 bytes and successful normal window close. Temporary pointer removed. No owner library used.

### Limitations and sign-off

Current host has development tools installed. Clean-machine runtime-free validation, physical display scaling and SmartScreen, manual extracted sample walkthrough and AI configuration remain pending. Prior interrupted relocation copy caution remains. No formal licensing opinion. Verify public download, hash, judge access, accepted upload format and links only after authorization. The latest-release URL above is a proposed destination.

Historical coverage is uneven. Earlier entries include actual prompts where captured and summaries elsewhere. Missing full prompts, responses, session exports, elapsed sessions, models, reasoning effort, token counters and unavailable manual records: Not available. Current exact model, effort, token counts and session timing: Not available. CLI times are measured command results only. No invented transcripts, owner approvals or submission claims. This is the single available evidence record, subject to owner review.

### M7 — Packaging revision only, pending approval

Owner requested root startup instructions and PDF guide beside the application directory. This revision supersedes the earlier archive hash and layout. PowerShell, Git and Python. Verified prior digest before repacking. No build, source changes or new regression run. Prior Release 59/59 applies to unchanged payload. Converted the existing guide to a two-page PDF with revised paths. README updated.

ZIP root: READ_ME_FIRST.txt, User-Guide.pdf and ExamPilotAI/. Launch ExamPilotAI/ExamPilotAI.exe after extracting all. Samples and third-party notices remain inside ExamPilotAI/. Archive ExamPilotAI-1.0.0-win-x64.zip = 69974010 bytes. SHA-256 4d544eaaca4c3e763786fc70a45f470eda3521e911ed9d8f44fc49d265a64771. Separate .zip.sha256 verified. ZIP integrity passed, 419 files. Compared all 417 application payload files byte-for-byte with earlier archive and checked extracted hashes against staging. No application payload differences.

Expand-Archive into a separate path containing spaces. Initial launch exited before window detection, cause unknown. Two subsequent independent launches from the extraction passed, including restricted PATH with nonexistent DOTNET_ROOT. Responsive ExamPilot AI window, local hostfxr/coreclr/SQLite, temporary 303104-byte database, normal close. Disposable pointer removed. Clean-machine and visual review still pending. No historical metrics inferred. No commit, push or publication.

### M7 — Approved Wikipedia corrections and owner instructions

Owner requested local query refinement, filtering, cited-only references and one transient retry, preserving original AI question. Wikipedia.cs strips common framing, checks token overlap and disambiguation, ranks eight candidates and keeps up to four. One retry shares a 12 s deadline, respects bounded Retry-After and Stop. LearningPrompt removes unconditional source listing. LearningViewModel distinguishes rate limit, stop and timeout. No added provider calls or dependencies. PublicUrlImporterTests cover both examples, unsupported citations, 429/503 limits, permanent failure and cancellation. First Release suite 61/61. After timeout clarification and extra cases, dotnet build ExamPilotAI.slnx -c Release --no-restore --disable-build-servers passed 8.14 s zero warnings/errors. dotnet test ExamPilotAI.slnx -c Release --no-build --disable-build-servers passed 65/65, zero skipped in 9 s. Self-contained untrimmed win-x64 Release publish succeeded to artifacts/M7/FinalPayload.

PowerShell reflection invoked published Wikipedia adapter directly. Photosynthesis led the first example. Management results included The Principles of Scientific Management and Fayolism but also Generally Accepted Privacy Principles. Filtering remains heuristic. No live transient outage reproduced. No live AI generation.

Python ZIP and PowerShell extraction: ExamPilotAI-1.0.0-win-x64.zip 69979238 bytes, 419 files. SHA256 2bbecd9e758b0b2f72c777438c2832e2e8aba5369cb718d4c98c723b1e1aad54 verified by Get-FileHash. Replaces earlier hashes. docs/Release/READ_ME_FIRST.txt copied as raw bytes, extracted SequenceEqual passed. Root contains that file, User-Guide.pdf and ExamPilotAI/. Independent extracted EXE launch responsive with local runtime and SQLite, disposable database 303104 bytes and normal close. Clean Windows and manual approval pending. Historical metrics unavailable. No commit, push, publication or submission.


### M7 owner approval and repository finalization

Owner reported manual verification and approved M7 implementation and package. This supersedes pending approval above. No separate clean-machine claim or inferred historical metrics. Existing Release 65/65 and verified ZIP digest retained. No application edits during finalization. Git review confirmed main, origin and repository identity nilsankar-m5. Owner instructions matched ZIP bytes and required explicit staging because Release folders are ignored. README updated for approval, search and limitations. Publication and competition entry remain separate. Session usage unavailable.
