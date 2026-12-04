using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Enum;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace MediaLifecycleChecks;

// No database or HTTP: the working About singleton is never changed by these tests.
public sealed class AboutTests
{
    [Fact]
    public async Task ReadSanitizesStoredHtmlWithoutMutatingDaoRecord()
    {
        const string html = "<h2>Giới thiệu</h2><p><b>Content</b></p><script>alert(1)</script><img src=\"/image.png\" onerror=\"alert(2)\">";
        var stored = new AboutDto { ContentID = 1, ContentHTML = html, UpdatedAt = new DateTime(2026, 11, 2), UpdatedBy = "editor" };
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        dao.Setup(value => value.GetAbout()).Returns(new GetAboutResponse { AboutInfo = stored });
        var result = await new AboutService(dao.Object).GetAbout();
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal(1, result.Data.AboutInfo!.ContentID);
        Assert.Equal(stored.UpdatedAt, result.Data.AboutInfo.UpdatedAt);
        Assert.Equal("editor", result.Data.AboutInfo.UpdatedBy);
        Assert.Contains("<h2>Giới thiệu</h2>", result.Data.AboutInfo.ContentHTML);
        Assert.Contains("<b>Content</b>", result.Data.AboutInfo.ContentHTML);
        Assert.DoesNotContain("<script", result.Data.AboutInfo.ContentHTML);
        Assert.DoesNotContain("onerror", result.Data.AboutInfo.ContentHTML);
        Assert.Equal(html, stored.ContentHTML);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-3)]
    [InlineData(-99)]
    public async Task SaveSanitizesHtmlAndPreservesActorAndDaoResult(int code)
    {
        var request = new AboutUpdate_RequestData
        {
            ContentHTML = "<p>Tiếng Việt <strong>About</strong></p><a href=\"javascript:alert(1)\">link</a><iframe src=\"/evil\"></iframe>",
            UpdatedBy = "local.editor"
        };
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        UpdateAboutRequest? saved = null;
        dao.Setup(value => value.UpdateAbout(It.IsAny<UpdateAboutRequest>()))
            .Callback<UpdateAboutRequest>(value => saved = value)
            .Returns(new BaseActionResponse { ResponseCode = code, ResponseMessage = "DAO message" });
        var result = await new AboutService(dao.Object).UpdateAbout(request);
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("DAO message", result.Description);
        Assert.NotNull(saved);
        Assert.Equal("local.editor", saved.UpdatedBy);
        Assert.Contains("Tiếng Việt", saved.ContentHTML);
        Assert.Contains("<strong>About</strong>", saved.ContentHTML);
        Assert.DoesNotContain("javascript:", saved.ContentHTML);
        Assert.DoesNotContain("iframe", saved.ContentHTML);
        Assert.Contains("javascript:", request.ContentHTML);
        dao.Verify(value => value.UpdateAbout(It.IsAny<UpdateAboutRequest>()), Times.Once);
    }

    [Fact]
    public async Task EmptyHtmlRemainsAnExplicitSave()
    {
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        dao.Setup(value => value.UpdateAbout(It.Is<UpdateAboutRequest>(request => request.ContentHTML == "")))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        var result = await new AboutService(dao.Object).UpdateAbout(new AboutUpdate_RequestData { ContentHTML = "", UpdatedBy = "editor" });
        Assert.Equal(1, result.ResponseCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NullInputDoesNotReachDao(bool nullRequest)
    {
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        var result = await new AboutService(dao.Object).UpdateAbout(nullRequest ? null! : new AboutUpdate_RequestData { ContentHTML = null! });
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MissingContentHasExistingNotFoundResponse()
    {
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        dao.Setup(value => value.GetAbout()).Returns(new GetAboutResponse());
        var result = await new AboutService(dao.Object).GetAbout();
        Assert.Equal(EResponseCode.DATA_NOT_FOUND.Id, result.ResponseCode);
        Assert.Null(result.Data.AboutInfo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DaoExceptionHasExistingErrorEnvelope(bool update)
    {
        var dao = new Mock<IAboutDAO>(MockBehavior.Strict);
        dao.Setup(value => value.GetAbout()).Throws(new InvalidOperationException("owned fixture failure"));
        dao.Setup(value => value.UpdateAbout(It.IsAny<UpdateAboutRequest>())).Throws(new InvalidOperationException("owned fixture failure"));
        var service = new AboutService(dao.Object);
        var code = update
            ? (await service.UpdateAbout(new AboutUpdate_RequestData { ContentHTML = "<p>fixture</p>", UpdatedBy = "editor" })).ResponseCode
            : (await service.GetAbout()).ResponseCode;
        Assert.Equal(EResponseCode.EXCEPTION.Id, code);
    }
}
