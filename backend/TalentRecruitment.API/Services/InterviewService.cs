using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.DTOs.Jobs;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Interview scheduling and viewing. Ownership, mode/time validation, overlap
/// prevention, and the Shortlisted → InterviewScheduled application transition (with
/// history, in one transaction) live here. Persistence goes through
/// <see cref="IInterviewRepository"/>; the shared <see cref="ApplicationDbContext"/> is
/// the Unit of Work, used for the transaction, status history and profile lookups.
/// </summary>
public class InterviewService : IInterviewService
{
    private const int MaxPageSize = 50;

    /// <summary>Application statuses from which a recruiter may schedule an interview round.</summary>
    private static readonly ApplicationStatus[] SchedulableStatuses =
        { ApplicationStatus.Shortlisted, ApplicationStatus.InterviewScheduled };

    private readonly IInterviewRepository _interviews;
    private readonly ApplicationDbContext _db;
    private readonly IAuditLogService _auditLog;

    public InterviewService(IInterviewRepository interviews, ApplicationDbContext db, IAuditLogService auditLog)
    {
        _interviews = interviews;
        _db = db;
        _auditLog = auditLog;
    }

    public async Task<IReadOnlyList<HiringManagerSummaryResponse>> ListHiringManagersAsync(string? search, CancellationToken cancellationToken)
    {
        var managers = await _interviews.ListHiringManagersAsync(search, cancellationToken);
        return managers
            .Select(u => new HiringManagerSummaryResponse { UserId = u.Id, FullName = u.FullName, Email = u.Email ?? string.Empty })
            .ToList();
    }

