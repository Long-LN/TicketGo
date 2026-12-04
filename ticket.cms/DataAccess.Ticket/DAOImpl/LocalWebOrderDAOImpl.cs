using DataAccess.Ticket.DAO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalWebOrderDAOImpl : ILocalWebOrderDAO
{
    private readonly IMySQLHelper db;

    public Task<(int HttpStatus, int Code, string Message, string? Json)> CancellationRequestsAsync(int page, CancellationToken cancellationToken)
    {
        return ReadAsync("LocalWeb_Cancellation_GetAdminRequests",
            MySqlParameterExtention.CreateMySqlParameters().AddInput("p_Page", page).Build(), cancellationToken);
    }

    public Task<(int HttpStatus, int Code, string Message, string? Json)> DecideCancellationAsync(Guid orderId, Guid requestId, string state, string? note, string? reference, int actorId, string actor, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_OrderId", orderId.ToString("D")).AddInput("p_RequestId", requestId.ToString("D"))
            .AddInput("p_State", state).AddInput("p_Note", note).AddInput("p_Reference", reference)
            .AddInput("p_ActorId", actorId).AddInput("p_Actor", actor).Build();
        return ReadAsync("LocalWeb_Cancellation_Decide", parameters, cancellationToken);
    }

    public LocalWebOrderDAOImpl(IMySQLHelperFactory factory)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }
    public Task<(int HttpStatus, int Code, string Message, string? Json)> ListAsync(int page, CancellationToken cancellationToken)
        => ReadAsync("LocalWeb_Order_GetAdminOrders", MySqlParameterExtention.CreateMySqlParameters().AddInput("p_Page", page).Build(), cancellationToken);

    public Task<(int HttpStatus, int Code, string Message, string? Json)> ConfirmAsync(Guid orderId, Guid requestId, long revision, int actorId, string actor, long amount, string reference, string reason, CancellationToken cancellationToken)
        => ReadAsync("LocalWeb_Order_ConfirmLocalOrder", MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_OrderId", orderId.ToString("D")).AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_Revision", revision)
            .AddInput("p_ActorId", actorId).AddInput("p_Actor", actor).AddInput("p_Amount", amount).AddInput("p_Reference", reference).AddInput("p_Reason", reason).Build(), cancellationToken);

    public Task<(int HttpStatus, int Code, string Message, string? Json)> GateGrantsAsync(CancellationToken cancellationToken)
        => ReadAsync("LocalWeb_Gate_GetGrants", [], cancellationToken);

    public Task<(int HttpStatus, int Code, string Message, string? Json)> RevokeAsync(Guid ticketId, Guid requestId, string reason, int actorId, string actor, CancellationToken cancellationToken)
        => ReadAsync("LocalWeb_Order_RevokeTicket", MySqlParameterExtention.CreateMySqlParameters().AddInput("p_TicketId", ticketId.ToString("D")).AddInput("p_RequestId", requestId.ToString("D"))
            .AddInput("p_Reason", reason).AddInput("p_ActorId", actorId).AddInput("p_Actor", actor).Build(), cancellationToken);

    public Task<(int HttpStatus, int Code, string Message, string? Json)> SetGateGrantAsync(int staffId, int scheduleId, bool active, DateTime expiresAtUtc, Guid requestId, string reason, int actorId, string actor, CancellationToken cancellationToken)
        => ReadAsync("LocalWeb_Gate_SetGrant", MySqlParameterExtention.CreateMySqlParameters().AddInput("p_StaffId", staffId).AddInput("p_ScheduleId", scheduleId)
            .AddInput("p_Active", active).AddInput("p_ExpiresAtUtc", expiresAtUtc).AddInput("p_Reason", reason).AddInput("p_RequestId", requestId.ToString("D"))
            .AddInput("p_ActorId", actorId).AddInput("p_Actor", actor).Build(), cancellationToken);

    public Task<(int HttpStatus, int Code, string Message, string? Json)> VnpayAttemptAsync(Guid orderId, int actorId, string actor, CancellationToken cancellationToken)
    {
        return ReadAsync("LocalWeb_Vnpay_GetAdminAttempt", MySqlParameterExtention.CreateMySqlParameters().AddInput("p_ActorId", actorId)
            .AddInput("p_Actor", actor).AddInput("p_OrderId", orderId.ToString("D")).Build(), cancellationToken);
    }

    private async Task<(int HttpStatus, int Code, string Message, string? Json)> ReadAsync(string procedure, MySqlParameter[] input, CancellationToken cancellationToken)
    {
        var output = MySqlParameterExtention.CreateMySqlParameters().AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var json = await db.ReadLocalJsonSPAsync(procedure, cancellationToken, [.. input, .. output]);
        return (output.GetValue<int>("p_HttpStatus"), output.GetValue<int>("p_ResponseCode"), output.GetValue<string>("p_ResponseMessage"), json);
    }
}
