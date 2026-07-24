using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.Domain.Entities;

/// <summary>
/// A hiring manager's evaluation of an interview. Exactly one evaluation per
/// (interview, evaluator) — enforced by a unique index — and only the assigned
/// interviewer may submit it. The overall/average score is never stored: it is
/// derived from the four category scores.
/// </summary>
public class InterviewEvaluation
{
    public Guid Id { get; set; }

    public Guid InterviewId { get; set; }

    /// <summary>Hiring manager (identity user id) who submitted — from the JWT.</summary>
    public Guid EvaluatorUserId { get; set; }

    public int TechnicalScore { get; set; }

    public int CommunicationScore { get; set; }

    public int ProblemSolvingScore { get; set; }

    public int CultureFitScore { get; set; }

    public EvaluationRecommendation Recommendation { get; set; }

    public string? Strengths { get; set; }

    public string? Concerns { get; set; }

    public string? Comments { get; set; }

    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The interview being evaluated.</summary>
    public Interview Interview { get; set; } = null!;

    /// <summary>The hiring manager that submitted the evaluation.</summary>
    public ApplicationUser Evaluator { get; set; } = null!;

    /// <summary>Average of the four category scores (derived, never persisted), 2 decimals.</summary>
    public decimal AverageScore =>
        Math.Round((TechnicalScore + CommunicationScore + ProblemSolvingScore + CultureFitScore) / 4m, 2,
            MidpointRounding.AwayFromZero);
}
