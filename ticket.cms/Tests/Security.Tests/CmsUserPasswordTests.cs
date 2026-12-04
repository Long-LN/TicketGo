using System.Net;
using System.Security.Claims;
using System.Text;
using CMS.Controllers;
using CMS.Helpers;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Newtonsoft.Json;
using Xunit;

namespace Security.Tests;

public class CmsUserPasswordTests
{
    private const string Password = "StrongPassword123!";

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void MatchingPasswordIsHashedBeforeSavingAndExcludedFromAuditLog(int userId)
    {
        var users = new Mock<IUsersDAO>(MockBehavior.Strict);
        users.Setup(x => x.UpdateUsers(It.Is<Users>(user =>
            user.UserID == userId && user.Password == Encrypt.MD5(Password) && user.CreatedUser == "editor")))
            .Returns(1);
        var logs = new Mock<IUsersLogDAO>(MockBehavior.Strict);
        logs.Setup(x => x.InsertUsersLog(It.Is<UsersLog>(log =>
            log.UserID == 7 && log.FunctionID == 2 && log.Description.Contains("target-user") &&
            !log.Description.Contains(Password) && !log.Description.Contains(Encrypt.MD5(Password)))))
            .Returns(1);
        var controller = Create(users.Object, logs.Object, insert: true, update: true);

        var result = controller.SaveDataUser(Request(userId, Password), Password);

        Assert.Equal(1, Response(result).ResponseCode);
        users.VerifyAll();
        logs.VerifyAll();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    public void EmptyPasswordFieldsDoNotReplaceExistingPassword(string? password, string? confirmation)
    {
        var users = new Mock<IUsersDAO>(MockBehavior.Strict);
        users.Setup(x => x.UpdateUsers(It.Is<Users>(user => user.UserID == 8 && user.Password == password)))
            .Returns(1);
        var controller = Create(users.Object, Mock.Of<IUsersLogDAO>(), insert: false, update: true);

        var result = controller.SaveDataUser(Request(8, password), confirmation);

        Assert.Equal(1, Response(result).ResponseCode);
        users.VerifyAll();
    }

    [Theory]
    [InlineData(0, null, null, -6001)]
    [InlineData(8, "", Password, -6001)]
    [InlineData(8, Password, null, -6003)]
    [InlineData(8, Password, "", -6003)]
    [InlineData(8, Password, "StrongPassword124!", -6003)]
    [InlineData(8, Password, "strongPassword123!", -6003)]
    [InlineData(8, "short", "short", -6001)]
    [InlineData(8, "weakpassword123", "weakpassword123", -6001)]
    [InlineData(8, " StrongPassword123!", " StrongPassword123!", -6001)]
    [InlineData(8, "StrongPassword123! ", "StrongPassword123! ", -6001)]
    public void InvalidPasswordOrConfirmationStopsBeforeDatabaseWrite(int userId, string? password, string? confirmation, int expectedCode)
    {
        var users = new Mock<IUsersDAO>(MockBehavior.Strict);
        var logs = new Mock<IUsersLogDAO>(MockBehavior.Strict);
        var controller = Create(users.Object, logs.Object, insert: true, update: true);

        var result = controller.SaveDataUser(Request(userId, password), confirmation);

        Assert.Equal(expectedCode, Response(result).ResponseCode);
        users.VerifyNoOtherCalls();
        logs.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(8, true, false, true, false)]
    [InlineData(8, false, false, true, false)]
    [InlineData(8, false, true, true, true)]
    [InlineData(8, true, true, false, false)]
    [InlineData(0, true, false, true, true)]
    [InlineData(0, false, true, true, false)]
    public void SaveRequiresPermissionForRequestedOperation(int userId, bool insert, bool update, bool grant, bool allowed)
    {
        var users = new Mock<IUsersDAO>(MockBehavior.Strict);
        if (allowed)
        {
            users.Setup(x => x.UpdateUsers(It.IsAny<Users>())).Returns(1);
        }
        var controller = Create(users.Object, Mock.Of<IUsersLogDAO>(), insert, update, grant);

        var result = controller.SaveDataUser(Request(userId, Password), Password);

        Assert.Equal(allowed ? 1 : -403, Response(result).ResponseCode);
        if (allowed)
        {
            users.Verify(x => x.UpdateUsers(It.IsAny<Users>()), Times.Once);
        }
        users.VerifyNoOtherCalls();
    }

    [Fact]
    public void SaveRetainsAuthenticationFunctionAuthorizationAndCsrfProtection()
    {
        var method = typeof(HomeController).GetMethod(nameof(HomeController.SaveDataUser))!;
        Assert.Single(method.GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Single(method.GetCustomAttributes(typeof(HttpPostAttribute), true));
        Assert.Single(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true));
        var attribute = Assert.IsType<AllowPermissionAttribute>(Assert.Single(
            method.GetCustomAttributes(typeof(AllowPermissionAttribute), true)));
        Assert.Equal("ManagerUser", attribute.Arguments![0]);
        var required = Assert.IsType<string[]>(attribute.Arguments[1]);
        Assert.True(AllowPermissionFilter.HasPermissionAllowed(new UserFunction { IsGrant = true, IsUpdate = true }, required));
        Assert.False(AllowPermissionFilter.HasPermissionAllowed(new UserFunction { IsUpdate = true }, required));
    }

    [Theory]
    [InlineData("ManagerFunction")]
    [InlineData(null)]
    public void PermissionForAnotherFunctionCannotChangeUserPassword(string? actionName)
    {
        var users = new Mock<IUsersDAO>(MockBehavior.Strict);
        var controller = Create(users.Object, Mock.Of<IUsersLogDAO>(), insert: true, update: true, actionName: actionName);

        var result = controller.SaveDataUser(Request(8, Password), Password);

        Assert.Equal(-403, Response(result).ResponseCode);
        users.VerifyNoOtherCalls();
    }

    private static HomeController Create(IUsersDAO users, IUsersLogDAO logs, bool insert, bool update, bool grant = true, string? actionName = "ManagerUser")
    {
        var permission = new UserFunction
        {
            FunctionID = 2,
            FunctionName = "Quản lý người dùng",
            ActionName = actionName!,
            IsGrant = grant,
            IsRead = true,
            IsInsert = insert,
            IsUpdate = update
        };
        var permissionBytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(permission));
        var session = new Mock<ISession>();
        session.Setup(x => x.TryGetValue(SessionsManager.SESSION_PERMISSION, out permissionBytes)).Returns(true);
        var http = new DefaultHttpContext
        {
            Session = session.Object,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
            }, "test"))
        };
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        return new HomeController(null!, users, Mock.Of<IFunctionsDAO>(), logs,
            Mock.Of<IErrorLogDAO>(), Mock.Of<IUserRoleDAO>(), null!, null!);
    }

    private static Users Request(int userId, string? password)
    {
        return new Users
        {
            UserID = userId,
            Username = "target-user",
            FullName = "Target User",
            Email = "target@example.com",
            Password = password!,
            Status = true
        };
    }

    private static ResponseData Response(JsonResult result)
    {
        return Assert.IsType<ResponseData>(result.Value);
    }
}