    public async Task<InterviewResult<InterviewDetailsResponse>> ScheduleInterviewAsync(
        Guid recruiterId, Guid applicationId, CreateInterviewRequest request, CancellationToken cancellationToken)
    {
        var application = await _interviews.GetRecruiterApplicationForSchedulingAsync(applicationId, recruiterId, cancellationToken);
        if (application is null)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.NotFound);
        }

        if (!SchedulableStatuses.Contains(application.Status))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, $"An interview cannot be scheduled while the application is {application.Status}.");
        }

        var start = request.ScheduledStartUtc!.Value;
        var end = request.ScheduledEndUtc!.Value;
        var mode = request.Mode!.Value;

        var validation = ValidateSchedule(start, end, mode, request.Location, request.MeetingLink, requireFutureStart: true);
        if (validation is not null)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.ValidationFailed, validation);
        }

        if (!await _interviews.IsActiveHiringManagerAsync(request.InterviewerUserId, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.ValidationFailed, "The assigned interviewer must be an active Hiring Manager.");
        }

        if (await _interviews.RoundExistsAsync(applicationId, request.RoundNumber, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, $"Round {request.RoundNumber} already exists for this application.");
        }

        if (await _interviews.HasInterviewerOverlapAsync(request.InterviewerUserId, start, end, null, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, "The interviewer already has a scheduled interview overlapping this time.");
        }

        if (await _interviews.HasApplicationOverlapAsync(applicationId, start, end, null, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, "This application already has a scheduled interview overlapping this time.");
        }

        var now = DateTime.UtcNow;
        var interview = new Interview
        {
            Id = Guid.NewGuid(),
            JobApplicationId = applicationId,
            ScheduledByUserId = recruiterId,
            InterviewerUserId = request.InterviewerUserId,
            RoundNumber = request.RoundNumber,
            Title = request.Title.Trim(),
            Mode = mode,
            ScheduledStartUtc = start,
            ScheduledEndUtc = end,
            Location = TrimToNull(request.Location),
            MeetingLink = TrimToNull(request.MeetingLink),
            Notes = TrimToNull(request.Notes),
            Status = InterviewStatus.Scheduled,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        _interviews.AddInterview(interview);

        if (application.Status == ApplicationStatus.Shortlisted)
        {
            application.Status = ApplicationStatus.InterviewScheduled;
            application.UpdatedAtUtc = now;
            _db.ApplicationStatusHistories.Add(new ApplicationStatusHistory
            {
                Id = Guid.NewGuid(),
                JobApplicationId = applicationId,
                FromStatus = ApplicationStatus.Shortlisted,
                ToStatus = ApplicationStatus.InterviewScheduled,
                ChangedByUserId = recruiterId,
                ChangedAtUtc = now,
            });
        }

        _auditLog.Record(recruiterId, AuditActions.InterviewScheduled, AuditEntityTypes.Interview, interview.Id,
            $"Scheduled interview round {interview.RoundNumber}.",
            new Dictionary<string, string?> { ["round"] = interview.RoundNumber.ToString(), ["mode"] = interview.Mode.ToString() });

        // A single SaveChanges commits the interview insert, application update, history
        // insert and audit row atomically in one transaction. (An explicit user
        // transaction is avoided because the SQL Server retrying execution strategy disallows it.)
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _interviews.GetRecruiterInterviewAsync(interview.Id, recruiterId, cancellationToken);
        return InterviewResult<InterviewDetailsResponse>.Ok(MapRecruiterDetails(created!));
    }

    public async Task<InterviewResult<IReadOnlyList<InterviewListItemResponse>>> ListApplicationInterviewsAsync(
        Guid recruiterId, Guid applicationId, CancellationToken cancellationToken)
    {
        var owned = await _interviews.GetRecruiterApplicationAsync(applicationId, recruiterId, cancellationToken);
        if (owned is null)
        {
            return InterviewResult<IReadOnlyList<InterviewListItemResponse>>.Fail(InterviewError.NotFound);
        }

        var interviews = await _interviews.ListApplicationInterviewsAsync(applicationId, cancellationToken);
        return InterviewResult<IReadOnlyList<InterviewListItemResponse>>.Ok(interviews.Select(MapRecruiterListItem).ToList());
    }

    public async Task<InterviewResult<InterviewDetailsResponse>> GetRecruiterInterviewAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken)
    {
        var interview = await _interviews.GetRecruiterInterviewAsync(interviewId, recruiterId, cancellationToken);
        return interview is null
            ? InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.NotFound)
            : InterviewResult<InterviewDetailsResponse>.Ok(MapRecruiterDetails(interview));
    }

    public async Task<InterviewResult<InterviewDetailsResponse>> UpdateInterviewAsync(
        Guid recruiterId, Guid interviewId, UpdateInterviewRequest request, CancellationToken cancellationToken)
    {
        var interview = await _interviews.GetTrackedRecruiterInterviewAsync(interviewId, recruiterId, cancellationToken);
        if (interview is null)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.NotFound);
        }

        if (interview.Status != InterviewStatus.Scheduled)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, $"A {interview.Status} interview cannot be updated.");
        }

        var start = request.ScheduledStartUtc!.Value;
        var end = request.ScheduledEndUtc!.Value;
        var mode = request.Mode!.Value;

        var validation = ValidateSchedule(start, end, mode, request.Location, request.MeetingLink, requireFutureStart: false);
        if (validation is not null)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.ValidationFailed, validation);
        }

        if (!await _interviews.IsActiveHiringManagerAsync(request.InterviewerUserId, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.ValidationFailed, "The assigned interviewer must be an active Hiring Manager.");
        }

        if (await _interviews.HasInterviewerOverlapAsync(request.InterviewerUserId, start, end, interviewId, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, "The interviewer already has a scheduled interview overlapping this time.");
        }

        if (await _interviews.HasApplicationOverlapAsync(interview.JobApplicationId, start, end, interviewId, cancellationToken))
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, "This application already has a scheduled interview overlapping this time.");
        }

        interview.Title = request.Title.Trim();
        interview.InterviewerUserId = request.InterviewerUserId;
        interview.Mode = mode;
        interview.ScheduledStartUtc = start;
        interview.ScheduledEndUtc = end;
        interview.Location = TrimToNull(request.Location);
        interview.MeetingLink = TrimToNull(request.MeetingLink);
        interview.Notes = TrimToNull(request.Notes);
        interview.UpdatedAtUtc = DateTime.UtcNow;

        _auditLog.Record(recruiterId, AuditActions.InterviewUpdated, AuditEntityTypes.Interview, interview.Id,
            $"Updated interview round {interview.RoundNumber}.",
            new Dictionary<string, string?> { ["round"] = interview.RoundNumber.ToString() });
        await _db.SaveChangesAsync(cancellationToken);

        var updated = await _interviews.GetRecruiterInterviewAsync(interviewId, recruiterId, cancellationToken);
        return InterviewResult<InterviewDetailsResponse>.Ok(MapRecruiterDetails(updated!));
    }

    public async Task<InterviewResult<InterviewDetailsResponse>> CancelInterviewAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken)
    {
        var interview = await _interviews.GetTrackedRecruiterInterviewAsync(interviewId, recruiterId, cancellationToken);
        if (interview is null)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(InterviewError.NotFound);
        }

        if (interview.Status != InterviewStatus.Scheduled)
        {
            return InterviewResult<InterviewDetailsResponse>.Fail(
                InterviewError.Conflict, $"A {interview.Status} interview cannot be cancelled.");
        }

        var now = DateTime.UtcNow;
        interview.Status = InterviewStatus.Cancelled;
        interview.CancelledAtUtc = now;
        interview.UpdatedAtUtc = now;

        _auditLog.Record(recruiterId, AuditActions.InterviewCancelled, AuditEntityTypes.Interview, interview.Id,
            $"Cancelled interview round {interview.RoundNumber}.",
            new Dictionary<string, string?> { ["round"] = interview.RoundNumber.ToString() });
        await _db.SaveChangesAsync(cancellationToken);

        var cancelled = await _interviews.GetRecruiterInterviewAsync(interviewId, recruiterId, cancellationToken);
        return InterviewResult<InterviewDetailsResponse>.Ok(MapRecruiterDetails(cancelled!));
    }

    public async Task<PagedResponse<CandidateInterviewListItemResponse>> GetCandidateInterviewsAsync(
        Guid candidateUserId, InterviewSearchRequest request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);

        var profile = await _db.CandidateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == candidateUserId, cancellationToken);
        if (profile is null)
        {
            return new PagedResponse<CandidateInterviewListItemResponse> { Page = page, PageSize = pageSize };
        }

        var (items, total) = await _interviews.GetCandidateInterviewsAsync(profile.Id, request.Status, page, pageSize, cancellationToken);
        return new PagedResponse<CandidateInterviewListItemResponse>
        {
            Items = items.Select(MapCandidateListItem).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    public async Task<InterviewResult<CandidateInterviewDetailsResponse>> GetCandidateInterviewAsync(
        Guid candidateUserId, Guid interviewId, CancellationToken cancellationToken)
    {
        var profile = await _db.CandidateProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == candidateUserId, cancellationToken);
        if (profile is null)
        {
            return InterviewResult<CandidateInterviewDetailsResponse>.Fail(InterviewError.NotFound);
        }

        var interview = await _interviews.GetCandidateInterviewAsync(interviewId, profile.Id, cancellationToken);
        return interview is null
            ? InterviewResult<CandidateInterviewDetailsResponse>.Fail(InterviewError.NotFound)
            : InterviewResult<CandidateInterviewDetailsResponse>.Ok(MapCandidateDetails(interview));
    }

    public async Task<PagedResponse<HiringManagerInterviewListItemResponse>> GetHiringManagerInterviewsAsync(
        Guid interviewerUserId, InterviewSearchRequest request, CancellationToken cancellationToken)
    {
        var (page, pageSize) = ClampPaging(request.Page, request.PageSize);
        var (items, total) = await _interviews.GetHiringManagerInterviewsAsync(interviewerUserId, request.Status, page, pageSize, cancellationToken);
        return new PagedResponse<HiringManagerInterviewListItemResponse>
        {
            Items = items.Select(MapHiringManagerListItem).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    public async Task<InterviewResult<HiringManagerInterviewDetailsResponse>> GetHiringManagerInterviewAsync(
        Guid interviewerUserId, Guid interviewId, CancellationToken cancellationToken)
    {
        var interview = await _interviews.GetHiringManagerInterviewAsync(interviewId, interviewerUserId, cancellationToken);
        return interview is null
            ? InterviewResult<HiringManagerInterviewDetailsResponse>.Fail(InterviewError.NotFound)
            : InterviewResult<HiringManagerInterviewDetailsResponse>.Ok(MapHiringManagerDetails(interview));
    }

    // --- validation & helpers ---

    private static string? ValidateSchedule(DateTime start, DateTime end, InterviewMode mode, string? location, string? meetingLink, bool requireFutureStart)
    {
        if (end <= start)
        {
            return "The interview end time must be later than the start time.";
        }
        if (requireFutureStart && start <= DateTime.UtcNow)
        {
            return "The interview start time must be in the future.";
        }
        if (mode == InterviewMode.Online && string.IsNullOrWhiteSpace(meetingLink))
        {
            return "An online interview requires a meeting link.";
        }
        if (mode == InterviewMode.InPerson && string.IsNullOrWhiteSpace(location))
        {
            return "An in-person interview requires a location.";
        }
        return null;
    }

    private static (int Page, int PageSize) ClampPaging(int page, int pageSize) =>
        (page < 1 ? 1 : page, pageSize < 1 ? 1 : Math.Min(pageSize, MaxPageSize));

    private static string? TrimToNull(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static string CandidateName(Interview i) => i.JobApplication?.CandidateProfile?.User?.FullName ?? string.Empty;
    private static string JobTitle(Interview i) => i.JobApplication?.JobPosting?.Title ?? string.Empty;
    private static string OrgName(Interview i) => i.JobApplication?.JobPosting?.Organization?.Name ?? string.Empty;

    private static InterviewEvaluationResponse? MapEvaluation(InterviewEvaluation? e) => e is null ? null : new InterviewEvaluationResponse
    {
        Id = e.Id,
        InterviewId = e.InterviewId,
        EvaluatorName = e.Evaluator?.FullName ?? string.Empty,
        TechnicalScore = e.TechnicalScore,
        CommunicationScore = e.CommunicationScore,
        ProblemSolvingScore = e.ProblemSolvingScore,
        CultureFitScore = e.CultureFitScore,
        AverageScore = e.AverageScore,
        Recommendation = e.Recommendation,
        Strengths = e.Strengths,
        Concerns = e.Concerns,
        Comments = e.Comments,
        SubmittedAtUtc = e.SubmittedAtUtc,
    };

    private static InterviewListItemResponse MapRecruiterListItem(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        CandidateName = CandidateName(i),
        HiringManagerName = i.Interviewer?.FullName ?? string.Empty,
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Status = i.Status,
        HasEvaluation = i.Evaluation is not null,
    };

    private static InterviewDetailsResponse MapRecruiterDetails(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        CandidateName = CandidateName(i),
        HiringManagerUserId = i.InterviewerUserId,
        HiringManagerName = i.Interviewer?.FullName ?? string.Empty,
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Location = i.Location,
        MeetingLink = i.MeetingLink,
        Notes = i.Notes,
        Status = i.Status,
        CreatedAtUtc = i.CreatedAtUtc,
        UpdatedAtUtc = i.UpdatedAtUtc,
        CompletedAtUtc = i.CompletedAtUtc,
        CancelledAtUtc = i.CancelledAtUtc,
        Evaluation = MapEvaluation(i.Evaluation),
    };

    private static CandidateInterviewListItemResponse MapCandidateListItem(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Status = i.Status,
    };

    private static CandidateInterviewDetailsResponse MapCandidateDetails(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Location = i.Location,
        MeetingLink = i.MeetingLink,
        Status = i.Status,
    };

    private static HiringManagerInterviewListItemResponse MapHiringManagerListItem(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        CandidateName = CandidateName(i),
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Status = i.Status,
        HasEvaluation = i.Evaluation is not null,
    };

    private static HiringManagerInterviewDetailsResponse MapHiringManagerDetails(Interview i) => new()
    {
        Id = i.Id,
        JobApplicationId = i.JobApplicationId,
        JobTitle = JobTitle(i),
        OrganizationName = OrgName(i),
        CandidateName = CandidateName(i),
        RoundNumber = i.RoundNumber,
        Title = i.Title,
        Mode = i.Mode,
        ScheduledStartUtc = i.ScheduledStartUtc,
        ScheduledEndUtc = i.ScheduledEndUtc,
        Location = i.Location,
        MeetingLink = i.MeetingLink,
        Notes = i.Notes,
        Status = i.Status,
        Evaluation = MapEvaluation(i.Evaluation),
    };
}
