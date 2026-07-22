namespace TalentRecruitment.API.Domain.Constants;

/// <summary>
/// Canonical role names used consistently across the backend, database,
/// tokens, and documentation. These exact values must not be abbreviated
/// (e.g. no "Admin", "HR", or "Manager").
/// </summary>
public static class RoleNames
{
    public const string Candidate = "Candidate";
    public const string Recruiter = "Recruiter";
    public const string HiringManager = "HiringManager";
    public const string Administrator = "Administrator";

    /// <summary>All roles that must exist in the system.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        Candidate,
        Recruiter,
        HiringManager,
        Administrator
    };
}
