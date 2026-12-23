# ExamPilot AI

*Learn. Practise. Progress.*

ExamPilot AI is a local-first Windows desktop project for competitive examination preparation. It is designed to bring study materials, document-grounded AI learning, multiple-choice practice and progress tracking into one workspace.

## Objectives

- Organize study materials by subject and keep them available for offline reading.
- Use an optional AI connection for questions, summaries and practice questions grounded in selected materials.
- Practise saved questions offline and track performance by subject and topic over time.

## Planned technology stack

| Area | Technology |
| --- | --- |
| Desktop and architecture | C#, .NET 10 LTS, WPF, MVVM and CommunityToolkit.Mvvm |
| Storage and credentials | SQLite, Microsoft.Data.Sqlite and Windows DPAPI |
| Document processing | PdfPig and HtmlAgilityPack |
| AI communication | HttpClient and System.Text.Json |
| Charts and tests | LiveCharts2 and xUnit |
| Source and distribution | Git, GitHub and a self-contained Windows x64 release |

## Development status

The project is at the M0 Git and GitHub foundation stage. The existing WPF scaffold targets `net10.0-windows`. The first planned release is `0.1.0`.

## Developer

H Nilsankar Singha · [Nilsankar's Lab](https://nilsankar.vercel.app/) · [GitHub](https://github.com/nilsankar-m5)
