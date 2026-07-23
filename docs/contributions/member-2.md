# Member 2 — Candidate Management (Slice A)

This document describes the Candidate Management slice (Slice A) contributed by
Member 2. It builds directly on the authentication foundation (Identity + JWT).

## Candidate profile purpose

A candidate's professional profile captures the information recruiters will later
search and evaluate: a headline, professional summary, contact/location details,
total years of experience, highest education level, and a set of skills with
per-skill proficiency and experience. Slice A implements profile and skill
management for the signed-in candidate only.

## CandidateProfile ↔ ApplicationUser relationship

- One-to-one: each `ApplicationUser` may have **at most one** `CandidateProfile`.
- `CandidateProfile.UserId` is a foreign key to the identity user and has a
  **unique index**, so duplicate profiles are impossible at the database level.
- `ApplicationUser` gained an optional `CandidateProfile?` navigation only;
  authentication behaviour is unchanged.
- Deleting a user cascades to their profile (and its skill links).

## CandidateSkill many-to-many model

- `Skill` records are **shared** across all candidates.
- `CandidateSkill` is the join entity between `CandidateProfile` and `Skill`,
  carrying `ProficiencyLevel` and `YearsOfExperience`.
- Composite primary key `(CandidateProfileId, SkillId)` means a candidate cannot
  hold the same skill twice.
- Delete behaviour: removing a profile cascades to its `CandidateSkill` rows;
  the FK from `CandidateSkill` to `Skill` is **Restrict**, so removing a
  candidate's skill never deletes the shared `Skill`.

## Skill normalization

Skill names are normalized (`SkillNormalizer`): trimmed, internal whitespace
collapsed, and upper-cased to a `NormalizedName` that has a **unique index**.
"Java", "java", and "  java " therefore resolve to a single shared skill. Adding
a skill reuses the matching shared record case-insensitively, or creates one when
none exists. The original display casing is preserved in `Skill.Name`.

## Ownership security

- The authenticated user id is taken **only** from the JWT (`sub` claim, via
  `ClaimsPrincipal.GetUserId()`); request DTOs never contain a `UserId`.
- Every service operation is scoped to that user id, so one candidate can never
  read or modify another candidate's profile or skills.
- All candidate profile/skill endpoints require the **Candidate** role
  (`[Authorize(Roles = RoleNames.Candidate)]`); skill search requires any
  authenticated user. Authorization is enforced on the backend — not merely by
  frontend routing.

## New endpoints

| Method | Route                                | Auth       | Success | Failures |
| ------ | ------------------------------------ | ---------- | ------- | -------- |
| GET    | `/api/candidates/me/profile`         | Candidate  | 200     | 404 (no profile), 401, 403 |
| PUT    | `/api/candidates/me/profile`         | Candidate  | 200     | 400, 401, 403 |
| GET    | `/api/candidates/me/skills`          | Candidate  | 200     | 404 (no profile) |
| POST   | `/api/candidates/me/skills`          | Candidate  | 201     | 404 (no profile), 409 (duplicate) |
| PUT    | `/api/candidates/me/skills/{skillId}`| Candidate  | 200     | 404 |
| DELETE | `/api/candidates/me/skills/{skillId}`| Candidate  | 204     | 404 |
| GET    | `/api/skills?search=`                | Any auth   | 200     | 400 (search > 100 chars) |

Enums are serialized/accepted as readable strings (e.g. `"Intermediate"`).

## Migration

- Migration name: **`AddCandidateProfilesAndSkills`**.
- Creates `CandidateProfiles`, `Skills`, and `CandidateSkills` with the unique
  indexes, composite key, string-valued enum columns, and `YearsOfExperience`
  check constraints (0–60). Generated files are not hand-edited.

## Azure SQL persistence

Data persists to Azure SQL via EF Core (`Microsoft.EntityFrameworkCore.SqlServer`
with transient-fault retries). Apply the migration with `dotnet ef database update`
against the configured `DefaultConnection` (a secret in user secrets/environment —
never committed).

## Frontend profile workflow

- Route `/candidate/profile` requires authentication **and** the Candidate role
  (`CandidateRoute`); other roles see an unauthorized state.
- The dashboard shows a "Manage candidate profile" link only for candidates.
- The page loads the profile (empty state when none exists yet), saves it
  (create-or-update), and manages skills: add (with duplicate handling), inline
  edit of proficiency/years, and remove (with a confirmation prompt). Loading,
  validation, success, and API-error states are all handled.
- All candidate API calls live in `candidateService.ts`, using the shared API
  client, `VITE_API_BASE_URL`, and the stored token. `UserId` is never sent.

## Validation rules

- Backend DTO validation: required headline; max lengths matching the database
  (headline 150, summary 2000, phone 30, location 150, skill name 100);
  `YearsOfExperience` range 0–60; required, valid enum values; blank/whitespace
  skill names rejected. String values are trimmed in the service.
- The database independently enforces uniqueness (profile per user; normalized
  skill name) and the 0–60 check constraints.
- The frontend mirrors the key rules for immediate feedback.

## Tests

Automated tests (xUnit) use a **real SQLite relational database** (not EF
InMemory) so unique indexes, foreign keys, and delete behaviour are genuinely
exercised. Coverage includes: profile create; upsert updates instead of
duplicating; `YearsOfExperience` validation below 0 and above 60; add skill;
skill normalization (Java/java/whitespace collapse to one); duplicate skill
rejected; update proficiency; remove skill; removing a `CandidateSkill` preserves
the shared `Skill`; `UserId` uniqueness enforced; controller role authorization;
skill-search requires authentication; enum serialization/validation.

## Current limitations

- No resume upload or storage (deferred — see below).
- No recruiter/hiring-manager/administrator features, jobs, applications,
  matching, interviews, notifications, analytics, or AI integrations.
- Skill search is a simple case-insensitive contains match (max 20 results).
- `dotnet ef database update` and full HTTP CRUD against Azure SQL are run in an
  environment with a reachable database; they are not exercised where no database
  is available.

## Resume management deferred to Slice B

Resume upload, storage, parsing, and any file-handling concerns are intentionally
**out of scope for Slice A** and are planned for Slice B.
