using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// An immutable audit record of a single application status change. Rows are
/// created when an application is submitted, withdrawn, or advanced by a recruiter,
/// and are never modified or deleted through the APIs.
/// </summary>
public class ApplicationStatusHistory
{
    public Guid Id { get; set; }

    public Guid JobApplicationId { get; set; }

    /// <summary>Previous status; null for the initial (submission) record.</summary>
    public ApplicationStatus? FromStatus { get; set; }

    public ApplicationStatus ToStatus { get; set; }

    /// <summary>Identity user id that made the change (candidate or recruiter), from the JWT.</summary>
    public Guid ChangedByUserId { get; set; }

    /// <summary>Optional note supplied with the change.</summary>
    public string? Note { get; set; }

    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The application this record belongs to.</summary>
    public JobApplication JobApplication { get; set; } = null!;

    /// <summary>The user that made the change.</summary>
    public ApplicationUser ChangedByUser { get; set; } = null!;
}
