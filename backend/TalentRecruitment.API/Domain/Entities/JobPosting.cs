using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A recruiter-owned job posting. Ownership is captured by
/// <see cref="CreatedByRecruiterId"/> (always taken from the authenticated token).
/// The <see cref="Status"/> drives the lifecycle: Draft → Published → Closed, with
/// Archived as a terminal soft-delete state.
/// </summary>
public class JobPosting
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public Guid DepartmentId { get; set; }

    /// <summary>Owning recruiter (identity user id). Never supplied by the client.</summary>
    public Guid CreatedByRecruiterId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Responsibilities { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public EmploymentType EmploymentType { get; set; }

    public WorkplaceType WorkplaceType { get; set; }

    public JobStatus Status { get; set; } = JobStatus.Draft;

    public int MinimumYearsExperience { get; set; }

    public EducationLevel MinimumEducationLevel { get; set; }

    public decimal? SalaryMinimum { get; set; }

    public decimal? SalaryMaximum { get; set; }

    /// <summary>ISO 4217 three-letter currency code, stored uppercase.</summary>
    public string? Currency { get; set; }

    public DateTime? ApplicationDeadlineUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? PublishedAtUtc { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    /// <summary>Owning organization.</summary>
    public Organization Organization { get; set; } = null!;

    /// <summary>Owning department.</summary>
    public Department Department { get; set; } = null!;

    /// <summary>The recruiter that created the posting.</summary>
    public ApplicationUser CreatedByRecruiter { get; set; } = null!;

    /// <summary>Required/optional skills for this posting (join to shared <see cref="Skill"/>).</summary>
    public ICollection<JobSkill> JobSkills { get; set; } = new List<JobSkill>();

    /// <summary>Applications submitted to this posting.</summary>
    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}
