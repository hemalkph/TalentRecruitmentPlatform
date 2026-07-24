using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Analytics;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>User counts split by administrative active/inactive state.</summary>
public readonly record struct UserCounts(int Total, int Active, int Inactive);

/// <summary>
/// Specific, read-only analytics repository (not a generic repository). All aggregation
/// is performed in the database (<c>CountAsync</c>/<c>GroupBy</c>); no entities are
/// returned, nothing is written, and no aggregates are persisted.
/// </summary>
public interface IAnalyticsRepository
{
    Task<UserCounts> CountUsersAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<string, int>> CountUsersByRoleAsync(CancellationToken cancellationToken);
    Task<int> CountOrganizationsAsync(CancellationToken cancellationToken);
    Task<int> CountDepartmentsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<JobStatus, int>> CountJobsByStatusAsync(
        Guid? recruiterId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<ApplicationStatus, int>> CountApplicationsByStatusAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<InterviewStatus, int>> CountInterviewsByStatusAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);

    Task<int> CountEvaluationsAsync(
        Guid? recruiterId, Guid? jobId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);

    Task<int> CountAuditLogsAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);

    /// <summary>The job's title if it exists and is owned by the recruiter; otherwise null.</summary>
    Task<string?> GetOwnedJobTitleAsync(Guid jobId, Guid recruiterId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TopJobAnalyticsItemResponse>> TopRecruiterJobsByApplicationsAsync(
        Guid recruiterId, int top, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken);
}
