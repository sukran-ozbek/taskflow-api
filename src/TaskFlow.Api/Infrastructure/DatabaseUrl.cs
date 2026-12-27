using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TaskFlow.Api.Infrastructure;

/// <summary>
/// Hosts such as Vercel (with Neon), Render and Railway hand the database over as a postgres:// URL
/// in DATABASE_URL. When no ConnectionStrings__Default variable is set, this turns that URL into the
/// Npgsql connection string the app reads from ConnectionStrings:Default.
/// </summary>
public static class DatabaseUrl
{
    public static void UseDatabaseUrlFromEnvironment(this IConfiguration configuration)
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ConnectionStrings__Default")))
        {
            return;
        }

        // The direct (unpooled) address suits migrations and background jobs better than a pooler.
        var url = Environment.GetEnvironmentVariable("DATABASE_URL_UNPOOLED")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL");
        if (ToConnectionString(url) is { } connectionString)
        {
            configuration["ConnectionStrings:Default"] = connectionString;
        }
    }

    public static string? ToConnectionString(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("postgres" or "postgresql"))
        {
            return null;
        }

        var credentials = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            SslMode = SslMode.Require,
        };
        if (credentials.Length > 1)
        {
            builder.Password = Uri.UnescapeDataString(credentials[1]);
        }

        return builder.ConnectionString;
    }
}
