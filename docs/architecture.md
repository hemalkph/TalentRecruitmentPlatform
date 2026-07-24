# Architecture — Talent Recruitment Platform

## Project overview

The Talent Recruitment Platform is an AI-powered recruitment and talent
management system. It is being built as a university Software Architecture group
assignment to demonstrate a clean, well-structured application design.

The system's eventual goal is to support the end-to-end hiring workflow —
publishing roles, receiving and screening candidates, and assisting recruiters
with AI-based matching and ranking. This document describes the **target
architecture** the codebase is being shaped toward, and clearly marks what is
actually implemented in the current stage.

The technology stack is:

- **Backend:** C# and ASP.NET Core 10 Web API (controller-based)
- **Frontend:** React, Vite, and TypeScript
- **Database (later stages):** Azure SQL / SQL Server with Entity Framework Core
- **API documentation:** Swagger / OpenAPI
- **Architecture style:** Layered modular monolith

## Layered modular monolith architecture

The platform is designed as a **layered modular monolith**: a single deployable
application internally organised into distinct, ordered layers and — as features
grow — into feature modules (for example: Jobs, Candidates, Applications,
Matching). Each layer has a single responsibility and depends only on the layer
directly beneath it. Modules are separated by clear boundaries so the monolith
stays maintainable and could, if ever needed, be decomposed later.

The intended dependency flow is top-to-bottom:

```
┌─────────────────────────────────────────────────────────┐
│  Frontend layer (React + Vite + TypeScript)              │
│  Browser SPA — calls the API over HTTP(S)                │
└───────────────────────────┬─────────────────────────────┘
                            │  JSON / REST
┌───────────────────────────▼─────────────────────────────┐
│  API / Controller layer (ASP.NET Core controllers)       │
│  HTTP concerns: routing, model binding, status codes     │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Application / Service layer                              │
│  Use cases, orchestration, validation, business rules    │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Domain layer                                            │
│  Entities, value objects, domain logic (no dependencies) │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  Infrastructure / Data-access layer                      │
│  EF Core repositories, external-service clients          │
└──────────────┬───────────────────────────┬──────────────┘
              │                           │
┌──────────────▼──────────┐   ┌────────────▼─────────────────┐
│  Database layer         │   │  External-service integration │
│  Azure SQL / SQL Server │   │  layer (AI, email, storage…)  │
└─────────────────────────┘   └───────────────────────────────┘
```

### Frontend layer

A React single-page application built with Vite and TypeScript. It is the user's
entry point and communicates with the backend exclusively over HTTP(S) using the
REST API. The backend base URL is supplied through the `VITE_API_BASE_URL`
environment variable rather than being hardcoded, so the same build can target
different environments. In the current stage this layer renders a landing page
and a health-check button that verifies backend connectivity.

### API / Controller layer

ASP.NET Core controllers form the HTTP boundary of the backend. This layer is
responsible strictly for web concerns: routing, model binding, content
negotiation, and translating results into HTTP responses and status codes. It
contains no business logic; it delegates downward to the application layer.
Controllers are attribute-routed (`[ApiController]`, `[Route("api/[controller]")]`),
and minimal-API endpoints are intentionally not used for business functionality.

### Application / Service layer

The application layer expresses the system's **use cases** — the operations the
platform offers (e.g. "publish a job", "screen a candidate"). It orchestrates
domain objects, enforces business rules and validation, and coordinates calls to
infrastructure. It depends on the domain layer and on abstractions
(interfaces) of infrastructure, never on concrete infrastructure. *Not yet
implemented in Stage 0.*

### Domain layer

The domain layer is the heart of the system: entities, value objects, and the
core business rules that are true regardless of database or framework. It has no
outward dependencies, which keeps the business model pure and testable. *Not yet
implemented in Stage 0.*

### Infrastructure / Data-access layer

This layer implements the abstractions defined higher up. It will host Entity
Framework Core `DbContext`, repositories, and clients for external services. It
is the only layer that knows about databases, HTTP clients to third parties, or
file storage, isolating those concerns from the rest of the system. *Not yet
implemented in Stage 0.*

### Database layer

Persistent storage using Azure SQL / SQL Server, accessed through Entity
Framework Core. Schema, migrations, and entities are deferred to a later stage.
The database is reached only via the infrastructure layer. *Not yet implemented
in Stage 0.*

### External-service integration layer

Integrations with services outside the application — AI/ML providers for
candidate matching and ranking, email/notification providers, and file/blob
storage for résumés. Each integration will sit behind an interface owned by the
application layer, so providers can be swapped or mocked. *Not yet implemented
in Stage 0.*

