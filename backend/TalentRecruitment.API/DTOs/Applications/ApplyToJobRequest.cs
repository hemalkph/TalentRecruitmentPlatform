using System.ComponentModel.DataAnnotations;

namespace TalentRecruitment.API.DTOs.Applications;

/// <summary>
/// Payload to apply to a job. The job id comes from the route and the candidate is
/// resolved from the JWT — neither is accepted in the body.
/// </summary>
public class ApplyToJobRequest
{
    [MaxLength(3000)]
    public string? CoverLetter { get; set; }
}
