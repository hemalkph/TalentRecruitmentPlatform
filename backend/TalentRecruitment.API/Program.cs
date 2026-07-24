using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TalentRecruitment.API.Configuration;
using TalentRecruitment.API.Data;
using TalentRecruitment.API.Domain.Constants;
using TalentRecruitment.API.Domain.Entities;
using TalentRecruitment.API.Repositories;
using TalentRecruitment.API.Repositories.Interfaces;
using TalentRecruitment.API.Services;
using TalentRecruitment.API.Services.Interfaces;
using TalentRecruitment.API.Services.Matching;

var builder = WebApplication.CreateBuilder(args);

// Named CORS policy for local frontend development.
// Restricted to the Vite dev server origin only — AllowAnyOrigin is deliberately not used.
const string DevelopmentCorsPolicy = "DevelopmentCors";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevelopmentCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// --- Database: Azure SQL via EF Core ---
// The connection string is a secret and must come from user secrets or the
// environment. It is intentionally absent from appsettings files.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. " +
        "Set it via user secrets or environment variables (never in appsettings).");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

// --- ASP.NET Core Identity ---
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// --- JWT options (non-secret values from appsettings; signing key from secrets) ---
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration section 'Jwt' is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.Key))
{
    throw new InvalidOperationException(
        "JWT signing key 'Jwt:Key' is not configured. " +
        "Set it via user secrets or environment variables (never in appsettings).");
}

// --- Authentication: JWT bearer ---
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep JWT claim names as issued (do not remap "sub"/"role" etc.).
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = AppClaimTypes.Subject,
            RoleClaimType = AppClaimTypes.Role
        };
    });

builder.Services.AddAuthorization();

// --- Application services ---
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICandidateProfileService, CandidateProfileService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();
// Matching (Member 5): the scoring strategy is stateless and pure ⇒ Singleton;
// the repository/service depend on the scoped DbContext ⇒ Scoped.
builder.Services.AddSingleton<IMatchScoringStrategy, SkillExperienceMatchScoringStrategy>();
builder.Services.AddScoped<IMatchingRepository, MatchingRepository>();
builder.Services.AddScoped<IMatchingService, MatchingService>();
// Interviews & evaluations (Member 6 Phase A1).
builder.Services.AddScoped<IInterviewRepository, InterviewRepository>();
builder.Services.AddScoped<IInterviewEvaluationRepository, InterviewEvaluationRepository>();
builder.Services.AddScoped<IInterviewService, InterviewService>();
builder.Services.AddScoped<IInterviewEvaluationService, InterviewEvaluationService>();
// Administration, analytics & audit logging (Member 6 Phase A2).
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IAdministrationRepository, AdministrationRepository>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

// Serialize/accept enums as readable strings (e.g. "Intermediate", not 1).
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// --- Swagger / OpenAPI with JWT bearer support ---
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Talent Recruitment API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter the JWT access token (the raw token, without the 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", document, null), new List<string>() }
    });
});

var app = builder.Build();

// Seed required roles and (optionally) an administrator. Seeding is gated on a
// fast connectivity check so an unreachable database does not stall startup with
// connection retries. In Development a failure is logged and startup continues so
// the API remains inspectable; outside Development it fails fast.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var database = services.GetRequiredService<ApplicationDbContext>().Database;

    try
    {
        if (await database.CanConnectAsync())
        {
            await DataSeeder.SeedAsync(services);
        }
        else
        {
            logger.LogError(
                "Database is not reachable; skipping role/administrator seeding. " +
                "Verify DefaultConnection and apply migrations with 'dotnet ef database update'.");

            if (!app.Environment.IsDevelopment())
            {
                throw new InvalidOperationException("Database is not reachable at startup.");
            }
        }
    }
    catch (Exception ex) when (app.Environment.IsDevelopment())
    {
        logger.LogError(ex, "Startup database initialization failed; continuing in Development.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Talent Recruitment API v1");
    });

    app.UseCors(DevelopmentCorsPolicy);
}
else
{
    // HTTPS support is retained via Kestrel (see launchSettings.json). HTTPS
    // redirection is enforced outside Development only, so the local Vite SPA
    // can reach the API over plain HTTP without dev-certificate trust friction.
    app.UseHttpsRedirection();
}

// Authentication must run before authorization.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposed so the WebApplicationFactory-based integration tests (if added) can
// reference the entry point. Harmless for normal runs.
public partial class Program;
