# Member 6 — Interviews & Evaluations (Phase A1, backend)

This document describes the Interviews & Evaluations slice contributed by Member 6
(Phase A1, backend only). It builds on applications and application-status history and
reuses the existing shortlisting workflow — it does **not** introduce a second
application-status system.

## Interview data model

- An **`Interview`** is a scheduled round for a `JobApplication`, scheduled by a recruiter
  (`ScheduledByUserId`) and assigned to a hiring-manager **interviewer**
  (`InterviewerUserId`). It carries a `RoundNumber`, `Title`, `InterviewMode`
  (Online / InPerson / Phone), `ScheduledStartUtc`/`ScheduledEndUtc`, optional
  `Location` / `MeetingLink` / `Notes`, an `InterviewStatus`
  (Scheduled / Completed / Cancelled), and lifecycle timestamps.
- Constraints (entity + database): `Title` required ≤ 200; `RoundNumber ≥ 1`;
  `ScheduledEndUtc > ScheduledStartUtc`; `Location ≤ 500`, `MeetingLink ≤ 1000`,
  `Notes ≤ 2000`; **unique `(JobApplicationId, RoundNumber)`** — one interview per round
  per application. Delete behaviour: Interview → JobApplication / ScheduledBy /
  Interviewer are all **Restrict**. Indexes: `JobApplicationId`,
  `(InterviewerUserId, ScheduledStartUtc)`, `(Status, ScheduledStartUtc)`,
  `ScheduledByUserId`.

## Multiple interview rounds

An application may have several rounds, each with a distinct `RoundNumber` (enforced by
the unique index). The round number is fixed at creation and is not editable on update.

## Recruiter scheduling ownership

The recruiter id comes **only** from the JWT. A recruiter may schedule/read/update/cancel
interviews only for applications to jobs **they created**; another recruiter's
application or interview is reported as **404** (ownership is never disclosed).

## Hiring Manager assignment

The assigned interviewer must be an **active user in the HiringManager role** (verified
against Identity roles; locked-out users are rejected). Recruiters discover assignable
managers via `GET /api/recruiter/hiring-managers` (Recruiter-only), which returns a
minimal projection (user id, full name, email) with an optional search — no identity
security fields.

## Candidate interview visibility

Candidates see only their **own** interviews (resolved from the JWT). Candidate responses
carry enough to attend (mode, time, location or meeting link) but **never** include
evaluation content, internal recruiter notes, or internal user ids.

## Interview modes & validation

`Online` interviews require a `MeetingLink`; `InPerson` interviews require a `Location`;
`Phone` requires neither. At creation the start must be in the future and the end must be
after the start.

## Overlap prevention

The service rejects scheduling (and rescheduling) that would create an overlapping
**Scheduled** interview for the same **interviewer** or the same **application**.
Cancelled and Completed interviews do not block future scheduling.

## Application-status integration

When a recruiter schedules the **first** active interview for a **Shortlisted**
application, the application transitions to **InterviewScheduled** and an
`ApplicationStatusHistory` record (`Shortlisted → InterviewScheduled`,
`ChangedByUserId` = the recruiter) is written. The interview insert, application update
and history insert are committed **atomically in one transaction** (a single
`SaveChanges`; an explicit user transaction is intentionally avoided because the SQL
Server retrying execution strategy disallows it). Only `Shortlisted` or already
`InterviewScheduled` applications are schedulable — Submitted, UnderReview, Selected,
Rejected and Withdrawn are not — so scheduling never moves a terminal application back
into an active state. This reuses the existing status workflow (no second matrix).

## Interview cancellation

A recruiter may cancel only a **Scheduled** interview they own; Completed or
already-Cancelled interviews return **409**. Cancellation sets `Status = Cancelled` and
`CancelledAtUtc`, **retains the row**, and does **not** move the application backwards —
historical application status stays intact.

## Evaluation model, scores & recommendation

- An **`InterviewEvaluation`** records four category scores (**Technical, Communication,
  ProblemSolving, CultureFit**, each **1–5**), an `EvaluationRecommendation`
  (StrongHire / Hire / Neutral / NoHire / StrongNoHire), and optional Strengths (≤ 2000),
  Concerns (≤ 2000) and Comments (≤ 3000).
