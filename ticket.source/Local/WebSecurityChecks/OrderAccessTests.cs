using System.Security.Claims;
using APIs.HomePage.Controllers;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Model.HomePage;
using Moq;
using Service.HomePage.IService;
using Xunit;

namespace WebSecurityChecks;

public class OrderAccessTests
{
    [Theory]
    [InlineData(false, "16")]
    [InlineData(true, null)]
    [InlineData(true, "0")]
    [InlineData(true, "-1")]
    [InlineData(true, "invalid")]
    public async Task Local_invalid_identity_is_denied_before_service(bool authenticated, string? userId)
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        var controller = CreateController(service, "true", authenticated, userId);

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039, PaymentCode = "synthetic-code" });

        Assert.Equal(401, controller.Response.StatusCode);
        Assert.Equal(EResponseCode.ACCESSTOKEN_INVALID.Id, result.ResponseCode);
        Assert.Null(result.Data);
        Assert.Equal("no-store", controller.Response.Headers.CacheControl);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Local_owner_receives_own_order_without_caching()
    {
        var expected = new DataResponsive<HomePageOrderGetByIdModel>().returnData(new HomePageOrderGetByIdModel { OrderID = 1039, CustomerID = 16 }, EResponseCode.SUCCESS);
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>())).ReturnsAsync(expected);
        var controller = CreateController(service, "true", true, "16");

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039 });

        Assert.Equal(200, controller.Response.StatusCode);
        Assert.Same(expected, result);
        Assert.Equal("no-store", controller.Response.Headers.CacheControl);
        service.Verify(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>()), Times.Once);
    }

    [Theory]
    [InlineData(17L)]
    [InlineData(null)]
    public async Task Local_other_owner_and_guest_order_are_hidden(long? ownerId)
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>()))
            .ReturnsAsync(new DataResponsive<HomePageOrderGetByIdModel>().returnData(new HomePageOrderGetByIdModel
            {
                CustomerID = ownerId,
                CustomerName = "synthetic-private-marker",
                TicketsJSON = "synthetic-private-marker"
            }, EResponseCode.SUCCESS));
        var controller = CreateController(service, "true", true, "16");

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { PaymentCode = "synthetic-code" });

        Assert.Equal(404, controller.Response.StatusCode);
        Assert.Equal(EResponseCode.DATA_NOT_FOUND.Id, result.ResponseCode);
        Assert.Equal(EResponseCode.DATA_NOT_FOUND.Name, result.Description);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Local_missing_order_has_same_public_error_as_other_owner()
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>()))
            .ReturnsAsync(new DataResponsive<HomePageOrderGetByIdModel>().returnData(EResponseCode.DATA_NOT_FOUND, "private-storage-description"));
        var controller = CreateController(service, "true", true, "16");

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039 });

        Assert.Equal(404, controller.Response.StatusCode);
        Assert.Equal(EResponseCode.DATA_NOT_FOUND.Name, result.Description);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Local_error_response_discards_attached_data()
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>()))
            .ReturnsAsync(new DataResponsive<HomePageOrderGetByIdModel>
            {
                Status = false,
                ResponseCode = EResponseCode.EXCEPTION.Id,
                Description = EResponseCode.EXCEPTION.Name,
                Data = new HomePageOrderGetByIdModel { CustomerID = 16, CustomerName = "synthetic-private-marker" }
            });
        var controller = CreateController(service, "true", true, "16");

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039 });

        Assert.Equal(EResponseCode.EXCEPTION.Id, result.ResponseCode);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Local_null_service_response_is_unavailable_without_data()
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>())).ReturnsAsync((DataResponsive<HomePageOrderGetByIdModel>)null!);
        var controller = CreateController(service, "true", true, "16");

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039 });

        Assert.Equal(503, controller.Response.StatusCode);
        Assert.Null(result.Data);
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public async Task Nonlocal_order_lookup_keeps_existing_behavior(string? local)
    {
        var expected = new DataResponsive<HomePageOrderGetByIdModel>().returnData(new HomePageOrderGetByIdModel { OrderID = 1039 }, EResponseCode.SUCCESS);
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderById(It.IsAny<HomePageGetOrderByIdRequestData>())).ReturnsAsync(expected);
        var controller = CreateController(service, local, false, null);

        var result = await controller.GetOrderById(new HomePageGetOrderByIdRequestData { OrderID = 1039 });

        Assert.Same(expected, result);
        Assert.Equal(200, controller.Response.StatusCode);
        Assert.False(controller.Response.Headers.ContainsKey("Cache-Control"));
    }

    [Fact]
    public async Task Local_token_lookup_stays_closed_without_calling_service()
    {
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        var controller = CreateController(service, "true", false, null);

        var result = await controller.GetOrderFullDetail(new HomePageGetOrderFullDetailRequestData { OrderToken = Guid.NewGuid() });

        Assert.Equal(503, controller.Response.StatusCode);
        Assert.Null(result.Data);
        Assert.Equal("no-store", controller.Response.Headers.CacheControl);
        service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public async Task Nonlocal_token_lookup_keeps_existing_behavior(string? local)
    {
        var expected = new DataResponsive<HomePageOrderFullDetailModel>().returnData(new HomePageOrderFullDetailModel(), EResponseCode.SUCCESS);
        var service = new Mock<IHomePageService>(MockBehavior.Strict);
        service.Setup(client => client.GetOrderFullDetail(It.IsAny<HomePageGetOrderFullDetailRequestData>())).ReturnsAsync(expected);
        var controller = CreateController(service, local, false, null);

        var result = await controller.GetOrderFullDetail(new HomePageGetOrderFullDetailRequestData { OrderToken = Guid.NewGuid() });

        Assert.Same(expected, result);
        Assert.Equal(200, controller.Response.StatusCode);
    }

    private static HomePageController CreateController(Mock<IHomePageService> service, string? local, bool authenticated, string? userId)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = local }).Build();
        var claims = userId == null ? Array.Empty<Claim>() : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticated ? "unit-test-only" : null)) };
        return new HomePageController(service.Object, configuration) { ControllerContext = new ControllerContext { HttpContext = context } };
    }
}
