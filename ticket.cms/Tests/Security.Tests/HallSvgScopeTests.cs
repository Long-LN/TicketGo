using APIClient.Ticket.CDN.APIClient;
using CMS.Controllers;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;
using Minio.DataModel.Response;
using Model.CDN;
using Moq;
using Newtonsoft.Json;
using Service.CDN.Service;
using SkiaSharp;
using System.Net;
using System.Text;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class HallSvgScopeTests
{
    private const string Svg = "<svg xmlns='http://www.w3.org/2000/svg' width='100' height='100'><rect width='100' height='100' fill='#336699'/></svg>";

    private sealed class UploadHandler : HttpMessageHandler
    {
        private readonly CDNService service;
        public bool? LastAllowSvg;

        public UploadHandler(CDNService service)
        {
            this.service = service;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("/v1.0/UploadObject", request.RequestUri!.AbsolutePath);
            var upload = new UploadObjectRequestData();
            foreach (var part in Assert.IsType<MultipartFormDataContent>(request.Content))
            {
                var name = part.Headers.ContentDisposition!.Name!.Trim('"');
                if (name == "File")
                {
                    var bytes = await part.ReadAsByteArrayAsync(cancellationToken);
                    upload.File = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", part.Headers.ContentDisposition.FileName!.Trim('"'))
                    {
                        Headers = new HeaderDictionary(), ContentType = part.Headers.ContentType!.ToString()
                    };
                }
                else if (name == "FilePath")
                {
                    upload.FilePath = await part.ReadAsStringAsync(cancellationToken);
                }
                else if (name == "AllowSvg")
                {
                    upload.AllowSvg = bool.Parse(await part.ReadAsStringAsync(cancellationToken));
                    LastAllowSvg = upload.AllowSvg;
                }
            }
            var result = await service.UploadObjectAsync(upload);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonConvert.SerializeObject(result), Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class Flow : IDisposable
    {
        public readonly Mock<IMinioClient> Storage = new(MockBehavior.Strict);
        public readonly UploadHandler Handler;
        public readonly MediaClient Client;
        private readonly HttpClient http;

        public Flow(bool storageAllowed = false)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Minio:Bucket"] = "test-bucket", ["Minio:URL"] = "https://media.test",
                ["APIClient:TicketAPIsCDN"] = "https://cdn.test/"
            }).Build();
            Config.configuration = configuration;
            if (storageAllowed)
            {
                Storage.Setup(x => x.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new PutObjectResponse(HttpStatusCode.OK, "", new Dictionary<string, string>(), 1, "Ticket/CMS-Editor/test"));
            }
            Handler = new UploadHandler(new CDNService(Storage.Object, configuration));
            http = new HttpClient(Handler);
            Client = new MediaClient(http, configuration);
        }

        public void Dispose()
        {
            http.Dispose();
        }
    }

    private static IFormFile SvgFile()
    {
        var bytes = Encoding.UTF8.GetBytes(Svg);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", "background.svg")
        {
            Headers = new HeaderDictionary(), ContentType = "image/svg+xml"
        };
    }

    [Theory]
    [InlineData(null, "CMS-Editor", false)]
    [InlineData(false, "CMS-Editor", false)]
    [InlineData(null, "Banner", false)]
    [InlineData(true, "Banner", false)]
    [InlineData(true, "CMS-Editor", true)]
    [InlineData(null, "Staff", false)]
    [InlineData(false, "Staff", false)]
    [InlineData(true, "Staff", true)]
    [InlineData(null, "SitePartner", false)]
    [InlineData(false, "SitePartner", false)]
    [InlineData(true, "SitePartner", true)]
    [InlineData(null, "Capability", false)]
    [InlineData(false, "Capability", false)]
    [InlineData(true, "Capability", true)]
    [InlineData(true, "Shows/SHOW_1", false)]
    [InlineData(true, "StaffX", false)]
    public async Task SvgRequiresExplicitOptInAndAllowedPathAcrossClientBoundary(bool? optIn, string folder, bool accepted)
    {
        using var flow = new Flow(storageAllowed: accepted);
        var request = new MediaRequest.UploadImageRequestData { File = SvgFile(), FilePath = folder };
        Assert.False(request.AllowSvg);
        Assert.False(new UploadObjectRequestData().AllowSvg);
        if (optIn.HasValue)
        {
            request.AllowSvg = optIn.Value;
        }
        var result = await flow.Client.UploadImage(request);
        Assert.Equal(optIn ?? false, flow.Handler.LastAllowSvg);
        Assert.Equal(accepted ? 1 : -600, result.ResponseCode);
        if (accepted)
        {
            flow.Storage.Verify(x => x.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        flow.Storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MediaManagerRejectsSvgEvenWhenFormAttemptsOptIn(bool postedOptIn)
    {
        using var flow = new Flow();
        var controller = new MediaManagerController(flow.Client);
        var result = Assert.IsType<JsonResult>(await controller.AjaxUpload(new MediaRequest.UploadImageRequestData
        {
            File = SvgFile(), FilePath = "CMS-Editor", AllowSvg = postedOptIn
        }));
        Assert.Equal(-600, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        Assert.Null(flow.Handler.LastAllowSvg);
        flow.Storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CommonUploadRemainsRestrictiveByDefault()
    {
        using var flow = new Flow();
        var controller = new CommonController(null!, null!, flow.Client, null!);
        var result = Assert.IsType<JsonResult>(await controller.UploadImage(new UploadImageRequestData
        {
            File = SvgFile(), FilePath = "CMS-Editor"
        }));
        Assert.Equal(-600, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        Assert.Equal(false, flow.Handler.LastAllowSvg);
        flow.Storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MultiImageUploadDoesNotOptIn()
    {
        using var flow = new Flow();
        var results = await flow.Client.UploadMultiImage(new MediaRequest.UploadMultiImageRequestData
        {
            Files = new List<IFormFile> { SvgFile() }, FilePath = "CMS-Editor"
        });
        Assert.Equal(-600, Assert.Single(results).ResponseCode);
        Assert.Equal(false, flow.Handler.LastAllowSvg);
        flow.Storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(".png", "image/png")]
    [InlineData(".jpg", "image/jpeg")]
    [InlineData(".jpeg", "image/jpeg")]
    [InlineData(".webp", "image/webp")]
    public async Task RasterGenericUploadsStillReachStorage(string extension, string mime)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(SKColors.Blue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(extension == ".webp" ? SKEncodedImageFormat.Webp
            : extension == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg, 90);
        var bytes = encoded.ToArray();
        using var flow = new Flow(storageAllowed: true);
        var result = await flow.Client.UploadImage(new MediaRequest.UploadImageRequestData
        {
            File = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", "background" + extension)
            {
                Headers = new HeaderDictionary(), ContentType = mime
            },
            FilePath = "CMS-Editor"
        });
        Assert.True(result.ResponseCode > 0);
        Assert.Equal(false, flow.Handler.LastAllowSvg);
        flow.Storage.Verify(x => x.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()), Times.Once);
        flow.Storage.VerifyNoOtherCalls();
    }
}
