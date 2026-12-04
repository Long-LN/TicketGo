using APIClient.LibraryAPIs.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Helper;
using Service.Admin.Service;
using Xunit;

namespace OperationsChecks;

public class CustomerOperationsTests
{
    [Fact]
    public async Task CreateUsesLocalPasswordProviderAndNeverLibraryApi()
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var dao = new Mock<IUserDAO>(MockBehavior.Strict);
            var security = new Mock<ISecurityClient>(MockBehavior.Strict);
            InsertUserRequest? captured = null;
            dao.Setup(x => x.InsertUser(It.IsAny<InsertUserRequest>())).Callback<InsertUserRequest>(request => captured = request).Returns(new InsertUserResponse { NewUserId = 7, ResponseCode = 1 });
            var response = await new UserService(dao.Object, security.Object).InsertUser(new UserInsert_RequestData
            {
                Email = "owned@example.invalid", Phone = "+84912345678", Fullname = "Owned customer", Gender = 0,
                MaxTicketPerOrder = 4, Password = " literal password! ", CreatedBy = "canonical-actor"
            });
            Assert.Equal(1, response.ResponseCode);
            Assert.Equal(7, response.Data.NewUserId);
            Assert.NotNull(captured);
            Assert.True(LocalCustomerPassword.Verify(" literal password! ", captured.Password));
            Assert.False(LocalCustomerPassword.Verify("literal password!", captured.Password));
            Assert.Equal("canonical-actor", captured.CreatedBy);
            Assert.Equal((byte)0, captured.Gender);
            security.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = previous;
        }
    }

    [Theory]
    [InlineData("bad", "0912345678", 4, "Password!")]
    [InlineData("owned@example.invalid", "84912345678", 4, "Password!")]
    [InlineData("owned@example.invalid", "0912345678", 0, "Password!")]
    [InlineData("owned@example.invalid", "0912345678", null, "Password!")]
    [InlineData("owned@example.invalid", "0912345678", 4, "short")]
    public async Task InvalidCreateDoesNotCallDaoOrRemoteSecurity(string email, string phone, int? limit, string password)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var dao = new Mock<IUserDAO>(MockBehavior.Strict);
            var security = new Mock<ISecurityClient>(MockBehavior.Strict);
            var response = await new UserService(dao.Object, security.Object).InsertUser(new UserInsert_RequestData { Email = email, Phone = phone, Fullname = "Owned", MaxTicketPerOrder = limit, Password = password });
            Assert.True(response.ResponseCode < 0);
            dao.VerifyNoOtherCalls();
            security.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = previous;
        }
    }

    [Fact]
    public async Task ResetPassesOnlyVersionedHashAndCanonicalActorToDao()
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
            var dao = new Mock<IUserDAO>(MockBehavior.Strict);
            var security = new Mock<ISecurityClient>(MockBehavior.Strict);
            dao.Setup(x => x.GetUserById(It.Is<GetUserByIdRequest>(r => r.UserId == 7))).Returns(new GetUserByIdResponse { ResponseCode = 1, UserInfo = new UserDto { UserId = 7, UserCode = "owned-code" } });
            dao.Setup(x => x.ResetUserPassword(It.Is<ResetUserPasswordRequest>(r => r.UserId == 7 && r.Actor == "actor" && LocalCustomerPassword.Verify(" new password! ", r.NewPasswordHash)))).Returns(new BaseActionResponse { ResponseCode = 1 });
            var response = await new UserService(dao.Object, security.Object).ResetUserPassword(new UserResetPassword_RequestData { UserId = 7, NewPassword = " new password! ", UpdatedBy = "actor" });
            Assert.Equal(1, response.ResponseCode);
            dao.VerifyAll();
            security.VerifyNoOtherCalls();
        }
        finally
        {
            Config.configuration = previous;
        }
    }
}
