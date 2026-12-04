using System;
using Lib.Utils;
using MySqlConnector;

namespace MySQLHelpers
{
    public static class LocalMySqlGuard
    {
        public static void Validate(string connectionString)
        {
            if (!TicketLocalMode.IsEnabledInEnvironment())
            {
                return;
            }
            MySqlConnectionStringBuilder connection;
            try
            {
                connection = new MySqlConnectionStringBuilder(connectionString);
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("Invalid database configuration in local mode.");
            }
            if (connection.Server != "127.0.0.1")
            {
                throw new InvalidOperationException("A non-loopback database connection was blocked in local mode.");
            }
            if (connection.Port != 33407)
            {
                throw new InvalidOperationException("A database outside the workspace port was blocked.");
            }
            if (connection.ConnectionProtocol != MySqlConnectionProtocol.Tcp)
            {
                throw new InvalidOperationException("Local database connections require TCP.");
            }
            var acceptanceRunId = Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__RunId") ?? Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__RunId");
            var acceptanceSchema = Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__Schema") ?? Environment.GetEnvironmentVariable("Ticket__Local__Acceptance__Schema");
            if (acceptanceRunId != null || acceptanceSchema != null)
            {
                if (!Guid.TryParseExact(acceptanceRunId, "N", out var runId) || acceptanceRunId != runId.ToString("N")
                    || acceptanceSchema != "cms_banner_test_" + acceptanceRunId)
                {
                    throw new InvalidOperationException("Invalid local acceptance database identity.");
                }
                var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
                if (!string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("An acceptance database requires Development.");
                }
            }
            // Explicit acceptance processes cannot fall back to the user business schema.
            var businessSchema = acceptanceSchema ?? "ticket_local";
            if (connection.Database != "cms_admin_local" && connection.Database != businessSchema)
            {
                throw new InvalidOperationException("A database outside the local schema allowlist was blocked.");
            }
            if (connection.UserID != "ticket_app" || string.IsNullOrWhiteSpace(connection.Password))
            {
                throw new InvalidOperationException("Local database connections require the restricted application account.");
            }
        }
    }
}
