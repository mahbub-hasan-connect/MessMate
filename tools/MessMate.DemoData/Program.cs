using MessMate.Application;
using MessMate.DemoData;
using MessMate.Infrastructure;
using MessMate.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Run through demo-data.ps1 in the repository folder. Arguments: the API folder, then optionally --remove.
const string apiUserSecretsId = "messmate-api-7c3e1f52-4b9a-4d2e-9f61-2a8d5c0e7b14";

if (args.Length == 0 || !File.Exists(Path.Combine(args[0], "MessMate.Api.csproj")))
{
    return Fail("Run this through demo-data.ps1 in the MessMate folder.");
}

// The same settings as the API in development: its appsettings, its User Secrets, then the environment.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = Path.GetFullPath(args[0]),
    EnvironmentName = Environments.Development,
});
builder.Configuration.AddUserSecrets(apiUserSecretsId).AddEnvironmentVariables();
builder.Logging.ClearProviders(); // Every SQL command would be printed; errors still stop the program.

var connectionString = builder.Configuration.GetConnectionString(MessMate.Infrastructure.DependencyInjection.ConnectionStringName);
if (string.IsNullOrWhiteSpace(connectionString))
{
    return Fail("The connection string is missing. Set it with 'dotnet user-secrets' first (see README, step 1).");
}

if (!LocalDatabaseGuard.IsLocal(connectionString, Environment.MachineName))
{
    return Fail("The database is not on this computer. Demo accounts use a password anyone can read on GitHub, so they are never added to a hosted database.");
}

var clock = new DemoClock(DateTimeOffset.UtcNow);
builder.Services.AddDataProtection(); // Identity's token provider needs it; a web app has it by default.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<TimeProvider>(clock);
builder.Services.AddScoped<DemoRemover>();

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
var remover = scope.ServiceProvider.GetRequiredService<DemoRemover>();

Console.WriteLine("Bringing the database up to date...");
await db.Database.MigrateAsync();
var plan = await remover.PlanAsync();
return args.Contains("--remove") ? await RemoveAsync() : await AddAsync();

async Task<int> AddAsync()
{
    if (plan.UserIds.Count > 0)
    {
        Console.WriteLine("Demo data is already in the database, so nothing was added. To start fresh, run it with -Remove first.");
        PrintLogins();
        return 0;
    }

    Console.WriteLine("Adding demo data (less than a minute)...");

    // All or nothing: if one step fails, the database stays as it was.
    // The execution strategy is needed because the app retries dropped connections (EnableRetryOnFailure).
    await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await new DemoSeeder(scope.ServiceProvider, clock).SeedAsync();
        await transaction.CommitAsync();
    });

    Console.WriteLine("Done. Your own accounts and messes were not touched.");
    PrintLogins();
    return 0;
}

async Task<int> RemoveAsync()
{
    if (plan.UserIds.Count == 0)
    {
        Console.WriteLine("There is no demo data in the database.");
        return 0;
    }

    if (plan.OtherMesses.Count > 0)
    {
        return Fail($"Nothing was removed: a demo account has been added to {string.Join(", ", plan.OtherMesses)}, which is not a demo mess. Its records there would break.");
    }

    Console.WriteLine($"This deletes {plan.UserIds.Count} demo accounts and these messes with all their records: {string.Join(", ", plan.Messes.Select(m => m.Name))}.");
    if (plan.OutsidePeople > 0)
    {
        Console.WriteLine($"{plan.OutsidePeople} of your own accounts joined a demo mess. The accounts stay, but their records in that mess go.");
    }

    Console.Write("Type yes to delete: ");
    if (!string.Equals(Console.ReadLine()?.Trim(), "yes", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Nothing was removed.");
        return 0;
    }

    await remover.RemoveAsync(plan);
    Console.WriteLine("Demo data removed.");
    return 0;
}

static void PrintLogins()
{
    Console.WriteLine();
    Console.WriteLine($"Password for every demo account: {DemoPeople.Password}");
    foreach (var person in DemoPeople.All)
    {
        Console.WriteLine($"  {person.Email,-22} {person.Shows}");
    }
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
