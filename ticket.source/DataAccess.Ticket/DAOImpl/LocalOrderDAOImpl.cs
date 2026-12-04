using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalOrderDAOImpl : ILocalOrderDAO
{
    private readonly IMySQLHelper db;
    private readonly LocalSepayAccount? sepay;

    public LocalOrderDAOImpl(IMySQLHelperFactory factory, LocalSepayAccount? sepay = null)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        this.sepay = sepay;
    }

    public async Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> ExecuteAsync(LocalOrderOperation operation, int userId, string sessionId, Guid targetId, Guid requestId, long revision, int page, CancellationToken cancellationToken)
    {
        if (operation == LocalOrderOperation.Create)
            return await VoucherAsync(false, userId, sessionId, targetId, requestId, revision, "", cancellationToken);

        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId);
        var procedure = operation switch
        {
            LocalOrderOperation.Cancel => "LocalWeb_Order_CancelOrder",
            LocalOrderOperation.Get => "LocalWeb_Order_GetOwnOrder",
            LocalOrderOperation.List => "LocalWeb_Order_GetOwnOrders",
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        if (operation == LocalOrderOperation.List) parameters.AddInput("p_Page", page);
        else parameters.AddInput("p_OrderId", targetId.ToString("D"));
        if (operation == LocalOrderOperation.Cancel)
            parameters.AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_Revision", revision);
        return await ReadAsync(procedure, parameters.Build(), cancellationToken);
    }

    public Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> TicketOrdersAsync(int userId, string sessionId, int page, string filter, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId)
            .AddInput("p_Page", page).AddInput("p_Filter", filter).Build();
        return ReadAsync("LocalWeb_Cancellation_GetOwnOrders", parameters, cancellationToken);
    }

    public Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> RequestCancellationAsync(int userId, string sessionId, Guid orderId, Guid requestId, string reason, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId)
            .AddInput("p_OrderId", orderId.ToString("D")).AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_Reason", reason).Build();
        return ReadAsync("LocalWeb_Cancellation_Request", parameters, cancellationToken);
    }

    private async Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> ReadAsync(string procedure, MySqlParameter[] parameters, CancellationToken cancellationToken)
    {
        var output = MySqlParameterExtention.CreateMySqlParameters().AddOutput("p_HttpStatus", MySqlDbType.Int32)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalOrderJsonRow>(procedure, 10, cancellationToken, [.. parameters, .. output]);
        return (output.GetValue<int>("p_HttpStatus"), output.GetValue<int>("p_ResponseCode"), output.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.ResultJson);
    }

    public async Task<(int HttpStatus, int ResponseCode, string Message, string? Json)> VoucherAsync(bool preview, int userId, string sessionId, Guid holdId, Guid requestId, long revision, string voucherCode, CancellationToken cancellationToken)
    {
        if (!preview && sepay == null)
            return (503, EResponseCode.EXCEPTION.Id, "Kết nối SePay chưa sẵn sàng. Vui lòng thử lại.", null);

        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId).AddInput("p_HoldId", holdId.ToString("D"));
        if (!preview) parameters.AddInput("p_RequestId", requestId.ToString("D"));
        parameters.AddInput("p_Revision", revision).AddInput("p_VoucherCode", voucherCode);
        var procedure = preview ? "LocalWeb_Voucher_Preview" : "LocalWeb_Order_CreateSepayOrder";
        if (!preview && sepay != null)
        {
            parameters.AddInput("p_AccountId", sepay.AccountId)
                .AddInput("p_VaId", sepay.VirtualAccountId).AddInput("p_Payee", sepay.Payee);
        }
        return await ReadAsync(procedure, parameters.Build(), cancellationToken);
    }
}

public sealed class LocalOrderJsonRow
{
    public string? ResultJson { get; set; }
}
