using DataAccess.Ticket.DAO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalGateDAOImpl : ILocalGateDAO
{
    private readonly IMySQLHelper db;
    public LocalGateDAOImpl(IMySQLHelperFactory factory)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }
    public async Task<(int StaffId, string PasswordHash)?> FindCredentialAsync(string username, CancellationToken cancellationToken)
    {
        var rows = await db.GetListSPAsync<LocalGateCredentialRow>("LocalWeb_Gate_FindCredential", 10, cancellationToken, MySqlParameterExtention.CreateMySqlParameters().AddInput("p_Username", username).Build());
        var item = rows.SingleOrDefault();
        return item == null ? null : (item.StaffId, item.PasswordHash);
    }
    public async Task<(int HttpStatus, int Code, string Message, string? Json)> ExecuteAsync(LocalGateOperation operation, string tokenHash, int scheduleId, string qrCode, Guid requestId, int page, int staffId, string passwordHash, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters();
        var procedure = operation switch
        {
            LocalGateOperation.CreateSession => "LocalWeb_Gate_CreateSession",
            LocalGateOperation.Logout => "LocalWeb_Gate_Logout",
            LocalGateOperation.Schedules => "LocalWeb_Gate_GetSchedules",
            _ => "LocalWeb_Gate_Execute"
        };
        if (operation == LocalGateOperation.CreateSession) parameters.AddInput("p_StaffId", staffId).AddInput("p_ExpectedHash", passwordHash);
        if (procedure == "LocalWeb_Gate_Execute") parameters.AddInput("p_Operation", operation switch
        {
            LocalGateOperation.Validate => "VALIDATE", LocalGateOperation.Confirm => "CONFIRM", LocalGateOperation.History => "HISTORY", LocalGateOperation.Stats => "STATS",
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        });
        parameters.AddInput("p_TokenHash", tokenHash);
        if (procedure == "LocalWeb_Gate_Execute") parameters.AddInput("p_ScheduleId", scheduleId).AddInput("p_QRCode", qrCode).AddInput("p_RequestId", requestId.ToString("D")).AddInput("p_Page", page);
        var values = parameters.AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalOrderJsonRow>(procedure, 10, cancellationToken, values);
        return (values.GetValue<int>("p_HttpStatus"), values.GetValue<int>("p_ResponseCode"), values.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.ResultJson);
    }

    public async Task<(int HttpStatus, int Code, string Message, string? Json)> ReadAsync(string operation, string tokenHash, int scheduleId, string keyword, long eventId, int page, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_Operation", operation.ToUpperInvariant()).AddInput("p_TokenHash", tokenHash)
            .AddInput("p_ScheduleId", scheduleId).AddInput("p_Keyword", keyword).AddInput("p_EventId", eventId).AddInput("p_Page", page)
            .AddOutput("p_HttpStatus", MySqlDbType.Int32).AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalOrderJsonRow>("LocalWeb_Gate_Read", 10, cancellationToken, parameters);
        return (parameters.GetValue<int>("p_HttpStatus"), parameters.GetValue<int>("p_ResponseCode"), parameters.GetValue<string>("p_ResponseMessage"), rows.SingleOrDefault()?.ResultJson);
    }
}

public sealed class LocalGateCredentialRow
{
    public int StaffId { get; set; }
    public string PasswordHash { get; set; } = "";
}
