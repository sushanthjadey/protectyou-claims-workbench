using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using ProtectYou.Claims.Api.Claims;
using ProtectYou.Claims.Application.Claims.Lifecycle;
using ProtectYou.Claims.Application.Claims.Queries;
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
builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer(
        (operation, context, _) =>
        {
            if (
                operation.OperationId
                    is "listClaims"
                        or "getClaim"
                        or "updateClaimStatus"
                        or "listClaimEvents"
                        or "getWorkbenchSummary"
            )
            {
                var document = context.Document;
                if (document is not null)
                {
                    document.AddComponent("ProblemDetails", CreateProblemDetailsSchema());
                    document.AddComponent(
                        "Problem",
                        new OpenApiResponse
                        {
                            Description = "Problem Details response",
                            Content = new Dictionary<string, OpenApiMediaType>
                            {
                                ["application/problem+json"] = new OpenApiMediaType
                                {
                                    Schema = new OpenApiSchemaReference("ProblemDetails", document),
                                },
                            },
                        }
                    );

                    operation.Responses ??= new OpenApiResponses();
                    operation.Responses.Remove("400");
                    operation.Responses["default"] = new OpenApiResponseReference(
                        "Problem",
                        document
                    );

                    switch (operation.OperationId)
                    {
                        case "listClaims":
                        case "listClaimEvents":
                            operation.Responses.Remove("404");
                            break;
                        case "getClaim":
                            operation.Responses["404"] = new OpenApiResponse
                            {
                                Description = "Claim not found",
                            };
                            break;
                        case "updateClaimStatus":
                            operation.Responses.Remove("404");
                            operation.Responses["409"] = new OpenApiResponse
                            {
                                Description = "Invalid business transition",
                            };
                            operation.Responses["412"] = new OpenApiResponse
                            {
                                Description = "Claim version is stale",
                            };
                            break;
                    }
                }
            }

            if (operation.OperationId == "listClaims")
            {
                foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
                {
                    if (parameter.Schema is not OpenApiSchema schema)
                    {
                        continue;
                    }

                    switch (parameter.Name)
                    {
                        case "search":
                            schema.MaxLength = 100;
                            break;
                        case "marketCode":
                            schema.MaxLength = 10;
                            break;
                        case "page":
                            SetIntegerParameter(schema, 1, null, 1);
                            break;
                        case "pageSize":
                            SetIntegerParameter(schema, 1, 100, 20);
                            break;
                        case "sort":
                            schema.Enum =
                            [
                                JsonValue.Create("reportedAt")!,
                                JsonValue.Create("lastActivityAt")!,
                                JsonValue.Create("claimReference")!,
                            ];
                            schema.Default = JsonValue.Create("lastActivityAt");
                            break;
                        case "direction":
                            schema.Enum = [JsonValue.Create("asc")!, JsonValue.Create("desc")!];
                            schema.Default = JsonValue.Create("desc");
                            break;
                    }
                }
            }

            if (operation.OperationId == "updateClaimStatus")
            {
                var ifMatchParameter = operation.Parameters?.OfType<OpenApiParameter>()
                    .FirstOrDefault(parameter =>
                        parameter.Name == "If-Match"
                        && parameter.In == ParameterLocation.Header
                    );

                if (ifMatchParameter is null)
                {
                    operation.Parameters ??= new List<IOpenApiParameter>();
                    ifMatchParameter = new OpenApiParameter
                    {
                        Name = "If-Match",
                        In = ParameterLocation.Header,
                        Required = true,
                        Description = "Strong ETag returned by the claim detail operation.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                    };
                    operation.Parameters.Add(ifMatchParameter);
                }
                else
                {
                    ifMatchParameter.Required = true;
                    ifMatchParameter.Schema = new OpenApiSchema { Type = JsonSchemaType.String };
                    ifMatchParameter.Description =
                        "Strong ETag returned by the claim detail operation.";
                }
            }

            if (
                (operation.OperationId is "getClaim" or "updateClaimStatus")
                && operation.Responses is not null
                && operation.Responses.TryGetValue("200", out var response)
                && response is OpenApiResponse openApiResponse
            )
            {
                openApiResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                openApiResponse.Headers["ETag"] = new OpenApiHeader
                {
                    Description = "Claim aggregate version",
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                };
            }

            return Task.CompletedTask;
        }
    );

    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (schema is not OpenApiSchema openApiSchema)
        {
            return Task.CompletedTask;
        }

        var responseType = context.JsonTypeInfo.Type;
        if (responseType == typeof(PagedClaimsResponse))
        {
            SetRequiredProperties(openApiSchema, "items", "page", "pageSize", "totalCount");
            SetPropertyFormat(openApiSchema, "page", null);
            SetPropertyFormat(openApiSchema, "pageSize", null);
            SetPropertyFormat(openApiSchema, "totalCount", null);
        }
        else if (responseType == typeof(ClaimListItemResponse))
        {
            SetRequiredProperties(
                openApiSchema,
                "claimId",
                "claimReference",
                "claimType",
                "status",
                "marketCode"
            );
            SetPropertyNonNullable(openApiSchema, "exposure");
        }
        else if (responseType == typeof(ClaimDetailResponse))
        {
            SetRequiredProperties(
                openApiSchema,
                "claimId",
                "claimReference",
                "claimType",
                "status",
                "marketCode"
            );
            SetPropertyNonNullable(openApiSchema, "exposure");
            SetPropertyNonNullable(openApiSchema, "policyReference");
            SetPropertyNonNullable(openApiSchema, "lossDate");
            SetPropertyNonNullable(openApiSchema, "claimant");
            SetPropertyNonNullable(openApiSchema, "allowedTransitions");
            SetPropertyNonNullable(openApiSchema, "version");
            SetPropertyNonNullable(openApiSchema, "description");
            SetPropertyFormat(openApiSchema, "version", null);
        }
        else if (responseType == typeof(ExposureSummaryResponse))
        {
            // The canonical ExposureSummary defines all properties as optional. Nullable DTO
            // properties are non-null when emitted; JsonIgnore omits unavailable values.
            SetRequiredProperties(openApiSchema);
            SetPropertyNonNullable(openApiSchema, "currencyCode");
            SetPropertyNonNullable(openApiSchema, "reserveAmount");
            SetPropertyNonNullable(openApiSchema, "paidAmount");
            SetPropertyNonNullable(openApiSchema, "recoveryAmount");
            SetPropertyNonNullable(openApiSchema, "outstandingAmount");
            SetPropertyNonNullable(openApiSchema, "asOf");
            SetPropertyNonNullable(openApiSchema, "isStale");
            SetPropertyFormat(openApiSchema, "reserveAmount", "double");
            SetPropertyFormat(openApiSchema, "paidAmount", "double");
            SetPropertyFormat(openApiSchema, "recoveryAmount", "double");
            SetPropertyFormat(openApiSchema, "outstandingAmount", null);
            if (
                openApiSchema.Properties?.TryGetValue("currencyCode", out var currencyCodeSchema)
                    == true
                && currencyCodeSchema is OpenApiSchema currencyCode
            )
            {
                currencyCode.Pattern = "^[A-Z]{3}$";
            }
            if (
                openApiSchema.Properties?.TryGetValue(
                    "outstandingAmount",
                    out var outstandingAmountSchema
                ) == true
                && outstandingAmountSchema is OpenApiSchema outstandingAmount
            )
            {
                outstandingAmount.Description =
                    "Formula must be approved before this field is computed.";
            }
        }
        else if (responseType == typeof(WorkbenchSummaryResponse))
        {
            SetRequiredProperties(openApiSchema, "totalClaims");
            SetPropertyNonNullable(openApiSchema, "totalClaims");
            SetPropertyNonNullable(openApiSchema, "countsByStatus");
            SetPropertyNonNullable(openApiSchema, "exposure");
            SetPropertyFormat(openApiSchema, "totalClaims", null);
            if (
                openApiSchema.Properties?.TryGetValue("totalClaims", out var totalClaimsSchema)
                    == true
                && totalClaimsSchema is OpenApiSchema totalClaims
            )
            {
                totalClaims.Minimum = "0";
            }
            if (
                openApiSchema.Properties?.TryGetValue(
                    "countsByStatus",
                    out var countsByStatusSchema
                ) == true
                && countsByStatusSchema is OpenApiSchema countsByStatus
                && countsByStatus.AdditionalProperties is OpenApiSchema countSchema
            )
            {
                countSchema.Type = JsonSchemaType.Integer;
                countSchema.Format = null;
                countSchema.Minimum = "0";
            }
        }
        else if (responseType == typeof(ClaimantSummaryResponse))
        {
            SetRequiredProperties(openApiSchema);
        }
        else if (responseType == typeof(UpdateClaimStatusRequest))
        {
            SetRequiredProperties(openApiSchema, "targetStatus");
            SetPropertyNonNullable(openApiSchema, "targetStatus");
            SetPropertyNonNullable(openApiSchema, "reason");
            if (
                openApiSchema.Properties?.TryGetValue("reason", out var reasonSchema) == true
                && reasonSchema is OpenApiSchema reason
            )
            {
                reason.MaxLength = 1000;
            }
        }
        else if (responseType == typeof(ClaimEventResponse))
        {
            SetRequiredProperties(openApiSchema, "eventId", "eventType", "occurredAt");
            SetPropertyNonNullable(openApiSchema, "actorDisplay");
            SetPropertyNonNullable(openApiSchema, "summary");
        }

        return Task.CompletedTask;
    });
});

