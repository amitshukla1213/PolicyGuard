# PolicyGuard

PolicyGuard is an internal document Q&A assistant. Users upload documents, personal data gets masked, and authorized users can ask questions that are answered only from documents they're allowed to see — with citations.

Built with **Blazor Web App (Interactive Server)**, **ASP.NET Core Identity**, **SQL Server**, and **Google Gemini**.

## Flow: Uploading a document

```
Pick file + access roles (HR/Sales/Finance/IT)
   -> Save raw file to disk
   -> Extract text (PDF/Markdown/text)
   -> Mask PII in text
   -> Split into chunks (~1200 chars)
   -> Embed each chunk with Gemini (768-dim vector)
   -> Store chunks + vectors + role assignments in SQL Server
   -> Show "X chunks indexed"
```

## Flow: Asking a question

```
Type a question
   -> Mask PII in question
   -> Embed question with Gemini
   -> Search SQL Server for chunks you own or have role access to
   -> Score matches by cosine similarity, keep only score >= 0.35
   -> No matches? Return fallback: "I cannot verify this from the authorized documents."
   -> Matches found? Send question + chunks to Gemini chat model
   -> Mask PII in the answer
   -> Attach source citations
   -> Log everything to the audit table
   -> Show answer + citations
```

## Roles

| Role | Access |
|---|---|
| `HR`, `Sales`, `Finance`, `IT` | Controls which documents a user can see |
| `IT` | Can also manage other users' roles at `/admin/roles` |

A document is visible if you're the **owner** or your role was assigned to it at upload time.

## Tech stack

- **.NET 10**, Blazor Web App (Interactive Server)
- **ASP.NET Core Identity** — login + roles: `HR`, `Sales`, `Finance`, `IT`
- **SQL Server LocalDB** — stores documents, chunks, embeddings, audit log
- **Google Gemini** — `gemini-3.5-flash-lite` for chat, `gemini-embedding-001` for embeddings (768 dimensions)
- **PII masking** — regex-based, masks emails, IBANs, phone numbers, labeled names

## Architecture (4 projects)

```
Domain          -> Document, DocumentChunk entities (no dependencies)
Application     -> Business logic + interfaces (DocumentService, AssistantService)
Infrastructure  -> Real implementations (SQL Server, Gemini, PII masking, Identity)
Web             -> Blazor UI + Identity pages + minimal APIs
```

Application defines interfaces; Infrastructure implements them. This means the AI provider or database can be swapped without touching business logic.

## Run locally

Set your Gemini API key (never commit it):

```powershell
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GOOGLE_AI_STUDIO_API_KEY" --project src\PolicyGuard.Web\PolicyGuard.Web.csproj
```

Start the app:

```powershell
dotnet run --project src/PolicyGuard.Web/PolicyGuard.Web.csproj
```

SQL Server LocalDB databases are created automatically on first run.

## Important note

Embeddings are tied to the model that created them. If the embedding model ever changes, existing documents must be **re-uploaded** so search results stay accurate.

## Before production use

This is a solid internal foundation, not a certified compliance solution. Still needed: encryption at rest, data retention/deletion policies, malware scanning on uploads, prompt-injection defenses, and a security/DPIA review before handling real employee or customer data.
