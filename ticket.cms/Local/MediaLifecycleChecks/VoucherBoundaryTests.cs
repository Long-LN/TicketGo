using APIClient.Ticket.Admin.IAPIClient;
using CMS.Controllers;
using CMS.Helpers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Moq;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;

namespace MediaLifecycleChecks;

public sealed class VoucherBoundaryTests
{
    [Fact]
    public void MySQL_driver_GUID_maps_to_explicit_web_identifier_string_without_losing_null_legacy_ID()
    {
        var identifier = Guid.NewGuid();
        var row = new DataAccess.Ticket.DTO.VoucherUsageDto();
        var setter = typeof(MySQLHelpers.MySQLHelper).GetMethod("SetPropertyValue",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        Assert.NotNull(setter);
        setter.Invoke(null,[typeof(DataAccess.Ticket.DTO.VoucherUsageDto).GetProperty(nameof(row.WebOrderId)),row,identifier]);
        setter.Invoke(null,[typeof(DataAccess.Ticket.DTO.VoucherUsageDto).GetProperty(nameof(row.OrderCode)),row,identifier]);
        setter.Invoke(null,[typeof(DataAccess.Ticket.DTO.VoucherUsageDto).GetProperty(nameof(row.OrderID)),row,DBNull.Value]);
        Assert.Equal(identifier.ToString("D"),row.WebOrderId);
        Assert.Equal(identifier.ToString("D"),row.OrderCode);
        Assert.Null(row.OrderID);
    }

    [Fact]
    public async Task Web_usage_preserves_GUID_and_null_legacy_ID_and_formats_server_money()
    {
        var identifier = Guid.NewGuid().ToString();
        var dao = new Mock<DataAccess.Ticket.DAO.IVoucherDAO>();
        dao.Setup(x => x.GetUsageHistory(It.IsAny<DataAccess.Ticket.DTO.VoucherGetUsageHistoryRequest>())).Returns(new DataAccess.Ticket.DTO.VoucherGetUsageHistoryResponse
        {
            ResponseCode = 1, TotalRecords = 1,
            Stats = new() { VoucherID = 7, VoucherCode = "FIXTURE", TotalTransactionAmount = 108000, TotalDiscountAmount = 12000 },
            Usages = [new() { OrderID = null, WebOrderId = identifier, OrderCode = identifier, TotalAmount = 108000, DiscountAmount = 12000 }]
        });
        var result = await new Service.Admin.Service.VoucherService(dao.Object).GetUsageHistory(new() { VoucherID = 7 });
        var row = Assert.Single(result.Data.Usages);
        Assert.Null(row.OrderID);
        Assert.Equal(identifier,row.WebOrderId);
        Assert.Equal("108.000 đ",row.TotalAmountDisplay);
        Assert.Equal("12.000 đ",row.DiscountAmountDisplay);
        Assert.Equal("12.000 đ",result.Data.Stats.TotalDiscountAmountDisplay);
    }

    [Theory]
    [InlineData("list")]
    [InlineData("history")]
    [InlineData("audience")]
    public async Task Dependency_failure_is_503_without_empty_success_or_exception_content(string operation)
    {
        var client = new Mock<IVoucherClient>();
        client.Setup(x => x.GetList(It.IsAny<Request.VoucherGetList>())).ThrowsAsync(new InvalidOperationException("private fixture detail"));
        client.Setup(x => x.GetUsageHistory(It.IsAny<Request.VoucherGetUsageHistory>())).ThrowsAsync(new InvalidOperationException("private fixture detail"));
        client.Setup(x => x.GetAudienceMembers(It.IsAny<Request.VoucherGetAudienceMembers>())).ThrowsAsync(new InvalidOperationException("private fixture detail"));
        var controller = new VoucherController(client.Object, Mock.Of<APIClient.Ticket.Admin.APIClient.IScheduleClient>());
        var response = operation switch
        {
            "list" => await controller.VoucherGetList(new()),
            "history" => await controller.VoucherGetUsageHistory(new()),
            _ => await controller.GetAudienceMembers(new() { VoucherID = 1 })
        };
        var result = Assert.IsType<ObjectResult>(response);
        Assert.Equal(503, result.StatusCode);
        Assert.DoesNotContain("private fixture detail", result.Value?.ToString());
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("negative")]
    [InlineData("duplicate")]
    [InlineData("not-form")]
    public async Task Local_save_rejects_ambiguous_operation_before_authorization_or_API(string kind)
    {
        var http = new DefaultHttpContext();
        if (kind != "not-form")
        {
            http.Request.ContentType = "application/x-www-form-urlencoded";
            http.Request.Form = new FormCollection(kind == "missing" ? new Dictionary<string,StringValues>() : new Dictionary<string,StringValues>
            {
                ["VoucherID"] = kind == "duplicate" ? new StringValues(["0","1"]) : new StringValues("-1")
            });
        }
        var context = new AuthorizationFilterContext(new ActionContext(http,new RouteData(),new ActionDescriptor()),new List<IFilterMetadata>());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Ticket:Local:Enabled"] = "true" }).Build();
        await new LocalVoucherWriteFilter("Save",configuration,new Mock<IAntiforgery>(MockBehavior.Strict).Object).OnAuthorizationAsync(context);
        Assert.IsType<BadRequestResult>(context.Result);
    }
}
