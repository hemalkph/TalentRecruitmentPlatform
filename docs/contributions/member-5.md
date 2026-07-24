# Member 5 — Candidate Matching, Applicant Ranking & Job Recommendations

This document describes the matching module contributed by Member 5 (Phase A backend +
Phase B frontend). It reuses the existing shared `Skill` identity, the
`JobPosting`/`JobSkill` requirements, `CandidateProfile`/`CandidateSkill`, and
`JobApplication` data.

## Purpose

Help candidates find jobs they fit and help recruiters rank applicants — using a
**rule-based, weighted and explainable** algorithm. This is **not** artificial
intelligence: there is no machine learning, no model, no embeddings, and no semantic
search. Every score is a deterministic arithmetic function of the current source data,
and every result carries a human-readable explanation.

## Explainable, deterministic scoring

Scores are computed **dynamically** from current candidate skills and job requirements
and are **never persisted** — candidate skills, job requirements and applications change
over time, so a stored score would quickly be wrong. Given the same source data the
algorithm always produces the same score (verified reproducible across an API restart).

## Strategy Pattern

Scoring is pluggable behind `Services/Matching/IMatchScoringStrategy.cs`; the current
rule is `Services/Matching/SkillExperienceMatchScoringStrategy.cs`. A coordinating
`MatchingService` loads data via `IMatchingRepository`, calls the strategy, and applies
deterministic ranking/paging. (No factory is introduced for a single strategy.) The
strategy is a pure, stateless function registered as a **Singleton**; the repository and
service depend on the scoped `DbContext` and are **Scoped**.

## Scoring formula

Matching keys on the shared **`SkillId`** (never raw skill-name comparison). Each job
skill has an importance weight — **required = 3**, **preferred = 1** — and its weighted
contribution is split 70% presence / 30% experience:

- **Skill-present score**: 1 if the candidate has the skill (by `SkillId`), else 0.
- **Experience-adequacy score**: 0 if the candidate lacks the skill; 1 if the job skill
  has no positive minimum-years requirement; otherwise `min(candidateYears / requiredYears, 1)`.
- **Per-skill contribution** = `weight × (0.70 × presence + 0.30 × experienceAdequacy)`.
- **Final score** = `Σ actual contributions ÷ Σ maximum contributions × 100`.

Rules honoured: clamped to 0–100; rounded to two decimals (`AwayFromZero`); never NaN or
divide-by-zero; a job with **no** `JobSkill` requirements returns **0** with the summary
"No matching criteria available"; missing **required** skills are listed; preferred
skills are never treated as mandatory; exceeding the required years never grants more than
full credit. Because required skills carry weight 3 vs preferred weight 1, required
coverage moves the score more strongly than preferred coverage.

## Required vs preferred weighting & experience adequacy

`RequiredSkillCoveragePercentage` = required skills matched ÷ required skills total × 100
(100 when a job lists no required skills). Each skill's breakdown reports
`ExperienceAdequacyPercentage`, `ContributionPercentage` (its share of the final score),
and `IsExperienceRequirementMet`.

## Calculated (non-EF) models

`Domain/Matching/MatchScoreResult.cs` and `SkillMatchResult.cs` are calculated models —
not entities, never persisted. API responses are DTOs under `DTOs/Matching` and never
expose EF entities, password hashes, security stamps, JWT data, or candidate user ids.

## Candidate recommendations

`MatchingService.GetRecommendationsAsync` scores every Published, non-expired job the
candidate has **not** already applied to (re-application is blocked by the unique
application index, so any application — including withdrawn — excludes the job), applies
the requested filters, and returns a deterministic, paged ranking. Score 0 jobs may
appear unless excluded by `minScore`.

## Recruiter applicant ranking

`MatchingService.GetRankedApplicationsAsync` ranks the applications for one
**recruiter-owned** job (any status) by match score. Another recruiter's job — or a
missing job — returns **404**; ownership is never disclosed.

## Deterministic sorting

- **Recommendations**: score desc → required-skill coverage desc → published/created date
  desc → title asc → job id (final tie-break).
- **Ranked applications**: score desc → required-skill coverage desc → applied date asc →
  application id (final tie-break).

Score-based ranking cannot be expressed in SQL, so the repository applies all
database-supported filters (published/non-expired, not-applied, org, department,
employment/workplace type, search — and status for ranking) `AsNoTracking` before
materialization, and the service scores, filters by `minScore`, sorts and pages in memory.
No matching operation writes to the database.

## API endpoints

| Method | Route | Auth | Success | Notable failures |
| ------ | ----- | ---- | ------- | ---------------- |
| GET | `/api/jobs/{jobId}/match` | Candidate | 200 | 404 (not Published/expired), 409 (no profile) |
| GET | `/api/candidates/me/recommendations` | Candidate | 200 | 401 |
| GET | `/api/recruiter/jobs/{jobId}/ranked-applications` | Recruiter | 200 | 404 (not owner) |

`GET /api/jobs/{jobId}/match` returns a `JobMatchResponse` (score, required-skill
coverage, matched/total counts, missing required skills, per-skill breakdown, summary).
Recommendations and ranking return `PagedResponse<T>`. `RecommendationSearchRequest`
supports `minScore` (0–100), `search`, `organizationId`, `departmentId`,
`employmentType`, `workplaceType`, `page`, `pageSize`; `RankedApplicationSearchRequest`
supports `status`, `minScore`, `page`, `pageSize`. Page size is clamped to the system
maximum (50).

