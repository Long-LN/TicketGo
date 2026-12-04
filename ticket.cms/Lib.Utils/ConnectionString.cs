using System;

namespace Lib.Utils;

public static class ConnectionString
{
    public static string ResolveLocal(string name) =>
        name == "RedisCache"
            ? Config.configuration["Ticket:Local:Redis"]
                ?? throw new InvalidOperationException("Local Redis configuration is missing.")
            : LocalDatabaseConfiguration.Resolve(Config.configuration, name);

    public static string RedisCache => ResolveLocal("RedisCache");
    public static string CMS_Admin => ResolveLocal("CMS_Admin");
}
