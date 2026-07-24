# Member 4 — Job Applications & Application Status Tracking

This document describes the Job Applications module contributed by Member 4
(Phase A backend + Phase B frontend). It builds on Candidate Management (the
`CandidateProfile`) and Job & Organization Management (the `JobPosting` lifecycle).

## Application data model

- A **`JobApplication`** links a `JobPosting` to a `CandidateProfile`, carrying an
  optional cover letter (max 3000), an `ApplicationStatus`, and timestamps
  (`AppliedAtUtc`, `UpdatedAtUtc`, `WithdrawnAtUtc`).
- An **`ApplicationStatusHistory`** is an immutable audit record of a single status
  change: `FromStatus` (null for the initial submission), `ToStatus`,
  `ChangedByUserId` (the JWT user that made the change), an optional `Note`
  (max 1000), and `ChangedAtUtc`.
- `ApplicationStatus` (stored as a readable string in the DB and JSON): `Submitted`,
  `UnderReview`, `Shortlisted`, `InterviewScheduled`, `Selected`, `Rejected`,
  `Withdrawn`.
- Delete behaviour: `JobApplication → JobPosting` and `JobApplication → CandidateProfile`
  are **Restrict** (applications are never cascade-deleted with a job or profile);
  `ApplicationStatusHistory → JobApplication` is **Cascade**;
  `ApplicationStatusHistory → ApplicationUser` is **Restrict**. Indexes exist on
  application status, candidate profile, job posting, and on
  `(JobApplicationId, ChangedAtUtc)` for chronological history lookups.

## Unique candidate/job constraint

A **unique index** on `(JobPostingId, CandidateProfileId)` guarantees a candidate can
apply to a given job **at most once**. The service checks for an existing application
first (returning 409), and the unique index independently guards against a race — a
duplicate insert is caught and also reported as 409.

## Candidate ownership

- The candidate's identity comes **only** from the JWT (`sub` claim, via
  `ClaimsPrincipal.GetUserId()`); no candidate id is accepted in any request body.
- The candidate must have a `CandidateProfile` to apply.
- Every candidate operation is scoped to that candidate's profile — a candidate can
  only list, read, or withdraw **their own** applications. Another candidate's
  application is reported as **404**.

## Recruiter ownership

- The recruiter identity comes only from the JWT.
- Recruiters may list/read/update applications **only for jobs they created** (the
  query joins on `JobPosting.CreatedByRecruiterId`). A missing job, or another
  recruiter's job/application, is reported as **404** — ownership is never disclosed
  via a 403.

## Status transition matrix

Applying creates status `Submitted` and writes an initial history record
(`FromStatus = null`, `ToStatus = Submitted`). Allowed recruiter-driven transitions:

| From | Allowed To |
| ---- | ---------- |
| Submitted | UnderReview, Rejected |
| UnderReview | Shortlisted, Rejected |
| Shortlisted | InterviewScheduled, Rejected |
| InterviewScheduled | Selected, Rejected |

- **Selected**, **Rejected**, and **Withdrawn** are terminal (no further transitions).
- **Recruiters can never set `Withdrawn`** — only the candidate may withdraw.
- **Withdrawal** (candidate only) is allowed from any non-terminal status; it sets
  `Withdrawn` + `WithdrawnAtUtc`.
- Any invalid transition returns **409 Conflict**.

## Status-history tracking

Every status change — submission, withdrawal, and each recruiter transition — appends
an immutable `ApplicationStatusHistory` row recording the from/to statuses, the JWT
user id that made the change, an optional note, and the UTC timestamp. History is
returned in chronological order (`ChangedAtUtc` ascending) and is never modified or
deleted through the APIs.

## REST endpoints

Enums are serialized/accepted as readable strings (e.g. `"UnderReview"`). Candidate
and recruiter ids always come from the JWT; ids that come from the route or token are
never accepted in request bodies.

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| POST   | `/api/jobs/{jobId}/applications` | Candidate | 201 | 400 (no profile), 404 (job not open), 409 (duplicate) |
| GET    | `/api/candidates/me/applications` | Candidate | 200 | 401 |
| GET    | `/api/candidates/me/applications/{applicationId}` | Candidate | 200 | 404 |
| PATCH  | `/api/candidates/me/applications/{applicationId}/withdraw` | Candidate | 200 | 404, 409 (terminal) |
| GET    | `/api/recruiter/jobs/{jobId}/applications` | Recruiter | 200 | 404 (not owner) |
| GET    | `/api/recruiter/applications/{applicationId}` | Recruiter | 200 | 404 |
| PATCH  | `/api/recruiter/applications/{applicationId}/status` | Recruiter | 200 | 404, 409 (invalid transition) |

Listing endpoints support an optional `status` filter and pagination (`page`,
`pageSize`, max page size 50).

## Repository pattern & Unit of Work

`IApplicationRepository` / `ApplicationRepository` is a **specific** repository (no
generic repository). It encapsulates the candidate-owned and recruiter-owned queries,
duplicate detection, insertion, and the tracked loads used for mutation. Read queries
use `AsNoTracking`; mutation loads are tracked and include status history. The
repository **never** calls `SaveChanges` — `ApplicationDbContext` is the Unit of Work
and `ApplicationService` owns the save, sharing the same scoped context instance.

## Migration