## Why this architecture was selected

- **Separation of concerns.** Each layer has one job, which makes the code easier
  to understand, test, and change. HTTP concerns, business rules, and data access
  do not bleed into one another.
- **Testability.** Because the domain and application layers depend on
  abstractions rather than concrete infrastructure, they can be unit-tested
  without a database or network.
- **Maintainability and onboarding.** A clear, conventional layering is easy for a
  student team to reason about and divide work across.
- **Right-sized for the problem.** A single deployable unit keeps local
  development, debugging, and deployment simple while still enforcing internal
  boundaries through modules and layers.
- **Evolvability.** Modular boundaries mean individual modules could later be
  extracted into separate services *if* real scaling pressure ever demanded it —
  without paying that cost up front.

## Why microservices were rejected for this prototype

- **Operational overhead.** Microservices require service discovery, inter-service
  networking, distributed configuration, independent deployment pipelines, and
  distributed monitoring — a large amount of infrastructure work unrelated to the
  assignment's learning goals.
- **Distributed-systems complexity.** Cross-service transactions, eventual
  consistency, retries, and network partitions add failure modes that are
  unnecessary for a prototype and would dominate development time.
- **Team size and timeframe.** A student group over an academic term is far more
  productive shipping one well-structured application than coordinating many
  independently deployed services.
- **Unknown boundaries.** Correct service boundaries emerge from understanding the
  domain. Committing to them prematurely risks expensive, chatty splits. A modular
  monolith lets boundaries firm up inside one codebase first.
- **Simple, reversible.** The modular monolith keeps the option open: if a genuine
  need appears, a module can be promoted to a service later. The reverse — merging
  premature microservices — is far harder.

## Stage 1 — Authentication and Identity

Stage 1 adds the authentication foundation. It begins populating the layers that
Stage 0 only described:

- **API/controller layer:** `AuthController` (`/api/auth/register`, `/login`, `/me`).
- **Application/service layer:** `AuthService` (registration, login, current-user)
  and `JwtTokenService` (token issuance).
- **Domain layer:** `ApplicationUser`, `RoleNames`, and claim-type constants.
- **Infrastructure/data-access layer:** `ApplicationDbContext` (EF Core + Identity),
  the `InitialIdentity` migration, and `DataSeeder`.
- **Database layer:** Azure SQL, reached only through EF Core.

### Azure SQL and EF Core

- `ApplicationDbContext` inherits `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.
- The database is Azure SQL, accessed with the `Microsoft.EntityFrameworkCore.SqlServer`
  provider via `UseSqlServer(...)` with `EnableRetryOnFailure()` for Azure SQL's
  transient connection faults.
- The connection string is read from the `DefaultConnection` key and is treated as a
  **secret**: it lives in user secrets or environment variables, never in
  `appsettings.json`. If it is missing the application fails fast with a clear error.
- A design-time factory (`ApplicationDbContextFactory`) lets `dotnet ef migrations add`
  build the model without a live database or secret; `dotnet ef database update`
  targets the real `DefaultConnection` when present.

### Identity and JWT authentication

- ASP.NET Core Identity is configured with `Guid` keys, a unique-email requirement,
  and secure password rules (min length 8, upper/lower/digit/non-alphanumeric).
- Authentication is stateless JWT bearer. Tokens are HMAC-SHA256 signed and carry:
  the user id (`sub`), `email`, `full_name`, one `role` claim per role, and a unique
  `jti`. Password hashes and security stamps are never included.
- Token validation checks issuer, audience, lifetime, and signing key, with
  `ClockSkew = TimeSpan.Zero`. Authentication middleware runs before authorization.
- Non-secret JWT settings (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes`) live in
  `appsettings.json`; the signing key `Jwt:Key` is a secret from user secrets/environment.

### Role definitions

Exactly four roles, used verbatim across backend, database, tokens, and docs — never
abbreviated (no "Admin", "HR", "Manager"):

- `Candidate` — every public self-registration.
- `Recruiter`
- `HiringManager`
- `Administrator` — only ever created by the opt-in seeder.

