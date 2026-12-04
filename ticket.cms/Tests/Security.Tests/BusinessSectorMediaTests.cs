using System.Security.Claims;
using CMS.Helpers;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Newtonsoft.Json;
using Xunit;

namespace Security.Tests;

public sealed class BusinessSectorMediaTests
{
    [Theory]
    [InlineData("upload", "BusinessSectorManage", true, false, false, true)]
    [InlineData("upload", "BusinessSectorManage", false, true, false, true)]
    [InlineData("upload", "BusinessSectorManage", false, false, true, false)]
    [InlineData("upload", "SiteServiceManage", true, true, true, false)]
    [InlineData("delete", "BusinessSectorManage", true, true, false, false)]
    [InlineData("delete", "BusinessSectorManage", false, false, true, true)]
    [InlineData("delete", "SiteServiceManage", true, true, true, false)]
    public void MediaUsesSectorPermission(string operation, string grantedAction,
        bool insert, bool update, bool delete, bool expected)
    {
        Assert.True(ContentSecurity.IsAllowedFolder("BusinessSector"));
        Assert.False(ContentSecurity.IsAllowedFolder("BusinessSector/../Banner"));
        var user = new Users { UserID = 7, Status = true };
        var users = new Mock<IUsersDAO>();
        users.Setup(x => x.SelectByUserID(7)).Returns(user);
        var roles = new Mock<IUserRoleDAO>();
        roles.Setup(x => x.CheckPermission(7, grantedAction)).Returns(new UserFunction
        { FunctionID = 1, IsInsert = insert, IsUpdate = update, IsDelete = delete });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton(users.Object).AddSingleton(roles.Object)
            .AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            { new Claim("UserData", JsonConvert.SerializeObject(user)) }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var args = operation == "delete"
            ? new Dictionary<string, object?> { ["fullPath"] = ContentSecurityTests.Root + "BusinessSector/a.png" }
            : new Dictionary<string, object?> { ["requestData"] = new { FilePath = "BusinessSector" } };
        var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(), args, new object());
        new MediaPermissionAttribute(operation).OnActionExecuting(context);
        Assert.Equal(expected, context.Result == null);
        if (!expected) Assert.IsType<ForbidResult>(context.Result);
        roles.Verify(x => x.CheckPermission(7, "BusinessSectorManage"), Times.Once);
        roles.Verify(x => x.CheckPermission(7, "SiteServiceManage"), Times.Never);
    }
}
