using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MessMate.Api.Controllers;
using MessMate.Api.ExceptionHandling;
using MessMate.Api.OpenApi;
using MessMate.Application;
using MessMate.Infrastructure;
using MessMate.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ----------------------------------------------------------------
// Each layer registers its own services, so Program.cs stays short and the
// API does not need to know what happens inside Application or Infrastructure.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Enums are sent as readable text ("Pending", "Manager") instead of numbers (0, 1).
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Consistent error responses (ProblemDetails) for every failure:
// broken business rule → 400, not allowed → 403, not found → 404, anything else → 500.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ApplicationExceptionHandler>();

// Generates the OpenAPI description at /openapi/v1.json.
// The transformer adds a JWT "Bearer" scheme so Swagger UI shows an Authorize button.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

// ---- Authentication: validate JWTs issued by our own /api/auth/login -----------
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "The 'Jwt' configuration section is missing. Add Issuer/Audience/ExpiryMinutes to " +
        "appsettings.json and Key to User Secrets (see README).");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });

builder.Services.AddAuthorization();

// The search by a Manager's phone or email is open to visitors: 20 tries a minute for each address.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { detail = "Too many tries. Wait a minute and try again." }, cancellationToken);
    options.AddPolicy(JoinRequestsController.SearchLimit, httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

// Behind a host's proxy every request seems to come from the proxy. The host can name the header that
// carries the visitor's own address, so the limit above counts each visitor separately.
if (builder.Configuration["ForwardedHeaders:ClientIpHeader"] is { Length: > 0 } clientIpHeader)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options => options.ForwardedForHeaderName = clientIpHeader);
}

var app = builder.Build();

// On a host there is no one to run "dotnet ef database update", so the app can do it when it starts.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync();
}

// ---- HTTP pipeline (order matters) -------------------------------------------
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI reads the built-in OpenAPI document; open https://localhost:7015/swagger
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "MessMate API v1");
    });
}

app.UseHttpsRedirection();

// On a host the built React app sits in wwwroot, so one address serves both. In development the
// folder does not exist and Vite serves the client.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Addresses of the React app (such as /join/CODE) open index.html; an unknown API address stays a 404.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
