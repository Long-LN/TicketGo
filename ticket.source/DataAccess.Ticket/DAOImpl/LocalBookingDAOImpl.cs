using DataAccess.Ticket.DAO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;
using System.Text.Json;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalBookingDAOImpl : ILocalBookingDAO
{
    private readonly IMySQLHelper db;

    public LocalBookingDAOImpl(IMySQLHelperFactory factory)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    public async Task<(int HttpStatus, int ResponseCode, string Message, string? SnapshotJson)> ExecuteAsync(LocalBookingOperation operation, int userId, string sessionId, int scheduleId, int[]? seatIds, Guid holdId, Guid requestId, long expectedRevision, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId);
        var procedure = "LocalWeb_Booking_GetSnapshot";
        if (operation == LocalBookingOperation.Release)
        {
            procedure = "LocalWeb_Booking_Release";
            parameters.AddInput("p_HoldId", holdId.ToString("D"));
        }
        else
        {
            parameters.AddInput("p_ScheduleId", scheduleId);
        }
        if (operation == LocalBookingOperation.Selection)
        {
            procedure = "LocalWeb_Booking_ReplaceSelection";
            parameters.AddInput("p_SeatIdsJson", JsonSerializer.Serialize(seatIds));
        }
        if (operation != LocalBookingOperation.Snapshot)
        {
            parameters.AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_ExpectedRevision", expectedRevision);
        }
        var values = parameters.AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalBookingSnapshotRow>(procedure, 10, cancellationToken, values);
        return (values.GetValue<int>("p_HttpStatus"), values.GetValue<int>("p_ResponseCode"), values.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.SnapshotJson);
    }

    public async Task ExpireAsync(CancellationToken cancellationToken)
    {
        await db.ExecuteNonQuerySPAsync("LocalWeb_Booking_ExpireHolds", 10, cancellationToken, MySqlParameterExtention.CreateMySqlParameters().AddInput("p_BatchSize", 100).Build());
    }
}

public sealed class LocalBookingSnapshotRow
{
    public string? SnapshotJson { get; set; }
}
