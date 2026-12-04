using System;
using System.Data.Common;
using Microsoft.Extensions.Configuration;

namespace Lib.Utils
{
    public static class LocalDatabaseConfiguration
    {
        public static string Resolve(IConfiguration configuration, string alias)
        {
            var database = alias switch
            {
                "CMS_Admin" => "cms_admin_local",
                "Ticket" or "Ticket" => "ticket_local",
                _ => throw new InvalidOperationException("This database alias is unavailable in local mode.")
            };
            var acceptanceRunId = configuration["Ticket:Local:Acceptance:RunId"];
            var acceptanceSchema = configuration["Ticket:Local:Acceptance:Schema"];
            if (acceptanceRunId != null || acceptanceSchema != null)
            {
                if (!configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    throw new InvalidOperationException("An acceptance database requires explicit local mode.");
                }
                if (!Guid.TryParseExact(acceptanceRunId, "N", out var runId) || acceptanceRunId != runId.ToString("N")
                    || acceptanceSchema != "cms_banner_test_" + acceptanceRunId)
                {
                    throw new InvalidOperationException("Invalid local acceptance database identity.");
                }
                if (alias is "Ticket" or "Ticket")
                {
                    database = acceptanceSchema;
                }
            }
            if (configuration["Ticket:Local:Database:Host"] != "127.0.0.1")
            {
                throw new InvalidOperationException("Local database host must be the literal loopback address.");
            }
            if (configuration["Ticket:Local:Database:Port"] != "33407")
            {
                throw new InvalidOperationException("Local database must use the dedicated workspace port.");
            }
            if (configuration["Ticket:Local:Database:Username"] != "ticket_app")
            {
                throw new InvalidOperationException("Local database must use the restricted application account.");
            }
            var password = configuration["Ticket:Local:Database:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Local database credentials are missing; remote fallback is disabled.");
            }
            var connection = new DbConnectionStringBuilder
            {
                ["Server"] = "127.0.0.1",
                ["Port"] = 33407,
                ["Database"] = database,
                ["User ID"] = "ticket_app",
                ["Password"] = password,
                ["Connection Protocol"] = "Tcp",
                ["SslMode"] = "None",
                ["Allow Public Key Retrieval"] = true,
                ["Connection Timeout"] = 2
            };
            return connection.ConnectionString;
        }
    }
}
