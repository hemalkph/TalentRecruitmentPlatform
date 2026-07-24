using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Matching;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.DTOs.Matching;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;
using TalentRecruitment.API.Services.Matching;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Coordinates candidate-to-job matching. Loads source data via
/// <see cref="IMatchingRepository"/>, delegates scoring to the pluggable
/// <see cref="IMatchScoringStrategy"/>, and applies deterministic ranking, filtering
/// and pagination in memory (a computed score cannot be ordered in SQL). No method
/// writes to the database.
/// </summary>
public class MatchingService : IMatchingService
{
    private const int MaxPageSize = 50;

    private readonly IMatchingRepository _repository;
    private readonly IMatchScoringStrategy _scoring;

    public MatchingService(IMatchingRepository repository, IMatchScoringStrategy scoring)
    {
        _repository = repository;
        _scoring = scoring;
    }

    public async Task<MatchResult<JobMatchResponse>> GetJobMatchAsync(
        Guid candidateUserId, Guid jobId, CancellationToken cancellationToken)
    {
        var profile = await _repository.GetCandidateProfileWithSkillsAsync(candidateUserId, cancellationToken);
        if (profile is null)
        {
            return MatchResult<JobMatchResponse>.Fail(
                MatchError.ProfileRequired, "Create a candidate profile before requesting a match.");
        }

        var job = await _repository.GetPublishedJobWithRequirementsAsync(jobId, DateTime.UtcNow, cancellationToken);
        if (job is null)
        {
            return MatchResult<JobMatchResponse>.Fail(MatchError.NotFound);
        }

        var match = _scoring.Score(ToRequirements(job), ToCandidateSkills(profile));
        return MatchResult<JobMatchResponse>.Ok(MapJobMatch(job, match));
    }

    public async Task<PagedResponse<JobRecommendationListItemResponse>> GetRecommendationsAsync(
        Guid candidateUserId, RecommendationSearchRequest request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);

        var profile = await _repository.GetCandidateProfileWithSkillsAsync(candidateUserId, cancellationToken);
        if (profile is null)
        {
            return new PagedResponse<JobRecommendationListItemResponse> { Page = page, PageSize = pageSize };
        }

        var candidateSkills = ToCandidateSkills(profile);
        var jobs = await _repository.GetRecommendationJobsAsync(profile.Id, request, DateTime.UtcNow, cancellationToken);

        var scored = jobs
            .Select(job => (Job: job, Match: _scoring.Score(ToRequirements(job), candidateSkills)))
            .Where(x => request.MinScore is not { } min || x.Match.Score >= min)
            // Deterministic ordering: score, then required coverage, then recency, then title.
            .OrderByDescending(x => x.Match.Score)
            .ThenByDescending(x => x.Match.RequiredSkillCoveragePercentage)
            .ThenByDescending(x => x.Job.PublishedAtUtc ?? x.Job.CreatedAtUtc)
            .ThenBy(x => x.Job.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Job.Id)
            .ToList();

