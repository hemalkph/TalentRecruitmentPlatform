# Talent Recruitment Platform

An AI-Powered Recruitment and Talent Management Platform, built as a university
Software Architecture group assignment, structured as a layered modular monolith.
Implemented so far:

- **Stage 0 — project foundation:** runnable ASP.NET Core Web API + React SPA and a health check.
- **Stage 1 — authentication:** EF Core + Azure SQL, ASP.NET Core Identity (Guid keys),
  JWT bearer auth, register/login/current-user APIs, and a login/register frontend.

## Technology stack

| Area            | Technology                                             |
| --------------- | ------------------------------------------------------ |
| Backend         | C# · ASP.NET Core 10 Web API (controllers)             |
| Frontend        | React · Vite · TypeScript · React Router               |
| Auth            | ASP.NET Core Identity · JWT bearer authentication      |
| Data access     | Entity Framework Core 10                               |
| Database        | Azure SQL / SQL Server                                 |
| API docs        | Swagger / OpenAPI (Swashbuckle) with JWT Authorize     |
| Architecture    | Layered modular monolith                               |

See [`docs/architecture.md`](docs/architecture.md) for the full architecture.

## Repository structure

```
TalentRecruitmentPlatform/
├── backend/
│   └── TalentRecruitment.API/         ASP.NET Core Web API (net10.0)
│       ├── Configuration/             JwtOptions
│       ├── Controllers/               HealthController, AuthController
│       ├── Data/                      ApplicationDbContext, DataSeeder, Migrations/
│       ├── Domain/                    ApplicationUser, RoleNames, claim types
│       ├── DTOs/Auth/                 Register/Login/Auth/CurrentUser DTOs
│       ├── Services/                  AuthService, JwtTokenService (+ interfaces)
│       └── Program.cs                 Startup: EF Core, Identity, JWT, CORS, Swagger
├── frontend/                          React + Vite + TypeScript SPA
│   └── src/
│       ├── components/                AuthLayout
│       ├── contexts/                  AuthProvider, useAuth
│       ├── pages/                     Login, Register, Dashboard
│       ├── routes/                    ProtectedRoute
│       ├── services/                  apiClient, authService, tokenStorage
│       └── types/                     auth types
├── docs/architecture.md              Architecture documentation
├── testing/TalentRecruitment.API.Tests   xUnit tests (JWT + DTO validation)
├── .config/dotnet-tools.json         Local tool manifest (dotnet-ef 10.0.9)
├── README.md · .gitignore · .env.example
├── global.json                       Pins .NET SDK 10.0.301 (latest patch)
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

The EF Core CLI is pinned as a local tool (`dotnet-ef` 10.0.9); restore it once with:

```bash
dotnet tool restore
```

## Configuration & secrets (user secrets)

Secrets are **never** stored in `appsettings.json` or committed. Provide them through
user secrets (or environment variables). Run these from `backend/TalentRecruitment.API`
and substitute your own values — the placeholders below are not real secrets:

```bash
# Azure SQL connection string
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your-azure-sql-connection-string>"

# JWT signing key (use a long, random value, e.g. `openssl rand -base64 48`)
dotnet user-secrets set "Jwt:Key" "<your-long-random-signing-key>"

# OPTIONAL — seed one Administrator (only if BOTH are set)
dotnet user-secrets set "SeedAdmin:Email" "<admin-email>"
dotnet user-secrets set "SeedAdmin:Password" "<admin-password>"
```

Non-secret JWT settings (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes`) live in
`appsettings.json`. The app fails fast with a clear message if `DefaultConnection` or
`Jwt:Key` is missing.

## Database & migrations

Migrations (apply with `dotnet ef database update` from `backend/TalentRecruitment.API`;
first restore the EF tool with `dotnet tool restore`):

- **`InitialIdentity`** — ASP.NET Core Identity schema (users, roles, claims, logins,
  tokens) with `Guid` keys plus custom `FullName` / `CreatedAtUtc`.
- **`AddCandidateProfilesAndSkills`** — `CandidateProfiles`, `Skills`, and
  `CandidateSkills` with unique indexes (profile per user; normalized skill name),
  a composite key, string-valued enum columns, and 0–60 check constraints.

```bash
dotnet ef database update
```

