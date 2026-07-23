using System.Security.Claims;
using TalentRecruitment.API.Domain.Constants;

namespace TalentRecruitment.API.Extensions;

/// <summary>
/// Helpers for reading the authenticated user's identity from JWT claims,
/// so token parsing is not duplicated across controllers.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the authenticated user's id from the "sub" claim (falling back to
    /// the standard name-identifier claim), or null when not present/parseable.
    /// </summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(AppClaimTypes.Subject)
                      ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(subject, out var userId) ? userId : null;
    }
}
