using MySqlConnector;
using System.Data;

namespace MySQLHelpers;

public static class LocalJsonProcedure
{
    // CMS's existing helper has no asynchronous result-set API. A JSON local
    // procedure owns this connection rather than sharing ConnectionToDB.
    public static async Task<string?> ReadLocalJsonSPAsync(this IMySQLHelper helper, string procedure, CancellationToken cancellationToken, params MySqlParameter[] parameters)
    {
        if (!procedure.StartsWith("LocalWeb_", StringComparison.Ordinal)) throw new ArgumentException("Local procedure required.", nameof(procedure));
        var settings = new MySqlConnectionStringBuilder(helper.cnnString) { ConnectionTimeout = 10, CancellationTimeout = 1 };
        await using var connection = new MySqlConnection(settings.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(procedure, connection) { CommandType = CommandType.StoredProcedure, CommandTimeout = 10 };
        command.Parameters.AddRange(parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        string? result = null;
        do
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                if (reader.FieldCount > 0 && reader.GetName(0) == "ResultJson")
                {
                    if (result != null) throw new InvalidOperationException("Unexpected multiple JSON rows.");
                    result = reader.IsDBNull(0) ? null : reader.GetString(0);
                }
            }
        } while (await reader.NextResultAsync(cancellationToken));
        return result;
    }
}