        var items = scored
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapRecommendation(x.Job, x.Match))
            .ToList();

        return new PagedResponse<JobRecommendationListItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = scored.Count,
        };
    }

    public async Task<MatchResult<PagedResponse<RankedApplicationListItemResponse>>> GetRankedApplicationsAsync(
        Guid recruiterId, Guid jobId, RankedApplicationSearchRequest request, CancellationToken cancellationToken)
    {
        var job = await _repository.GetRecruiterJobWithRequirementsAsync(jobId, recruiterId, cancellationToken);
        if (job is null)
        {
            // Missing job or another recruiter's job ⇒ 404.
            return MatchResult<PagedResponse<RankedApplicationListItemResponse>>.Fail(MatchError.NotFound);
        }

        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);
        var requirements = ToRequirements(job);
        var applications = await _repository.GetJobApplicationsWithCandidateSkillsAsync(jobId, request.Status, cancellationToken);

        var scored = applications
            .Select(app => (App: app, Match: _scoring.Score(requirements, ToCandidateSkills(app.CandidateProfile))))
            .Where(x => request.MinScore is not { } min || x.Match.Score >= min)
            // Deterministic ordering: score, then required coverage, then earliest applied, then id.
            .OrderByDescending(x => x.Match.Score)
            .ThenByDescending(x => x.Match.RequiredSkillCoveragePercentage)
            .ThenBy(x => x.App.AppliedAtUtc)
            .ThenBy(x => x.App.Id)
            .ToList();

        var items = scored
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapRanked(x.App, x.Match))
            .ToList();

        return MatchResult<PagedResponse<RankedApplicationListItemResponse>>.Ok(
            new PagedResponse<RankedApplicationListItemResponse>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = scored.Count,
            });
    }

    // --- helpers -----------------------------------------------------------

    private static (int Page, int PageSize) ClampPaging(int page, int pageSize) =>
        (page < 1 ? 1 : page, pageSize < 1 ? 1 : Math.Min(pageSize, MaxPageSize));

    private static IReadOnlyCollection<JobSkillRequirement> ToRequirements(JobPosting job) =>
        job.JobSkills
            .Select(js => new JobSkillRequirement(js.SkillId, js.Skill?.Name ?? string.Empty, js.IsRequired, js.MinimumYearsExperience))
            .ToList();

    private static IReadOnlyCollection<CandidateSkillInfo> ToCandidateSkills(CandidateProfile profile) =>
        profile.CandidateSkills
            .Select(cs => new CandidateSkillInfo(cs.SkillId, cs.YearsOfExperience))
            .ToList();

    private static string MatchedSummary(MatchScoreResult match) =>
        $"{match.RequiredSkillsMatched}/{match.RequiredSkillsTotal} required, " +
        $"{match.PreferredSkillsMatched}/{match.PreferredSkillsTotal} preferred";

    private static JobMatchResponse MapJobMatch(JobPosting job, MatchScoreResult match) => new()
    {
        JobPostingId = job.Id,
        JobTitle = job.Title,
        OrganizationName = job.Organization?.Name ?? string.Empty,
        DepartmentName = job.Department?.Name ?? string.Empty,
        Score = match.Score,
        RequiredSkillCoveragePercentage = match.RequiredSkillCoveragePercentage,
        RequiredSkillsMatched = match.RequiredSkillsMatched,
        RequiredSkillsTotal = match.RequiredSkillsTotal,
        PreferredSkillsMatched = match.PreferredSkillsMatched,
        PreferredSkillsTotal = match.PreferredSkillsTotal,
        MissingRequiredSkills = match.MissingRequiredSkills.ToList(),
        SkillBreakdown = match.SkillMatches.Select(MapBreakdown).ToList(),
        Summary = match.Summary,
    };

    private static SkillMatchBreakdownResponse MapBreakdown(SkillMatchResult s) => new()
    {
        SkillId = s.SkillId,
        SkillName = s.SkillName,
        IsRequired = s.IsRequired,
        CandidateHasSkill = s.CandidateHasSkill,
        CandidateYearsExperience = s.CandidateYearsExperience,
        RequiredYearsExperience = s.RequiredYearsExperience,
        ExperienceAdequacyPercentage = s.ExperienceAdequacyPercentage,
        ContributionPercentage = s.ContributionPercentage,
        IsExperienceRequirementMet = s.IsExperienceRequirementMet,
    };

    private static JobRecommendationListItemResponse MapRecommendation(JobPosting job, MatchScoreResult match) => new()
    {
        JobPostingId = job.Id,
        JobTitle = job.Title,
        OrganizationName = job.Organization?.Name ?? string.Empty,
        DepartmentName = job.Department?.Name ?? string.Empty,
        Location = job.Location,
        EmploymentType = job.EmploymentType,
        WorkplaceType = job.WorkplaceType,
        Score = match.Score,
        RequiredSkillCoveragePercentage = match.RequiredSkillCoveragePercentage,
        MissingRequiredSkills = match.MissingRequiredSkills.ToList(),
        MatchedSkillSummary = MatchedSummary(match),
        ApplicationDeadlineUtc = job.ApplicationDeadlineUtc,
        PublishedAtUtc = job.PublishedAtUtc,
        CreatedAtUtc = job.CreatedAtUtc,
    };

    private static RankedApplicationListItemResponse MapRanked(JobApplication app, MatchScoreResult match) => new()
    {
        ApplicationId = app.Id,
        CandidateProfileId = app.CandidateProfileId,
        CandidateName = app.CandidateProfile?.User?.FullName ?? string.Empty,
        CandidateHeadline = app.CandidateProfile?.Headline ?? string.Empty,
        CandidateLocation = app.CandidateProfile?.Location ?? string.Empty,
        CandidateYearsOfExperience = app.CandidateProfile?.YearsOfExperience ?? 0,
        Status = app.Status,
        AppliedAtUtc = app.AppliedAtUtc,
        Score = match.Score,
        RequiredSkillCoveragePercentage = match.RequiredSkillCoveragePercentage,
        MissingRequiredSkills = match.MissingRequiredSkills.ToList(),
        MatchedSkillSummary = MatchedSummary(match),
    };
}
