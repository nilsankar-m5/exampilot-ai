# ExamPilot AI

*Learn. Practise. Progress.*

ExamPilot AI is a local-first Windows desktop app for competitive exam preparation. Organize study materials, read and annotate topics, practise offline, and optionally ask AI about selected materials.

## What you can do

- Import PDF and plain-text files, paste text, or import a public URL. Organize material into editable chapters and topics, with a raw reader available for extracted pages and search results.
- Read with file and page references where available. Navigate between topics, collapse Chapter Contents, use focus mode, and save personal notes.
- Open Flashcards, Fill in the Blanks, or Question & Answer from a chapter or topic. ExamPilot loads saved questions or generates source-backed drafts locally. Review and edit them without an AI connection.
- Connect to Ollama, OpenAI, Gemini, or a compatible endpoint for streaming Q&A, Quick Summaries, and multiple-choice question generation. Revisit saved conversations, summaries, and question sets offline.

- Practise saved MCQs offline, bookmark questions and review scored results. Retakes create separate attempts. Performance Report shows elapsed time, accuracy, attempt history and subject and topic breakdowns. Scoring and recommendations run locally.
- Ask independent questions without attachments. Read streamed Markdown answers, stop generation or copy responses. Explicit follow-ups use the selected answer. Learning History stays local.

## Technology stack

| Area | Technology |
| --- | --- |
| Desktop and architecture | C#, .NET 10 LTS, WPF, MVVM and CommunityToolkit.Mvvm |
| Storage and credentials | SQLite, Microsoft.Data.Sqlite and Windows DPAPI |
| Document processing | PdfPig and HtmlAgilityPack |
| AI communication | HttpClient, System.Text.Json and Markdig |
| Tests | xUnit |
| Source and version control | Git and GitHub |

## Windows x64 distribution

Use the application ZIP and matching .sha256 file from the approved distributor. In PowerShell run
`Get-FileHash .\ExamPilotAI-1.0.0-win-x64.zip -Algorithm SHA256` and compare the full hash with the trusted checksum. Stop if it differs. Choose Extract All, open the ExamPilotAI folder and launch `ExamPilotAI/ExamPilotAI.exe`. The self-contained folder includes .NET. No SDK is needed for this route.

The executable is unsigned. Windows SmartScreen may show an unknown publisher warning. Verify the source and checksum before proceeding. Cancel if uncertain and keep Windows Security enabled. Read READ_ME_FIRST.txt and User-Guide.pdf at the extraction root. Samples and Third-Party-Notices.txt are inside ExamPilotAI/. The ZIP is portable. Your library and protected settings are stored separately.

## Run from source

Install the .NET 10 SDK on Windows, then run:

```powershell
dotnet run --project ExamPilotAI/ExamPilotAI.csproj
dotnet test ExamPilotAI.slnx
```

Choose **Try Sample** on Home to open the bundled management study material, or **Download Sample PDF** to save a separate copy.

## Storage and privacy

Study records and managed material copies are stored in a local SQLite library under the Windows Documents folder by default. Removing a managed copy leaves the original external file intact. Saved API keys use Windows DPAPI. Sending study content to a hosted endpoint requires acknowledgment, and search defaults to Off. When Wikipedia Search is selected, pressing Send immediately shares the refined query and IP address with Wikipedia, even when AI is disconnected. With AI disconnected, you get sources only. With AI connected, relevant excerpts accompany the current question to your provider.

Reset All Data clears the active learning library after confirmation and returns to Home. Original external files, AI settings, protected credentials and the selected storage location are preserved. Earlier library locations and exported files remain separate.

## Limitations

Windows x64 only. Scanned PDFs require a text version. Wikipedia Search sends the locally refined current question to English Wikipedia. Results can be incomplete, tangential or rate-limited. Only cited passages appear as references. Verify generated answers against the originals. Self-contained launch was tested from an extraction on a development machine. Clean-machine testing remains outstanding.

## Development status

M6 and the M7 Windows x64 package are owner-approved. Version 1.0.0 targets net10.0-windows. GitHub publication is pending.

## Developer

H Nilsankar Singha · [Nilsankar's Lab](https://nilsankar.vercel.app/) · [GitHub](https://github.com/nilsankar-m5)
