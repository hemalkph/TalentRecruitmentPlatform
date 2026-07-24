using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Applications;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Candidate application tracking and recruiter applicant management. Ownership,
/// application preconditions, the status-transition matrix, and immutable status
/// history all live here. Application persistence goes through
/// <see cref="IApplicationRepository"/>; the shared <see cref="ApplicationDbContext"/>
/// is the Unit of Work and is also used for job/profile lookups and SaveChanges.
/// </summary>
public class ApplicationService : IApplicationService
{
    private const int MaxPageSize = 50;

    /// <summary>Allowed recruiter-driven transitions. Selected/Rejected/Withdrawn are terminal.</summary>
    private static readonly IReadOnlyDictionary<ApplicationStatus, ApplicationStatus[]> RecruiterTransitions =
        new Dictionary<ApplicationStatus, ApplicationStatus[]>
        {
            [ApplicationStatus.Submitted] = new[] { ApplicationStatus.UnderReview, ApplicationStatus.Rejected },
            [ApplicationStatus.UnderReview] = new[] { ApplicationStatus.Shortlisted, ApplicationStatus.Rejected },
            [ApplicationStatus.Shortlisted] = new[] { ApplicationStatus.InterviewScheduled, ApplicationStatus.Rejected },
            [ApplicationStatus.InterviewScheduled] = new[] { ApplicationStatus.Selected, ApplicationStatus.Rejected },
        };

    private static readonly ApplicationStatus[] TerminalStatuses =
        { ApplicationStatus.Selected, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn };

    private readonly IApplicationRepository _applications;
    private readonly ApplicationDbContext _db;
    private readonly IAuditLogService _auditLog;

    public ApplicationService(IApplicationRepository applications, ApplicationDbContext db, IAuditLogService auditLog)
    {
        _applications = applications;
        _db = db;
        _auditLog = auditLog;
    }

