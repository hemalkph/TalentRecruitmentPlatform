namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A department within an <see cref="Organization"/>. The pair
/// (OrganizationId + NormalizedName) is unique, so the same department name may
/// exist in different organizations but not twice within one.
/// </summary>
public class Department
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    /// <summary>Display name, with original casing preserved.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Case-insensitive, whitespace-collapsed key. Unique within an organization.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Owning organization.</summary>
    public Organization Organization { get; set; } = null!;

    /// <summary>Job postings created under this department.</summary>
    public ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();
}
