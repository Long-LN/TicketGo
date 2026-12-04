using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Minio;
using Model.CDN;
using Moq;
using Service.CDN;
using Service.CDN.Service;
using System.Text;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace Security.Tests;

public class HallSvgUploadTests
{
    private const string SafeSvg = "<svg xmlns='http://www.w3.org/2000/svg' width='1170' height='990' viewBox='0 0 1170 990'><defs><linearGradient id='bg'><stop offset='0' stop-color='#ffffff'/><stop offset='1' stop-color='#dddddd'/></linearGradient></defs><rect width='1170' height='990' fill='url(#bg)'/><g transform='translate(10 10)'><path d='M0 0 L100 0 L50 80 Z' style='fill:#334455;stroke:rgb(1,2,3);stroke-width:2'/><text x='20' y='100' font-size='24'>Hall</text></g></svg>";

    [Theory]
    [InlineData(".svg", true)]
    [InlineData(".SVG", true)]
    [InlineData(".png", true)]
    [InlineData(".jpg", true)]
    [InlineData(".jpeg", true)]
    [InlineData(".webp", true)]
    [InlineData(".gif", false)]
    public void UploadBindingAndClientAcceptOnlySupportedImageExtensions(string extension, bool valid)
    {
        var file = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "File", "background" + extension);
        var endpoint = new UploadObjectRequestData { File = file, FilePath = "CMS-Editor" };
        var client = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadImageRequestData { File = file, FilePath = "CMS-Editor" };
        Assert.Equal(valid, Validator.TryValidateProperty(file, new ValidationContext(endpoint) { MemberName = "File" }, null));
        Assert.Equal(valid, Validator.TryValidateProperty(file, new ValidationContext(client) { MemberName = "File" }, null));
    }

    [Fact]
    public void StaticSvgDrawingRetainsOriginalBytes()
    {
        var bytes = Encoding.UTF8.GetBytes(SafeSvg);
        Assert.Equal(bytes, UploadContent.ValidateAndNormalize(bytes, ".svg"));
    }

    [Theory]
    [InlineData("<html>not svg</html>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'>")]
    [InlineData("<!DOCTYPE svg [<!ENTITY x SYSTEM 'file:///secret'>]><svg xmlns='http://www.w3.org/2000/svg'>&x;</svg>")]
    [InlineData("<?xml-stylesheet href='https://evil.test/x.css'?><svg xmlns='http://www.w3.org/2000/svg'/>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><foreignObject><div xmlns='http://www.w3.org/1999/xhtml'>active</div></foreignObject></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><use href='https://evil.test/x.svg#x'/></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><use xmlns:xlink='http://www.w3.org/1999/xlink' xlink:href='data:text/html,test'/></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><rect fill='url(https://evil.test/x)'/></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><rect style='fill:u\\72l(https://evil.test/x)'/></svg>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'><animate attributeName='href' to='javascript:alert(1)'/></svg>")]
    public void InvalidOrActiveSvgIsRejected(string content)
    {
        Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize(Encoding.UTF8.GetBytes(content), ".svg"));
    }

    [Theory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".jpeg")]
    public void SvgCannotMasqueradeAsRaster(string extension)
    {
        Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize(Encoding.UTF8.GetBytes(SafeSvg), extension));
    }

    [Fact]
    public void SvgManagedUrlIsOptInAndUntrustedUrlsRemainRejected()
    {
        const string root = "https://media.test/bucket/Ticket/";
        Assert.True(ContentSecurity.IsImageUrl(root + "CMS-Editor/a.svg", root, allowSvg: true));
        Assert.False(ContentSecurity.IsImageUrl(root + "CMS-Editor/a.svg", root));
        foreach (var url in new[] { "blob:preview", "data:image/svg+xml,test", "https://evil.test/a.svg", root + "CMS-Editor/../a.svg", root + "CMS-Editor/a.svg?x=1" })
        {
            Assert.False(ContentSecurity.IsImageUrl(url, root, allowSvg: true));
        }
    }

    [Theory]
    [InlineData("CMS-Editor", "image/png", "safe")]
    [InlineData("Banner", "image/svg+xml", "safe")]
    [InlineData("CMS-Editor", "image/svg+xml", "<html>not svg</html>")]
    [InlineData("CMS-Editor", "image/svg+xml", "<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>")]
    [InlineData("Staff", "image/svg+xml", "<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>")]
    [InlineData("SitePartner", "image/svg+xml", "<svg xmlns='http://www.w3.org/2000/svg'><use href='https://evil.test/x.svg#x'/></svg>")]
    [InlineData("Capability", "image/svg+xml", "<svg xmlns='http://www.w3.org/2000/svg'><animate attributeName='x' to='100'/></svg>")]
    public async Task InvalidSvgNeverReachesStorage(string folder, string mime, string content)
    {
        var configuration = new ConfigurationBuilder().Build();
        Config.configuration = configuration;
        var storage = new Mock<IMinioClient>(MockBehavior.Strict);
        var service = new CDNService(storage.Object, configuration);
        using var bytes = new MemoryStream(Encoding.UTF8.GetBytes(content == "safe" ? SafeSvg : content));
        var file = new FormFile(bytes, 0, bytes.Length, "File", "background.svg")
        { Headers = new HeaderDictionary(), ContentType = mime };
        var result = await service.UploadObjectAsync(new UploadObjectRequestData { File = file, FilePath = folder, AllowSvg = true });
        Assert.True(result.ResponseCode < 0);
        storage.VerifyNoOtherCalls();
    }
}
