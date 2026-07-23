# Member 3 — Job & Organization Management

This document describes the Job & Organization Management module contributed by
Member 3. It builds directly on authentication (Identity + JWT) and the shared
`Skill` table introduced by Candidate Management (Member 2).

## Organization and department model

- An **`Organization`** is a hiring company. `NormalizedName` (trimmed,
  whitespace-collapsed, upper-cased via `NameNormalizer`) has a **unique index**, so
  "Acme Corp" / "acme corp" / "  ACME  CORP " collapse to one record.
- A **`Department`** belongs to one organization. The pair
  `(OrganizationId, NormalizedName)` is **unique**, so the same department name may
  exist in different organizations but never twice within one.
- Organization and department **mutations are Administrator-only**; listing is
  available to any authenticated user. (A full admin UI is out of scope — mutations
  are exercised via Swagger for now.)
- `NameNormalizer` is a general-purpose name normalizer, deliberately kept separate
  from `SkillNormalizer` so skill-specific normalization is never conflated with
  unrelated domain names.

## Recruiter ownership

- A `JobPosting` records its owner in `CreatedByRecruiterId`, which is taken **only**
  from the JWT (`sub` claim, via `ClaimsPrincipal.GetUserId()`). Client request DTOs
  never contain a recruiter id.
- Every recruiter operation is scoped to that id. A recruiter can only list, read,
  update, publish, close, or archive **their own** jobs.
- Accessing another recruiter's job is always reported as **404 Not Found** —
  ownership is never disclosed via a 403. This is enforced in `JobService` (the query
  filters on both job id and recruiter id) and verified by unit tests and live runtime
  checks.

## Job lifecycle

```
Draft ──publish──▶ Published ──close──▶ Closed
  │                    │                   │
  └────────────────────┴───────────────────┴──▶ Archived (soft-delete)
```

- **Create** always produces a **Draft** owned by the caller.
- **Update** is allowed for **Draft** or **Published** jobs; Closed/Archived jobs
  return 409.
- **Publish** requires the job to be a Draft, to have **at least one required skill**,
  and — when an application deadline is provided — that the deadline is in the future.
  Publishing sets `Status = Published` and stamps `PublishedAtUtc`.
- **Close** applies only to a Published job; it sets `Status = Closed` and
  `ClosedAtUtc`.
- **Delete** is a **soft-delete**: `DELETE /api/recruiter/jobs/{id}` sets
  `Status = Archived` and **retains the row** (it is never physically removed).
- Invalid transitions (e.g. closing a draft, publishing an already-published job)
  return **409 Conflict**.

## Shared Skill relationship

- `JobSkill` is the join entity between `JobPosting` and the **shared** `Skill` table,
  carrying `MinimumProficiencyLevel`, `MinimumYearsExperience`, and `IsRequired`.
- Composite primary key `(JobPostingId, SkillId)` prevents a posting listing the same
  skill twice; duplicates within a single request are rejected **case-insensitively**.
- Skill names are normalized with the same `SkillNormalizer` candidates use, so a
  job's skills reuse the existing shared `Skill` records (case-insensitively) or create
  a new one when none exists.
- Delete behaviour: deleting a job **cascades** to its `JobSkill` rows; the
  `JobSkill → Skill` FK is **Restrict**, so replacing or removing a job's skill never
  deletes the shared `Skill`. Replacing a job's skill set removes and re-adds only the
  join rows.

## Specific Repository Pattern

- `IJobRepository` / `JobRepository` is a **job-specific** repository (there is no
  generic repository). It encapsulates the EF Core queries for recruiter-owned and
  published jobs, the tracked fetch used for updates, and job insertion.
- Read queries use `AsNoTracking`; the update path returns a tracked entity.
- Organization/department/skill lookups are not job concerns and stay in the services.

## ApplicationDbContext as Unit of Work

- `ApplicationDbContext` **is** the Unit of Work. EF Core's change tracker already
  provides atomic, transactional `SaveChanges`, so no separate generic `UnitOfWork`
  abstraction is introduced.
- `JobService` and `JobRepository` share the same scoped `ApplicationDbContext`
  instance; the **service** owns the `SaveChangesAsync` call. This decision is
  documented in the `IJobRepository` interface remarks.

## Backend endpoints

