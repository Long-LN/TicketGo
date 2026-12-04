using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Controllers;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

public sealed class GenericMediaDeleteTests
{
    [Theory]
    [InlineData("CMS-Editor/shared.png")]
    [InlineData("Shows/S1/shared.webp")]
    [InlineData("Staff/shared.png")]
    [InlineData("SitePartner/shared.svg")]
    [InlineData("Capability/shared.png")]
    public async Task LocalBlocksBothDeleteRoutesAndOtherModesKeepForwarding(string path)
    {
        const string root = "https://media.fixture.invalid/Ticket/";
        foreach (var local in new bool?[] { true, false, null })
        {
            var values = new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = root };
            if (local.HasValue)
            {
                values["Ticket:Local:Enabled"] = local.Value.ToString();
            }
            var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
            using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
            var media = new Mock<IMediaClient>(MockBehavior.Strict);
            if (local != true)
            {
                media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == root + path)))
                    .ReturnsAsync(new DataResponsive().returnData(1, "fixture deleted"));
            }
            var common = new CommonController(Mock.Of<IHttpClientFactory>(), Mock.Of<ILocationClient>(), media.Object, Mock.Of<ISystemManageClient>())
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } }
            };
            var manager = new MediaManagerController(media.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } }
            };
            foreach (var result in new[] { await common.DeleteObject(root + path),
                await manager.AjaxDelete(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = root + path }) })
            {
                var response = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(result).Value);
                Assert.Equal(local != true, response.ResponseCode == 1);
                if (local == true)
                {
                    Assert.Contains("bảo toàn nội dung", response.Description);
                }
            }
            media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), local == true ? Times.Never() : Times.Exactly(2));
            media.VerifyNoOtherCalls();
        }
    }
}
