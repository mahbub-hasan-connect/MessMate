using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MessMate.Api.OpenApi;

/// <summary>
/// Adds a "Bearer" security scheme to the generated OpenAPI document and requires it on
/// every operation, so Swagger UI shows an Authorize button for pasting a JWT instead of
/// requiring the header to be set by hand.
/// </summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    /// <inheritdoc />
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var securitySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                In = ParameterLocation.Header,
                BearerFormat = "JWT",
                Description = "Paste only the raw token — Swagger UI adds the 'Bearer ' prefix for you.",
            },
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = securitySchemes;

        // A path with no operations has a null Operations collection, so skip those.
        var operations = document.Paths.Values
            .Where(path => path.Operations is not null)
            .SelectMany(path => path.Operations!);

        foreach (var operation in operations)
        {
            operation.Value.Security ??= [];
            operation.Value.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
            });
        }

        return Task.CompletedTask;
    }
}
