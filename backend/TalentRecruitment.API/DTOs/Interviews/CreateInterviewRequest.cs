using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Payload to schedule an interview round. The scheduling recruiter comes from the
/// JWT and the application from the route — never from this body. Mode-specific
/// requirements (Online → meeting link, InPerson → location) are enforced in the service.
/// </summary>
public class CreateInterviewRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Round number must be at least 1.")]
    public int RoundNumber { get; set; } = 1;

    [Required]
    [MaxLength(200)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be blank.")]
    public string Title { get; set; } = string.Empty;

    [Required]
    public Guid InterviewerUserId { get; set; }

    [Required]
    [EnumDataType(typeof(InterviewMode))]
    public InterviewMode? Mode { get; set; }

    [Required]
    public DateTime? ScheduledStartUtc { get; set; }

    [Required]
    public DateTime? ScheduledEndUtc { get; set; }

    [MaxLength(500)]
    public string? Location { get; set; }

    [MaxLength(1000)]
    public string? MeetingLink { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }
}
