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
    }
}
