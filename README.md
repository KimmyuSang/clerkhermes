# SOP Search

An offline search engine for standard operating procedures: ASP.NET Core, C#, ADO.NET, SQLite full-text search and XML import.

## Run (.NET 10 SDK; internet needed once to download packages)

    cd src/SopSearch
    dotnet run -- import samples/sops.xml
    dotnet run

Open http://127.0.0.1:5080

Tests, from the repository root: `dotnet test tests/SopSearch.Tests`

## Design decisions
- Runs on this computer only; no outside services.
- Parameterized SQL, and search words are quoted before reaching FTS5.
- SOP text is displayed as text, never as HTML.
- XML import is transactional and command-line only.

## Roadmap
- [ ] Admin sign-in with hashed passwords
- [ ] Encrypted database
- [ ] SOP revision history and audit log
- [ ] Usage report (top searches, searches with no results)
- [ ] Import from Word documents