On first run the app seeds the four roles (`Candidate`, `Recruiter`, `HiringManager`,
`Administrator`) and, if `SeedAdmin:*` is configured, one Administrator. Never edit
generated migration files by hand.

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
`http://localhost:5119/swagger/v1/swagger.json`. Use the **Authorize** button in
Swagger to paste a JWT and call protected endpoints.

**Terminal 2 — frontend SPA:**

```bash
cd frontend
npm run dev
```

The frontend runs at `http://localhost:5173` (the only origin the backend CORS
policy allows). Register a candidate or sign in, and the protected dashboard shows
your name, email, and roles; reloading keeps you signed in, and **Log out** clears
the session.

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

## Authentication endpoints

| Method | Route                | Auth      | Success | Notable failures                  |
| ------ | -------------------- | --------- | ------- | --------------------------------- |
| POST   | `/api/auth/register` | anonymous | 201     | 409 duplicate email · 400 invalid |
| POST   | `/api/auth/login`    | anonymous | 200     | 401 invalid credentials (generic) |
| GET    | `/api/auth/me`       | bearer    | 200     | 401 without a valid token         |

Registration always creates a **Candidate** — a role can never be requested by the
client. Login failures are generic and do not reveal whether the email or password
was wrong. Successful register/login return a JWT plus safe user info (no password
hashes). Roles used verbatim: `Candidate`, `Recruiter`, `HiringManager`,
`Administrator`.

```jsonc
// POST /api/auth/register
{ "fullName": "Nimal Perera", "email": "nimal@example.com", "password": "SecurePassword123!" }
```

## Candidate endpoints (Slice A)

All candidate profile/skill endpoints require the **Candidate** role; skill search
requires any authenticated user. The user id always comes from the JWT — `UserId` is
never accepted from the client. Enums are readable strings (e.g. `"Intermediate"`).

| Method | Route                                 | Auth      | Success | Notable failures |
| ------ | ------------------------------------- | --------- | ------- | ---------------- |
| GET    | `/api/candidates/me/profile`          | Candidate | 200     | 404, 401, 403    |
| PUT    | `/api/candidates/me/profile`          | Candidate | 200     | 400, 401, 403    |
| GET    | `/api/candidates/me/skills`           | Candidate | 200     | 404 (no profile) |
| POST   | `/api/candidates/me/skills`           | Candidate | 201     | 404, 409 (dup)   |
| PUT    | `/api/candidates/me/skills/{skillId}` | Candidate | 200     | 404              |
| DELETE | `/api/candidates/me/skills/{skillId}` | Candidate | 204     | 404              |
| GET    | `/api/skills?search=`                 | any auth  | 200     | 400 (> 100 chars)|

```jsonc
// POST /api/candidates/me/skills
{ "skillName": "C#", "proficiencyLevel": "Intermediate", "yearsOfExperience": 2 }
```

Shared `Skill` records are reused case-insensitively ("Java" / "java" / "  java " are
one skill) and are never deleted when a candidate removes the skill from their profile.
The candidate frontend lives at `/candidate/profile` (Candidate-only). See
[`docs/contributions/member-2.md`](docs/contributions/member-2.md).

## Job & organization endpoints (Member 3)

Listing organizations/departments and browsing published jobs is available to any
authenticated user; organization/department mutations are **Administrator-only**; job
management is **Recruiter-only**. The recruiter id always comes from the JWT — it is
never accepted from the client. Enums are readable strings (e.g. `"FullTime"`).

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET    | `/api/organizations` | any auth | 200 | 401 |
| GET    | `/api/organizations/{organizationId}/departments` | any auth | 200 | 404 |
| POST   | `/api/admin/organizations` | Administrator | 201 | 409 (dup name) |
| PUT    | `/api/admin/organizations/{id}` | Administrator | 200 | 404, 409 |
| DELETE | `/api/admin/organizations/{id}` | Administrator | 204 | 404, 409 (in use) |
| POST   | `/api/admin/departments` | Administrator | 201 | 404 (org), 409 (dup) |
| PUT    | `/api/admin/departments/{id}` | Administrator | 200 | 404, 409 |
| DELETE | `/api/admin/departments/{id}` | Administrator | 204 | 404, 409 (in use) |
| GET    | `/api/recruiter/jobs` | Recruiter | 200 | 401, 403 |
| GET    | `/api/recruiter/jobs/{id}` | Recruiter | 200 | 404 (missing/other owner) |
| POST   | `/api/recruiter/jobs` | Recruiter | 201 | 400 |
| PUT    | `/api/recruiter/jobs/{id}` | Recruiter | 200 | 400, 404, 409 |
| PATCH  | `/api/recruiter/jobs/{id}/publish` | Recruiter | 200 | 404, 409 |
| PATCH  | `/api/recruiter/jobs/{id}/close` | Recruiter | 200 | 404, 409 |
| DELETE | `/api/recruiter/jobs/{id}` | Recruiter | 204 (archived) | 404 |
| GET    | `/api/jobs` | any auth | 200 | 401 |
| GET    | `/api/jobs/{id}` | any auth | 200 | 404 |