- **Unique `(InterviewId, EvaluatorUserId)`** — one evaluation per evaluator; the
  one-to-one Interview↔Evaluation relationship means one evaluation per interview.
  Delete behaviour: Evaluation → Interview **Cascade**, Evaluation → Evaluator **Restrict**.

### Dynamic average calculation

The overall/average score is **never stored or accepted from the client** — it is derived
from the four category scores and rounded to two decimals (`(T + C + P + F) / 4`).

## Evaluation privacy

- Only the **assigned** hiring manager may submit; another manager (or a recruiter or
  candidate reaching the service) receives **404**. The interview must not be Cancelled and
  its scheduled start must have passed; a duplicate submission returns **409**.
- Submitting an evaluation sets the interview to **Completed** (`CompletedAtUtc`) in one
  atomic `SaveChanges`. Evaluations are **not editable or deletable** through Phase A1 APIs.
- The **candidate never sees evaluation content**. The **recruiter that owns the job** may
  read the completed evaluation; the **submitting manager** may read their own. Submitting
  an evaluation does **not** auto-select or -reject the application — the recruiter keeps
  using the existing application-status workflow.

## REST endpoints

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET  | `/api/recruiter/hiring-managers` | Recruiter | 200 | 401/403 |
| POST | `/api/recruiter/applications/{applicationId}/interviews` | Recruiter | 201 | 400, 404, 409 |
| GET  | `/api/recruiter/applications/{applicationId}/interviews` | Recruiter | 200 | 404 |
| GET  | `/api/recruiter/interviews/{interviewId}` | Recruiter | 200 | 404 |
| PUT  | `/api/recruiter/interviews/{interviewId}` | Recruiter | 200 | 400, 404, 409 |
| PATCH| `/api/recruiter/interviews/{interviewId}/cancel` | Recruiter | 200 | 404, 409 |
| GET  | `/api/recruiter/interviews/{interviewId}/evaluation` | Recruiter | 200 | 404 |
| GET  | `/api/candidates/me/interviews` | Candidate | 200 | 401 |
| GET  | `/api/candidates/me/interviews/{interviewId}` | Candidate | 200 | 404 |
| GET  | `/api/hiring-manager/interviews` | HiringManager | 200 | 401 |
| GET  | `/api/hiring-manager/interviews/{interviewId}` | HiringManager | 200 | 404 |
| POST | `/api/hiring-manager/interviews/{interviewId}/evaluation` | HiringManager | 201 | 400, 404, 409 |
| GET  | `/api/hiring-manager/interviews/{interviewId}/evaluation` | HiringManager | 200 | 404 |

Controllers are thin: they return DTOs only, never query the DbContext, never compute the
average, never accept actor ids in bodies, and never expose database exceptions.
Specific repositories (`IInterviewRepository`, `IInterviewEvaluationRepository`) do the
data access (`AsNoTracking` reads, tracked mutation loads, `CancellationToken`, no
`SaveChanges`); `ApplicationDbContext` remains the Unit of Work.

## Migration

Migration **`AddInterviewsAndEvaluations`** (EF-generated, not hand-edited) creates
`Interviews` and `InterviewEvaluations` with the string-valued enum columns, max lengths,
check constraints (round ≥ 1, end > start, each score 1–5), the unique round/evaluator
indexes, the query indexes, and the Restrict/Cascade delete behaviours above. Applied to
Azure SQL; `has-pending-model-changes` reports none.

## Hiring-manager seeding

`DataSeeder` gained an opt-in `SeedHiringManagerAsync` (gated on `SeedHiringManager:Email`
+ `:Password` + `:FullName`, all present) that mirrors the admin/recruiter seeds: no
hardcoded credentials, never logs secrets, never recreates an existing account, assigns
only the HiringManager role, and leaves the other seeders unchanged.

## Tests

