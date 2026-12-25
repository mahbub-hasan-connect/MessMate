using MessMate.Application.Common.Interfaces;
using MessMate.Infrastructure.Files;
using MessMate.Infrastructure.Identity;
using MessMate.Infrastructure.Persistence;
using MessMate.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.Infrastructure;

/// <summary>
/// Registers the Infrastructure layer's services: database access now,
/// and later Identity, file storage, email and AI clients.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Name of the connection string in configuration (User Secrets in development).</summary>
    public const string ConnectionStringName = "Default";

    /// <summary>Adds all Infrastructure services to the container.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">App configuration, used to read the connection string.</param>
    /// <returns>The same collection, so calls can be chained.</returns>
    /// <exception cref="InvalidOperationException">When the connection string is missing.</exception>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fail fast with a clear message instead of a confusing SQL error later.
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. " +
                "Add it with 'Manage User Secrets' on the MessMate.Api project (see README).");
        }

        // One shared clock for the whole app; tests can replace it with a fake time.
        services.AddSingleton(TimeProvider.System);

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
            PostgresConnectionString.Parse(connectionString),
            // A free cloud database sleeps when idle and drops open connections; try again instead of failing.
            npgsql => npgsql.EnableRetryOnFailure()));

        // ---- Identity: account creation, password hashing, lockout -------------------
        // AddIdentityCore (not the full AddIdentity) because we don't use cookie sign-in
        // or Identity's own role system — just UserManager, backed by our AppDbContext.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                // Reasonable defaults: enforce decent length/variety but skip the symbol
                // requirement, which mostly just frustrates users without adding much.
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;

                options.User.RequireUniqueEmail = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        // ---- JWT issuing ---------------------------------------------------------------
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IUserAccountService, UserAccountService>();

        // ---- Repositories ----------------------------------------------------------------
        services.AddScoped<IMemberProfileRepository, MemberProfileRepository>();
        services.AddScoped<IMessRepository, MessRepository>();
        services.AddScoped<IMonthRepository, MonthRepository>();
        services.AddScoped<IMealRepository, MealRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IBazarRepository, BazarRepository>();
        services.AddScoped<IEditPermissionRepository, EditPermissionRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IDepositRepository, DepositRepository>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IMemberDocumentRepository, MemberDocumentRepository>();

        // ---- File storage (identity documents) --------------------------------------------
        services.AddScoped<IFileStore, DatabaseFileStore>();

        return services;
    }

    /// <summary>Applies migrations the database does not have yet; creates the tables on an empty database.</summary>
    /// <param name="services">The app's services.</param>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}