Job lifecycle: **Draft → Published → Closed**, with **Archived** as a soft-delete
(`DELETE` sets `Status = Archived` and retains the row). Publishing requires at least
one required skill and a future deadline when one is provided. Browsing (`GET /api/jobs`)
returns only Published, non-expired jobs and supports `search`, `organizationId`,
`departmentId`, `employmentType`, `workplaceType`, and `maxYearsExperience` filters with
pagination (max page size 50). Job skills reuse the shared `Skill` table
case-insensitively and never delete it. The recruiter frontend lives under
`/recruiter/jobs` (Recruiter-only) and browsing under `/jobs` (any authenticated user).
Optional Recruiter seeding mirrors the admin seed (`SeedRecruiter:Email` /
`:Password` / `:FullName`, all required). See
[`docs/contributions/member-3.md`](docs/contributions/member-3.md).

## Application endpoints (Member 4)

Candidates apply to published jobs and track their applications; recruiters manage
applicants for their own jobs. Candidate and recruiter ids come only from the JWT —
never the request body. Status is a readable string (e.g. `"UnderReview"`). The React
SPA now covers the full workflow (apply, candidate tracking + withdrawal, recruiter
applicant management + status updates).

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| POST   | `/api/jobs/{jobId}/applications` | Candidate | 201 | 400 (no profile), 404 (job not open), 409 (dup) |
| GET    | `/api/candidates/me/applications` | Candidate | 200 | 401 |
| GET    | `/api/candidates/me/applications/{id}` | Candidate | 200 | 404 |
| PATCH  | `/api/candidates/me/applications/{id}/withdraw` | Candidate | 200 | 404, 409 (terminal) |
| GET    | `/api/recruiter/jobs/{jobId}/applications` | Recruiter | 200 | 404 (not owner) |
| GET    | `/api/recruiter/applications/{id}` | Recruiter | 200 | 404 |
| PATCH  | `/api/recruiter/applications/{id}/status` | Recruiter | 200 | 404, 409 (invalid transition) |

Status lifecycle: `Submitted → UnderReview → Shortlisted → InterviewScheduled → Selected`,
with `Rejected` reachable from any active state and `Withdrawn` set only by the
candidate. `Selected`/`Rejected`/`Withdrawn` are terminal; invalid transitions return
409. A candidate may apply to a job at most once (unique index). Every status change
writes an immutable history record (from/to status, JWT user id, optional note,
timestamp). The candidate application UI lives under `/candidate/applications` and
`/jobs/:jobId/apply` (Candidate-only); recruiter applicant management under
`/recruiter/jobs/:jobId/applications` and `/recruiter/applications/:id` (Recruiter-only).
See [`docs/contributions/member-4.md`](docs/contributions/member-4.md).

## Matching & recommendation endpoints (Member 5)

Rule-based, weighted and **explainable** candidate-to-job matching (not AI). Scores are
computed dynamically from shared `SkillId` matches and experience, normalized 0–100, and
**never persisted**. Candidate/recruiter ids come only from the JWT. The React SPA now
surfaces recommendations, a per-job match explanation, and recruiter applicant ranking.

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET | `/api/jobs/{jobId}/match` | Candidate | 200 | 404 (not Published/expired), 409 (no profile) |
| GET | `/api/candidates/me/recommendations` | Candidate | 200 | 401 |
| GET | `/api/recruiter/jobs/{jobId}/ranked-applications` | Recruiter | 200 | 404 (not owner) |