173 tests total (126 pre-existing + 47 new). Using a **real relational SQLite** database
(not EF InMemory): scheduling for own shortlisted application; Shortlisted →
InterviewScheduled with history; second round on an already-scheduled application;
non-schedulable statuses (Submitted/UnderReview/Selected/Rejected/Withdrawn) rejected;
cross-recruiter 404; interviewer must be a hiring manager; duplicate round, end-before-
start, mode-link/location, interviewer- and application-overlap rejected; cancelled
interviews don't block; candidate/hiring-manager/recruiter access scoping; update and
cancel rules; evaluation submission/completion/atomicity; average calculation; duplicate,
unassigned, recruiter, candidate, cancelled, before-start, out-of-range and
missing-recommendation cases; recruiter-owner evaluation visibility; the unique
application/round and interview/evaluator indexes; controller authorization metadata; and
string-enum serialization. Timestamps are controlled by the tests (no reliance on the
real clock).

## Security

Recruiter/candidate/hiring-manager identities come only from JWT claims. Recruiters
schedule/read only for their own jobs; candidates see only their interviews; hiring
managers see only assigned interviews; cross-owner access is 404. The evaluator id and the
average score are never accepted from request bodies; the average is derived; candidates
never see evaluation content; completed/cancelled interviews cannot be improperly mutated;
DTOs (not EF entities) are returned; database check constraints back the service
validation.

## Deferred

Member 6 **frontend**, general administrator user-management APIs, analytics
dashboards/APIs, a general audit-log entity/APIs, notifications, calendar/video
integration, offer letters, and background jobs are **out of scope** for Phase A1.
Administration, Analytics and Audit Logging are **Phase A2** (below); the frontend and
final verification are **Phase B**.

---

# Member 6 — Administration, Analytics & Audit Logging (Phase A2, backend)

Phase A2 adds administrator user management, on-demand analytics, and an append-only audit
log. It is **backend only**. It does **not** add user deletion, admin password
viewing/reset, impersonation, bulk import, private-data export, notifications, background
jobs, calendar/AI features, or any persisted analytics aggregates.

## Administrator user management

- **Listing/detail** — `GET /api/admin/users` supports a free-text search (full name or
  email, case-insensitive), a `role` filter, an `isActive` filter, and paging (page size
  capped at 50). `GET /api/admin/users/{userId}` returns one user. Responses are safe
  projections (`AdminUserView` → DTO): id, full name, email, roles, active/locked-out
  flags, created timestamp, and derived counts (has candidate profile, jobs created,
  interviews assigned). **No** Identity security fields (password hash, security/concurrency
  stamps, access-failed count) are ever exposed. Roles are fetched once per page — no N+1.
- **Activation/deactivation** — `PATCH /api/admin/users/{userId}/status` with
  `{ "isActive": false|true }` deactivates or reactivates through **ASP.NET Identity
  lockout**: deactivation sets `LockoutEnd` to a far-future sentinel
  (`DateTimeOffset.MaxValue`) and enables lockout; reactivation clears `LockoutEnd`. All
  lockout changes go through `UserManager` (never raw SQL on Identity tables).
- **Role management** — `PATCH /api/admin/users/{userId}/role` with `{ "role": "…" }`
  replaces the user's single business role via `RemoveFromRolesAsync` + `AddToRoleAsync`.
  Only known roles (`RoleNames.All`) are accepted; an unknown role → **400**. The operation
  is idempotent when the user already holds exactly that role. Candidate profiles, jobs, and
  recruitment history are untouched by a role change.
- **`GET /api/admin/roles`** returns each role with its current user count.

### Self- and last-admin protection

An administrator **cannot deactivate their own account** and **cannot remove their own
Administrator access** (both → **409**). The **last active administrator** cannot be
deactivated or demoted (→ **409**), so the platform can never be left without an active
admin. These checks run before the Identity mutation.

### Deactivated-login behaviour & the stateless-token limitation

`AuthService.LoginAsync` checks `IsLockedOutAsync` after the password check and rejects a
deactivated account with a dedicated `AccountDeactivated` code → **403**. Because JWTs are
**stateless**, a token issued *before* deactivation remains valid until it expires — the
platform does **not** implement immediate token revocation. This is a documented, tested
limitation, **not** a claim of instant revocation.

## Analytics (computed on demand, never persisted)

