# Talent Recruitment Platform

An AI-Powered Recruitment and Talent Management Platform, built as a university
Software Architecture group assignment. This repository currently contains
**Stage 0 — the project foundation**: a runnable ASP.NET Core Web API and a React
frontend wired together with a health check, structured as a layered modular
monolith ready for later feature work.

## Technology stack

| Area            | Technology                                             |
| --------------- | ------------------------------------------------------ |
| Backend         | C# · ASP.NET Core 10 Web API (controllers)             |
| Frontend        | React · Vite · TypeScript                              |
| API docs        | Swagger / OpenAPI (`Microsoft.AspNetCore.OpenApi` + Swagger UI) |
| Database (later)| Azure SQL / SQL Server with Entity Framework Core      |
| Architecture    | Layered modular monolith                               |

See [`docs/architecture.md`](docs/architecture.md) for the full architecture.

## Repository structure

```
TalentRecruitmentPlatform/
├── backend/
│   └── TalentRecruitment.API/        ASP.NET Core Web API (net10.0)
│       ├── Controllers/
│       │   └── HealthController.cs    GET /api/health
│       └── Program.cs                 App startup, CORS, OpenAPI/Swagger
├── frontend/                          React + Vite + TypeScript SPA
│   ├── src/
│   │   ├── App.tsx                     Landing page + Check API Health button
│   │   └── ...
│   └── .env.example                    VITE_API_BASE_URL template
├── docs/
│   └── architecture.md                Architecture documentation
├── testing/                           (reserved for future tests)
├── README.md
├── .gitignore
├── .env.example
├── global.json                        Pins .NET SDK 10.0.301 (latest patch)
└── TalentRecruitmentPlatform.sln
```

## Prerequisites

- **.NET SDK 10.0.301** (or a later 10.0.x patch — see `global.json`)
- **Node.js 20+** and **npm** (developed against Node 24 / npm 11)
- Git

## Backend setup

```bash
# From the repository root
dotnet restore TalentRecruitmentPlatform.sln
dotnet build TalentRecruitmentPlatform.sln
```

## Frontend setup

```bash
cd frontend
npm install

# Configure the API base URL used by the SPA
cp .env.example .env        # then edit .env if your API URL differs
```

The frontend reads the backend URL from the `VITE_API_BASE_URL` environment
variable; it is **not** hardcoded in the source. A real `.env` file is git-ignored
and must never be committed.

## How to run both applications

Open two terminals.

**Terminal 1 — backend API:**

```bash
cd backend/TalentRecruitment.API
dotnet run
```

The API listens on:

- HTTP:  `http://localhost:5119`
- HTTPS: `https://localhost:7160`

In Development, HTTPS redirection is disabled so the SPA can call the API over
plain HTTP without trusting the local dev certificate. Swagger UI is available at
`http://localhost:5119/swagger` and the OpenAPI document at
`http://localhost:5119/openapi/v1.json`.

**Terminal 2 — frontend SPA:**

```bash
cd frontend
npm run dev
```

The frontend runs at `http://localhost:5173`. Open it, click **Check API
Health**, and you should see *"API connected successfully"*. The backend CORS
policy allows exactly this origin.

## Health endpoint

```
GET /api/health
```

Response — HTTP `200 OK`:

```json
{
  "status": "healthy",
  "service": "Talent Recruitment API"
}
```

Quick check:

```bash
curl http://localhost:5119/api/health
```

## Current implementation status

Stage 0 (project foundation) is complete:

- ✅ Solution, layered folder structure, `global.json`, `.gitignore`, env templates
- ✅ ASP.NET Core 10 Web API (controllers) targeting `net10.0`
- ✅ `GET /api/health` returning a static status payload
- ✅ Named development CORS policy restricted to `http://localhost:5173`
- ✅ Swagger / OpenAPI enabled in Development
- ✅ React + Vite + TypeScript SPA with a backend connectivity check

Not yet implemented (deferred to later stages): authentication, Entity Framework
Core and database entities, recruitment modules, design patterns, and AI
features. See the Stage 0 limitations in `docs/architecture.md`.

## Database note for Apple Silicon

The database is introduced in a later stage; Stage 0 uses no database. When it is
added, note the following for Apple Silicon (arm64) Macs:

- **Azure SQL Edge** — Microsoft's traditional `mssql-server` container image was
  x64-only; **Azure SQL Edge** (`mcr.microsoft.com/azure-sql-edge`) is the
  container that runs on arm64 and is the simplest local option under Docker /
  Colima / Podman.
- **SQL Server 2025 arm64** — newer SQL Server container images add arm64 support;
  if you use one, prefer an arm64-tagged image so it runs natively rather than
  under emulation.
- **Rosetta 2 emulation** — the x64 SQL Server image can run under Rosetta 2, but
  it is slower and less reliable; a native arm64 image is preferred.
- **Cloud alternative** — a real Azure SQL Database instance avoids local
  container issues entirely and matches the production target.

EF Core connects the same way regardless of host once a reachable SQL Server /
Azure SQL endpoint is configured (in a later stage, via a git-ignored `.env` or
user secrets — never committed).
