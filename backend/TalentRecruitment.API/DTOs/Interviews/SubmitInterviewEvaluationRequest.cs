using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Payload for the assigned hiring manager to submit an interview evaluation. The
/// evaluator comes from the JWT; the overall/average score is never accepted — it is
/// derived from the four category scores.
/// </summary>
public class SubmitInterviewEvaluationRequest
{
    [Range(1, 5)]
    public int TechnicalScore { get; set; }

    [Range(1, 5)]
    public int CommunicationScore { get; set; }

    [Range(1, 5)]
    public int ProblemSolvingScore { get; set; }

    [Range(1, 5)]
    public int CultureFitScore { get; set; }

    [Required]
    [EnumDataType(typeof(EvaluationRecommendation))]
    public EvaluationRecommendation? Recommendation { get; set; }

    [MaxLength(2000)]
    public string? Strengths { get; set; }

    [MaxLength(2000)]
    public string? Concerns { get; set; }

    [MaxLength(3000)]
    public string? Comments { get; set; }
}
