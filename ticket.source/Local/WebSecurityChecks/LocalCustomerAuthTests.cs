using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using Model.HomePage;
using Moq;
using Service.HomePage.Service;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace WebSecurityChecks;

public class LocalCustomerAuthTests
{
    private const string Password = " Synthetic credential with spaces! ";
    private static readonly string Encoded = LocalCustomerPassword.Hash(Password);

    [Fact]
    public void Verifier_matches_the_existing_CMS_independent_Python_vector()
    {
        var salt = Convert.ToBase64String(Enumerable.Range(0, 16).Select(value => (byte)value).ToArray());
        var key = Convert.ToBase64String(Convert.FromHexString("6d01336052e5ef808c21a484a366b2510916017a7dbf3d1a372716d77eeb5c83"));
        Assert.True(LocalCustomerPassword.Verify("Local fixture password!", "pbkdf2-sha256$v1$600000$" + salt + "$" + key));
    }

    [Theory]
    [InlineData("correct", true)]
    [InlineData("trimmed", false)]
    [InlineData("wrong", false)]
    [InlineData("legacy-md5", false)]
    public void Password_format_preserves_literal_input_and_rejects_legacy(string scenario, bool expected)
    {
        var password = scenario == "trimmed" ? Password.Trim() : scenario == "wrong" ? "incorrect" : Password;
        Assert.Equal(expected, LocalCustomerPassword.Verify(password, scenario == "legacy-md5" ? new string('a', 32) : Encoded));
    }

    [Theory]
    [InlineData("wrong-password")]
    [InlineData("missing")]
    [InlineData("locked")]
    [InlineData("deleted")]
    public async Task Invalid_credentials_never_create_a_session(string scenario)
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        dao.Setup(x => x.FindCredentialAsync("customer@example.invalid", It.IsAny<CancellationToken>()))
            .ReturnsAsync(scenario == "missing" ? null : new LocalCustomerCredential
            {
                UserId = 7, PasswordHash = Encoded, UserStatus = scenario == "locked" ? -2 : 1, IsDeleted = scenario == "deleted"
            });

        var result = await Service(dao).LoginAsync(new LocalCustomerLoginRequest
        {
            Username = " CUSTOMER@example.invalid ", Password = scenario == "wrong-password" ? "wrong" : Password
        }, CancellationToken.None);

        Assert.Equal(EResponseCode.ACCESSTOKEN_INVALID.Id, result.ResponseCode);
        Assert.Null(result.Data);
        dao.Verify(x => x.CreateSessionAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Session_creation_handles_lock_or_reset_race_and_issues_bounded_jwt(bool rejected)
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        var expires = DateTime.UtcNow.AddHours(2).AddSeconds(-1);
        string? sessionId = null;
        dao.Setup(x => x.FindCredentialAsync("0912345678", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LocalCustomerCredential { UserId = 7, UserStatus = 1, PasswordHash = Encoded });
        dao.Setup(x => x.CreateSessionAsync(7, Encoded, It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Callback<int, string, string, DateTime, CancellationToken>((_, _, id, expiry, _) => { sessionId = id; Assert.InRange(expiry, DateTime.UtcNow.AddMinutes(119), DateTime.UtcNow.AddHours(2)); })
            .ReturnsAsync(rejected ? null : new LocalCustomerSessionRow { UserId = 7, ExpiresAtUtc = expires });

        var result = await Service(dao).LoginAsync(new LocalCustomerLoginRequest { Username = "+84912345678", Password = Password }, CancellationToken.None);

        if (rejected)
        {
            Assert.False(result.Status);
            Assert.Null(result.Data);
        }
        else
        {
            Assert.True(result.Status);
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Data.ShortAccessToken);
            Assert.Equal(sessionId, jwt.Claims.Single(x => x.Type == LocalCustomerAuthService.SessionClaim).Value);
            Assert.InRange(jwt.ValidTo, expires.AddSeconds(-1), expires);
            Assert.DoesNotContain(jwt.Claims, claim => claim.Type == "Password" || claim.Type == "DeviceDetail" || claim.Type == "AccessToken");
        }
    }

    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("other-user")]
    [InlineData("database-error")]
    public async Task Session_validation_fails_closed(string scenario)
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        var id = Guid.NewGuid().ToString();
        dao.Setup(x => x.ValidateSessionAsync(7, id, It.IsAny<CancellationToken>()))
            .Returns(scenario == "database-error" ? Task.FromException<LocalCustomerSessionRow?>(new InvalidOperationException("Synthetic secret must not appear in response"))
                : Task.FromResult<LocalCustomerSessionRow?>(scenario == "revoked" ? null : new LocalCustomerSessionRow
                {
                    UserId = scenario == "other-user" ? 8 : 7,
                    ExpiresAtUtc = scenario == "expired" ? DateTime.UtcNow.AddMinutes(-1) : DateTime.UtcNow.AddHours(1)
                }));

        var result = await Service(dao).ValidateAsync(7, id, CancellationToken.None);

        Assert.False(result.Status);
        Assert.Null(result.Data);
        Assert.DoesNotContain("Synthetic secret", result.Description);
        Assert.Equal(scenario == "database-error" ? EResponseCode.EXCEPTION.Id : EResponseCode.ACCESSTOKEN_INVALID.Id, result.ResponseCode);
    }

    private static LocalCustomerAuthService Service(Mock<ILocalCustomerAuthDAO> dao)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('x', 64), ["Jwt:Issuer"] = "synthetic-local", ["Jwt:Audience"] = "synthetic-local"
        }).Build();
        return new LocalCustomerAuthService(dao.Object, configuration);
    }
}