- **Admin overview** (`GET /api/admin/analytics/overview`) — platform totals: users
  (total/active/inactive), users by role, organizations, departments, jobs by status,
  applications by status, interviews by status, evaluations, and audit-log count.
- **Admin hiring funnel** (`GET /api/admin/analytics/hiring-funnel`) — current
  application-status counts (a **current-state** snapshot, not a time-series), with an
  optional `fromUtc`/`toUtc` range (inverted range → **400**).
- **Recruiter analytics** (`GET /api/recruiter/analytics/overview`,
  `GET /api/recruiter/analytics/jobs/{jobId}`) — the same shape but **scoped to the
  recruiter's own jobs** (recruiter id from the JWT). A job the recruiter does not own → **404**.

Every figure is a live database `Count`/`GroupBy` evaluated server-side (`AsNoTracking`);
**no aggregates are stored**. Status breakdowns use **fixed enum-ordered lists** so an
absent status deterministically reports `0` (no reliance on dictionary ordering), and an
empty database returns all-zero counts rather than gaps.

## Audit logging

- **Model** — `AuditLog`: `Id`, optional `ActorUserId` (+ `ActorUser` nav, FK
  `OnDelete = SetNull`), `Action`, `EntityType`, optional `EntityId`, `Description`,
  optional `MetadataJson`, and `CreatedAtUtc`. Columns are length-capped (action/entity
  ≤ 150, description ≤ 1000, metadata ≤ 4000) and four indexes support the search filters
  (timestamp; actor+timestamp; action+timestamp; entity type+id).
- **Append-only by design** — there is **no** update or delete API for audit rows, and no
  service method mutates an existing row. `AuditLogService` exposes only `Record` /
  `RecordAndSaveAsync` (write) and `SearchAsync` (read).
- **Covered events** — job create/update/publish/close/archive; application
  submit/withdraw/status-change; interview schedule/update/cancel; evaluation submit; and
  user deactivate/reactivate/role-change (`AuditActions` constants).
- **Atomicity** — business mutations call `Record()`, which **adds** the audit row to the
  shared `ApplicationDbContext`; it is then committed in the **same `SaveChanges`** as the
  business change (one transaction — nothing extra, and no audit row without its change).
  Identity operations save through `UserManager`, so administration uses
  `RecordAndSaveAsync` (record **after** the Identity op succeeds); there is no
  cross-store transaction between the Identity store and the audit table, which is
  acceptable for an audit trail.
- **Safe metadata** — metadata is a small string→string map serialized to JSON and capped
  at 4000 chars; only non-sensitive descriptors are recorded (e.g. old/new role names). No
  passwords, tokens, connection strings, or profile contents are ever written.
- **Search API** — `GET /api/admin/audit-logs` (Administrator-only) filters by actor,
  action, entity type, entity id, and `fromUtc`/`toUtc`, paged and ordered newest-first
  (`CreatedAtUtc` desc, then `Id` desc).

## Authorization

`/api/admin/*` requires the **Administrator** role; `/api/recruiter/analytics/*` requires
**Recruiter**. Non-privileged callers receive **403** and unauthenticated callers **401**
(verified at runtime and by controller authorization-metadata tests).

## Migration

Migration **`AddAuditLogs`** (EF-generated, not hand-edited) creates the `AuditLogs` table
with the string-valued enum-like columns, length caps, four query indexes, and the
`SetNull` actor FK. Applied to Azure SQL; `has-pending-model-changes` reports none.

## Tests

211 tests total (173 from Phase A1 + 38 new), on a **real relational SQLite** database with
a genuine `UserManager` (not EF InMemory, no mocking library): user search/filter/paging;
activate/deactivate via lockout and the deactivated-login block; role change and
unknown-role rejection; self-lockout, self-demotion, and last-active-administrator
protections; admin and recruiter analytics (including recruiter scoping and fixed
enum-order zero-fill); audit row creation for each covered event, append-only search,
action/entity/date filters, and metadata safety; and controller authorization metadata.
Existing Phase A1 service tests were updated to construct the audited services with a real
`AuditLogService` over the same context.

## Runtime verification (real Azure SQL)