Enums are serialized/accepted as readable strings (e.g. `"FullTime"`, `"Published"`).

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET    | `/api/organizations` | any auth | 200 | 401 |
| GET    | `/api/organizations/{organizationId}/departments` | any auth | 200 | 404 (org missing) |
| POST   | `/api/admin/organizations` | Administrator | 201 | 400, 409 (dup name) |
| PUT    | `/api/admin/organizations/{id}` | Administrator | 200 | 404, 409 (dup name) |
| DELETE | `/api/admin/organizations/{id}` | Administrator | 204 | 404, 409 (in use) |
| POST   | `/api/admin/departments` | Administrator | 201 | 404 (org), 409 (dup) |
| PUT    | `/api/admin/departments/{id}` | Administrator | 200 | 404, 409 (dup) |
| DELETE | `/api/admin/departments/{id}` | Administrator | 204 | 404, 409 (in use) |
| GET    | `/api/recruiter/jobs` | Recruiter | 200 | 401, 403 |
| GET    | `/api/recruiter/jobs/{id}` | Recruiter | 200 | 404 (missing/other owner) |
| POST   | `/api/recruiter/jobs` | Recruiter | 201 | 400 (validation) |
| PUT    | `/api/recruiter/jobs/{id}` | Recruiter | 200 | 400, 404, 409 (bad state) |
| PATCH  | `/api/recruiter/jobs/{id}/publish` | Recruiter | 200 | 404, 409 |
| PATCH  | `/api/recruiter/jobs/{id}/close` | Recruiter | 200 | 404, 409 |
| DELETE | `/api/recruiter/jobs/{id}` | Recruiter | 204 (archived) | 404 |
| GET    | `/api/jobs` | any auth | 200 | 401 |
| GET    | `/api/jobs/{id}` | any auth | 200 | 404 (not published/expired) |

Published-job queries (`GET /api/jobs`, `GET /api/jobs/{id}`) return **only** jobs where
`Status == Published` **and** the application deadline is null or in the future. They
support `search`, `organizationId`, `departmentId`, `employmentType`, `workplaceType`,
and `maxYearsExperience` filters plus pagination (`page`, `pageSize`), with page size
capped at **50**.

## Frontend routes and workflow

| Route | Guard | Roles |
| ----- | ----- | ----- |
| `/recruiter/jobs` | `RecruiterRoute` | Recruiter |
| `/recruiter/jobs/new` | `RecruiterRoute` | Recruiter |
| `/recruiter/jobs/:id/edit` | `RecruiterRoute` | Recruiter |
| `/jobs` | `ProtectedRoute` | any authenticated |
| `/jobs/:id` | `ProtectedRoute` | any authenticated |

- **Recruiter**: `RecruiterJobsPage` lists the recruiter's own jobs with a status badge
  and Edit / Publish / Close / Archive actions (destructive actions confirm first, and
  the list refreshes after each action). `CreateJobPage` and `EditJobPage` share a
  reusable `JobForm` (organization → department dependent selects, all job fields, and
  a required-skills editor with add/remove, proficiency, min-experience, and a
  required/optional toggle). Client-side validation plus backend validation messages
  are shown.
- **Browsing**: `JobsPage` (any authenticated user) offers search + organization,
  department, employment-type, workplace-type, and max-experience filters, with
  pagination and loading/empty/error states. `JobDetailsPage` shows the full posting
  (including required and nice-to-have skills) and a non-interactive note —
  "Applications will be available in the next development stage." — **no Apply button**.
- The dashboard shows role-appropriate links: Candidates → Candidate profile + Browse
  jobs; Recruiters → Manage jobs + Browse jobs; Hiring Managers & Administrators →
  Browse jobs.
- All API calls live in `jobService.ts` / `organizationService.ts`, using the shared
  `apiClient`, `VITE_API_BASE_URL`, and the stored token. The recruiter id is never
  sent. Role route guards are **UX only** — backend authorization remains authoritative.

## Azure SQL migration

- Migration name: **`AddOrganizationsDepartmentsAndJobs`** (EF-generated, not
  hand-edited). It creates `Organizations`, `Departments`, `JobPostings`, and
  `JobSkills` with: the unique index on `Organizations.NormalizedName`; the composite
  unique index on `Departments (OrganizationId, NormalizedName)`; the composite
  `JobSkills` key; string-valued enum columns; `decimal(18,2)` salary precision; the
  0–60 experience and salary/range check constraints; and the delete behaviours below.
