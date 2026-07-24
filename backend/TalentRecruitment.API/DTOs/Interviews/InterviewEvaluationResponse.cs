using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// An interview evaluation (safe projection). Visible to the assigned hiring manager
/// (their own submission) and the recruiter that owns the job — never the candidate.
/// The average is derived, not a stored/editable value.
/// </summary>
public record InterviewEvaluationResponse
{
    public Guid Id { get; init; }

    public Guid InterviewId { get; init; }

    public string EvaluatorName { get; init; } = string.Empty;

    public int TechnicalScore { get; init; }

    public int CommunicationScore { get; init; }

    public int ProblemSolvingScore { get; init; }

    public int CultureFitScore { get; init; }

    public decimal AverageScore { get; init; }

    public EvaluationRecommendation Recommendation { get; init; }

    public string? Strengths { get; init; }

    public string? Concerns { get; init; }

    public string? Comments { get; init; }

    public DateTime SubmittedAtUtc { get; init; }
}
