using APIClient.TicketAPIs.HomePage.IAPIClient;
using APIClient.TicketAPIs.HomePage.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using WEB.Ticket.Controllers;
using Xunit;

namespace WebSecurityChecks;

public class OrderWebProxyTests
{
    [Fact]
    public async Task Local_anonymous_web_result_and_polling_do_not_call_api()
    {
        var api = new Mock<IHomePageClient>(MockBehavior.Strict);
        var controller = CreateController(api, "true");

        Assert.IsType<UnauthorizedResult>(await controller.TransactionResult("synthetic-code"));
        Assert.IsType<UnauthorizedResult>(await controller.PaymentStatus("synthetic-code"));

        Assert.Equal("no-store", controller.Response.Headers.CacheControl);
        api.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public async Task Nonlocal_web_result_and_polling_keep_existing_api_calls(string? local)
    {
        var api = new Mock<IHomePageClient>(MockBehavior.Strict);
        api.Setup(client => client.GetOrderById(It.IsAny<ClientRequest.CircusAPIs.HomePageGetOrderById>()))
            .ReturnsAsync(new DataResponsive<ClientResponse.CircusAPIs.HomePageOrderGetByIdModel>().returnData(EResponseCode.DATA_NOT_FOUND));
        var controller = CreateController(api, local);

        Assert.IsType<RedirectToActionResult>(await controller.TransactionResult("synthetic-code"));
        Assert.IsType<NotFoundResult>(await controller.PaymentStatus("synthetic-code"));

        api.Verify(client => client.GetOrderById(It.IsAny<ClientRequest.CircusAPIs.HomePageGetOrderById>()), Times.Exactly(2));
    }

    private static BookTicketController CreateController(Mock<IHomePageClient> api, string? local)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = local }).Build();
        return new BookTicketController(new Mock<ITicketClient>(MockBehavior.Strict).Object, api.Object, configuration)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }
}
