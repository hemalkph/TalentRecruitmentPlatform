using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Jobs;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Recruiter job management and published-job browsing. Ownership, lifecycle
/// transitions, shared-skill reuse and duplicate prevention live here — not in the
/// controllers. Job persistence goes through <see cref="IJobRepository"/>; the
/// shared <see cref="ApplicationDbContext"/> is the Unit of Work and is also used
/// for skill/organization/department lookups and SaveChanges.
/// </summary>
public class JobService : IJobService
{
    private const int MaxPageSize = 50;

    private readonly IJobRepository _jobs;
    private readonly ApplicationDbContext _db;
    private readonly IAuditLogService _auditLog;

    public JobService(IJobRepository jobs, ApplicationDbContext db, IAuditLogService auditLog)
    {
        _jobs = jobs;
        _db = db;
        _auditLog = auditLog;
    }

    public async Task<JobResult<RecruiterJobResponse>> CreateJobAsync(Guid recruiterId, CreateJobRequest request)
    {
        var validation = await ValidateOrganizationAndDepartmentAsync(request.OrganizationId, request.DepartmentId);
        if (validation is not null)
        {
            return JobResult<RecruiterJobResponse>.Fail(validation.Value.Error, validation.Value.Message);
        }

        var salaryError = ValidateSalary(request.SalaryMinimum, request.SalaryMaximum);
        if (salaryError is not null)
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.ValidationFailed, salaryError);
        }

        if (HasDuplicateSkills(request.RequiredSkills))
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.DuplicateSkill, "A skill was listed more than once.");
        }

        var now = DateTime.UtcNow;
        var job = new JobPosting
        {
            Id = Guid.NewGuid(),
            OrganizationId = request.OrganizationId,
            DepartmentId = request.DepartmentId,
            CreatedByRecruiterId = recruiterId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Responsibilities = (request.Responsibilities ?? string.Empty).Trim(),
            Location = (request.Location ?? string.Empty).Trim(),
            EmploymentType = request.EmploymentType!.Value,
            WorkplaceType = request.WorkplaceType!.Value,
            Status = JobStatus.Draft,
            MinimumYearsExperience = request.MinimumYearsExperience,
            MinimumEducationLevel = request.MinimumEducationLevel!.Value,
            SalaryMinimum = request.SalaryMinimum,
            SalaryMaximum = request.SalaryMaximum,
            Currency = NormalizeCurrency(request.Currency),
            ApplicationDeadlineUtc = request.ApplicationDeadlineUtc,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        foreach (var skillRequest in request.RequiredSkills)
        {
            var skill = await ResolveSkillAsync(skillRequest.SkillName);
            job.JobSkills.Add(new JobSkill
            {
                JobPostingId = job.Id,
                Skill = skill,
                MinimumProficiencyLevel = skillRequest.MinimumProficiencyLevel!.Value,
                MinimumYearsExperience = skillRequest.MinimumYearsExperience,
                IsRequired = skillRequest.IsRequired
            });
        }

        _jobs.AddJob(job);
        _auditLog.Record(recruiterId, AuditActions.JobCreated, AuditEntityTypes.Job, job.Id,
            $"Created draft job '{job.Title}'.", new Dictionary<string, string?> { ["status"] = job.Status.ToString() });
        await _db.SaveChangesAsync();

        return await BuildRecruiterResponseAsync(recruiterId, job.Id);
    }

    public async Task<IReadOnlyList<RecruiterJobResponse>> GetRecruiterJobsAsync(Guid recruiterId)
    {
        var jobs = await _jobs.GetRecruiterJobsAsync(recruiterId);
        return jobs.Select(MapRecruiterJob).ToList();
    }

    public async Task<JobResult<RecruiterJobResponse>> GetRecruiterJobAsync(Guid recruiterId, Guid jobId)
    {
        var job = await _jobs.GetRecruiterJobAsync(recruiterId, jobId);
        return job is null
            ? JobResult<RecruiterJobResponse>.Fail(JobError.NotFound)
            : JobResult<RecruiterJobResponse>.Ok(MapRecruiterJob(job));
    }

    public async Task<JobResult<RecruiterJobResponse>> UpdateJobAsync(Guid recruiterId, Guid jobId, UpdateJobRequest request)
    {
        var job = await _jobs.GetTrackedRecruiterJobAsync(recruiterId, jobId);
        if (job is null)
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.NotFound);
        }

        // Only draft or published jobs may be edited.
        if (job.Status is not (JobStatus.Draft or JobStatus.Published))
        {
            return JobResult<RecruiterJobResponse>.Fail(
                JobError.InvalidState, "Only draft or published jobs can be updated.");
        }

        var validation = await ValidateOrganizationAndDepartmentAsync(request.OrganizationId, request.DepartmentId);
        if (validation is not null)
        {
            return JobResult<RecruiterJobResponse>.Fail(validation.Value.Error, validation.Value.Message);
        }

        var salaryError = ValidateSalary(request.SalaryMinimum, request.SalaryMaximum);
        if (salaryError is not null)
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.ValidationFailed, salaryError);
        }

        if (HasDuplicateSkills(request.RequiredSkills))
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.DuplicateSkill, "A skill was listed more than once.");
        }

        job.OrganizationId = request.OrganizationId;
        job.DepartmentId = request.DepartmentId;
        job.Title = request.Title.Trim();
        job.Description = request.Description.Trim();
        job.Responsibilities = (request.Responsibilities ?? string.Empty).Trim();
        job.Location = (request.Location ?? string.Empty).Trim();
        job.EmploymentType = request.EmploymentType!.Value;
        job.WorkplaceType = request.WorkplaceType!.Value;
        job.MinimumYearsExperience = request.MinimumYearsExperience;
        job.MinimumEducationLevel = request.MinimumEducationLevel!.Value;
        job.SalaryMinimum = request.SalaryMinimum;
        job.SalaryMaximum = request.SalaryMaximum;
        job.Currency = NormalizeCurrency(request.Currency);
        job.ApplicationDeadlineUtc = request.ApplicationDeadlineUtc;
        job.UpdatedAtUtc = DateTime.UtcNow;

        // Replace the skill set: remove the old join rows (shared Skill records are
        // never deleted) and add the new ones.
        _db.JobSkills.RemoveRange(job.JobSkills);
        job.JobSkills.Clear();

        foreach (var skillRequest in request.RequiredSkills)
        {
            var skill = await ResolveSkillAsync(skillRequest.SkillName);
            job.JobSkills.Add(new JobSkill
            {
                JobPostingId = job.Id,
                Skill = skill,
                MinimumProficiencyLevel = skillRequest.MinimumProficiencyLevel!.Value,
                MinimumYearsExperience = skillRequest.MinimumYearsExperience,
                IsRequired = skillRequest.IsRequired
            });
        }

        _auditLog.Record(recruiterId, AuditActions.JobUpdated, AuditEntityTypes.Job, job.Id,
            $"Updated job '{job.Title}'.");
        await _db.SaveChangesAsync();
        return await BuildRecruiterResponseAsync(recruiterId, job.Id);
    }

    public async Task<JobResult<RecruiterJobResponse>> PublishJobAsync(Guid recruiterId, Guid jobId)
    {
        var job = await _jobs.GetTrackedRecruiterJobAsync(recruiterId, jobId);
        if (job is null)
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.NotFound);
        }

        if (job.Status != JobStatus.Draft)
        {
            return JobResult<RecruiterJobResponse>.Fail(
                JobError.InvalidState, "Only a draft job can be published.");
        }

        if (!job.JobSkills.Any(js => js.IsRequired))
        {
            return JobResult<RecruiterJobResponse>.Fail(
                JobError.ValidationFailed, "At least one required skill is needed before publishing.");
        }

        var now = DateTime.UtcNow;
        if (job.ApplicationDeadlineUtc is { } deadline && deadline <= now)
        {
            return JobResult<RecruiterJobResponse>.Fail(
                JobError.ValidationFailed, "The application deadline must be in the future.");
        }

        job.Status = JobStatus.Published;
        job.PublishedAtUtc = now;
        job.UpdatedAtUtc = now;

        _auditLog.Record(recruiterId, AuditActions.JobPublished, AuditEntityTypes.Job, job.Id,
            $"Published job '{job.Title}'.", new Dictionary<string, string?> { ["status"] = JobStatus.Published.ToString() });
        await _db.SaveChangesAsync();
        return await BuildRecruiterResponseAsync(recruiterId, job.Id);
    }

    public async Task<JobResult<RecruiterJobResponse>> CloseJobAsync(Guid recruiterId, Guid jobId)
    {
        var job = await _jobs.GetTrackedRecruiterJobAsync(recruiterId, jobId);
        if (job is null)
        {
            return JobResult<RecruiterJobResponse>.Fail(JobError.NotFound);
        }

        if (job.Status != JobStatus.Published)
        {
            return JobResult<RecruiterJobResponse>.Fail(
                JobError.InvalidState, "Only a published job can be closed.");
        }

        var now = DateTime.UtcNow;
        job.Status = JobStatus.Closed;
        job.ClosedAtUtc = now;
        job.UpdatedAtUtc = now;

        _auditLog.Record(recruiterId, AuditActions.JobClosed, AuditEntityTypes.Job, job.Id,
            $"Closed job '{job.Title}'.", new Dictionary<string, string?> { ["status"] = JobStatus.Closed.ToString() });
        await _db.SaveChangesAsync();
        return await BuildRecruiterResponseAsync(recruiterId, job.Id);
    }

    public async Task<JobResult> ArchiveJobAsync(Guid recruiterId, Guid jobId)
    {
        var job = await _jobs.GetTrackedRecruiterJobAsync(recruiterId, jobId);
        if (job is null)
        {
            return JobResult.Fail(JobError.NotFound);
        }

        // Soft-delete: the row is retained; only the status changes.
        if (job.Status != JobStatus.Archived)
        {
            job.Status = JobStatus.Archived;
            job.UpdatedAtUtc = DateTime.UtcNow;
            _auditLog.Record(recruiterId, AuditActions.JobArchived, AuditEntityTypes.Job, job.Id,
                $"Archived job '{job.Title}'.", new Dictionary<string, string?> { ["status"] = JobStatus.Archived.ToString() });
            await _db.SaveChangesAsync();
        }

        return JobResult.Ok();
    }

    public async Task<PagedResponse<PublishedJobListItemResponse>> SearchPublishedJobsAsync(JobSearchRequest request)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 1 : Math.Min(request.PageSize, MaxPageSize);

        var (items, totalCount) = await _jobs.SearchPublishedAsync(request, page, pageSize, DateTime.UtcNow);

        return new PagedResponse<PublishedJobListItemResponse>
        {
            Items = items.Select(MapPublishedListItem).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PublishedJobDetailsResponse?> GetPublishedJobAsync(Guid jobId)
    {
        var job = await _jobs.GetPublishedJobAsync(jobId, DateTime.UtcNow);
        return job is null ? null : MapPublishedDetails(job);
    }

    // --- Helpers -----------------------------------------------------------

    private async Task<(JobError Error, string? Message)?> ValidateOrganizationAndDepartmentAsync(
        Guid organizationId, Guid departmentId)
    {
        var organizationExists = await _db.Organizations.AnyAsync(o => o.Id == organizationId);
        if (!organizationExists)
        {
            return (JobError.OrganizationNotFound, "The selected organization does not exist.");
        }

        var department = await _db.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == departmentId);

        if (department is null)
        {
            return (JobError.DepartmentNotFound, "The selected department does not exist.");
        }

        if (department.OrganizationId != organizationId)
        {
            return (JobError.DepartmentMismatch, "The selected department does not belong to the organization.");
        }

        return null;
    }

    private static string? ValidateSalary(decimal? min, decimal? max)
    {
        if (min is < 0 || max is < 0)
        {
            return "Salary values cannot be negative.";
        }

        if (min is { } minimum && max is { } maximum && maximum < minimum)
        {
            return "Salary maximum cannot be lower than salary minimum.";
        }

        return null;
    }

    private static bool HasDuplicateSkills(IEnumerable<JobSkillRequest> skills)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var skill in skills)
        {
            if (!seen.Add(SkillNormalizer.Normalize(skill.SkillName)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reuses an existing shared skill (case-insensitively) or creates a new one.</summary>
    private async Task<Skill> ResolveSkillAsync(string skillName)
    {
        var normalized = SkillNormalizer.Normalize(skillName);

        // Check the change tracker first (a skill added earlier in this request),
        // then the database, before creating a new shared record.
        var tracked = _db.Skills.Local.FirstOrDefault(s => s.NormalizedName == normalized);
        if (tracked is not null)
        {
            return tracked;
        }

        var existing = await _db.Skills.FirstOrDefaultAsync(s => s.NormalizedName == normalized);
        if (existing is not null)
        {
            return existing;
        }

        var skill = new Skill
        {
            Id = Guid.NewGuid(),
            Name = SkillNormalizer.ToDisplayName(skillName),
            NormalizedName = normalized,
            CreatedAtUtc = DateTime.UtcNow
        };
        _db.Skills.Add(skill);
        return skill;
    }

    private static string? NormalizeCurrency(string? currency)
    {
        var trimmed = currency?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed.ToUpperInvariant();
    }

    private async Task<JobResult<RecruiterJobResponse>> BuildRecruiterResponseAsync(Guid recruiterId, Guid jobId)
    {
        var job = await _jobs.GetRecruiterJobAsync(recruiterId, jobId);
        return JobResult<RecruiterJobResponse>.Ok(MapRecruiterJob(job!));
    }

    private static RecruiterJobResponse MapRecruiterJob(JobPosting job) => new()
    {
        Id = job.Id,
        OrganizationId = job.OrganizationId,
        OrganizationName = job.Organization?.Name ?? string.Empty,
        DepartmentId = job.DepartmentId,
        DepartmentName = job.Department?.Name ?? string.Empty,
        Title = job.Title,
        Description = job.Description,
        Responsibilities = job.Responsibilities,
        Location = job.Location,
        EmploymentType = job.EmploymentType,
        WorkplaceType = job.WorkplaceType,
        Status = job.Status,
        MinimumYearsExperience = job.MinimumYearsExperience,
        MinimumEducationLevel = job.MinimumEducationLevel,
        SalaryMinimum = job.SalaryMinimum,
        SalaryMaximum = job.SalaryMaximum,
        Currency = job.Currency,
        ApplicationDeadlineUtc = job.ApplicationDeadlineUtc,
        CreatedAtUtc = job.CreatedAtUtc,
        UpdatedAtUtc = job.UpdatedAtUtc,
        PublishedAtUtc = job.PublishedAtUtc,
        ClosedAtUtc = job.ClosedAtUtc,
        RequiredSkills = job.JobSkills
            .OrderBy(js => js.Skill.Name)
            .Select(MapJobSkill)
            .ToList()
    };

    private static PublishedJobListItemResponse MapPublishedListItem(JobPosting job) => new()
    {
        Id = job.Id,
        Title = job.Title,
        OrganizationName = job.Organization?.Name ?? string.Empty,
        DepartmentName = job.Department?.Name ?? string.Empty,
        Location = job.Location,
        EmploymentType = job.EmploymentType,
        WorkplaceType = job.WorkplaceType,
        MinimumYearsExperience = job.MinimumYearsExperience,
        SalaryMinimum = job.SalaryMinimum,
        SalaryMaximum = job.SalaryMaximum,
        Currency = job.Currency,
        ApplicationDeadlineUtc = job.ApplicationDeadlineUtc,
        PublishedAtUtc = job.PublishedAtUtc
    };

    private static PublishedJobDetailsResponse MapPublishedDetails(JobPosting job) => new()
    {
        Id = job.Id,
        OrganizationName = job.Organization?.Name ?? string.Empty,
        DepartmentName = job.Department?.Name ?? string.Empty,
        Title = job.Title,
        Description = job.Description,
        Responsibilities = job.Responsibilities,
        Location = job.Location,
        EmploymentType = job.EmploymentType,
        WorkplaceType = job.WorkplaceType,
        MinimumYearsExperience = job.MinimumYearsExperience,
        MinimumEducationLevel = job.MinimumEducationLevel,
        SalaryMinimum = job.SalaryMinimum,
        SalaryMaximum = job.SalaryMaximum,
        Currency = job.Currency,
        ApplicationDeadlineUtc = job.ApplicationDeadlineUtc,
        PublishedAtUtc = job.PublishedAtUtc,
        RequiredSkills = job.JobSkills
            .OrderBy(js => js.Skill.Name)
            .Select(MapJobSkill)
            .ToList()
    };

    private static JobSkillResponse MapJobSkill(JobSkill js) => new()
    {
        SkillId = js.SkillId,
        SkillName = js.Skill.Name,
        MinimumProficiencyLevel = js.MinimumProficiencyLevel,
        MinimumYearsExperience = js.MinimumYearsExperience,
        IsRequired = js.IsRequired
    };
}
