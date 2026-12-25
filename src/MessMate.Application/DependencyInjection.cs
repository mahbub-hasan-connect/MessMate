using MessMate.Application.Features.Audit;
using MessMate.Application.Features.Auth;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Dashboard;
using MessMate.Application.Features.Deposits;
using MessMate.Application.Features.Files;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Permissions;
using MessMate.Application.Features.Profiles;
using MessMate.Application.Features.Settlement;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.Application;

/// <summary>
/// Registers the Application layer's services (use cases, validators).
/// The API calls this once at startup, so it does not need to know the details.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Adds all Application layer services to the container.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same collection, so calls can be chained.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ProfileService>();
        services.AddScoped<ProfileChangeService>();
        services.AddScoped<MessService>();
        services.AddScoped<JoinRequestService>();
        services.AddScoped<MealService>();
        services.AddScoped<PermissionService>();
        services.AddScoped<AuditService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<BazarService>();
        services.AddScoped<DepositService>();
        services.AddScoped<BillService>();
        services.AddScoped<SettlementService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<SignUpService>();
        services.AddScoped<ProfileDocumentService>();

        // More use-case services are added here as later days add features
        // (membership, meals, bazar, ...).
        return services;
    }
}