- Delete behaviours: Organization → Department, Organization → JobPosting,
  Department → JobPosting, and Recruiter → JobPosting are all **Restrict** (deleting a
  referenced organization/department/recruiter never cascade-deletes jobs);
  JobPosting → JobSkill is **Cascade**; JobSkill → Skill is **Restrict**.
- Applied to Azure SQL with `dotnet ef database update` against the configured
  `DefaultConnection` (a secret in user secrets/environment — never committed).

## Role authorization

- `OrganizationsController` — `[Authorize]` (any authenticated user).
- `AdminOrganizationsController` — `[Authorize(Roles = RoleNames.Administrator)]`.
- `RecruiterJobsController` — `[Authorize(Roles = RoleNames.Recruiter)]`.
- `JobsController` — `[Authorize]` (any authenticated user).

Authorization is enforced on the backend using the existing role constants; the
frontend route guards are convenience only.

## Optional recruiter seeding

`DataSeeder` can create a single Recruiter account when — and only when —
`SeedRecruiter:Email`, `SeedRecruiter:Password`, and `SeedRecruiter:FullName` are all
configured (via user secrets / environment). It never hardcodes credentials, never
overwrites an existing account's password, never logs secret values, and assigns
exactly the `Recruiter` role. This mirrors the existing opt-in administrator seeding.

## Automated tests

Tests (xUnit) use a **real SQLite relational database** (not EF InMemory) so unique
indexes, foreign keys, composite keys, check constraints, and delete behaviour are
genuinely exercised. Coverage includes: organization normalized uniqueness; department
name unique within an organization but allowed across organizations; recruiter creates
a Draft; the recruiter id comes from the authenticated context (not the request);
department must belong to the selected organization; duplicate job skills rejected
case-insensitively; existing shared `Skill` reused (no duplicate created); recruiter
updates own job; another recruiter's job returns NotFound; publishing requires a
required skill; publishing sets status and `PublishedAtUtc`; closing a published job;
invalid transitions return conflict; archived / closed / expired jobs excluded from
published search; search filters (employment type, max experience); pagination max of
50; replacing a `JobSkill` preserves the shared `Skill`; controller authorization
metadata (reflection); and DTO validation + enum-string serialization. These are
service-level tests — **no HTTP integration tests are claimed**.

## Runtime verification

The following was verified against **real Azure SQL** with a running API using an
Administrator, two Recruiters, and a registered Candidate (tokens/secrets never
displayed):

1. Admin creates organization → **201**; duplicate normalized name → **409**.
2. Admin creates department → **201**; duplicate in the same organization → **409**.
3. Recruiter 1 creates a draft job → **201**; lists own jobs → **200**.
4. Recruiter 2 requests / updates Recruiter 1's job → **404** (ownership not disclosed).
5. Recruiter 1 updates → **200**; publishes → **200**.
6. Candidate browses published jobs → **200**; opens details → **200**.
7. Candidate calling a recruiter endpoint → **403**; unauthenticated request → **401**.
8. Recruiter 1 closes the job → **200**; the closed job disappears from browse results.
9. After an API restart, the organization, department, and job **persist** (job still
   `Closed`).
10. Job skills reference the shared `Skills` table, and replacing a `JobSkill` (C# → Go)
    leaves the shared `C#` skill intact.

The frontend passes `oxlint`, `tsc`, and a production `vite build`, and every endpoint
it calls was verified directly against the API. Interactive in-browser click-through
was **not** performed in this environment.

## Applications deferred to Member 4

Job **applications** and everything downstream — application tracking, candidate
matching/ranking, recommendations, interviews, hiring-manager evaluations,
notifications, analytics, and AI functionality — are intentionally **out of scope** and
deferred to Member 4. The job details page shows a placeholder note instead of an Apply
button.

## Current limitations

- No application, tracking, matching, interview, evaluation, notification, analytics, or
  AI features.
- No administrator UI for organizations/departments; those mutations are Administrator-
  only via the API/Swagger for now.
- Published-job search is a case-insensitive contains match over title/description/
  location; `maxYearsExperience` returns jobs whose minimum required experience is at
  most the supplied value.
- Frontend role guards are UX only; backend authorization is authoritative.
- Automated tests run on a real **SQLite** relational database; Azure SQL migration and
  the runtime workflow are exercised where a database is reachable. No HTTP integration
  tests are claimed.
