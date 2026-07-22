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

// Add controller support (attribute-routed controllers, not minimal API business endpoints).
builder.Services.AddControllers();

// Generate the OpenAPI document. Learn more at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // Expose the OpenAPI document and a Swagger UI to explore it during development.
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Talent Recruitment API v1");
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

app.MapControllers();

app.Run();
