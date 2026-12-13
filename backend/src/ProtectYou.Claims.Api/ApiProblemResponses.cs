using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ProtectYou.Claims.Api;

/// <summary>Creates MVC validation responses using the configured Problem Details factory.</summary>
internal static class ApiProblemResponses
{
    public static IActionResult ValidationProblem(
        ControllerBase controller,
        IReadOnlyDictionary<string, string[]> errors
    )
    {
        var details = new ValidationProblemDetails(
            errors.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal)
        )
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        };
        details.Extensions["traceId"] = Activity.Current?.Id
            ?? controller.HttpContext.TraceIdentifier;

        return new ObjectResult(details)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" },
        };
    }
}
