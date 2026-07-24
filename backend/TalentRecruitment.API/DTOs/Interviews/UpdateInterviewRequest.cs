using System.ComponentModel.DataAnnotations;
using TalentRecruitment.API.Domain.Enums;

namespace TalentRecruitment.API.DTOs.Interviews;

/// <summary>
/// Payload to update a Scheduled interview. The round number is fixed at creation and
/// is not editable here. Ownership is enforced from the JWT, not this body.
/// </summary>
public class UpdateInterviewRequest
{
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
