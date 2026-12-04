using DataAccess.Ticket.DAO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Model.HomePage;
using Service.HomePage.IService;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Service.HomePage.Service;

public sealed partial class LocalCustomerAuthService : ILocalCustomerAuthService
{
    public const string SessionClaim = "LocalCustomerSession";
    public const string InvalidLoginMessage = "Thông tin đăng nhập không hợp lệ hoặc tài khoản không khả dụng.";
    private readonly ILocalCustomerAuthDAO dao;
    private readonly IConfiguration configuration;
    private static readonly string DummyHash = LocalCustomerPassword.Hash(Guid.NewGuid().ToString());

    public LocalCustomerAuthService(ILocalCustomerAuthDAO dao, IConfiguration configuration)
    {
        this.dao = dao;
        this.configuration = configuration;
    }

    public async Task<DataResponsive<LocalCustomerLoginData>> LoginAsync(LocalCustomerLoginRequest request, CancellationToken cancellationToken)
    {
        var response = new DataResponsive<LocalCustomerLoginData>();
        if (request == null || string.IsNullOrWhiteSpace(request.Username) || request.Username.Length > 100)
        {
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID, InvalidLoginMessage);
        }
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length > 128)
        {
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID, InvalidLoginMessage);
        }
        try
        {
            var username = request.Username.Trim().ToLowerInvariant();
            if (username.StartsWith("+84", StringComparison.Ordinal))
            {
                username = "0" + username[3..];
            }
            var credential = await dao.FindCredentialAsync(username, cancellationToken);
            var verified = LocalCustomerPassword.Verify(request.Password, credential?.PasswordHash ?? DummyHash);
            if (!verified || credential == null || credential.UserStatus != 1 || credential.IsDeleted)
            {
                return response.returnData(EResponseCode.ACCESSTOKEN_INVALID, InvalidLoginMessage);
            }
            var sessionId = Guid.NewGuid().ToString();
            var session = await dao.CreateSessionAsync(credential.UserId, credential.PasswordHash, sessionId, DateTime.UtcNow.AddHours(2), cancellationToken);
            if (session == null || session.UserId != credential.UserId)
            {
                return response.returnData(EResponseCode.ACCESSTOKEN_INVALID, InvalidLoginMessage);
            }
            var expiresAtUtc = DateTime.SpecifyKind(session.ExpiresAtUtc, DateTimeKind.Utc);
            var jwt = configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"] ?? throw new InvalidOperationException("Missing local signing configuration.")));
            var token = new JwtSecurityToken(jwt["Issuer"], jwt["Audience"],
                [new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture)), new Claim(SessionClaim, sessionId)],
                expires: expiresAtUtc, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return response.returnData(new LocalCustomerLoginData
            {
                UserId = session.UserId, Fullname = session.Fullname, Email = session.Email, Phone = session.Phone,
                MaxTicketPerOrder = session.MaxTicketPerOrder, ExpiresAtUtc = expiresAtUtc,
                ShortAccessToken = new JwtSecurityTokenHandler().WriteToken(token)
            }, EResponseCode.SUCCESS);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Driver/transport exception text may contain sensitive parameter values.
            NLogLogger.LogWarning("Local customer login dependency failed; payload omitted.");
            return response.returnData(EResponseCode.EXCEPTION, "Chưa thể đăng nhập. Vui lòng thử lại sau.");
        }
    }

    public async Task<DataResponsive<LocalCustomerProfile>> ValidateAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var response = new DataResponsive<LocalCustomerProfile>();
        if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
        {
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
        }
        try
        {
            var session = await dao.ValidateSessionAsync(userId, sessionId, cancellationToken);
            if (session == null || session.UserId != userId || DateTime.SpecifyKind(session.ExpiresAtUtc, DateTimeKind.Utc) <= DateTime.UtcNow)
            {
                return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
            }
            return response.returnData(new LocalCustomerProfile
            {
                UserId = session.UserId, Fullname = session.Fullname, Email = session.Email, Phone = session.Phone,
                MaxTicketPerOrder = session.MaxTicketPerOrder, ExpiresAtUtc = DateTime.SpecifyKind(session.ExpiresAtUtc, DateTimeKind.Utc)
            }, EResponseCode.SUCCESS);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local customer session dependency failed; payload omitted.");
            return response.returnData(EResponseCode.EXCEPTION, "Chưa kiểm tra được phiên đăng nhập.");
        }
    }

    public async Task<DataResponsive> LogoutAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var response = new DataResponsive();
        if (userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
        {
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
        }
        try
        {
            await dao.RevokeSessionAsync(userId, sessionId, cancellationToken);
            return response.returnData(EResponseCode.SUCCESS);
        }
        catch (Exception)
        {
            NLogLogger.LogWarning("Local customer logout dependency failed; payload omitted.");
            return response.returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được đăng xuất.");
        }
    }
}
