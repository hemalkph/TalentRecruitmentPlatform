using Microsoft.EntityFrameworkCore;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.DTOs.Organizations;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Services;

/// <summary>
/// Organization and department management. Enforces case-insensitive name
/// uniqueness (via <see cref="NameNormalizer"/>) and blocks deletion of records
/// that are still referenced, returning typed errors the controller maps to
/// 404/409 — database foreign-key exceptions are never surfaced to callers.
/// </summary>
public class OrganizationService : IOrganizationService
{
    private readonly ApplicationDbContext _db;

    public OrganizationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync()
    {
        return await _db.Organizations
            .AsNoTracking()
            .OrderBy(o => o.Name)
            .Select(o => new OrganizationResponse
            {
                Id = o.Id,
                Name = o.Name,
                Description = o.Description,
                WebsiteUrl = o.WebsiteUrl,
                HeadquartersLocation = o.HeadquartersLocation,
                CreatedAtUtc = o.CreatedAtUtc,
                UpdatedAtUtc = o.UpdatedAtUtc
            })
            .ToListAsync();
    }

    public async Task<OrganizationResult<IReadOnlyList<DepartmentResponse>>> GetDepartmentsAsync(Guid organizationId)
    {
        var organizationExists = await _db.Organizations.AnyAsync(o => o.Id == organizationId);
        if (!organizationExists)
        {
            return OrganizationResult<IReadOnlyList<DepartmentResponse>>.Fail(OrganizationError.NotFound);
        }

        IReadOnlyList<DepartmentResponse> departments = await _db.Departments
            .AsNoTracking()
            .Where(d => d.OrganizationId == organizationId)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentResponse
            {
                Id = d.Id,
                OrganizationId = d.OrganizationId,
                Name = d.Name,
                Description = d.Description,
                CreatedAtUtc = d.CreatedAtUtc,
                UpdatedAtUtc = d.UpdatedAtUtc
            })
            .ToListAsync();

