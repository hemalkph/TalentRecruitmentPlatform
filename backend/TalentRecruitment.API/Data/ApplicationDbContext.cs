using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Data;

/// <summary>
/// EF Core database context for the platform, backed by ASP.NET Core Identity
/// with <see cref="Guid"/> keys.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();

    public DbSet<Skill> Skills => Set<Skill>();

    public DbSet<CandidateSkill> CandidateSkills => Set<CandidateSkill>();

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<JobPosting> JobPostings => Set<JobPosting>();

    public DbSet<JobSkill> JobSkills => Set<JobSkill>();

    public DbSet<JobApplication> JobApplications => Set<JobApplication>();

    public DbSet<ApplicationStatusHistory> ApplicationStatusHistories => Set<ApplicationStatusHistory>();

    public DbSet<Interview> Interviews => Set<Interview>();

    public DbSet<InterviewEvaluation> InterviewEvaluations => Set<InterviewEvaluation>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(256);
        });

        builder.Entity<CandidateProfile>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Headline).IsRequired().HasMaxLength(150);
            entity.Property(p => p.ProfessionalSummary).HasMaxLength(2000);
            entity.Property(p => p.PhoneNumber).HasMaxLength(30);
            entity.Property(p => p.Location).HasMaxLength(150);

            // Store the enum as a readable string rather than an integer.
            entity.Property(p => p.EducationLevel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            // One profile per user.
            entity.HasIndex(p => p.UserId).IsUnique();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_CandidateProfile_YearsOfExperience",
                "[YearsOfExperience] >= 0 AND [YearsOfExperience] <= 60"));

            // One-to-one with the identity user; deleting the user removes the profile.
            entity.HasOne(p => p.User)
                .WithOne(u => u.CandidateProfile)
                .HasForeignKey<CandidateProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Skill>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.Property(s => s.NormalizedName).IsRequired().HasMaxLength(100);

            entity.HasIndex(s => s.NormalizedName).IsUnique();
        });

        builder.Entity<CandidateSkill>(entity =>
        {
            // Composite primary key prevents a candidate holding the same skill twice.
            entity.HasKey(cs => new { cs.CandidateProfileId, cs.SkillId });

            entity.Property(cs => cs.ProficiencyLevel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_CandidateSkill_YearsOfExperience",
                "[YearsOfExperience] >= 0 AND [YearsOfExperience] <= 60"));

            // Deleting a profile removes its skill links.
            entity.HasOne(cs => cs.CandidateProfile)
                .WithMany(p => p.CandidateSkills)
                .HasForeignKey(cs => cs.CandidateProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            // Removing a CandidateSkill must never delete the shared Skill;
            // Restrict also blocks deleting a Skill that is still referenced.
            entity.HasOne(cs => cs.Skill)
                .WithMany(s => s.CandidateSkills)
                .HasForeignKey(cs => cs.SkillId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Organization>(entity =>
        {
            entity.HasKey(o => o.Id);

            entity.Property(o => o.Name).IsRequired().HasMaxLength(200);
            entity.Property(o => o.NormalizedName).IsRequired().HasMaxLength(200);
            entity.Property(o => o.Description).HasMaxLength(2000);
            entity.Property(o => o.WebsiteUrl).HasMaxLength(500);
            entity.Property(o => o.HeadquartersLocation).HasMaxLength(200);

            // Case-insensitive uniqueness across organizations.
            entity.HasIndex(o => o.NormalizedName).IsUnique();
        });

        builder.Entity<Department>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Name).IsRequired().HasMaxLength(150);
            entity.Property(d => d.NormalizedName).IsRequired().HasMaxLength(150);
            entity.Property(d => d.Description).HasMaxLength(1000);

            // The same department name may exist in different organizations, but
            // not twice within one organization.
            entity.HasIndex(d => new { d.OrganizationId, d.NormalizedName }).IsUnique();

            // Deleting an organization must not cascade-delete departments (and
            // through them, jobs); references are checked explicitly in the service.
            entity.HasOne(d => d.Organization)
                .WithMany(o => o.Departments)
                .HasForeignKey(d => d.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<JobPosting>(entity =>
        {
            entity.HasKey(j => j.Id);

            entity.Property(j => j.Title).IsRequired().HasMaxLength(200);
            entity.Property(j => j.Description).IsRequired().HasMaxLength(5000);
            entity.Property(j => j.Responsibilities).HasMaxLength(5000);
            entity.Property(j => j.Location).HasMaxLength(200);
            entity.Property(j => j.Currency).HasMaxLength(3);

            // Store enums as readable strings rather than integers.
            entity.Property(j => j.EmploymentType).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(j => j.WorkplaceType).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(j => j.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(j => j.MinimumEducationLevel).HasConversion<string>().HasMaxLength(20).IsRequired();

            entity.Property(j => j.SalaryMinimum).HasPrecision(18, 2);
            entity.Property(j => j.SalaryMaximum).HasPrecision(18, 2);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_JobPosting_MinimumYearsExperience",
                    "[MinimumYearsExperience] >= 0 AND [MinimumYearsExperience] <= 60");
                t.HasCheckConstraint(
                    "CK_JobPosting_SalaryMinimum",
                    "[SalaryMinimum] IS NULL OR [SalaryMinimum] >= 0");
                t.HasCheckConstraint(
                    "CK_JobPosting_SalaryMaximum",
                    "[SalaryMaximum] IS NULL OR [SalaryMaximum] >= 0");
                t.HasCheckConstraint(
                    "CK_JobPosting_SalaryRange",
                    "[SalaryMinimum] IS NULL OR [SalaryMaximum] IS NULL OR [SalaryMaximum] >= [SalaryMinimum]");
            });

            // Deleting an organization or department must not cascade-delete jobs.
            entity.HasOne(j => j.Organization)
                .WithMany(o => o.JobPostings)
                .HasForeignKey(j => j.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(j => j.Department)
                .WithMany(d => d.JobPostings)
                .HasForeignKey(j => j.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Deleting a recruiter must not cascade-delete their jobs.
            entity.HasOne(j => j.CreatedByRecruiter)
                .WithMany(u => u.CreatedJobPostings)
                .HasForeignKey(j => j.CreatedByRecruiterId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<JobSkill>(entity =>
        {
            // Composite key prevents a posting listing the same skill twice.
            entity.HasKey(js => new { js.JobPostingId, js.SkillId });

            entity.Property(js => js.MinimumProficiencyLevel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.ToTable(t => t.HasCheckConstraint(
                "CK_JobSkill_MinimumYearsExperience",
                "[MinimumYearsExperience] >= 0 AND [MinimumYearsExperience] <= 60"));

            // Deleting a job removes its skill links.
            entity.HasOne(js => js.JobPosting)
                .WithMany(j => j.JobSkills)
                .HasForeignKey(js => js.JobPostingId)
                .OnDelete(DeleteBehavior.Cascade);

            // Removing a JobSkill must never delete the shared Skill; Restrict also
            // blocks deleting a Skill that is still referenced by a posting.
            entity.HasOne(js => js.Skill)
                .WithMany()
                .HasForeignKey(js => js.SkillId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.CoverLetter).HasMaxLength(3000);

            entity.Property(a => a.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            // A candidate may apply to a given job at most once.
            entity.HasIndex(a => new { a.JobPostingId, a.CandidateProfileId }).IsUnique();

            // Query-support indexes.
            entity.HasIndex(a => a.Status);
            entity.HasIndex(a => a.CandidateProfileId);
            entity.HasIndex(a => a.JobPostingId);

            // Applications are never cascade-deleted with the job or candidate profile.
            entity.HasOne(a => a.JobPosting)
                .WithMany(j => j.Applications)
                .HasForeignKey(a => a.JobPostingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.CandidateProfile)
                .WithMany(p => p.Applications)
                .HasForeignKey(a => a.CandidateProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationStatusHistory>(entity =>
        {
            entity.HasKey(h => h.Id);

            entity.Property(h => h.FromStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(h => h.ToStatus)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(h => h.Note).HasMaxLength(1000);

            // Fast chronological lookup of an application's history.
            entity.HasIndex(h => new { h.JobApplicationId, h.ChangedAtUtc });

            // Deleting an application removes its history; the changing user is retained.
            entity.HasOne(h => h.JobApplication)
                .WithMany(a => a.StatusHistory)
                .HasForeignKey(h => h.JobApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(h => h.ChangedByUser)
                .WithMany(u => u.ApplicationStatusChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Interview>(entity =>
        {
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Title).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Location).HasMaxLength(500);
            entity.Property(i => i.MeetingLink).HasMaxLength(1000);
            entity.Property(i => i.Notes).HasMaxLength(2000);

            entity.Property(i => i.Mode).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(i => i.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Interview_RoundNumber", "[RoundNumber] >= 1");
                t.HasCheckConstraint("CK_Interview_EndAfterStart", "[ScheduledEndUtc] > [ScheduledStartUtc]");
            });

            // One interview per round number per application.
            entity.HasIndex(i => new { i.JobApplicationId, i.RoundNumber }).IsUnique();
            // Query-support indexes.
            entity.HasIndex(i => i.JobApplicationId);
            entity.HasIndex(i => new { i.InterviewerUserId, i.ScheduledStartUtc });
            entity.HasIndex(i => new { i.Status, i.ScheduledStartUtc });
            entity.HasIndex(i => i.ScheduledByUserId);

            // Interviews are never cascade-deleted with the application or the users.
            entity.HasOne(i => i.JobApplication)
                .WithMany(a => a.Interviews)
                .HasForeignKey(i => i.JobApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.ScheduledBy)
                .WithMany(u => u.InterviewsScheduled)
                .HasForeignKey(i => i.ScheduledByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Interviewer)
                .WithMany(u => u.InterviewsAssigned)
                .HasForeignKey(i => i.InterviewerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InterviewEvaluation>(entity =>
        {
            entity.HasKey(e => e.Id);

            // The average is derived and never stored.
            entity.Ignore(e => e.AverageScore);

            entity.Property(e => e.Recommendation).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.Strengths).HasMaxLength(2000);
            entity.Property(e => e.Concerns).HasMaxLength(2000);
            entity.Property(e => e.Comments).HasMaxLength(3000);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_InterviewEvaluation_TechnicalScore", "[TechnicalScore] >= 1 AND [TechnicalScore] <= 5");
                t.HasCheckConstraint("CK_InterviewEvaluation_CommunicationScore", "[CommunicationScore] >= 1 AND [CommunicationScore] <= 5");
                t.HasCheckConstraint("CK_InterviewEvaluation_ProblemSolvingScore", "[ProblemSolvingScore] >= 1 AND [ProblemSolvingScore] <= 5");
                t.HasCheckConstraint("CK_InterviewEvaluation_CultureFitScore", "[CultureFitScore] >= 1 AND [CultureFitScore] <= 5");
            });

            // One evaluation per (interview, evaluator).
            entity.HasIndex(e => new { e.InterviewId, e.EvaluatorUserId }).IsUnique();
            entity.HasIndex(e => e.InterviewId);

            // Deleting an interview removes its evaluation; the evaluator is retained.
            entity.HasOne(e => e.Interview)
                .WithOne(i => i.Evaluation)
                .HasForeignKey<InterviewEvaluation>(e => e.InterviewId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Evaluator)
                .WithMany(u => u.InterviewEvaluations)
                .HasForeignKey(e => e.EvaluatorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Action).IsRequired().HasMaxLength(150);
            entity.Property(a => a.EntityType).IsRequired().HasMaxLength(150);
            entity.Property(a => a.Description).IsRequired().HasMaxLength(1000);
            entity.Property(a => a.MetadataJson).HasMaxLength(4000);
            entity.Property(a => a.CreatedAtUtc).IsRequired();

            // Query-support indexes for the administrator audit search.
            entity.HasIndex(a => a.CreatedAtUtc);
            entity.HasIndex(a => new { a.ActorUserId, a.CreatedAtUtc });
            entity.HasIndex(a => new { a.Action, a.CreatedAtUtc });
            entity.HasIndex(a => new { a.EntityType, a.EntityId });

            // Never cascade-delete audit history; the actor is retained (SetNull) even if
            // the user were ever removed (user deletion is not implemented).
            entity.HasOne(a => a.ActorUser)
                .WithMany()
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
