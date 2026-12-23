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
