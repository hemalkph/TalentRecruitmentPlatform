namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A hiring organization (company). <see cref="NormalizedName"/> is unique so
/// case/whitespace variants collapse to a single record.
/// </summary>
public class Organization
{
    public Guid Id { get; set; }

    /// <summary>Display name, with original casing preserved.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Case-insensitive, whitespace-collapsed key. Unique.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? WebsiteUrl { get; set; }

    public string? HeadquartersLocation { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Departments belonging to this organization.</summary>
    public ICollection<Department> Departments { get; set; } = new List<Department>();

    /// <summary>Job postings created under this organization.</summary>
    public ICollection<JobPosting> JobPostings { get; set; } = new List<JobPosting>();
}
