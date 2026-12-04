using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalVietQrDAOImpl(IMySQLHelperFactory factory)
{
    private readonly IMySQLHelper db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));

    public async Task<(int Status, int Code, string Message, string? Json)> GetOwnAsync(int userId, Guid sessionId,
        Guid orderId, CancellationToken cancellationToken)
    {
        var values = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId.ToString("D")).AddInput("p_OrderId", orderId.ToString("D"))
            .AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalOrderJsonRow>("LocalWeb_VietQr_GetOwn", 10, cancellationToken, values);
        return (values.GetValue<int>("p_HttpStatus"), values.GetValue<int>("p_ResponseCode"),
            values.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.ResultJson);
    }

    public async Task RecordSepayAsync(LocalSepayAccount account, string transferCode, string transactionId,
        long amountVnd, DateTime transferredAtUtc, CancellationToken cancellationToken)
    {
        var values = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccountId", account.AccountId).AddInput("p_VaId", account.VirtualAccountId)
            .AddInput("p_TransferCode", transferCode).AddInput("p_TransactionId", transactionId)
            .AddInput("p_AmountVnd", amountVnd).AddInput("p_TransferredAtUtc", transferredAtUtc).Build();
        await db.GetListSPAsync<LocalOrderJsonRow>("LocalWeb_VietQr_RecordLive", 10, cancellationToken, values);
    }

    public async Task<LocalSepayCursor> GetSepayCursorAsync(LocalSepayAccount account, CancellationToken cancellationToken)
    {
        var values = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccountId", account.AccountId).AddInput("p_VaId", account.VirtualAccountId).Build();
        return (await db.GetListSPAsync<LocalSepayCursor>("LocalWeb_Sepay_ReadCursor", 10, cancellationToken, values)).Single();
    }

    public async Task SaveSepayCursorAsync(LocalSepayAccount account, string? previous, string transactionId, CancellationToken cancellationToken)
    {
        var values = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_AccountId", account.AccountId).AddInput("p_VaId", account.VirtualAccountId)
            .AddInput("p_Previous", previous).AddInput("p_TransactionId", transactionId).Build();
        await db.GetListSPAsync<LocalOrderJsonRow>("LocalWeb_Sepay_SaveCursor", 10, cancellationToken, values);
    }
}
