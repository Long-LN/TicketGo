using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalVnpayDAOImpl : ILocalVnpayDAO
{
    private readonly IMySQLHelper db;
    private readonly bool autoIssue;

    public LocalVnpayDAOImpl(IMySQLHelperFactory factory, bool autoIssue = false)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        this.autoIssue = autoIssue;
    }

    public async Task<(int HttpStatus, int Code, string Message, string? Json)> AttemptAsync(int userId, string sessionId, Guid orderId, Guid requestId, long revision, bool create, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId)
            .AddInput("p_SessionId", sessionId).AddInput("p_OrderId", orderId.ToString("D"));
        if (create)
        {
            parameters.AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_Revision", revision);
        }
        var values = parameters.AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32)
            .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var procedure = create ? (autoIssue ? "LocalWeb_Vnpay_CreateAutoAttempt" : "LocalWeb_Vnpay_CreateAttempt") : "LocalWeb_Vnpay_GetOwnAttempt";
        var rows = await db.GetListSPAsync<LocalVnpayJsonRow>(procedure, 10, cancellationToken, values);
        return (values.GetValue<int>("p_HttpStatus"), values.GetValue<int>("p_ResponseCode"), values.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.ResultJson);
    }

    public async Task<(string Code, string Message)> RecordReceiptAsync(LocalVnpayReceiptRecord receipt, CancellationToken cancellationToken)
    {
        var values = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_TxnRef", receipt.TxnRef).AddInput("p_TmnCode", receipt.MerchantCode)
            .AddInput("p_AmountMinor", receipt.AmountMinor).AddInput("p_TransactionNo", receipt.TransactionNo).AddInput("p_ResponseCode", receipt.ResponseCode)
            .AddInput("p_TransactionStatus", receipt.TransactionStatus).AddInput("p_PayloadHash", receipt.PayloadHash).AddInput("p_PayDateUtc", receipt.PayDateUtc)
            .AddOutput("p_RspCode", MySqlDbType.VarChar, 2).AddOutput("p_Message", MySqlDbType.VarChar, 255).Build();
        await db.GetListSPAsync<LocalVnpayJsonRow>(autoIssue ? "LocalWeb_Vnpay_RecordReceiptAndIssue" : "LocalWeb_Vnpay_RecordReceipt", 10, cancellationToken, values);
        return (values.GetValue<string>("p_RspCode"), values.GetValue<string>("p_Message"));
    }
}

public sealed class LocalVnpayJsonRow
{
    public string? ResultJson { get; set; }
}