Migration **`AddJobApplicationsAndStatusHistory`** (EF-generated, not hand-edited)
creates `JobApplications` and `ApplicationStatusHistories` with: string-valued status
columns; the unique `(JobPostingId, CandidateProfileId)` index; status/candidate/job
and `(JobApplicationId, ChangedAtUtc)` indexes; and the Restrict/Cascade delete
behaviours above. Applied to Azure SQL with `dotnet ef database update` against the
configured `DefaultConnection` (a secret — never committed or printed).

## Tests

Tests use a **real relational SQLite database** (not EF InMemory) so unique indexes,
foreign keys, and delete behaviour are genuinely enforced. Coverage includes: applying
to a published job; created as `Submitted` with an initial history record; candidate
id/profile taken from the authenticated context; no-profile, Draft, Closed, Archived,
and expired jobs rejected; duplicate rejected; candidate lists/reads only their own;
cross-candidate access is 404; withdrawal of an eligible application (with history) and
terminal applications blocked; recruiter lists applicants only for their own job and
gets 404 for another recruiter's; the full valid transition chain
(Submitted→UnderReview→Shortlisted→InterviewScheduled→Selected); invalid transitions
and recruiter-set `Withdrawn` rejected; history records the recruiter user id and is
chronological; the unique candidate/job index enforced at the database; controller
authorization metadata; DTO validation + string-enum serialization; and that shared
entities (job, profile, user) are preserved. These are service-level tests — **no HTTP
integration tests are claimed**.

## Security

- Candidate and recruiter ids come **only** from JWT claims; never from request bodies.
- Candidates see only their own applications; recruiters see only applicants to their
  own jobs; cross-recruiter access returns **404**.
- Candidates cannot choose an application status (they may only apply and withdraw);
  recruiters cannot set `Withdrawn`; invalid transitions are rejected.
- Status-history records are append-only and cannot be modified through the APIs.
- Controllers return DTOs, never EF entities; database exceptions are not exposed.

## Frontend (Phase B)

The React SPA now covers the full application workflow (plain CSS + the shared
`apiClient`/`tokenStorage`; no UI framework). All calls live in `applicationService.ts`;
candidate/recruiter ids are never sent.

- **Candidate application** — `JobDetailsPage` shows an **Apply** action to candidates
  only (hidden for Recruiter/HiringManager/Administrator; the details page only ever
  shows Published, open jobs). `ApplyToJobPage` (`/jobs/:jobId/apply`) offers an optional
  cover letter with a 3000-character counter and maps 409 (duplicate) / 400 (missing
  profile) to clear messages.
- **Candidate tracking** — `CandidateApplicationsPage` (`/candidate/applications`) lists
  the candidate's own applications with a status badge, applied/updated dates, a status
  filter, and pagination. `CandidateApplicationDetailsPage` shows the job, cover letter,
  a chronological **status-history timeline**, and a **Withdraw** action that appears only
  for non-terminal applications, confirms first, refreshes after success, and handles 409.
- **Recruiter applicant management** — `RecruiterJobsPage` gains a **View applicants**
  action on each non-Draft job. `RecruiterJobApplicationsPage`
  (`/recruiter/jobs/:jobId/applications`) lists applicants (name, headline, status,
  applied date) with a status filter and pagination and an ownership-safe 404 state.
  `RecruiterApplicationDetailsPage` shows candidate info, cover letter, the timeline, and
  a **status-update** control that offers only the valid next statuses per the transition
  matrix (never `Withdrawn`); the backend remains authoritative and a rejected transition
  shows the 409 message.
- **Routing/guards** — candidate application routes use `CandidateRoute`; recruiter
  applicant routes use `RecruiterRoute` (unchanged auth-only `ProtectedRoute` preserved).
  The dashboard shows **My applications** to candidates. A reusable
  `ApplicationStatusTimeline` component renders history without exposing user ids.

Interactive in-browser click-through was **not** performed in this environment; the
frontend passes `oxlint`, `tsc`, and a production `vite build`, and every endpoint it
calls was verified directly against the live Azure-SQL API (see below).

## Runtime verification (Phase B, real Azure SQL)

Verified end-to-end over HTTP against Azure SQL with an Administrator, Recruiter 1,
Recruiter 2, and two candidates (each with a profile), and two Published jobs owned by
Recruiter 1 (secrets/tokens never displayed):

1. Candidate 1 apply → **201**; duplicate → **409**; list own → **200**; open own → **200**.
2. Candidate 2 opens Candidate 1's application → **404**.
3. Candidate 1 withdraw → **200** (a `Withdrawn` history record is written); withdraw
   again → **409**.
4. Candidate 1 applies to Job 2 → **201**; Recruiter 1 lists applicants → **200**;
   Recruiter 2 requests Recruiter 1's application → **404**.
5. Recruiter 1 transitions `Submitted → UnderReview → Shortlisted → InterviewScheduled →
   Selected` → **200** each; `Selected → Rejected` → **409**; setting `Withdrawn` → **409**.
6. History is chronological (`Submitted, UnderReview, Shortlisted, InterviewScheduled,
   Selected`). No token → **401**; wrong role → **403**.
7. After stopping and restarting the API, the application and its full history **persist**
   in Azure SQL (status still `Selected`).

## Interviews deferred to Member 6

Interview scheduling and interview entities, hiring-manager evaluations, candidate
matching/ranking, recommendations, notifications, analytics, AI, and resume parsing are
**out of scope**. `InterviewScheduled` is only an application status here — interview
management itself is deferred to **Member 6**.
