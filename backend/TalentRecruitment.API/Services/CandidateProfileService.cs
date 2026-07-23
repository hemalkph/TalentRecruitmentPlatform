using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Candidates;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Candidate profile and skill management. Business rules (ownership, skill
/// normalization/reuse, duplicate prevention) live here, not in controllers.
/// </summary>
public class CandidateProfileService : ICandidateProfileService
{
    private const int MaxSkillSearchResults = 20;

    private readonly ApplicationDbContext _db;

    public CandidateProfileService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CandidateProfileResponse?> GetCandidateProfileAsync(Guid userId)
    {
        var profile = await _db.CandidateProfiles
            .AsNoTracking()
            .Include(p => p.CandidateSkills)
            .ThenInclude(cs => cs.Skill)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        return profile is null ? null : MapProfile(profile);
    }

    public async Task<CandidateProfileResponse> UpsertCandidateProfileAsync(
        Guid userId, UpsertCandidateProfileRequest request)
    {
        var profile = await _db.CandidateProfiles
            .Include(p => p.CandidateSkills)
            .ThenInclude(cs => cs.Skill)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        var now = DateTime.UtcNow;

        if (profile is null)
        {
            // Create — one profile per user is also guaranteed by the unique index.
            profile = new CandidateProfile
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CreatedAtUtc = now
            };
            _db.CandidateProfiles.Add(profile);
        }

        profile.Headline = request.Headline.Trim();
        profile.ProfessionalSummary = (request.ProfessionalSummary ?? string.Empty).Trim();
        profile.PhoneNumber = (request.PhoneNumber ?? string.Empty).Trim();
        profile.Location = (request.Location ?? string.Empty).Trim();
        profile.YearsOfExperience = request.YearsOfExperience;
        profile.EducationLevel = request.EducationLevel!.Value;
        profile.UpdatedAtUtc = now;

        await _db.SaveChangesAsync();
        return MapProfile(profile);
    }

    public async Task<CandidateResult<IReadOnlyList<CandidateSkillResponse>>> GetCandidateSkillsAsync(Guid userId)
    {
        var profile = await _db.CandidateProfiles
            .AsNoTracking()
            .Include(p => p.CandidateSkills)
            .ThenInclude(cs => cs.Skill)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (profile is null)
        {
            return CandidateResult<IReadOnlyList<CandidateSkillResponse>>.Fail(CandidateError.ProfileNotFound);
        }

        IReadOnlyList<CandidateSkillResponse> skills = profile.CandidateSkills
            .OrderBy(cs => cs.Skill.Name)
            .Select(MapSkill)
            .ToList();

        return CandidateResult<IReadOnlyList<CandidateSkillResponse>>.Ok(skills);
    }

    public async Task<CandidateResult<CandidateSkillResponse>> AddCandidateSkillAsync(
        Guid userId, AddCandidateSkillRequest request)
    {
        var profile = await _db.CandidateProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
        if (profile is null)
        {
            return CandidateResult<CandidateSkillResponse>.Fail(CandidateError.ProfileNotFound);
        }

        var normalizedName = SkillNormalizer.Normalize(request.SkillName);

        // Reuse an existing shared skill (case-insensitively) or create a new one.
        var skill = await _db.Skills.FirstOrDefaultAsync(s => s.NormalizedName == normalizedName);
        if (skill is null)
        {
            skill = new Skill
            {
                Id = Guid.NewGuid(),
                Name = SkillNormalizer.ToDisplayName(request.SkillName),
                NormalizedName = normalizedName,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.Skills.Add(skill);
        }
        else
        {
            var alreadyHasSkill = await _db.CandidateSkills
                .AnyAsync(cs => cs.CandidateProfileId == profile.Id && cs.SkillId == skill.Id);
            if (alreadyHasSkill)
            {
                return CandidateResult<CandidateSkillResponse>.Fail(CandidateError.DuplicateSkill);
            }
        }

        var candidateSkill = new CandidateSkill
        {
            CandidateProfileId = profile.Id,
            SkillId = skill.Id,
            ProficiencyLevel = request.ProficiencyLevel!.Value,
            YearsOfExperience = request.YearsOfExperience
        };
        _db.CandidateSkills.Add(candidateSkill);

        await _db.SaveChangesAsync();

        return CandidateResult<CandidateSkillResponse>.Ok(new CandidateSkillResponse
        {
            SkillId = skill.Id,
            SkillName = skill.Name,
            ProficiencyLevel = candidateSkill.ProficiencyLevel,
            YearsOfExperience = candidateSkill.YearsOfExperience
        });
    }

    public async Task<CandidateResult<CandidateSkillResponse>> UpdateCandidateSkillAsync(
        Guid userId, Guid skillId, UpdateCandidateSkillRequest request)
    {
        var candidateSkill = await _db.CandidateSkills
            .Include(cs => cs.Skill)
            .Include(cs => cs.CandidateProfile)
            .FirstOrDefaultAsync(cs => cs.SkillId == skillId && cs.CandidateProfile.UserId == userId);

        if (candidateSkill is null)
        {
            return CandidateResult<CandidateSkillResponse>.Fail(CandidateError.SkillNotFound);
        }

        candidateSkill.ProficiencyLevel = request.ProficiencyLevel!.Value;
        candidateSkill.YearsOfExperience = request.YearsOfExperience;

        await _db.SaveChangesAsync();
        return CandidateResult<CandidateSkillResponse>.Ok(MapSkill(candidateSkill));
    }

    public async Task<CandidateResult> RemoveCandidateSkillAsync(Guid userId, Guid skillId)
    {
        var candidateSkill = await _db.CandidateSkills
            .Include(cs => cs.CandidateProfile)
            .FirstOrDefaultAsync(cs => cs.SkillId == skillId && cs.CandidateProfile.UserId == userId);

        if (candidateSkill is null)
        {
            return CandidateResult.Fail(CandidateError.SkillNotFound);
        }

        // Remove only the join row; the shared Skill record is preserved.
        _db.CandidateSkills.Remove(candidateSkill);
        await _db.SaveChangesAsync();
        return CandidateResult.Ok();
    }

    public async Task<IReadOnlyList<SkillSearchResponse>> SearchSkillsAsync(string search)
    {
        var trimmed = search.Trim();
        if (trimmed.Length == 0)
        {
            return Array.Empty<SkillSearchResponse>();
        }

        // Both sides are upper-invariant so matching is case-insensitive on any provider.
        var normalizedSearch = trimmed.ToUpperInvariant();

        return await _db.Skills
            .AsNoTracking()
            .Where(s => s.NormalizedName.Contains(normalizedSearch))
            .OrderBy(s => s.Name)
            .Take(MaxSkillSearchResults)
            .Select(s => new SkillSearchResponse { Id = s.Id, Name = s.Name })
            .ToListAsync();
    }

    private static CandidateProfileResponse MapProfile(CandidateProfile profile) => new()
    {
        Id = profile.Id,
        Headline = profile.Headline,
        ProfessionalSummary = profile.ProfessionalSummary,
        PhoneNumber = profile.PhoneNumber,
        Location = profile.Location,
        YearsOfExperience = profile.YearsOfExperience,
        EducationLevel = profile.EducationLevel,
        CreatedAtUtc = profile.CreatedAtUtc,
        UpdatedAtUtc = profile.UpdatedAtUtc,
        Skills = profile.CandidateSkills
            .OrderBy(cs => cs.Skill.Name)
            .Select(MapSkill)
            .ToList()
    };

    private static CandidateSkillResponse MapSkill(CandidateSkill candidateSkill) => new()
    {
        SkillId = candidateSkill.SkillId,
        SkillName = candidateSkill.Skill.Name,
        ProficiencyLevel = candidateSkill.ProficiencyLevel,
        YearsOfExperience = candidateSkill.YearsOfExperience
    };
}
