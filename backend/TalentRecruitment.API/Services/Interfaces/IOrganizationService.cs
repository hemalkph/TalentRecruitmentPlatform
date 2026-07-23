using TalentRecruitment.API.DTOs.Organizations;

namespace TalentRecruitment.API.Services.Interfaces;

/// <summary>Reasons an organization/department operation did not succeed.</summary>
public enum OrganizationError
{
    None = 0,
    NotFound,
    DuplicateName,
    InUse
}

/// <summary>Result of an organization operation that returns a value.</summary>
public record OrganizationResult<T>
{
    public bool Succeeded { get; init; }
    public OrganizationError Error { get; init; }
    public T? Value { get; init; }

    public static OrganizationResult<T> Ok(T value) =>
        new() { Succeeded = true, Error = OrganizationError.None, Value = value };

    public static OrganizationResult<T> Fail(OrganizationError error) =>
        new() { Succeeded = false, Error = error };
}

/// <summary>Result of an organization operation that returns no value.</summary>
public record OrganizationResult
{
    public bool Succeeded { get; init; }
    public OrganizationError Error { get; init; }

    public static OrganizationResult Ok() =>
        new() { Succeeded = true, Error = OrganizationError.None };

    public static OrganizationResult Fail(OrganizationError error) =>
        new() { Succeeded = false, Error = error };
}

/// <summary>
/// Application service for organization and department management. Listing is
/// available to any authenticated user; mutations are restricted to Administrators
/// at the controller. Uniqueness and referential-integrity rules live here.
/// </summary>
public interface IOrganizationService
{
    Task<IReadOnlyList<OrganizationResponse>> GetOrganizationsAsync();

    Task<OrganizationResult<IReadOnlyList<DepartmentResponse>>> GetDepartmentsAsync(Guid organizationId);

    Task<OrganizationResult<OrganizationResponse>> CreateOrganizationAsync(CreateOrganizationRequest request);

    Task<OrganizationResult<OrganizationResponse>> UpdateOrganizationAsync(Guid id, UpdateOrganizationRequest request);

    Task<OrganizationResult> DeleteOrganizationAsync(Guid id);

    Task<OrganizationResult<DepartmentResponse>> CreateDepartmentAsync(CreateDepartmentRequest request);

    Task<OrganizationResult<DepartmentResponse>> UpdateDepartmentAsync(Guid id, UpdateDepartmentRequest request);

    Task<OrganizationResult> DeleteDepartmentAsync(Guid id);
}