    public async Task<ApplicationResult<CandidateApplicationDetailsResponse>> ApplyToJobAsync(
        Guid candidateUserId, Guid jobId, ApplyToJobRequest request)
    {
        var profile = await _db.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == candidateUserId);
        if (profile is null)
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(
                ApplicationError.ProfileRequired, "Create a candidate profile before applying.");
        }

        var job = await _db.JobPostings.FirstOrDefaultAsync(j => j.Id == jobId);
        // Draft, Closed, Archived, expired, or missing jobs all behave as "not available".
        if (job is null
            || job.Status != JobStatus.Published
            || (job.ApplicationDeadlineUtc is { } deadline && deadline <= DateTime.UtcNow))
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(
                ApplicationError.JobNotAvailable, "This job is not open for applications.");
        }

        if (await _applications.ExistsAsync(jobId, profile.Id))
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(
                ApplicationError.Duplicate, "You have already applied to this job.");
        }

        var now = DateTime.UtcNow;
        var application = new JobApplication
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobId,
            CandidateProfileId = profile.Id,
            CoverLetter = string.IsNullOrWhiteSpace(request.CoverLetter) ? null : request.CoverLetter.Trim(),
            Status = ApplicationStatus.Submitted,
            AppliedAtUtc = now,
            UpdatedAtUtc = now
        };
        application.StatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            JobApplicationId = application.Id,
            FromStatus = null,
            ToStatus = ApplicationStatus.Submitted,
            ChangedByUserId = candidateUserId,
            ChangedAtUtc = now
        });

        _applications.AddApplication(application);
        _auditLog.Record(candidateUserId, AuditActions.ApplicationSubmitted, AuditEntityTypes.Application, application.Id,
            "Submitted a job application.", new Dictionary<string, string?> { ["status"] = ApplicationStatus.Submitted.ToString() });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // The unique (JobPostingId, CandidateProfileId) index also guards against a race.
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(
                ApplicationError.Duplicate, "You have already applied to this job.");
        }

        var created = await _applications.GetCandidateApplicationAsync(application.Id, profile.Id);
        return ApplicationResult<CandidateApplicationDetailsResponse>.Ok(MapCandidateDetails(created!));
    }

    public async Task<PagedResponse<CandidateApplicationListItemResponse>> GetCandidateApplicationsAsync(
        Guid candidateUserId, ApplicationSearchRequest request)
    {
        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);

        var profile = await _db.CandidateProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == candidateUserId);
        if (profile is null)
        {
            // No profile ⇒ no applications yet.
            return new PagedResponse<CandidateApplicationListItemResponse> { Page = page, PageSize = pageSize };
        }

        var (items, totalCount) =
            await _applications.GetCandidateApplicationsAsync(profile.Id, request.Status, page, pageSize);

        return new PagedResponse<CandidateApplicationListItemResponse>
        {
            Items = items.Select(MapCandidateListItem).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ApplicationResult<CandidateApplicationDetailsResponse>> GetCandidateApplicationAsync(
        Guid candidateUserId, Guid applicationId)
    {
        var profile = await _db.CandidateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == candidateUserId);
        if (profile is null)
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(ApplicationError.NotFound);
        }

        var application = await _applications.GetCandidateApplicationAsync(applicationId, profile.Id);
        return application is null
            ? ApplicationResult<CandidateApplicationDetailsResponse>.Fail(ApplicationError.NotFound)
            : ApplicationResult<CandidateApplicationDetailsResponse>.Ok(MapCandidateDetails(application));
    }

    public async Task<ApplicationResult<CandidateApplicationDetailsResponse>> WithdrawApplicationAsync(
        Guid candidateUserId, Guid applicationId)
    {
        var profile = await _db.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == candidateUserId);
        if (profile is null)
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(ApplicationError.NotFound);
        }

        var application = await _applications.GetTrackedCandidateApplicationAsync(applicationId, profile.Id);
        if (application is null)
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(ApplicationError.NotFound);
        }

        if (TerminalStatuses.Contains(application.Status))
        {
            return ApplicationResult<CandidateApplicationDetailsResponse>.Fail(
                ApplicationError.InvalidTransition, "This application can no longer be withdrawn.");
        }

        var now = DateTime.UtcNow;
        var from = application.Status;
        application.Status = ApplicationStatus.Withdrawn;
        application.WithdrawnAtUtc = now;
        application.UpdatedAtUtc = now;

        // Add via the DbSet (not the tracked parent's collection) so EF reliably
        // marks the client-keyed history row as Added (INSERT), not Modified.
        _db.ApplicationStatusHistories.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            JobApplicationId = application.Id,
            FromStatus = from,
            ToStatus = ApplicationStatus.Withdrawn,
            ChangedByUserId = candidateUserId,
            ChangedAtUtc = now
        });
        _auditLog.Record(candidateUserId, AuditActions.ApplicationWithdrawn, AuditEntityTypes.Application, application.Id,
            "Withdrew a job application.",
            new Dictionary<string, string?> { ["from"] = from.ToString(), ["to"] = ApplicationStatus.Withdrawn.ToString() });

        await _db.SaveChangesAsync();

        var updated = await _applications.GetCandidateApplicationAsync(application.Id, profile.Id);
        return ApplicationResult<CandidateApplicationDetailsResponse>.Ok(MapCandidateDetails(updated!));
    }

    public async Task<ApplicationResult<PagedResponse<RecruiterApplicationListItemResponse>>> GetJobApplicationsAsync(
        Guid recruiterId, Guid jobId, ApplicationSearchRequest request)
    {
        var ownsJob = await _db.JobPostings.AnyAsync(j => j.Id == jobId && j.CreatedByRecruiterId == recruiterId);
        if (!ownsJob)
        {
            // Missing job or another recruiter's job ⇒ 404.
            return ApplicationResult<PagedResponse<RecruiterApplicationListItemResponse>>.Fail(ApplicationError.NotFound);
        }

        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);
        var (items, totalCount) = await _applications.GetJobApplicationsAsync(jobId, request.Status, page, pageSize);

        return ApplicationResult<PagedResponse<RecruiterApplicationListItemResponse>>.Ok(
            new PagedResponse<RecruiterApplicationListItemResponse>
            {
                Items = items.Select(MapRecruiterListItem).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            });
    }

    public async Task<ApplicationResult<RecruiterApplicationDetailsResponse>> GetRecruiterApplicationAsync(
        Guid recruiterId, Guid applicationId)
    {
        var application = await _applications.GetRecruiterApplicationAsync(applicationId, recruiterId);
        return application is null
            ? ApplicationResult<RecruiterApplicationDetailsResponse>.Fail(ApplicationError.NotFound)
            : ApplicationResult<RecruiterApplicationDetailsResponse>.Ok(MapRecruiterDetails(application));
    }

    public async Task<ApplicationResult<RecruiterApplicationDetailsResponse>> UpdateStatusAsync(
        Guid recruiterId, Guid applicationId, UpdateApplicationStatusRequest request)
    {
        var newStatus = request.Status!.Value;

        var application = await _applications.GetTrackedRecruiterApplicationAsync(applicationId, recruiterId);
        if (application is null)
        {
            return ApplicationResult<RecruiterApplicationDetailsResponse>.Fail(ApplicationError.NotFound);
        }

        // Recruiters may never withdraw; only the candidate can.
        if (newStatus == ApplicationStatus.Withdrawn || !IsValidRecruiterTransition(application.Status, newStatus))
        {
            return ApplicationResult<RecruiterApplicationDetailsResponse>.Fail(
                ApplicationError.InvalidTransition,
                $"Cannot change status from {application.Status} to {newStatus}.");
        }

        var now = DateTime.UtcNow;
        var from = application.Status;
        application.Status = newStatus;
        application.UpdatedAtUtc = now;

        // Add via the DbSet (not the tracked parent's collection) so EF reliably
        // marks the client-keyed history row as Added (INSERT), not Modified.
        _db.ApplicationStatusHistories.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            JobApplicationId = application.Id,
            FromStatus = from,
            ToStatus = newStatus,
            ChangedByUserId = recruiterId,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ChangedAtUtc = now
        });
        _auditLog.Record(recruiterId, AuditActions.ApplicationStatusChanged, AuditEntityTypes.Application, application.Id,
            $"Changed application status from {from} to {newStatus}.",
            new Dictionary<string, string?> { ["from"] = from.ToString(), ["to"] = newStatus.ToString() });

        await _db.SaveChangesAsync();

        var updated = await _applications.GetRecruiterApplicationAsync(application.Id, recruiterId);
        return ApplicationResult<RecruiterApplicationDetailsResponse>.Ok(MapRecruiterDetails(updated!));
    }

    // --- helpers -----------------------------------------------------------

    private static bool IsValidRecruiterTransition(ApplicationStatus from, ApplicationStatus to) =>
        RecruiterTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    private static (int Page, int PageSize) ClampPaging(int page, int pageSize) =>
        (page < 1 ? 1 : page, pageSize < 1 ? 1 : Math.Min(pageSize, MaxPageSize));

    private static IReadOnlyList<ApplicationStatusHistoryResponse> MapHistory(JobApplication a) =>
        a.StatusHistory
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => new ApplicationStatusHistoryResponse
            {
                Id = h.Id,
                FromStatus = h.FromStatus,
                ToStatus = h.ToStatus,
                ChangedByUserId = h.ChangedByUserId,
                Note = h.Note,
                ChangedAtUtc = h.ChangedAtUtc
            })
            .ToList();

    private static CandidateApplicationListItemResponse MapCandidateListItem(JobApplication a) => new()
    {
        Id = a.Id,
        JobPostingId = a.JobPostingId,
        JobTitle = a.JobPosting?.Title ?? string.Empty,
        OrganizationName = a.JobPosting?.Organization?.Name ?? string.Empty,
        DepartmentName = a.JobPosting?.Department?.Name ?? string.Empty,
        Status = a.Status,
        AppliedAtUtc = a.AppliedAtUtc,
        UpdatedAtUtc = a.UpdatedAtUtc
    };

    private static CandidateApplicationDetailsResponse MapCandidateDetails(JobApplication a) => new()
    {
        Id = a.Id,
        JobPostingId = a.JobPostingId,
        JobTitle = a.JobPosting?.Title ?? string.Empty,
        OrganizationName = a.JobPosting?.Organization?.Name ?? string.Empty,
        DepartmentName = a.JobPosting?.Department?.Name ?? string.Empty,
        Location = a.JobPosting?.Location ?? string.Empty,
        EmploymentType = a.JobPosting?.EmploymentType ?? default,
        WorkplaceType = a.JobPosting?.WorkplaceType ?? default,
        Status = a.Status,
        CoverLetter = a.CoverLetter,
        AppliedAtUtc = a.AppliedAtUtc,
        UpdatedAtUtc = a.UpdatedAtUtc,
        WithdrawnAtUtc = a.WithdrawnAtUtc,
        StatusHistory = MapHistory(a)
    };

    private static RecruiterApplicationListItemResponse MapRecruiterListItem(JobApplication a) => new()
    {
        Id = a.Id,
        JobPostingId = a.JobPostingId,
        JobTitle = a.JobPosting?.Title ?? string.Empty,
        CandidateProfileId = a.CandidateProfileId,
        CandidateName = a.CandidateProfile?.User?.FullName ?? string.Empty,
        CandidateHeadline = a.CandidateProfile?.Headline ?? string.Empty,
        Status = a.Status,
        AppliedAtUtc = a.AppliedAtUtc,
        UpdatedAtUtc = a.UpdatedAtUtc
    };

    private static RecruiterApplicationDetailsResponse MapRecruiterDetails(JobApplication a) => new()
    {
        Id = a.Id,
        JobPostingId = a.JobPostingId,
        JobTitle = a.JobPosting?.Title ?? string.Empty,
        CandidateProfileId = a.CandidateProfileId,
        CandidateName = a.CandidateProfile?.User?.FullName ?? string.Empty,
        CandidateHeadline = a.CandidateProfile?.Headline ?? string.Empty,
        CandidateProfessionalSummary = a.CandidateProfile?.ProfessionalSummary ?? string.Empty,
        CandidateLocation = a.CandidateProfile?.Location ?? string.Empty,
        CandidateYearsOfExperience = a.CandidateProfile?.YearsOfExperience ?? 0,
        CandidateEducationLevel = a.CandidateProfile?.EducationLevel ?? default,
        Status = a.Status,
        CoverLetter = a.CoverLetter,
        AppliedAtUtc = a.AppliedAtUtc,
        UpdatedAtUtc = a.UpdatedAtUtc,
        WithdrawnAtUtc = a.WithdrawnAtUtc,
        StatusHistory = MapHistory(a)
    };
}
