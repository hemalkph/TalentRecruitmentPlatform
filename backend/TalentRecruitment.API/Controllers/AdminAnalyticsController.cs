using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.DTOs.Analytics;
using TalentRecruitment.API.Extensions;
using TalentRecruitment.API.Services.Interfaces;

namespace TalentRecruitment.API.Controllers;

/// <summary>Platform-wide administrator analytics — Administrator-only, read-only.</summary>
[ApiController]
[Authorize(Roles = RoleNames.Administrator)]
public class AdminAnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public AdminAnalyticsController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("api/admin/analytics/overview")]
    [ProducesResponseType(typeof(AdminAnalyticsOverviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOverview([FromQuery] AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        if (AnalyticsDateRange.IsInvalid(range, out var error)) return BadRequest(new { message = error });
        return Ok(await _analytics.GetAdminOverviewAsync(range, cancellationToken));
    }

    [HttpGet("api/admin/analytics/hiring-funnel")]
    [ProducesResponseType(typeof(HiringFunnelResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetHiringFunnel([FromQuery] AnalyticsDateRangeRequest range, CancellationToken cancellationToken)
    {
        if (User.GetUserId() is null) return Unauthorized();
        if (AnalyticsDateRange.IsInvalid(range, out var error)) return BadRequest(new { message = error });
        return Ok(await _analytics.GetHiringFunnelAsync(range, cancellationToken));
    }
}

/// <summary>Shared validation for analytics date ranges.</summary>
internal static class AnalyticsDateRange
{
    public static bool IsInvalid(AnalyticsDateRangeRequest range, out string? error)
    {
        if (range.FromUtc is { } from && range.ToUtc is { } to && to < from)
        {
            error = "ToUtc must be greater than or equal to FromUtc.";
            return true;
        }
        error = null;
        return false;
    }
}