static OpenApiSchema CreateProblemDetailsSchema() =>
    new()
    {
        Type = JsonSchemaType.Object,
        Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
        {
            ["type"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uri-reference",
            },
            ["title"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
            ["detail"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["instance"] = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uri-reference",
            },
            ["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["errors"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            },
        },
    };

static void SetIntegerParameter(OpenApiSchema schema, int minimum, int? maximum, int defaultValue)
{
    schema.Type = JsonSchemaType.Integer;
    schema.Format = null;
    schema.Minimum = minimum.ToString(CultureInfo.InvariantCulture);
    schema.Maximum = maximum?.ToString(CultureInfo.InvariantCulture);
    schema.Default = JsonValue.Create(defaultValue);
}

static void SetRequiredProperties(OpenApiSchema schema, params string[] properties) =>
    schema.Required = new HashSet<string>(properties, StringComparer.Ordinal);

static void SetPropertyFormat(OpenApiSchema parentSchema, string propertyName, string? format)
{
    if (
        parentSchema.Properties?.TryGetValue(propertyName, out var property) == true
        && property is OpenApiSchema propertySchema
    )
    {
        propertySchema.Format = format;
    }
}

static void SetPropertyNonNullable(OpenApiSchema parentSchema, string propertyName)
{
    if (
        parentSchema.Properties?.TryGetValue(propertyName, out var property) != true
        || property is not OpenApiSchema propertySchema
    )
    {
        return;
    }

    if (propertySchema.Type is { } propertyType)
    {
        propertySchema.Type = propertyType & ~JsonSchemaType.Null;
    }

    if (propertySchema.OneOf is not null)
    {
        var nonNullAlternatives = propertySchema
            .OneOf.Where(option =>
                option is not OpenApiSchema inlineSchema
                || inlineSchema.Type != JsonSchemaType.Null
            )
            .ToList();

        if (nonNullAlternatives.Count == 1)
        {
            parentSchema.Properties[propertyName] = nonNullAlternatives[0];
        }
        else
        {
            propertySchema.OneOf = nonNullAlternatives;
        }
    }
}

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

    if (!string.IsNullOrWhiteSpace(claimsConnectionString))
    {
        app.MapClaimsQueryEndpoints(ClaimsDemoIdentity.AdjusterId);
        app.MapClaimsLifecycleEndpoints(ClaimsDemoIdentity.AdjusterId);
        app.MapWorkbenchSummaryEndpoints(ClaimsDemoIdentity.AdjusterId);
    }
}
else
{
    app.Logger.LogWarning(
        "Claims query, lifecycle and workbench summary endpoints are disabled outside "
            + "Development until authentication is configured."
    );
}

app.MapHealthChecks("/health");

app.Run();

/// <summary>Exposes the API host entry point to integration tests.</summary>
public partial class Program;
