using System.Security.Claims;
using CMS.Controllers;
using CMS.Helpers;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;
using Model.CDN;
using Moq;
using Newtonsoft.Json;
using Service.CDN.Service;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Security.Tests;

public class BoundaryTests
{
    [Fact]
    public void UserValidationResolvesPermissionsFromRequestScope()
    {
        var functions = new Mock<IFunctionsDAO>();
        functions.Setup(x => x.GetFunctionByActionName("HallManage")).Returns(new Functions { FunctionID = 5 });
        var roles = new Mock<IUserRoleDAO>();
        roles.Setup(x => x.CheckPermission(7, "HallManage")).Returns(new UserFunction { FunctionID = 5 });
        using var services = new ServiceCollection().AddScoped<IFunctionsDAO>(_ => functions.Object)
            .AddScoped<IUserRoleDAO>(_ => roles.Object)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = services.CreateScope();
        var session = new Mock<ISession>();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider, Session = session.Object };

        Assert.True(new CMS.Controllers.Common.UserValidation().CheckPermissionUser(http, "HallManage", 7));
        roles.Verify(x => x.CheckPermission(7, "HallManage"), Times.Once);
        session.Verify(x => x.Set(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Once);
    }

    [Theory]
    [InlineData(-50)]
    [InlineData(-49)]
    [InlineData(-1)]
    public void LoginDoesNotDiscloseAccountState(int daoResult)
    {
        var users = new Mock<IUsersDAO>();
        users.Setup(x => x.Authentication(It.IsAny<string>(), It.IsAny<string>())).Returns(daoResult);
        var controller = new AccountController(Mock.Of<IHttpClientFactory>(), users.Object,
            Mock.Of<IFunctionsDAO>(), Mock.Of<IUsersLogDAO>(), Mock.Of<IErrorLogDAO>(), Mock.Of<IUserRoleDAO>());
        var response = Assert.IsType<OkObjectResult>(controller.Login("someone", "incorrect"));
        var body = Assert.IsType<ResponseData>(response.Value);
        Assert.Equal(-1, body.ResponseCode);
        Assert.Equal("Thông tin tài khoản hoặc mật khẩu không chính xác", body.Description);
    }

    [Theory]
    [InlineData("upload", "NewsArticle", false, false, false, false)]
    [InlineData("upload", "NewsArticle", true, false, false, false)]
    [InlineData("upload", "NewsArticle", true, true, false, true)]
    [InlineData("upload", "Pentest/POC", true, true, true, false)]
    [InlineData("delete", "NewsArticle", true, true, false, false)]
    [InlineData("delete", "NewsArticle", true, false, true, true)]
    public void MediaOperationsRequireAuthenticationAndMatchingPermission(string operation, string folder,
        bool authenticated, bool canWrite, bool canDelete, bool expected)
    {
        var user = new Users { UserID = 7, Status = true };
        var users = new Mock<IUsersDAO>();
        users.Setup(x => x.SelectByUserID(7)).Returns(user);
        var roles = new Mock<IUserRoleDAO>();
        roles.Setup(x => x.CheckPermission(7, "NewsManage")).Returns(new UserFunction
        { FunctionID = 1, IsInsert = canWrite, IsDelete = canDelete });
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton(users.Object).AddSingleton(roles.Object)
            .AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        if (authenticated) http.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("UserData", JsonConvert.SerializeObject(user)) }, "test"));
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var args = operation == "delete"
            ? new Dictionary<string, object?> { ["fullPath"] = ContentSecurityTests.Root + folder + "/file.pdf" }
            : new Dictionary<string, object?> { ["requestData"] = new UploadPdfRequestData { FilePath = folder } };
        var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()),
            new List<IFilterMetadata>(), args, new object());
        new MediaPermissionAttribute(operation).OnActionExecuting(context);
        Assert.Equal(expected, context.Result == null);
        if (expected) roles.Verify(x => x.CheckPermission(7, "NewsManage"), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExportIsDeniedWithoutReadPermission(bool authenticated)
    {
        var user = new Users { UserID = 7, Status = true };
        var users = new Mock<IUsersDAO>();
        users.Setup(x => x.SelectByUserID(7)).Returns(user);
        var functions = new Mock<IFunctionsDAO>();
        functions.Setup(x => x.GetFunctionByActionName("HallManage")).Returns(new Functions { FunctionID = 5 });
        var roles = new Mock<IUserRoleDAO>();
        roles.Setup(x => x.CheckPermission(7, "HallManage")).Returns(new UserFunction { FunctionID = 5 });
        using var services = new ServiceCollection().AddScoped<IUsersDAO>(_ => users.Object)
            .AddScoped<IUserRoleDAO>(_ => roles.Object).AddScoped<IFunctionsDAO>(_ => functions.Object)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        if (authenticated)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim("UserData", JsonConvert.SerializeObject(user)) }, "test"));
        }
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        new AllowPermissionFilter("HallManage", new[] { "IsRead" }).OnAuthorization(context);
        Assert.IsType<ForbidResult>(context.Result);
        users.Verify(x => x.SelectByUserID(7), authenticated ? Times.Once() : Times.Never());
        roles.Verify(x => x.CheckPermission(7, "HallManage"), authenticated ? Times.Once() : Times.Never());
        var endpoint = typeof(SystemManageController).GetMethod(nameof(SystemManageController.ExportToExcel))!;
        var permission = Assert.Single(endpoint.GetCustomAttributes(typeof(AllowPermissionAttribute), true).Cast<AllowPermissionAttribute>());
        Assert.Equal("HallManage", permission.Arguments![0]);
    }

    [Theory]
    [InlineData("https://evil.example/bucket/Ticket/Contracts/file.pdf")]
    [InlineData("https://storage.example/other/Ticket/Contracts/file.pdf")]
    [InlineData("https://storage.example/bucket/Ticket/Contracts/../../file.pdf")]
    public async Task DeleteRejectsUntrustedStoragePathsBeforeCallingStorage(string url)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Minio:Bucket"] = "bucket", ["Minio:URL"] = "https://storage.example" }).Build();
        Config.configuration = config;
        var storage = new Mock<IMinioClient>(MockBehavior.Strict);
        var service = new CDNService(storage.Object, config);
        var result = await service.DeleteObjectByFullPath(new DeleteObjectByFullPathRequestData { FullPath = url });
        Assert.True(result.ResponseCode < 0);
        storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Pentest/POC", "payload.pdf", "application/pdf")]
    [InlineData("NewsArticle", "payload.png", "image/png")]
    [InlineData("NewsArticle", "payload.pdf", "text/html")]
    [InlineData("NewsArticle", "payload.html", "image/png")]
    public async Task InvalidUploadsDoNotReachStorage(string folder, string filename, string mime)
    {
        var config = new ConfigurationBuilder().Build();
        Config.configuration = config;
        var storage = new Mock<IMinioClient>(MockBehavior.Strict);
        var service = new CDNService(storage.Object, config);
        using var bytes = new MemoryStream("<html><script>alert(1)</script></html>"u8.ToArray());
        var file = new FormFile(bytes, 0, bytes.Length, "File", filename) { Headers = new HeaderDictionary(), ContentType = mime };
        var result = await service.UploadObjectAsync(new UploadObjectRequestData
        { File = file, FileName = "../../overwrite.html", FilePath = folder });
        Assert.True(result.ResponseCode < 0);
        storage.VerifyNoOtherCalls();
    }
}