Each job skill is weighted (required = 3, preferred = 1); 70% of the weight rewards
possessing the skill and 30% rewards meeting its minimum-years requirement. Results
include a per-skill breakdown, missing required skills, and a human-readable summary.
Recommendations return only Published, non-expired jobs the candidate hasn't applied to,
sorted by score (deterministic tie-breaks), with `minScore`/search/filters and pagination;
recruiter ranking orders a job's applicants by score. The candidate UI lives at
`/candidate/recommendations` and `/jobs/:jobId/match`; recruiter ranking at
`/recruiter/jobs/:jobId/ranked-applications`. See
[`docs/contributions/member-5.md`](docs/contributions/member-5.md).

## Interview & evaluation endpoints (Member 6 Phase A1)

Recruiters schedule interview rounds for applications to their own jobs and assign a
hiring-manager interviewer; the assigned manager submits a scored evaluation; candidates
see only their own interviews (no evaluation content). Actor ids come only from the JWT.
Enums are readable strings. Backend only in Phase A1 (no frontend yet).

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET  | `/api/recruiter/hiring-managers` | Recruiter | 200 | 401/403 |
| POST | `/api/recruiter/applications/{applicationId}/interviews` | Recruiter | 201 | 400, 404, 409 |
| GET/PUT/PATCH | `/api/recruiter/interviews/{id}` (+ `/cancel`, `/evaluation`) | Recruiter | 200 | 404, 409 |
| GET  | `/api/candidates/me/interviews[/{id}]` | Candidate | 200 | 404 |
| GET  | `/api/hiring-manager/interviews[/{id}]` | HiringManager | 200 | 404 |
| POST/GET | `/api/hiring-manager/interviews/{id}/evaluation` | HiringManager | 201/200 | 400, 404, 409 |

Scheduling the first interview for a **Shortlisted** application moves it to
**InterviewScheduled** (with status history) in one atomic transaction. Interviews have
modes (Online needs a link, InPerson needs a location), unique round numbers per
application, and overlap prevention per interviewer/application. Evaluations score four
1–5 categories plus a recommendation; the **average is derived, never stored**; submitting
completes the interview. Only the job-owning recruiter and the submitting manager may read
an evaluation. Optional hiring-manager seeding uses `SeedHiringManager:Email` / `:Password`
/ `:FullName`. See [`docs/contributions/member-6.md`](docs/contributions/member-6.md).

## Administration, analytics & audit endpoints (Member 6 Phase A2)

Administrators manage user accounts (list/search/detail, activate/deactivate, change the
business role) and read platform analytics and the append-only audit log; recruiters read
analytics scoped to their own jobs. Actor ids come only from the JWT. Backend only in
Phase A2 (no frontend yet).

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET   | `/api/admin/users` (search/`role`/`isActive`/paging) | Administrator | 200 | 401/403 |
| GET   | `/api/admin/users/{userId}` | Administrator | 200 | 404 |
| GET   | `/api/admin/roles` | Administrator | 200 | 401/403 |
| PATCH | `/api/admin/users/{userId}/status` | Administrator | 200 | 400, 404, 409 |
| PATCH | `/api/admin/users/{userId}/role` | Administrator | 200 | 400, 404, 409 |
| GET   | `/api/admin/analytics/overview` | Administrator | 200 | 401/403 |
| GET   | `/api/admin/analytics/hiring-funnel` | Administrator | 200 | 400 |
| GET   | `/api/admin/audit-logs` (actor/action/entity/date/paging filters) | Administrator | 200 | 400 |
| GET   | `/api/recruiter/analytics/overview` | Recruiter | 200 | 401/403 |
| GET   | `/api/recruiter/analytics/jobs/{jobId}` | Recruiter | 200 | 404 |

**Deactivation** uses ASP.NET Identity lockout (`LockoutEnd` = far future); reactivation
clears it and login blocks a locked-out account (403). Because JWTs are stateless, a token
issued **before** deactivation stays valid until it expires — the platform does not
implement immediate token revocation. Admins cannot deactivate or demote **themselves**,
and the **last active administrator** cannot be deactivated or demoted (all → 409). Admins
never see or set passwords; there is no user deletion or impersonation. Analytics are
**computed on demand** (server-side counts/groupings, never persisted) and use fixed
enum-ordered status lists so absent statuses report `0`. The **audit log is append-only**
(no update/delete API); each critical mutation — job create/update/publish/close/archive,
application submit/withdraw/status-change, interview schedule/update/cancel, evaluation
submit, and user deactivate/reactivate/role-change — records an actor, action, entity, and
a short safe description with non-sensitive metadata only. See
[`docs/contributions/member-6.md`](docs/contributions/member-6.md).

