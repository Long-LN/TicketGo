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
using Service.CDN;
using Service.CDN.Service;
using SkiaSharp;
using System.Net;
using System.Text;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class StaffPartnerCapabilityImageFormatTests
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

        public Flow(bool storageAllowed)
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
                    .ReturnsAsync(new PutObjectResponse(HttpStatusCode.OK, "", new Dictionary<string, string>(), 1, "Ticket/Staff/test"));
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

    private static byte[] Encode(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(SKColors.Blue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format, 90);
        return encoded.ToArray();
    }

    private static IFormFile File(byte[] bytes, string fileName, string mime)
    {
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", fileName)
        {
            Headers = new HeaderDictionary(), ContentType = mime
        };
    }

    [Theory]
    [InlineData("Staff", true)]
    [InlineData("SitePartner", true)]
    [InlineData("Capability", true)]
    [InlineData("CMS-Editor", false)]
    [InlineData("Banner", false)]
    public async Task CommonUploadAllowsSvgOnlyForStaffPartnerCapability(string folder, bool accepted)
    {
        using var flow = new Flow(storageAllowed: accepted);
        var controller = new CommonController(null!, null!, flow.Client, null!);
        var result = Assert.IsType<JsonResult>(await controller.UploadImage(new UploadImageRequestData
        {
            File = File(Encoding.UTF8.GetBytes(Svg), "logo.svg", "image/svg+xml"), FilePath = folder
        }));
        Assert.Equal(accepted, flow.Handler.LastAllowSvg);
        Assert.Equal(accepted ? 1 : -600, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        if (accepted)
        {
            flow.Storage.Verify(x => x.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        flow.Storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Staff", true)]
    [InlineData("SitePartner", true)]
    [InlineData("Capability", true)]
    [InlineData("CMS-Editor", true)]
    [InlineData("Banner", true)]
    [InlineData("NewsArticle", true)]
    [InlineData("StaffX", false)]
    public async Task WebpReachesStorageForAllowedMediaFolders(string folder, bool accepted)
    {
        using var flow = new Flow(storageAllowed: accepted);
        var result = await flow.Client.UploadImage(new MediaRequest.UploadImageRequestData
        {
            File = File(Encode(SKEncodedImageFormat.Webp), "avatar.webp", "image/webp"), FilePath = folder
        });
        Assert.Equal(accepted ? 1 : -600, result.ResponseCode);
        if (accepted)
        {
            flow.Storage.Verify(x => x.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        flow.Storage.VerifyNoOtherCalls();
    }

    [Fact]
    public void WebpWithAppendedPayloadIsRejected()
    {
        var bytes = Encode(SKEncodedImageFormat.Webp).Concat("<script>alert(1)</script>"u8.ToArray()).ToArray();
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(bytes, ".webp"));
    }

    [Fact]
    public void PngCannotMasqueradeAsWebp()
    {
        Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize(Encode(SKEncodedImageFormat.Png), ".webp"));
        Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize(Encoding.UTF8.GetBytes(Svg), ".webp"));
    }

    [Fact]
    public void WebpAndSvgUrlsAreOptIn()
    {
        const string root = "https://media.test/bucket/Ticket/";
        Assert.True(ContentSecurity.IsImageUrl(root + "Staff/a.webp", root, allowSvg: true, allowWebp: true));
        Assert.True(ContentSecurity.IsImageUrl(root + "SitePartner/a.svg", root, allowSvg: true, allowWebp: true));
        Assert.True(ContentSecurity.IsImageUrl(root + "Capability/a.png", root, allowSvg: true, allowWebp: true));
        Assert.False(ContentSecurity.IsImageUrl(root + "Staff/a.webp", root));
        Assert.False(ContentSecurity.IsImageUrl(root + "Staff/a.webp", root, allowSvg: true));
        Assert.False(ContentSecurity.IsImageUrl(root + "Staff/a.gif", root, allowSvg: true, allowWebp: true));
        Assert.False(ContentSecurity.IsImageUrl("https://evil.test/a.webp", root, allowSvg: true, allowWebp: true));
    }

    [Theory]
    [InlineData("Staff/a.svg", "Staff", true)]
    [InlineData("Staff/a.jpg", "Staff", true)]
    [InlineData("Staff/a.JPEG", "Staff", true)]
    [InlineData("Staff/nested/a.png", "Staff", true)]
    [InlineData("SitePartner/a.webp", "SitePartner", true)]
    [InlineData("Capability/a.png", "Capability", true)]
    [InlineData("Banner/a.png", "Capability", false)]
    [InlineData("CMS-Editor/a.svg", "Staff", false)]
    [InlineData("StaffX/a.png", "Staff", false)]
    [InlineData("a.png", "Staff", false)]
    [InlineData("staff/a.png", "Staff", false)]
    [InlineData("Staff/a.png", "staff", false)]
    [InlineData("Staff/a.png", "Staff/", false)]
    [InlineData("Staff/a.png", "", false)]
    public void ImageUrlMustStayInsideModuleFolder(string path, string folder, bool valid)
    {
        const string root = "https://media.test/bucket/Ticket/";
        Assert.Equal(valid, ContentSecurity.IsImageUrl(root + path, root, allowSvg: true, allowWebp: true, folder: folder));
        Assert.True(ContentSecurity.IsImageUrl(root + "Banner/a.png", root));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void EmptyImageRemainsOptionalWithOrWithoutFolder(string? value)
    {
        Assert.True(ContentSecurity.IsImageUrl(value!, ContentSecurityTests.Root));
        Assert.True(ContentSecurity.IsImageUrl(value!, ContentSecurityTests.Root, folder: "Staff"));
    }

    [Theory]
    [InlineData("Staff/../Staff/a.webp")]
    [InlineData("Staff/./a.png")]
    [InlineData("Staff/%61.png")]
    [InlineData("Staff%2fa.svg")]
    [InlineData("Staff/%252e%252e/a.png")]
    [InlineData("Staff\\a.png")]
    [InlineData("Staff/a.png?download=1")]
    [InlineData("Staff/a.png#x")]
    [InlineData("Staff/a b.png")]
    public void AmbiguousImagePathsRemainRejectedWithOrWithoutFolder(string path)
    {
        var url = ContentSecurityTests.Root + path;
        Assert.False(ContentSecurity.IsImageUrl(url, ContentSecurityTests.Root, allowSvg: true, allowWebp: true));
        Assert.False(ContentSecurity.IsImageUrl(url, ContentSecurityTests.Root, allowSvg: true, allowWebp: true, folder: "Staff"));
    }

    private static (Service.Admin.Service.CapabilityService Service, Mock<DataAccess.Ticket.DAO.ICapabilityDAO> Dao, Mock<APIClient.Ticket.CDN.IAPIClient.IMediaClient> Media) CapabilityService(string? oldIcon)
    {
        var dao = new Mock<DataAccess.Ticket.DAO.ICapabilityDAO>();
        dao.Setup(x => x.GetCapabilityById(It.IsAny<DataAccess.Ticket.DTO.GetCapabilityByIdRequest>()))
            .Returns(new DataAccess.Ticket.DTO.GetCapabilityByIdResponse
            {
                ResponseCode = 1, TotalRecords = 1,
                CapabilityInfo = new DataAccess.Ticket.DTO.CapabilityDto { CapabilityId = 7, Title = "A", Icon = oldIcon }
            });
        dao.Setup(x => x.UpdateCapability(It.IsAny<DataAccess.Ticket.DTO.UpdateCapabilityRequest>()))
            .Returns(new DataAccess.Ticket.DTO.BaseActionResponse { ResponseCode = 1, ResponseMessage = "OK" });
        dao.Setup(x => x.DeleteCapability(It.IsAny<DataAccess.Ticket.DTO.DeleteCapabilityRequest>()))
            .Returns(new DataAccess.Ticket.DTO.BaseActionResponse { ResponseCode = 1, ResponseMessage = "OK" });
        var options = new Mock<Microsoft.Extensions.Options.IOptionsMonitor<Lib.Utils.Helper.ImageUrlOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new Lib.Utils.Helper.ImageUrlOptions { ImageRootUrl = ContentSecurityTests.Root });
        var media = new Mock<APIClient.Ticket.CDN.IAPIClient.IMediaClient>();
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync(new DataResponsive().returnData(Lib.Utils.Enum.EResponseCode.SUCCESS));
        return (new Service.Admin.Service.CapabilityService(dao.Object, options.Object, media.Object), dao, media);
    }

    [Theory]
    [InlineData("Banner/old.png", false)]
    [InlineData("CMS-Editor/hall.svg", false)]
    [InlineData("Capability/old.svg", true)]
    public async Task CapabilityDeletesOnlyOldImageInsideItsFolder(string oldPath, bool deleted)
    {
        var flow = CapabilityService(ContentSecurityTests.Root + oldPath);
        var update = await flow.Service.UpdateCapability(new Model.Admin.CapabilityUpdate_RequestData
        {
            CapabilityID = 7, Position = 1, Title = "A", Icon = ContentSecurityTests.Root + "Capability/new.webp", UpdatedBy = "qa"
        });
        Assert.True(update.ResponseCode > 0);
        var delete = await flow.Service.DeleteCapability(new Model.Admin.CapabilityDelete_RequestData { CapabilityID = 7, DeletedBy = "qa" });
        Assert.True(delete.ResponseCode > 0);
        flow.Media.Verify(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == ContentSecurityTests.Root + oldPath)),
            deleted ? Times.Exactly(2) : Times.Never());
    }

    [Theory]
    [InlineData("Banner/a.png")]
    [InlineData("CMS-Editor/hall.svg")]
    [InlineData("Staff/a.png")]
    public async Task CapabilityRejectsIconFromAnotherFolder(string path)
    {
        var flow = CapabilityService(null);
        var insert = await flow.Service.InsertCapability(new Model.Admin.CapabilityInsert_RequestData
        {
            Position = 1, Title = "A", Icon = ContentSecurityTests.Root + path, CreatedBy = "qa"
        });
        Assert.True(insert.ResponseCode <= 0);
        var update = await flow.Service.UpdateCapability(new Model.Admin.CapabilityUpdate_RequestData
        {
            CapabilityID = 7, Position = 1, Title = "A", Icon = ContentSecurityTests.Root + path, UpdatedBy = "qa"
        });
        Assert.True(update.ResponseCode <= 0);
        flow.Dao.Verify(x => x.InsertCapability(It.IsAny<DataAccess.Ticket.DTO.InsertCapabilityRequest>()), Times.Never());
        flow.Dao.Verify(x => x.UpdateCapability(It.IsAny<DataAccess.Ticket.DTO.UpdateCapabilityRequest>()), Times.Never());
        flow.Media.VerifyNoOtherCalls();
    }
}
