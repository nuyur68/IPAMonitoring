using System.Data.Common;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;

public sealed record ClickHouseConnectionOptions(
    string Host,
    int Port,
    string Database,
    string Username,
    string Password)
{
    public static ClickHouseConnectionOptions Parse(string connectionString)
    {
        var builder = new DbConnectionStringBuilder
        {
            ConnectionString = connectionString
        };

        string GetRequired(params string[] keys)
        {
            foreach (var key in keys)
            {
                if (builder.TryGetValue(key, out var value) && value is not null)
                {
                    return value.ToString() ?? string.Empty;
                }
            }

            throw new InvalidOperationException($"Missing connection string key: {string.Join('/', keys)}");
        }

        var host = GetRequired("Host", "Server", "Data Source");
        var database = GetRequired("Database", "Initial Catalog");
        var username = GetRequired("Username", "User ID", "User");
        var password = GetRequired("Password", "Pwd");

        var portRaw = GetRequired("Port");
        var port = int.TryParse(portRaw, out var parsedPort) ? parsedPort : 8123;

        return new ClickHouseConnectionOptions(host, port, database, username, password);
    }
}
