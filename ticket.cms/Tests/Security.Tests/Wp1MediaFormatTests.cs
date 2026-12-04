using System.Security.Claims;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Controllers;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SkiaSharp;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class Wp1MediaFormatTests
{
    private const string Root = ContentSecurityTests.Root;
    private static IFormFile File(string extension)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(new SKColor(10, 20, 30, 128));
        using var image = SKImage.FromBitmap(bitmap);
        var format = extension == ".webp" ? SKEncodedImageFormat.Webp
            : extension == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
        using var encoded = image.Encode(format, 90);
        var bytes = encoded.ToArray();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", "image" + extension)
        {
            Headers = new HeaderDictionary(), ContentType = extension == ".webp" ? "image/webp"
                : extension == ".png" ? "image/png" : "image/jpeg"
        };
    }

    [Fact]
    public void WebpUrlOptInPreservesManagedTrustAndSvgDefaults()
    {
        var managed = Root + "CMS-Editor/a.webp";
        Assert.False(ContentSecurity.IsImageUrl(managed, Root));
        Assert.True(ContentSecurity.IsImageUrl(managed, Root, allowWebp: true));
        Assert.True(ContentSecurity.IsImageUrl(managed, Root, allowSvg: true, allowWebp: true));
        Assert.False(ContentSecurity.IsImageUrl(Root + "CMS-Editor/a.svg", Root, allowWebp: true));
        foreach (var untrusted in new[] { "https://external.test/a.webp", managed + "?x=1", managed + "#x",
            Root + "CMS-Editor/../a.webp", "blob:preview", "data:image/webp;base64,test", Root + "CMS-Editor/%61.webp" })
        {
            Assert.False(ContentSecurity.IsImageUrl(untrusted, Root, allowWebp: true));
        }
    }

    [Fact]
    public async Task LegacyCmsUploadRoutesKeepWebpDisabled()
    {
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var common = new CommonController(null!, null!, media.Object, null!);
        var single = Assert.IsType<JsonResult>(await common.UploadImage(new Model.CDN.UploadImageRequestData { File = File(".webp"), FilePath = "Banner" }));
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, Assert.IsType<DataResponsive>(single.Value).ResponseCode);
        var batch = Assert.IsType<JsonResult>(await common.UploadMultiImage(new Model.CDN.UploadMultiImageRequestData
        {
            Files = new() { File(".png"), File(".webp") }, FilePath = "Banner"
        }));
        Assert.All(Assert.IsAssignableFrom<IEnumerable<DataResponsive>>(batch.Value), result => Assert.True(result.ResponseCode < 0));
        var editor = new MediaManagerController(media.Object);
        var generic = Assert.IsType<JsonResult>(await editor.AjaxUpload(new MediaRequest.UploadImageRequestData { File = File(".webp"), FilePath = "CMS-Editor" }));
        Assert.True(Assert.IsType<DataResponsive>(generic.Value).ResponseCode < 0);
        media.VerifyNoOtherCalls();
    }
}
