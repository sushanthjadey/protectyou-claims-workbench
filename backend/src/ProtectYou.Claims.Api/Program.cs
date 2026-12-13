using System.Diagnostics;
using ProtectYou.Claims.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id
            ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();

var claimsConnectionString = builder.Configuration.GetConnectionString("ClaimsDatabase");
if (string.IsNullOrWhiteSpace(claimsConnectionString))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Configure the ClaimsDatabase connection string using user secrets or the "
                + "ConnectionStrings__ClaimsDatabase environment variable."
        );
    }
}
else
{
    builder.Services.AddClaimsPersistence(claimsConnectionString);
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ProtectYou Claims API v1");
    });
}

app.MapHealthChecks("/health");

app.Run();

/// <summary>Exposes the API host entry point to integration tests.</summary>
public partial class Program;