All 30 HTTP checks passed against the live Azure SQL database: admin user listing/search/
role-filter; candidate→403 and no-token→401 on admin routes; deactivate → login blocked →
reactivate → login works; admin self-deactivation and self-demotion → 409; role change and
unknown-role → 400; admin overview and hiring funnel; recruiter overview, own-job analytics,
cross-recruiter job analytics → 404, and candidate→403; audit listing, action/date filters,
candidate→403; audit rows present for `UserDeactivated`, `UserRoleChanged`, and
`JobPublished`; and, across an API **restart**, audit rows persisted and analytics
reproduced identically. No secrets, tokens, or connection strings were printed during
verification.

## Deferred to Phase B

The **frontend** for administration/analytics/audit, plus the intentionally out-of-scope
items above (user deletion, password reset/impersonation, bulk import, private-data export,
persisted aggregates, immediate token revocation), remain deferred. This document does not
claim the Phase A2 frontend is complete.

---

# Member 6 — Frontend & final verification (Phase B)

Phase B adds the React/TypeScript frontend for every Phase A1/A2 backend capability and
runs the final cross-stack verification. It uses the existing conventions unchanged: the
shared `apiClient` (`apiRequest` + `ApiError`, base URL from `VITE_API_BASE_URL`), the JWT
from `tokenStorage`, the `useAuth` context, and the established page/card/button CSS. **No
new HTTP wrapper, UI framework, or state library was introduced.** Actor ids (recruiter,
candidate, evaluator, administrator) are never sent from the client — the backend derives
them from the JWT.

## Types & services

Four focused type modules mirror the backend DTOs in camelCase with the exact enum strings
(`InterviewMode` Online/InPerson/Phone; `InterviewStatus` Scheduled/Completed/Cancelled;
`EvaluationRecommendation` StrongHire/Hire/Neutral/NoHire/StrongNoHire):
`types/interview.ts`, `types/administration.ts`, `types/analytics.ts`, `types/audit.ts`.
Four services wrap the real endpoints on the shared client: `interviewService`,
`administrationService`, `analyticsService`, `auditService`. The audit service exposes
**search only** — deliberately no create/update/delete.

## Route guards & navigation

Existing `ProtectedRoute`/`CandidateRoute`/`RecruiterRoute` are reused; new
`HiringManagerRoute` and `AdminRoute` follow the same pattern (login redirect when
unauthenticated, an "unauthorized" panel otherwise). Guards are **UX only** — the backend
role authorization remains authoritative. `DashboardPage` shows role-appropriate links:
Candidate (profile, recommended jobs, applications, **My interviews**), Recruiter (manage
jobs, **Analytics**, browse), Hiring Manager (**Assigned interviews**), Administrator
(**User management**, **Platform analytics**, **Audit logs**, browse).

## Candidate interview UI

`/candidate/interviews` and `/candidate/interviews/:interviewId` (Candidate-only) list and
show the candidate's own interviews — job/organization, round, title, mode, schedule,
status, and the location or meeting link needed to attend. They **never** render evaluation
scores, recommendation, strengths, concerns, comments, recruiter notes, or internal user
ids (the candidate DTOs do not carry them, and the UI shows only attend-to-interview
fields).

## Recruiter interview UI

`/recruiter/applications/:applicationId/interviews` lists an owned application's interviews;
`…/interviews/new` schedules a round via a shared `InterviewForm`; `…/interviews/:id` shows
detail; `…/interviews/:id/edit` reschedules. The form picks a hiring manager from the secure
`GET /api/recruiter/hiring-managers` lookup (searchable), chooses Online/InPerson/Phone, and
enforces the same rules the backend validates (future start, end after start, meeting link
for Online, location for InPerson); server 400/404/409 messages (duplicate round, overlap,
not-eligible) surface inline. Edit/Cancel controls appear **only for Scheduled** interviews;
Completed/Cancelled are read-only. Cancellation confirms first. The owning recruiter sees
the submitted evaluation once available. Cross-recruiter access resolves to a safe 404
message. The recruiter application-details page gained an **Interviews** action. A minimal,
backward-compatible backend addition (`HiringManagerUserId` on the recruiter interview
detail DTO) lets the edit form pre-select the current interviewer.

