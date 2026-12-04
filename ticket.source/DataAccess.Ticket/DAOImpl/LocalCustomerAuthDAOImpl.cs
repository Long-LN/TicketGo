using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using MySQLHelpers;
using MySqlConnector;

namespace DataAccess.Ticket.DAOImpl;

public sealed class LocalCustomerAuthDAOImpl : ILocalCustomerAuthDAO
{
    private readonly IMySQLHelper db;

    public LocalCustomerAuthDAOImpl(IMySQLHelperFactory factory)
    {
        db = factory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
    }

    public async Task<LocalCustomerCredential?> FindCredentialAsync(string username, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_Username", username).Build();
        var rows = await db.GetListSPAsync<LocalCustomerCredential>("LocalWeb_CustomerAuth_FindCredential", 5, cancellationToken, parameters);
        return rows.SingleOrDefault();
    }

    public async Task<LocalCustomerSessionRow?> CreateSessionAsync(int userId, string expectedPasswordHash, string sessionId, DateTime expiresAtUtc, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_UserId", userId).AddInput("p_ExpectedPasswordHash", expectedPasswordHash)
            .AddInput("p_SessionId", sessionId).AddInput("p_ExpiresAtUtc", expiresAtUtc)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        var rows = await db.GetListSPAsync<LocalCustomerSessionRow>("LocalWeb_CustomerAuth_CreateSession", 5, cancellationToken, parameters);
        if (parameters.GetValue<int>("p_ResponseCode") != 1)
        {
            return null;
        }
        return rows.SingleOrDefault();
    }

    public async Task<LocalCustomerSessionRow?> ValidateSessionAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId).Build();
        var rows = await db.GetListSPAsync<LocalCustomerSessionRow>("LocalWeb_CustomerAuth_ValidateSession", 5, cancellationToken, parameters);
        return rows.SingleOrDefault();
    }

    public async Task RevokeSessionAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId).Build();
        await db.ExecuteNonQuerySPAsync("LocalWeb_CustomerAuth_RevokeSession", 5, cancellationToken, parameters);
    }

    public async Task<LocalCustomerProfileRow?> GetProfileAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId).Build();
        var rows = await db.GetListSPAsync<LocalCustomerProfileRow>("LocalWeb_CustomerProfile_Get", 5, cancellationToken, parameters);
        return rows.SingleOrDefault();
    }

    public async Task<LocalCustomerCredential?> GetOwnCredentialAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId).Build();
        var rows = await db.GetListSPAsync<LocalCustomerCredential>("LocalWeb_CustomerProfile_Credential", 5, cancellationToken, parameters);
        return rows.SingleOrDefault();
    }

    public async Task<(int Code, string Message)> UpdateProfileAsync(LocalCustomerProfileWrite request, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", request.UserId).AddInput("p_SessionId", request.SessionId)
            .AddInput("p_Fullname", request.Fullname).AddInput("p_Email", request.Email).AddInput("p_Phone", request.Phone)
            .AddInput("p_DoB", request.DoB ?? (object)DBNull.Value).AddInput("p_Gender", request.Gender ?? (object)DBNull.Value)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        await db.ExecuteNonQuerySPAsync("LocalWeb_CustomerProfile_Update", 5, cancellationToken, parameters);
        return (parameters.GetValue<int>("p_ResponseCode"), parameters.GetValue<string>("p_ResponseMessage") ?? "");
    }

    public async Task<(int Code, string Message)> ChangePasswordAsync(int userId, string sessionId, string expectedHash, string newHash, CancellationToken cancellationToken)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters().AddInput("p_UserId", userId).AddInput("p_SessionId", sessionId)
            .AddInput("p_ExpectedHash", expectedHash).AddInput("p_NewHash", newHash)
            .AddOutput("p_ResponseCode", MySqlDbType.Int32).AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255).Build();
        await db.ExecuteNonQuerySPAsync("LocalWeb_CustomerProfile_Password", 5, cancellationToken, parameters);
        return (parameters.GetValue<int>("p_ResponseCode"), parameters.GetValue<string>("p_ResponseMessage") ?? "");
    }
}
