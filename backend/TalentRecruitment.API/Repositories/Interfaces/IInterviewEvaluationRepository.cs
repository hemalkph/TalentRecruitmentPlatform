using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Repositories.Interfaces;

/// <summary>
/// Specific repository for interview evaluations (not a generic repository). Reads use
/// <c>AsNoTracking</c>; the completion path returns a tracked interview. Never calls
/// SaveChanges — the service owns the save and the transaction.
/// </summary>
public interface IInterviewEvaluationRepository
{
    /// <summary>True when this evaluator has already evaluated this interview.</summary>
    Task<bool> ExistsAsync(Guid interviewId, Guid evaluatorUserId, CancellationToken cancellationToken);

    /// <summary>The interview tracked for completion, only if assigned to this hiring manager.</summary>
    Task<Interview?> GetAssignedTrackedInterviewAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken);

    /// <summary>The evaluation for an interview assigned to this hiring manager (read-only).</summary>
    Task<InterviewEvaluation?> GetHiringManagerEvaluationAsync(Guid interviewId, Guid interviewerUserId, CancellationToken cancellationToken);

    /// <summary>The evaluation for an interview belonging to a job the recruiter owns (read-only).</summary>
    Task<InterviewEvaluation?> GetRecruiterEvaluationAsync(Guid interviewId, Guid recruiterId, CancellationToken cancellationToken);

    void AddEvaluation(InterviewEvaluation evaluation);
}