        return OrganizationResult<IReadOnlyList<DepartmentResponse>>.Ok(departments);
    }

    public async Task<OrganizationResult<OrganizationResponse>> CreateOrganizationAsync(CreateOrganizationRequest request)
    {
        var normalized = NameNormalizer.Normalize(request.Name);

        if (await _db.Organizations.AnyAsync(o => o.NormalizedName == normalized))
        {
            return OrganizationResult<OrganizationResponse>.Fail(OrganizationError.DuplicateName);
        }

        var now = DateTime.UtcNow;
        var organization = new Organization
        {
            Id = Guid.NewGuid(),
            Name = NameNormalizer.ToDisplayName(request.Name),
            NormalizedName = normalized,
            Description = TrimToNull(request.Description),
            WebsiteUrl = TrimToNull(request.WebsiteUrl),
            HeadquartersLocation = TrimToNull(request.HeadquartersLocation),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.Organizations.Add(organization);
        await _db.SaveChangesAsync();

        return OrganizationResult<OrganizationResponse>.Ok(MapOrganization(organization));
    }

    public async Task<OrganizationResult<OrganizationResponse>> UpdateOrganizationAsync(Guid id, UpdateOrganizationRequest request)
    {
        var organization = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (organization is null)
        {
            return OrganizationResult<OrganizationResponse>.Fail(OrganizationError.NotFound);
        }

        var normalized = NameNormalizer.Normalize(request.Name);
        if (await _db.Organizations.AnyAsync(o => o.NormalizedName == normalized && o.Id != id))
        {
            return OrganizationResult<OrganizationResponse>.Fail(OrganizationError.DuplicateName);
        }

        organization.Name = NameNormalizer.ToDisplayName(request.Name);
        organization.NormalizedName = normalized;
        organization.Description = TrimToNull(request.Description);
        organization.WebsiteUrl = TrimToNull(request.WebsiteUrl);
        organization.HeadquartersLocation = TrimToNull(request.HeadquartersLocation);
        organization.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return OrganizationResult<OrganizationResponse>.Ok(MapOrganization(organization));
    }

    public async Task<OrganizationResult> DeleteOrganizationAsync(Guid id)
    {
        var organization = await _db.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (organization is null)
        {
            return OrganizationResult.Fail(OrganizationError.NotFound);
        }

        // Explicit reference check — return 409 rather than leaking an FK violation.
        var referenced = await _db.Departments.AnyAsync(d => d.OrganizationId == id)
                         || await _db.JobPostings.AnyAsync(j => j.OrganizationId == id);
        if (referenced)
        {
            return OrganizationResult.Fail(OrganizationError.InUse);
        }

        _db.Organizations.Remove(organization);
        await _db.SaveChangesAsync();
        return OrganizationResult.Ok();
    }

    public async Task<OrganizationResult<DepartmentResponse>> CreateDepartmentAsync(CreateDepartmentRequest request)
    {
        var organizationExists = await _db.Organizations.AnyAsync(o => o.Id == request.OrganizationId);
        if (!organizationExists)
        {
            return OrganizationResult<DepartmentResponse>.Fail(OrganizationError.NotFound);
        }

        var normalized = NameNormalizer.Normalize(request.Name);
        if (await _db.Departments.AnyAsync(d => d.OrganizationId == request.OrganizationId && d.NormalizedName == normalized))
        {
            return OrganizationResult<DepartmentResponse>.Fail(OrganizationError.DuplicateName);
        }

        var now = DateTime.UtcNow;
        var department = new Department
        {
            Id = Guid.NewGuid(),
            OrganizationId = request.OrganizationId,
            Name = NameNormalizer.ToDisplayName(request.Name),
            NormalizedName = normalized,
            Description = TrimToNull(request.Description),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.Departments.Add(department);
        await _db.SaveChangesAsync();

        return OrganizationResult<DepartmentResponse>.Ok(MapDepartment(department));
    }

    public async Task<OrganizationResult<DepartmentResponse>> UpdateDepartmentAsync(Guid id, UpdateDepartmentRequest request)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (department is null)
        {
            return OrganizationResult<DepartmentResponse>.Fail(OrganizationError.NotFound);
        }

        var normalized = NameNormalizer.Normalize(request.Name);
        if (await _db.Departments.AnyAsync(d =>
                d.OrganizationId == department.OrganizationId && d.NormalizedName == normalized && d.Id != id))
        {
            return OrganizationResult<DepartmentResponse>.Fail(OrganizationError.DuplicateName);
        }

        department.Name = NameNormalizer.ToDisplayName(request.Name);
        department.NormalizedName = normalized;
        department.Description = TrimToNull(request.Description);
        department.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return OrganizationResult<DepartmentResponse>.Ok(MapDepartment(department));
    }

    public async Task<OrganizationResult> DeleteDepartmentAsync(Guid id)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (department is null)
        {
            return OrganizationResult.Fail(OrganizationError.NotFound);
        }

        var referenced = await _db.JobPostings.AnyAsync(j => j.DepartmentId == id);
        if (referenced)
        {
            return OrganizationResult.Fail(OrganizationError.InUse);
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        return OrganizationResult.Ok();
    }

    private static string? TrimToNull(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static OrganizationResponse MapOrganization(Organization o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        Description = o.Description,
        WebsiteUrl = o.WebsiteUrl,
        HeadquartersLocation = o.HeadquartersLocation,
        CreatedAtUtc = o.CreatedAtUtc,
        UpdatedAtUtc = o.UpdatedAtUtc
    };

    private static DepartmentResponse MapDepartment(Department d) => new()
    {
        Id = d.Id,
        OrganizationId = d.OrganizationId,
        Name = d.Name,
        Description = d.Description,
        CreatedAtUtc = d.CreatedAtUtc,
        UpdatedAtUtc = d.UpdatedAtUtc
    };
}
