using Microsoft.AspNetCore.Identity;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;

namespace TalentRecruitment.API.Data;

/// <summary>
/// Seeds the four required roles and, only when explicitly configured, a single
/// Administrator account. No email or password is ever hardcoded, an existing
/// administrator's password is never overwritten, and no secret values are logged.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DataSeeder");

        await SeedRolesAsync(roleManager, logger);
        await SeedAdministratorAsync(userManager, configuration, logger);
        await SeedRecruiterAsync(userManager, configuration, logger);
        await SeedHiringManagerAsync(userManager, configuration, logger);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager, ILogger logger)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                if (result.Succeeded)
                {
                    logger.LogInformation("Created role {Role}.", roleName);
                }
                else
                {
                    logger.LogError("Failed to create role {Role}: {Errors}",
                        roleName, string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    private static async Task SeedAdministratorAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];

        // Administrator seeding is opt-in: both values must be supplied (via user
        // secrets / environment). Values themselves are never read into logs.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation(
                "Administrator seeding skipped: SeedAdmin:Email and SeedAdmin:Password are not both configured.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Never overwrite an existing administrator's password.
            if (!await userManager.IsInRoleAsync(existing, RoleNames.Administrator))
            {
                await userManager.AddToRoleAsync(existing, RoleNames.Administrator);
                logger.LogInformation("Existing account promoted to Administrator; password left unchanged.");
            }
            else
            {
                logger.LogInformation("Administrator account already present; no changes made.");
            }

            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = configuration["SeedAdmin:FullName"] ?? "Platform Administrator",
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            logger.LogError("Failed to create Administrator account: {Errors}",
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, RoleNames.Administrator);
        logger.LogInformation("Administrator account created from configured SeedAdmin values.");
    }

    private static async Task SeedRecruiterAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedRecruiter:Email"];
        var password = configuration["SeedRecruiter:Password"];
        var fullName = configuration["SeedRecruiter:FullName"];

        // Recruiter seeding is opt-in: all three values must be supplied (via user
        // secrets / environment). Values themselves are never read into logs.
        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(fullName))
        {
            logger.LogInformation(
                "Recruiter seeding skipped: SeedRecruiter:Email, SeedRecruiter:Password and SeedRecruiter:FullName are not all configured.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Never overwrite an existing account's password.
            if (!await userManager.IsInRoleAsync(existing, RoleNames.Recruiter))
            {
                await userManager.AddToRoleAsync(existing, RoleNames.Recruiter);
                logger.LogInformation("Existing account promoted to Recruiter; password left unchanged.");
            }
            else
            {
                logger.LogInformation("Recruiter account already present; no changes made.");
            }

            return;
        }

        var recruiter = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(recruiter, password);
        if (!createResult.Succeeded)
        {
            logger.LogError("Failed to create Recruiter account: {Errors}",
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(recruiter, RoleNames.Recruiter);
        logger.LogInformation("Recruiter account created from configured SeedRecruiter values.");
    }

    private static async Task SeedHiringManagerAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["SeedHiringManager:Email"];
        var password = configuration["SeedHiringManager:Password"];
        var fullName = configuration["SeedHiringManager:FullName"];

        // Hiring-manager seeding is opt-in: all three values must be supplied (via user
        // secrets / environment). Values themselves are never read into logs.
        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(fullName))
        {
            logger.LogInformation(
                "Hiring-manager seeding skipped: SeedHiringManager:Email, SeedHiringManager:Password and SeedHiringManager:FullName are not all configured.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Never recreate or overwrite an existing account's password.
            if (!await userManager.IsInRoleAsync(existing, RoleNames.HiringManager))
            {
                await userManager.AddToRoleAsync(existing, RoleNames.HiringManager);
                logger.LogInformation("Existing account promoted to HiringManager; password left unchanged.");
            }
            else
            {
                logger.LogInformation("Hiring-manager account already present; no changes made.");
            }

            return;
        }

        var hiringManager = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(hiringManager, password);
        if (!createResult.Succeeded)
        {
            logger.LogError("Failed to create Hiring-manager account: {Errors}",
                string.Join("; ", createResult.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(hiringManager, RoleNames.HiringManager);
        logger.LogInformation("Hiring-manager account created from configured SeedHiringManager values.");
    }
}
