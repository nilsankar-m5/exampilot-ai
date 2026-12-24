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

## Run from source

Install the .NET 10 SDK on Windows, then run:

```powershell
dotnet run --project ExamPilotAI/ExamPilotAI.csproj
dotnet test ExamPilotAI.slnx
```

Choose **Try Sample** on Home to open the bundled management study material, or **Download Sample PDF** to save a separate copy.

## Storage and privacy

Study records and managed material copies are stored in a local SQLite library under the Windows Documents folder by default. Removing a managed copy leaves the original external file intact. Saved API keys use Windows DPAPI. Sending study content to a hosted endpoint requires acknowledgment, and search defaults to Off. When Wikipedia Search is selected, pressing Send immediately shares your current question and IP address with Wikipedia, even when AI is disconnected. With AI disconnected, you get sources only. With AI connected, relevant excerpts accompany the current question to your provider.

Reset All Data clears the active learning library after confirmation and returns to Home. Original external files, AI settings, protected credentials and the selected storage location are preserved. Earlier library locations and exported files remain separate.

## Development status

M5 is complete and owner-approved. M6 integration and quality assurance is awaiting manual verification. The app targets `net10.0-windows` and uses version `1.0.0`.

## Developer

H Nilsankar Singha · [Nilsankar's Lab](https://nilsankar.vercel.app/) · [GitHub](https://github.com/nilsankar-m5)
