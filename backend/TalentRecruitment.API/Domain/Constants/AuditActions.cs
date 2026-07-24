namespace TalentRecruitment.API.Domain.Constants;

/// <summary>Stable action names for audit records (never renamed once shipped).</summary>
public static class AuditActions
{
    // Administration
    public const string UserDeactivated = "UserDeactivated";
    public const string UserReactivated = "UserReactivated";
    public const string UserRoleChanged = "UserRoleChanged";

    // Jobs
    public const string JobCreated = "JobCreated";
    public const string JobUpdated = "JobUpdated";
    public const string JobPublished = "JobPublished";
    public const string JobClosed = "JobClosed";
    public const string JobArchived = "JobArchived";

    // Applications
    public const string ApplicationSubmitted = "ApplicationSubmitted";
    public const string ApplicationWithdrawn = "ApplicationWithdrawn";
    public const string ApplicationStatusChanged = "ApplicationStatusChanged";

    // Interviews & evaluations
    public const string InterviewScheduled = "InterviewScheduled";
    public const string InterviewUpdated = "InterviewUpdated";
    public const string InterviewCancelled = "InterviewCancelled";
    public const string InterviewEvaluationSubmitted = "InterviewEvaluationSubmitted";
}

/// <summary>Stable entity-type names used in audit records.</summary>
public static class AuditEntityTypes
{
    public const string User = "User";
    public const string Job = "Job";
    public const string Application = "Application";
    public const string Interview = "Interview";
    public const string InterviewEvaluation = "InterviewEvaluation";
}
