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

namespace Security.Tests;

public class MediaManagerCompatibilityTests
{
    [Theory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".jpeg")]
    public async Task GenericUploadKeepsExistingFolderAndImageContract(string extension)
    {
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var response = new DataResponsive().returnData(1, "uploaded", ContentSecurityTests.Root + "CMS-Editor/new" + extension);
        var file = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "File", "image" + extension);
        media.Setup(x => x.UploadImage(It.Is<MediaRequest.UploadImageRequestData>(request =>
                request.File == file && request.FilePath == "CMS-Editor" && !request.AllowSvg
                && !string.IsNullOrEmpty(request.FileName))))
            .ReturnsAsync(response);
        var controller = new MediaManagerController(media.Object);
        var result = await controller.AjaxUpload(new() { File = file, FilePath = "CMS-Editor" });
        Assert.Same(response, Assert.IsType<JsonResult>(result).Value);
        media.VerifyAll();
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenericListPreservesPagedResponseAndRequest()
    {
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var request = new MediaRequest.GetListObjectRequestData { Prefix = "Ticket/CMS-Editor/", PageIndex = 2, PageSize = 20 };
        var response = new DataResponsive<APIClient.Ticket.CDN.Models.ClientResponse.TicketAPIsCDN.ObjectPagedListResponseData>()
            .returnData(new() { PageIndex = 2, PageSize = 20, TotalCount = 21, TotalPages = 2 }, 1, "listed");
        media.Setup(x => x.GetListObject(request)).ReturnsAsync(response);
        Assert.Same(response, Assert.IsType<JsonResult>(await new MediaManagerController(media.Object).AjaxGetList(request)).Value);
        media.VerifyAll();
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("CMS-Editor/shared.png")]
    [InlineData("CMS-Editor/shared.svg")]
    [InlineData("Shows/S1/shared.webp")]
    public async Task BothGenericDeleteRoutesPreserveExistingForwardingContract(string path)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(request => request.FullPath == ContentSecurityTests.Root + path)))
            .ReturnsAsync(new DataResponsive().returnData(1, "deleted"));
        var common = new CommonController(null!, null!, media.Object, null!)
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } } };
        var manager = new MediaManagerController(media.Object)
            { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } } };
        foreach (var result in new[]
        {
            await common.DeleteObject(ContentSecurityTests.Root + path),
            await manager.AjaxDelete(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = ContentSecurityTests.Root + path })
        })
        {
            Assert.True(Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(result).Value).ResponseCode > 0);
        }
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Exactly(2));
        media.VerifyNoOtherCalls();
    }
}