## JWT browser-storage trade-off

For this prototype the frontend stores the JWT in `localStorage` (simple and survives
reloads). `localStorage` is readable by any JavaScript on the origin, so it is exposed
to XSS. A production system should keep a short-lived token in memory plus an httpOnly,
Secure, SameSite refresh cookie the browser JS cannot read. Only the token is stored
client-side — never passwords or profile data.

## Current implementation status

Stage 0 (foundation), Stage 1 (authentication), Candidate Management Slice A, Job &
Organization Management (Member 3), Job Applications (Member 4, backend + frontend),
Matching (Member 5), and Interviews/Administration/Analytics/Audit (Member 6 Phase A1 +
A2, backend) are complete:

- ✅ ASP.NET Core 10 Web API (controllers), `GET /api/health`, dev CORS to `http://localhost:5173`
- ✅ EF Core 10 + Azure SQL (`UseSqlServer` + retry), `ApplicationDbContext`, migrations
- ✅ ASP.NET Core Identity (Guid keys, unique email, strong passwords, role support)
- ✅ JWT bearer auth with id/email/full-name/role/jti claims; Swagger Authorize button
- ✅ `register` / `login` / `me` endpoints; Candidate-only public registration
- ✅ Candidate profile + skills: profile upsert, shared-skill reuse/normalization, skill CRUD, search
- ✅ Organizations & departments (Administrator-only mutations, unique names, reference-safe delete)
- ✅ Recruiter jobs: Draft → Published → Closed lifecycle, Archived soft-delete, shared-skill reuse
- ✅ Published-job browsing (Published/non-expired only) with filters + pagination (max page 50)
- ✅ Specific `IJobRepository`; `ApplicationDbContext` as the Unit of Work; optional Recruiter seeding
- ✅ Backend role authorization; recruiter ownership scoped to the JWT id (cross-recruiter → 404)
- ✅ React SPA: auth context, protected + Candidate/Recruiter role routes, recruiter & browse pages
- ✅ Job applications: apply once per job, candidate tracking + withdrawal, recruiter status transitions
- ✅ Immutable application status-history with an enforced transition matrix; specific `IApplicationRepository`
- ✅ Application frontend: candidate apply/tracking/withdraw + recruiter applicant management with status-history timeline
- ✅ Explainable matching: rule-based weighted scoring, candidate recommendations, recruiter applicant ranking (no scores persisted)
- ✅ Strategy Pattern scoring behind `IMatchScoringStrategy`; deterministic sorting; specific `IMatchingRepository`
- ✅ Matching frontend: candidate recommendations + per-job match explanation + recruiter applicant ranking with score/skill-breakdown components
- ✅ Interviews & evaluations (backend, Member 6 Phase A1): recruiter scheduling with rounds/overlap prevention, Shortlisted → InterviewScheduled transition, hiring-manager assignment + scored evaluations (derived average), evaluation privacy
- ✅ Administration, analytics & audit (backend, Member 6 Phase A2): admin user management (search, activate/deactivate via Identity lockout, role change) with self/last-admin protection, on-demand admin + recruiter analytics, and an append-only audit log covering critical recruitment mutations
- ✅ Member 6 frontend (Phase B): candidate interview viewing (no evaluation content), recruiter interview scheduling/edit/cancel + evaluation viewing, hiring-manager assigned-interview list + scored evaluation submission (server-derived average), admin user management + platform analytics + hiring funnel + append-only audit-log viewer, recruiter own-job analytics, and `HiringManager`/`Admin` route guards + role-aware dashboard navigation
- ✅ xUnit tests (211): JWT, DTO validation, candidate/job/organization/application services + matching + interviews/evaluations + administration/analytics/audit (real SQLite relational DB)

Not yet implemented (later work): user deletion, admin password reset/impersonation, bulk
import, and persisted analytics aggregates (out of scope); immediate JWT revocation on deactivation;
notifications, calendar/video integration, offer letters, AI/ML, and resume parsing; resume
upload/storage (Slice B); and refresh tokens. See `docs/architecture.md`.

## Database note for Apple Silicon

Stage 1 uses Azure SQL / SQL Server via EF Core. On Apple Silicon (arm64) Macs the
simplest options for a reachable SQL endpoint are a cloud Azure SQL database or a
local arm64 container:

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