## Hiring Manager evaluation UI

`/hiring-manager/interviews` (assigned only), `…/:id` (detail with the recruiter's notes and
the existing evaluation when present), and `…/:id/evaluate`. The evaluation form takes four
1–5 category scores, a recommendation, and optional strengths/concerns/comments at the
backend character limits. It collects **no evaluator id and no average** — the average is
computed by the server and shown on success. The page states that submitting does not
auto-select or -reject the application. Duplicate/too-early/validation errors surface from
the API.

## Administrator UI

- **Users** (`/admin/users`, `/admin/users/:userId`): search by name/email, filter by role
  and active/inactive, paginated. Details show only safe fields (role, active/locked-out,
  candidate-profile existence, jobs-created and interviews-assigned counts) — **never**
  Identity security properties. Activate/deactivate and role-change controls confirm before
  acting and surface the backend's **409** messages for self-deactivation, self-demotion,
  and last-active-administrator protection. Deactivation shows a clear note that a token
  already issued to the user may remain valid until it expires (no immediate revocation).
- **Platform analytics** (`/admin/analytics`): totals (users active/inactive, orgs,
  departments), users-by-role, jobs/applications/interviews by **current** status,
  evaluations, selected/rejected, recent audit activity, and the **current-status hiring
  funnel** — explicitly labelled as current status, never as historical conversion. Optional
  UTC date-range filter (inverted range → a clear message).
- **Audit logs** (`/admin/audit-logs`): newest-first table with filters (action, entity
  type, entity id, actor id, from/to UTC) and pagination. Safe metadata JSON is formatted as
  readable key/values. There are deliberately **no edit or delete controls**.

## Recruiter analytics UI

`/recruiter/analytics` and `/recruiter/analytics/jobs/:jobId` show only the recruiter's own
data: jobs by status, applications by current status, interview/evaluation counts, selected
candidates, and top jobs by application count (each linking to per-job analytics). A job the
recruiter does not own resolves to a safe **404** state. Recruiter job cards gained a **View
analytics** action.

## Accessibility & styling

Status and scores are conveyed by **text, not colour alone** (status badges carry labels;
scores read "n / 5"; funnel/breakdown bars are decorative `aria-hidden` with numeric
counts). All inputs use connected `<label htmlFor>`; meeting links have descriptive text;
tables collapse to labelled cards on small screens via `data-label`; loading, empty, error,
and success states are handled on every page. Styling extends the existing design system
(CSS variables, light/dark aware) — no new UI framework.

## Verification

- **Frontend:** `npm run lint` (oxlint) clean; `npm run build` (`tsc -b && vite build`)
  succeeds (96 modules).
- **Backend regression:** `dotnet build` 0 warnings/0 errors; **211 tests pass** (the one
  minimal DTO addition is covered by an assertion on the recruiter interview detail). No
  migration was required and `has-pending-model-changes` reports none.
- **Focused Azure SQL runtime (all passed):** candidate interview list 200; recruiter
  application interviews 200; hiring-manager assigned interviews 200; cross-owner interview
  404; candidate→evaluation 403; recruiter-owner→evaluation 200 (after a real
  schedule → wait → hiring-manager submit → 201 flow); admin users 200; candidate→admin
  users 403; admin analytics overview 200; admin hiring funnel 200; recruiter analytics
  overview 200; cross-recruiter job analytics 404; admin audit list 200; candidate→audit
  403; no-token→401. Across an API **restart**: the interview and its evaluation persisted
  (200/200), audit totals were unchanged, and analytics reproduced identically. No secrets,
  tokens, or connection strings were printed.
- **Browser:** interactive browser testing was **not performed** in this environment (no
  interactive browser available); it is not claimed. The production build compiling and the
  runtime API checks passing are the evidence provided.

## Still out of scope (unchanged)

Notifications/email, calendar and video-conference integration, user deletion, password
view/reset, impersonation, audit editing/deletion, persisted analytics aggregates, AI/ML,
offer-letter generation, background jobs, and immediate revocation of already-issued JWTs.
