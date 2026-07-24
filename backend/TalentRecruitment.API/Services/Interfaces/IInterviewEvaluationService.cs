using TalentRecruitment.API.DTOs.Interviews;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>
/// Interview evaluation submission and viewing. Only the assigned hiring manager may
/// submit; the recruiter that owns the job and the submitting manager may read. The
/// candidate never sees evaluation content. Submitting an evaluation completes the
/// interview in a single transaction. Reuses <see cref="InterviewResult{T}"/>/
/// <see cref="InterviewError"/>.
/// </summary>
public interface IInterviewEvaluationService
{
    Task<InterviewResult<InterviewEvaluationResponse>> SubmitEvaluationAsync(
        Guid hiringManagerUserId, Guid interviewId, SubmitInterviewEvaluationRequest request, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewEvaluationResponse>> GetHiringManagerEvaluationAsync(
        Guid hiringManagerUserId, Guid interviewId, CancellationToken cancellationToken);

    Task<InterviewResult<InterviewEvaluationResponse>> GetRecruiterEvaluationAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken);
}
