using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Controllers;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

// All media calls are mocked. No upload, database or external transport is used.
public sealed class CommonBatchTests
{
    [Theory]
    [InlineData("request")]
    [InlineData("files")]
    [InlineData("empty")]
    public async Task MissingFilesIsRejectedBeforeMediaTransport(string missing)
    {
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var controller = new CommonController(Mock.Of<IHttpClientFactory>(), Mock.Of<ILocationClient>(), media.Object, Mock.Of<ISystemManageClient>());
        var request = missing == "request" ? null : new Model.CDN.UploadMultiImageRequestData
        {
            FilePath = "Staff", Files = missing == "files" ? null! : new List<IFormFile>()
        };
        var result = Assert.IsType<JsonResult>(await controller.UploadMultiImage(request!));
        var response = Assert.Single(Assert.IsAssignableFrom<IEnumerable<DataResponsive>>(result.Value));
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode);
        Assert.False(response.Status);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExistingMixedOutcomesAreReturnedInOriginalOrder()
    {
        var first = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "Files", "one.png");
        var second = new FormFile(new MemoryStream(new byte[] { 2 }), 0, 1, "Files", "two.jpg");
        var files = new List<IFormFile> { first, second };
        var outcomes = new[]
        {
            new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: "https://media.fixture.invalid/one.png"),
            new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID)
        };
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(value => value.UploadMultiImage(It.Is<MediaRequest.UploadMultiImageRequestData>(request => request.Files == files && request.FilePath == "Staff"))).ReturnsAsync(outcomes);
        var controller = new CommonController(Mock.Of<IHttpClientFactory>(), Mock.Of<ILocationClient>(), media.Object, Mock.Of<ISystemManageClient>());
        var result = Assert.IsType<JsonResult>(await controller.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData { FilePath = "Staff", Files = files }));
        Assert.Same(outcomes, result.Value);
        media.Verify(value => value.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task WebpPreflightRejectsEveryItemWithoutUploadingValidSibling()
    {
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var controller = new CommonController(Mock.Of<IHttpClientFactory>(), Mock.Of<ILocationClient>(), media.Object, Mock.Of<ISystemManageClient>());
        var files = new List<IFormFile>
        {
            new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "Files", "one.png"),
            new FormFile(new MemoryStream(new byte[] { 2 }), 0, 1, "Files", "two.WEBP")
        };
        var result = Assert.IsType<JsonResult>(await controller.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData { FilePath = "Staff", Files = files }));
        var responses = Assert.IsAssignableFrom<IEnumerable<DataResponsive>>(result.Value).ToArray();
        Assert.Equal(2, responses.Length);
        Assert.All(responses, response => Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, response.ResponseCode));
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExistingTransportExceptionIsPreservedWithoutAutomaticRetry()
    {
        var failure = new HttpRequestException("owned fixture transport failure");
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(value => value.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ThrowsAsync(failure);
        var controller = new CommonController(Mock.Of<IHttpClientFactory>(), Mock.Of<ILocationClient>(), media.Object, Mock.Of<ISystemManageClient>());
        var files = new List<IFormFile> { new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "Files", "one.png") };
        var actual = await Assert.ThrowsAsync<HttpRequestException>(() => controller.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData { FilePath = "Staff", Files = files }));
        Assert.Same(failure, actual);
        media.Verify(value => value.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once);
        media.VerifyNoOtherCalls();
    }
}
