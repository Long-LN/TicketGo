using APIClient.Ticket.CDN.IAPIClient;
using AngleSharp.Html.Parser;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class ShowDescriptionTests
{
    [Theory]
    [InlineData("<img src='https://media.test/a.png'>")]
    [InlineData("<picture><source srcset='https://media.test/a.png'><img src='data:image/png;base64,AA'></picture>")]
    [InlineData("<p background='https://media.test/a.png' style='color:red;background-image:url(https://media.test/a.png)'>Body</p>")]
    [InlineData("<a href='https://media.test/a.png' style='background:url(https://media.test/a.png)'>Link</a>")]
    [InlineData("<ul style='list-style-image:url(https://media.test/a.png)'><li>Body</li></ul>")]
    [InlineData("<iframe src='https://media.test/a.png'></iframe><svg><image href='https://media.test/a.png'></image></svg>")]
    [InlineData("<p style='background-image:u\\72l(https://media.test/a.png)'>Body</p>")]
    [InlineData("<style>p{background:url(https://media.test/a.png)}</style><link rel='stylesheet' href='https://media.test/image.css'>")]
    [InlineData("<p style='font-family:url(https://media.test/a.png);color:red'>Body</p>")]
    public void DescriptionCannotEmbedImagesThroughHtmlOrCss(string html)
    {
        var clean = ContentSecurity.SanitizeHtml(html, allowImages: false);
        using var document = new HtmlParser().ParseDocument(clean);
        Assert.Null(document.QuerySelector("img, picture, source, iframe, object, embed, svg, video, audio, canvas, [src], [srcset], [background], [poster]"));
        Assert.DoesNotContain("url(", clean, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("background-image", clean, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FormattingAndLinksRemainAndSharedSanitizerStillAllowsImages()
    {
        var html = "<p style='color:red;text-align:center'><strong>Bold</strong><u>Underline</u><br>Text</p><ol><li>One</li></ol><a href='https://example.test/page'>Link</a>";
        var clean = ContentSecurity.SanitizeHtml(html, allowImages: false);
        using var document = new HtmlParser().ParseDocument(clean);
        Assert.Equal("Bold", document.QuerySelector("strong")?.TextContent);
        Assert.Equal("Underline", document.QuerySelector("u")?.TextContent);
        Assert.Equal("One", document.QuerySelector("ol li")?.TextContent);
        Assert.Equal("https://example.test/page", document.QuerySelector("a")?.GetAttribute("href"));
        Assert.Contains("color", document.QuerySelector("p")?.GetAttribute("style"));
        Assert.Contains("<img", ContentSecurity.SanitizeHtml("<img src='https://media.test/a.png'>"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DirectAdminWritesApplyDescriptionPolicyBeforePersistence(bool update)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        string? saved = null;
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new ShowDto { ShowID = 7, Status = "DRAFT" } });
        dao.Setup(x => x.InsertShow(It.IsAny<InsertShowRequest>())).Returns((InsertShowRequest request) =>
        {
            saved = request.Description;
            return new InsertShowResponse { ResponseCode = 1, NewShowID = 7 };
        });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns((UpdateShowRequest request) =>
        {
            saved = request.Description;
            return new BaseActionResponse { ResponseCode = 1 };
        });
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        var html = "<p><b>Keep</b></p><img src='https://media.test/a.png'><script>alert(1)</script>";
        var code = update
            ? (await service.UpdateShow(new() { ShowID = 7, ShowName = "Show", CategoryIdsJson = new() { 1 }, Description = html })).ResponseCode
            : (await service.InsertShow(new() { ShowName = "Show", CategoryIdsJson = new() { 1 }, Description = html })).ResponseCode;
        Assert.Equal(1, code);
        Assert.Contains("<b>Keep</b>", saved);
        Assert.DoesNotContain("<img", saved);
        Assert.DoesNotContain("<script", saved);
    }
}