Public registration always creates a **Candidate**; the registration request cannot
carry or influence a role. Roles and an optional administrator are created by
`DataSeeder` (administrator only when both `SeedAdmin:Email` and `SeedAdmin:Password`
are configured; an existing administrator's password is never overwritten).

### Authentication endpoints

| Method | Route                | Auth      | Success | Notable failures                 |
| ------ | -------------------- | --------- | ------- | -------------------------------- |
| POST   | `/api/auth/register` | anonymous | 201     | 409 duplicate email, 400 invalid |
| POST   | `/api/auth/login`    | anonymous | 200     | 401 invalid credentials (generic)|
| GET    | `/api/auth/me`       | bearer    | 200     | 401 without a valid token        |

Controllers return DTOs only; `ApplicationUser` is never exposed directly. Login
failures are deliberately generic and never reveal whether the email or the password
was wrong.

### Frontend login workflow

- `AuthProvider` holds auth state; `authService`/`apiClient` centralise API calls
  using `VITE_API_BASE_URL`. `ProtectedRoute` guards the dashboard.
- Register or Login → the JWT is stored → the app calls `/api/auth/me` to load the
  current user → the dashboard shows the user's name, email, and roles.
- On reload, a stored token is re-validated against `/api/auth/me`, so the session
  survives refresh. Logout clears the token and returns to the login page.

### JWT browser-storage trade-off

For this prototype the JWT is stored in `localStorage` for simplicity and reload
persistence. `localStorage` is readable by any script on the origin, so it is exposed
to XSS. A production system should keep a short-lived token in memory and use an
httpOnly, Secure, SameSite refresh cookie that JavaScript cannot read. Only the token
is stored client-side — never passwords or profile data.

## Candidate Management (Slice A)

Slice A is the first recruitment feature module, layered on top of authentication.
It populates the Domain, Application/Service, and Data-access layers further:

- **Domain:** `CandidateProfile`, `Skill`, `CandidateSkill` entities;
  `EducationLevel` and `SkillProficiencyLevel` enums; `SkillNormalizer`.
- **Application/Service:** `CandidateProfileService` holds all business rules
  (ownership, skill normalization/reuse, duplicate prevention) behind
  `ICandidateProfileService`, returning DTOs via a small result type.
- **API/Controller:** `CandidatesController` (Candidate-only) and `SkillsController`
  (any authenticated user). The user id comes from the JWT via a shared
  `ClaimsPrincipal.GetUserId()` helper — never from the request body.
- **Data-access/Database:** the `AddCandidateProfilesAndSkills` migration.

### Data model

- `CandidateProfile` ↔ `ApplicationUser` is one-to-one; `UserId` is unique, so a user
  has at most one profile. `ApplicationUser` gained only an optional
  `CandidateProfile?` navigation (authentication is unchanged).
- `Skill` records are shared; `NormalizedName` (trimmed, whitespace-collapsed,
  upper-cased) is unique, so "Java" / "java" / "  java " collapse to one record.
- `CandidateSkill` is the many-to-many join with composite key
  `(CandidateProfileId, SkillId)`, carrying proficiency and years. Deleting a profile
  cascades to its links; the link→`Skill` FK is **Restrict**, so removing a candidate's
  skill never deletes the shared `Skill`.
- Enums persist as readable strings; `YearsOfExperience` has a 0–60 check constraint.

### Ownership and validation

- Every operation is scoped to the authenticated user id; one candidate can never
  access another's data. Candidate endpoints require the `Candidate` role on the
  **backend**, not just via frontend routing.
- Requests are validated (required fields, max lengths matching the DB, 0–60 ranges,
  valid enum values, non-blank skill names) and string values are trimmed. The DB
  independently enforces uniqueness and the range check constraints.

### Frontend

- `/candidate/profile` is guarded by `CandidateRoute` (authenticated **and** Candidate);
  the dashboard links to it only for candidates. `candidateService` centralises the
  API calls using `VITE_API_BASE_URL` and the stored token; `UserId` is never sent.

## Job & Organization Management (Member 3)

Member 3 adds the recruiter-facing recruitment module, layered on authentication and the
shared `Skill` table from Candidate Management. It further populates every layer:

- **Domain:** `Organization`, `Department`, `JobPosting`, `JobSkill` entities;
  `EmploymentType`, `WorkplaceType`, `JobStatus` enums; `NameNormalizer` (a
  general-purpose name normalizer, kept separate from `SkillNormalizer`).
- **Application/Service:** `OrganizationService` (uniqueness + reference-safe deletion)
  and `JobService` (ownership, lifecycle, shared-skill reuse, duplicate prevention),
  each behind an interface returning DTOs via small result types.
- **Infrastructure/Data-access:** a **specific** `IJobRepository` / `JobRepository`
  (no generic repository) for recruiter-owned and published-job queries. The
  `ApplicationDbContext` **is** the Unit of Work — no separate `UnitOfWork` abstraction;
  the service owns `SaveChangesAsync` while sharing the scoped context with the repository.
- **API/Controller:** `OrganizationsController` (any auth), `AdminOrganizationsController`
  (Administrator), `RecruiterJobsController` (Recruiter), `JobsController` (any auth). The
  recruiter id comes from the JWT via `ClaimsPrincipal.GetUserId()` — never the request body.
- **Database:** the `AddOrganizationsDepartmentsAndJobs` migration.

### Data model

- `Organization.NormalizedName` is unique; `Department (OrganizationId, NormalizedName)`
  is a composite unique index (same name allowed across organizations, not within one).
- `JobPosting` belongs to an organization, a department, and a recruiter
  (`CreatedByRecruiterId`). Deleting a referenced organization, department, or recruiter
  is **Restricted** — it never cascade-deletes jobs; organization/department deletion is
  reference-checked in the service and returns 409 rather than leaking an FK error.
- `JobSkill` is the many-to-many join to the shared `Skill` table with composite key
  `(JobPostingId, SkillId)`. Deleting a job **cascades** to its `JobSkill` rows; the
  `JobSkill → Skill` FK is **Restrict**, so replacing/removing a job skill never deletes
  the shared `Skill`. Enums persist as readable strings; experience has a 0–60 check,
  salaries `decimal(18,2)` with non-negative and min ≤ max check constraints.

### Lifecycle, ownership, and browsing

- Lifecycle: **Draft → Published → Closed**, with **Archived** as a soft-delete (the row
  is retained). Publishing requires ≥ 1 required skill and a future deadline when provided;
  invalid transitions return 409.
- Ownership is enforced on the backend; a recruiter can only act on their own jobs, and
  another recruiter's job is reported as **404** (never 403).
- Published-job browsing returns only `Published`, non-expired jobs, with filters and
  pagination (max page size 50).

### Frontend

- `/recruiter/jobs`, `/recruiter/jobs/new`, `/recruiter/jobs/:id/edit` are guarded by
  `RecruiterRoute` (authenticated **and** Recruiter); `/jobs` and `/jobs/:id` use
  `ProtectedRoute` (any authenticated user). Create/Edit share a reusable `JobForm`.
  `jobService` / `organizationService` centralise the API calls; role guards are UX only.

## Job Applications (Member 4)

Member 4 adds candidate applications and recruiter applicant management, layered on the
candidate profile and job lifecycle (Phase A backend + Phase B frontend).

- **Domain:** `JobApplication` and `ApplicationStatusHistory` entities; the
  `ApplicationStatus` enum (stored as a string). Navigations added to
  `CandidateProfile.Applications`, `JobPosting.Applications`, and
  `ApplicationUser.ApplicationStatusChanges` (authentication unchanged).
- **Application/Service:** `ApplicationService` holds ownership rules, the
  application preconditions (profile required; job Published and not expired), the
  status-transition matrix, and immutable history writes, behind `IApplicationService`.
- **Infrastructure/Data-access:** a **specific** `IApplicationRepository` /
  `ApplicationRepository` (no generic repository) for candidate-owned and
  recruiter-owned queries, duplicate detection, insertion, and tracked mutation loads.
  `ApplicationDbContext` remains the Unit of Work; the repository never calls SaveChanges.
- **API/Controller:** `CandidateApplicationsController` (Candidate) and
  `RecruiterApplicationsController` (Recruiter). Candidate/recruiter ids come from the
  JWT via `ClaimsPrincipal.GetUserId()`.
- **Database:** the `AddJobApplicationsAndStatusHistory` migration.

### Data model & rules

- A unique index on `(JobPostingId, CandidateProfileId)` enforces one application per
  candidate per job. `JobApplication → JobPosting` and `→ CandidateProfile` are
  **Restrict**; `ApplicationStatusHistory → JobApplication` is **Cascade** and
  `→ ApplicationUser` is **Restrict**.
- Applying creates `Submitted` and an initial history record (`null → Submitted`).
  Recruiter transitions: `Submitted → UnderReview/Rejected`,
  `UnderReview → Shortlisted/Rejected`, `Shortlisted → InterviewScheduled/Rejected`,
  `InterviewScheduled → Selected/Rejected`. `Selected`/`Rejected`/`Withdrawn` are
  terminal; recruiters can never set `Withdrawn` (only the candidate withdraws).
  Invalid transitions return 409. Every change appends immutable history.
- Ownership: candidates access only their own applications; recruiters access only
  applicants to jobs they created; cross-owner access is **404**.

### Frontend

- Candidates apply from `JobDetailsPage` (Apply shown to candidates only) via
  `/jobs/:jobId/apply`, and track/withdraw at `/candidate/applications[/:id]`
  (`CandidateRoute`). Recruiters manage applicants at
  `/recruiter/jobs/:jobId/applications` and `/recruiter/applications/:id`
  (`RecruiterRoute`), with a status-update control that offers only valid next statuses.
  A shared `ApplicationStatusTimeline` renders read-only history; `applicationService`
  centralises the calls and never sends candidate/recruiter ids. Role guards are UX only —
  the backend remains authoritative.

## Candidate Matching & Recommendations (Member 5)

Member 5 adds rule-based, explainable candidate-to-job matching — no AI/ML. Scores are
computed dynamically from existing data and never persisted (Phase A backend + Phase B
frontend).

- **Domain (calculated, non-EF):** `Domain/Matching/MatchScoreResult` and
  `SkillMatchResult`.
- **Strategy Pattern:** `Services/Matching/IMatchScoringStrategy` with the concrete
  `SkillExperienceMatchScoringStrategy` (Singleton — pure and stateless). Weights
  required = 3, preferred = 1; per skill, 70% presence + 30% experience adequacy; the
  final score is Σ actual ÷ Σ maximum contributions × 100, clamped and 2-decimal rounded.
  Matching keys on the shared `SkillId`.
- **Application/Service:** `MatchingService` loads source data via `IMatchingRepository`,
  delegates scoring, and applies deterministic ranking/filtering/pagination in memory
  (a computed score cannot be ordered in SQL). No writes.
- **Infrastructure/Data-access:** a **specific**, read-only `IMatchingRepository`
  (`AsNoTracking`, `CancellationToken`; database-supported filters applied before
  materialization; never calls `SaveChanges`).
- **API/Controller:** `MatchingController` (Candidate) exposes `GET /api/jobs/{jobId}/match`
  and `GET /api/candidates/me/recommendations`; `RecruiterMatchingController` (Recruiter)
  exposes `GET /api/recruiter/jobs/{jobId}/ranked-applications`. Identities come from the
  JWT; controllers return DTOs only.
- **No database changes:** no entities, no migration — matching persists nothing.

Ownership/visibility: only Published, non-expired jobs are candidate-matchable
(Draft/Closed/Archived/expired → 404); recommendations exclude jobs already applied to;
recruiters rank only their own jobs' applicants (cross-owner → 404).

**Frontend (Phase B):** `CandidateRecommendationsPage` (`/candidate/recommendations`) and
`JobMatchPage` (`/jobs/:jobId/match`) are Candidate-guarded; `RecruiterRankedApplicationsPage`
(`/recruiter/jobs/:jobId/ranked-applications`) is Recruiter-guarded. Reusable
`MatchScoreBadge` and `SkillMatchBreakdown` components present scores, required-skill
coverage, and matched/missing/experience-gap detail as labelled text (never colour alone,
no AI-confidence wording). `matchingService` centralises the calls; results are shown in
the backend-provided order (no client re-sort); scores are never sent from the client.

## Current limitations (through Candidate Matching)

Implemented so far: foundation (Stage 0), authentication (Stage 1), candidate
profile/skill management (Slice A), job/organization management (Member 3), job
applications (Member 4), and rule-based matching/recommendations/ranking (Member 5,
backend). The following remain intentionally **not** implemented:

- No **interview scheduling or interview entities**, and no hiring-manager evaluations
  — deferred to **Member 6** (`InterviewScheduled` is only an application status here).
- No AI/ML, embeddings, semantic search, notifications, analytics, or resume parsing
  (matching is rule-based and explainable — not AI).
- No resume upload/storage (deferred to **Slice B**).
- No administrator UI for organizations/departments; those mutations are
  Administrator-only via the API/Swagger for now.
- No role-specific portals beyond the Candidate profile area, the Recruiter job area, and
  authenticated job browsing.
- No refresh tokens, email confirmation, password reset, or account lockout flows.
- Service tests run on a real **SQLite** relational database; the Azure SQL migration and
  the runtime workflow are exercised where a database is reachable. No HTTP integration
  tests are claimed.
- HTTPS redirection is enforced outside the Development environment; in Development the
  API is reachable over plain HTTP to avoid dev-certificate friction for the local SPA
  (HTTPS remains available via Kestrel).
