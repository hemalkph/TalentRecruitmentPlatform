using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TalentRecruitment.API.Data;

/// <summary>
/// Design-time factory used by the EF Core tools (e.g. <c>dotnet ef migrations add</c>).
///
/// Migration <em>generation</em> only builds the model and never opens a connection,
/// so when no <c>DefaultConnection</c> is configured a harmless design-time
/// placeholder is used. A real <c>DefaultConnection</c> (from user secrets,
/// environment variables, or configuration) is honoured when present so that
/// <c>dotnet ef database update</c> targets the actual Azure SQL database.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    // Never connected to — used only so the model can be built at design time.
    private const string DesignTimePlaceholderConnection =
        "Server=(design-time);Database=TalentRecruitment;Trusted_Connection=False;";

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile(
                $"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development"}.json",
                optional: true)
            .AddUserSecrets<ApplicationDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? DesignTimePlaceholderConnection;

        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
