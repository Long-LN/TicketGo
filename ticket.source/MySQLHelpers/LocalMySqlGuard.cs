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
            if (connection.Database != "cms_admin_local" && connection.Database != "ticket_local")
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

