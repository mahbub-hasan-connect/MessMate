using System.Data.Common;

namespace MessMate.DemoData;

/// <summary>
/// Demo accounts share one password that is public in the repository, so they may only go into a database on
/// this computer. There is no switch to turn this off.
/// </summary>
internal static class LocalDatabaseGuard
{
    private static readonly string[] ServerKeys = ["Server", "Data Source", "Address", "Addr", "Network Address", "Host"];

    /// <summary>True when every server named in the connection string is this computer.</summary>
    public static bool IsLocal(string connectionString, string machineName)
    {
        var parts = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var servers = ServerKeys
            .Where(parts.ContainsKey)
            .Select(key => parts[key].ToString() ?? string.Empty)
            .ToList();
        return servers.Count > 0 && servers.All(server => IsLocalServer(server, machineName));
    }

    private static bool IsLocalServer(string server, string machineName)
    {
        var name = server.Trim();
        if (name.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) || name.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase))
        {
            name = name[4..];
        }

        // "HOST\INSTANCE,PORT" → "HOST"
        name = name.Split('\\', ',')[0].Trim();
        string[] local = [".", "(local)", "(localdb)", "localhost", "127.0.0.1", "::1", machineName];
        return local.Contains(name, StringComparer.OrdinalIgnoreCase);
    }
}