## Authorization & ownership

- Candidate/recruiter identity comes **only** from the JWT (`User.GetUserId()`).
- Only Published, non-expired jobs are candidate-matchable; Draft/Closed/Archived/expired
  behave as not found.
- Recruiters rank only their own jobs' applicants; cross-recruiter access is **404**.
- Controllers are thin: they return DTOs, never compute scores, never touch
  `ApplicationDbContext`, and never expose internal exceptions.

## Database / migration

No new entities and **no migration** — matching reads existing data and persists nothing.
`dotnet ef migrations has-pending-model-changes` reports no pending changes.

## Tests

126 tests total (88 pre-existing + 38 new). The scoring strategy is unit-tested directly
(perfect/zero match, required-vs-preferred influence, missing-required reporting, partial
/full/excess experience credit, zero-requirement credit, no-skills explanation, clamping,
two-decimal rounding, coverage). Service tests use a **real relational SQLite** database
(not EF InMemory): candidate identity from context, no-profile handling, Published-only
matching, Draft/Closed/Archived/expired → not found, recommendation inclusion/exclusion
(applied jobs), score-descending and deterministic ordering, minScore and pagination,
search/filters, own-skills-only results, recruiter ranking/ownership/status-filter, and
"no database writes" assertions. Controller authorization metadata and DTO-not-entity
checks are included.

## Azure verification

Verified over HTTP against real Azure SQL (secrets/tokens never displayed) with three
candidates (strong/partial/none), two recruiters, and Published Job A (2 required + 1
preferred), Job B (partial), Job C (weak), plus Draft/Closed/expired jobs: match 200 with
score/coverage/breakdown; missing required skills listed; Draft/Closed/expired → 404;
recommendations 200 (only Published, non-expired; applied job excluded after applying;
sorted by score descending; minScore and pagination applied); stronger candidate scores
higher and ranks above weaker; ranked response includes application status; cross-recruiter
→ 404; candidate → recruiter endpoint → 403; no token → 401; and after an API restart the
same persisted source data reproduces the identical score (100.00 → 100.00).

## Frontend (Phase B)

The React SPA now surfaces the matching workflow (plain CSS + the shared
`apiClient`/`tokenStorage`; no UI framework). All calls live in `matchingService.ts`;
identity and all scores/coverage come from the backend and are never sent from the client.

- **Candidate recommendation page** — `CandidateRecommendationsPage`
  (`/candidate/recommendations`, Candidate role) lists recommendation cards in the
  **backend-provided order** (no client re-sort): title, organization/department,
  employment/workplace type, match score, required-skill coverage, missing required
  skills, matched-skill summary, with links to the job and to the full match. Filters
  match the API exactly — search, minimum score, organization, department, employment
  type, workplace type — plus pagination, with loading/empty/error states.
- **Job-match explanation page** — `JobMatchPage` (`/jobs/:jobId/match`, Candidate role)
  shows the score, required-skill coverage, matched/total required and preferred counts,
  the human-readable summary, missing required skills, and a full per-skill breakdown,
  plus Back-to-details and Apply actions. It handles the 404 (unavailable job) and 409
  (missing candidate profile) states.
- **Recruiter ranking page** — `RecruiterRankedApplicationsPage`
  (`/recruiter/jobs/:jobId/ranked-applications`, Recruiter role) lists applicants in the
  backend-provided ranked order (no client-side ranking): candidate name/headline/
  location/experience, application status, applied date, score, coverage, missing skills,
  matched-skill summary, with status and minimum-score filters, pagination, an
  ownership-safe 404 state, and links to the existing applicant details.
- **Reusable components** — `MatchScoreBadge` (score + required-skill coverage, labelled
  text — never colour-only, no AI-confidence wording) and `SkillMatchBreakdown` (separates
  matched required, missing required and preferred skills, and surfaces experience gaps).
  `SkillId` is used only as a React key; no internal user ids are exposed.
- **Integration** — `JobDetailsPage` gains a candidate-only **View match** action beside
  Apply (hidden for Recruiter/HiringManager/Administrator); the candidate dashboard gains
  **Recommended jobs**; `RecruiterJobsPage` gains a **Rank applicants** action on each
  non-Draft job. All existing routes/guards are preserved.

### Match-score presentation & explanation

Scores and coverage are shown as explicit percentages with text labels ("Match score",
"Required-skill coverage"). Required vs preferred skills, and matched vs missing states,
are always labelled in words; experience gaps show "X of Y required years". The UI states
plainly that this is a **rule-based, weighted match — not an AI score**.

### Accessibility

Links/buttons have meaningful labels; score meaning is never conveyed by colour alone
(numeric text always present); required/preferred and matched/missing states include
visible text; form controls use connected `<label>`s; loading/error messages are plain
text with `role="alert"`; and card/stat layouts reflow to a single column on small screens.

## Not AI

The matching is **rule-based, weighted and explainable** — deterministic arithmetic over
skill identity and experience. There is no machine learning, model, embedding, semantic
search or resume parsing, and none is claimed.
