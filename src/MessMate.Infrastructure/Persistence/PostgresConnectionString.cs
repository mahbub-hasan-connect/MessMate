using Npgsql;

namespace MessMate.Infrastructure.Persistence;

/// <summary>
/// Reads the connection string setting. Cloud databases such as Neon show it as a link
/// (<c>postgresql://user:password@host/database?sslmode=require</c>), but Npgsql only understands
/// <c>Host=...;Database=...</c>, so a link is translated.
/// </summary>
public static class PostgresConnectionString
{
    private const int DefaultPort = 5432;

    /// <summary>Returns the connection string in the form Npgsql needs.</summary>
    /// <param name="value">Either form.</param>
    /// <exception cref="InvalidOperationException">When it is neither, such as an old SQL Server string.</exception>
    public static string Parse(string value)
    {
        value = value.Trim();
        try
        {
            var isLink = value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase);
            var builder = isLink ? FromLink(new Uri(value)) : new NpgsqlConnectionStringBuilder(value);
            return string.IsNullOrEmpty(builder.Host) ? throw new FormatException() : builder.ConnectionString;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            // The original error is left out because it can repeat parts of the connection string.
            throw new InvalidOperationException(
                "The database connection string is not a PostgreSQL one. It should look like " +
                "Host=localhost;Database=messmate;Username=postgres;Password=... or postgresql://user:password@host/database");
        }
    }

    private static NpgsqlConnectionStringBuilder FromLink(Uri link)
    {
        var login = link.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = link.Host,
            Port = link.Port > 0 ? link.Port : DefaultPort,
            Database = Uri.UnescapeDataString(link.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(login[0]),
            Password = login.Length > 1 ? Uri.UnescapeDataString(login[1]) : null,
        };

        // ?sslmode=verify-full&channel_binding=require → SslMode=verifyfull, ChannelBinding=require
        foreach (var option in link.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = option.Split('=', 2);
            builder[pair[0].Replace("_", "")] = pair.Length > 1 ? Uri.UnescapeDataString(pair[1]).Replace("-", "") : "";
        }

        return builder;
    }
}
