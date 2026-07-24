using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Domain.Enums;
using TalentRecruitment.API.DTOs.Interviews;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Interview evaluation submission and viewing. Only the assigned hiring manager may
/// submit; submitting completes the interview (evaluation insert + completion in one
/// transaction). The overall score is derived, never accepted. Privacy: candidates
/// never reach this service; recruiters may read only evaluations for jobs they own.
/// </summary>
public class InterviewEvaluationService : IInterviewEvaluationService
{
    private readonly IInterviewEvaluationRepository _evaluations;
    private readonly ApplicationDbContext _db;
    private readonly IAuditLogService _auditLog;

    public InterviewEvaluationService(IInterviewEvaluationRepository evaluations, ApplicationDbContext db, IAuditLogService auditLog)
    {
        _evaluations = evaluations;
        _db = db;
        _auditLog = auditLog;
    }

    public async Task<InterviewResult<InterviewEvaluationResponse>> SubmitEvaluationAsync(
        Guid hiringManagerUserId, Guid interviewId, SubmitInterviewEvaluationRequest request, CancellationToken cancellationToken)
    {
        // Only the assigned interviewer can find/evaluate; others get 404.
        var interview = await _evaluations.GetAssignedTrackedInterviewAsync(interviewId, hiringManagerUserId, cancellationToken);
        if (interview is null)
        {
            return InterviewResult<InterviewEvaluationResponse>.Fail(InterviewError.NotFound);
        }

        if (interview.Status == InterviewStatus.Cancelled)
        {
            return InterviewResult<InterviewEvaluationResponse>.Fail(
                InterviewError.Conflict, "A cancelled interview cannot be evaluated.");
        }

        if (interview.ScheduledStartUtc > DateTime.UtcNow)
        {
            return InterviewResult<InterviewEvaluationResponse>.Fail(
                InterviewError.Conflict, "An evaluation can only be submitted after the interview start time.");
        }

        var scoreError = ValidateScores(request);
        if (scoreError is not null)
        {
            return InterviewResult<InterviewEvaluationResponse>.Fail(InterviewError.ValidationFailed, scoreError);
        }

        if (await _evaluations.ExistsAsync(interviewId, hiringManagerUserId, cancellationToken))
        {
            return InterviewResult<InterviewEvaluationResponse>.Fail(
                InterviewError.Conflict, "You have already evaluated this interview.");
        }

        var now = DateTime.UtcNow;
        var evaluation = new InterviewEvaluation
        {
            Id = Guid.NewGuid(),
            InterviewId = interviewId,
            EvaluatorUserId = hiringManagerUserId,
            TechnicalScore = request.TechnicalScore,
            CommunicationScore = request.CommunicationScore,
            ProblemSolvingScore = request.ProblemSolvingScore,
            CultureFitScore = request.CultureFitScore,
            Recommendation = request.Recommendation!.Value,
            Strengths = TrimToNull(request.Strengths),
            Concerns = TrimToNull(request.Concerns),
            Comments = TrimToNull(request.Comments),
            SubmittedAtUtc = now,
        };

        _evaluations.AddEvaluation(evaluation);
        interview.Status = InterviewStatus.Completed;
        interview.CompletedAtUtc = now;
        interview.UpdatedAtUtc = now;
        _auditLog.Record(hiringManagerUserId, AuditActions.InterviewEvaluationSubmitted, AuditEntityTypes.InterviewEvaluation, evaluation.Id,
            "Submitted an interview evaluation.",
            new Dictionary<string, string?> { ["recommendation"] = evaluation.Recommendation.ToString() });

        try
        {
            // A single SaveChanges commits the evaluation insert and interview completion
            // atomically in one transaction. (An explicit user transaction is avoided
            // because the SQL Server retrying execution strategy disallows it.)
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Unique (InterviewId, EvaluatorUserId) index guards against a race.
            return InterviewResult<InterviewEvaluationResponse>.Fail(
                InterviewError.Conflict, "You have already evaluated this interview.");
        }

        var stored = await _evaluations.GetHiringManagerEvaluationAsync(interviewId, hiringManagerUserId, cancellationToken);
        return InterviewResult<InterviewEvaluationResponse>.Ok(Map(stored!));
    }

    public async Task<InterviewResult<InterviewEvaluationResponse>> GetHiringManagerEvaluationAsync(
        Guid hiringManagerUserId, Guid interviewId, CancellationToken cancellationToken)
    {
        var evaluation = await _evaluations.GetHiringManagerEvaluationAsync(interviewId, hiringManagerUserId, cancellationToken);
        return evaluation is null
            ? InterviewResult<InterviewEvaluationResponse>.Fail(InterviewError.NotFound)
            : InterviewResult<InterviewEvaluationResponse>.Ok(Map(evaluation));
    }

    public async Task<InterviewResult<InterviewEvaluationResponse>> GetRecruiterEvaluationAsync(
        Guid recruiterId, Guid interviewId, CancellationToken cancellationToken)
    {
        var evaluation = await _evaluations.GetRecruiterEvaluationAsync(interviewId, recruiterId, cancellationToken);
        return evaluation is null
            ? InterviewResult<InterviewEvaluationResponse>.Fail(InterviewError.NotFound)
            : InterviewResult<InterviewEvaluationResponse>.Ok(Map(evaluation));
    }

    private static string? ValidateScores(SubmitInterviewEvaluationRequest request)
    {
        int[] scores = { request.TechnicalScore, request.CommunicationScore, request.ProblemSolvingScore, request.CultureFitScore };
        if (scores.Any(s => s < 1 || s > 5))
        {
            return "Each score must be between 1 and 5.";
        }
        if (request.Recommendation is null)
        {
            return "A recommendation is required.";
        }
        return null;
    }

    private static string? TrimToNull(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static InterviewEvaluationResponse Map(InterviewEvaluation e) => new()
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
}
