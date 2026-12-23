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

Both UI refinement prompts and their observed implementation and verification results are recorded above. Full session exports and any interface-only usage metrics remain pending for submission. The M1 commit identifier and live remote check are recorded in the Git history and completion report.
