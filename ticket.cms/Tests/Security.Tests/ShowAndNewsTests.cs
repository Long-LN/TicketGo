using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Controllers;
using CMS.Models;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class ShowAndNewsTests
{
    [Theory]
    [InlineData("avatar")]
    [InlineData("gallery")]
    [InlineData("trailer")]
    public async Task CmsRejectsUntrustedUrlsBeforeUploadsOrWrites(string field)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        using var services = new ServiceCollection().AddSingleton<IConfiguration>(config).BuildServiceProvider();
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var controller = new ShowController(show.Object, media.Object, Mock.Of<ICategoryClient>())
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } } };
        var request = new SaveShowModel { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 } };
        if (field == "avatar")
        {
            request.AvatarUrl = "https://evil.example/a.jpg";
        }
        if (field == "gallery")
        {
            request.GalleryUrlsJson = new() { "javascript:alert(1)" };
        }
        if (field == "trailer")
        {
            request.TrailerUrl = "https://evil.example/trailer.html";
        }
        var response = Assert.IsType<JsonResult>(await controller.InsertShow(request));
        Assert.True(Assert.IsType<DataResponsive>(response.Value).ResponseCode < 0);
        show.VerifyNoOtherCalls();
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DirectShowApiRejectsUntrustedUrlOnInsertAndUpdate()
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ImageUrlOptions:ImageRootUrl"] = ContentSecurityTests.Root }).Build();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new ShowDto { ShowID = 1, Status = "DRAFT" } });
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        var insert = await service.InsertShow(new ShowInsert_RequestData { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, AvatarUrl = "https://evil.example/a.png" });
        var update = await service.UpdateShow(new ShowUpdate_RequestData { ShowID = 1, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, TrailerUrl = "javascript:alert(1)" });
        Assert.True(insert.ResponseCode < 0);
        Assert.True(update.ResponseCode < 0);
        dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), Times.Once());
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShowDescriptionIsSanitizedBeforePersistenceOnInsertAndUpdate()
    {
        Config.configuration = new ConfigurationBuilder().Build();
        var dao = new Mock<IShowDAO>();
        dao.Setup(x => x.InsertShow(It.IsAny<InsertShowRequest>())).Returns(new InsertShowResponse { ResponseCode = 1 });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns(new BaseActionResponse { ResponseCode = 1 });
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new() { Status = "DRAFT" } });
        var service = new ShowService(dao.Object, Mock.Of<IMediaClient>());
        const string payload = "<p>hello</p><a href='javascript:alert(1)'>click</a>";
        await service.InsertShow(new ShowInsert_RequestData { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, Description = payload });
        await service.UpdateShow(new ShowUpdate_RequestData { ShowID = 1, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 }, Description = payload });
        dao.Verify(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.Description.Contains("<p>hello</p>") && !r.Description.Contains("javascript:"))), Times.Once);
        dao.Verify(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.Description.Contains("<p>hello</p>") && !r.Description.Contains("javascript:"))), Times.Once);
    }

    [Fact]
    public async Task NewsHtmlIsSanitizedBeforePersistenceOnInsertAndUpdate()
    {
        var dao = new Mock<ISystemManageDAO>();
        int newId = 1;
        dao.Setup(x => x.NewsArticle_Insert(It.IsAny<NewsArticleInsert_DbReq>(), It.IsAny<string>(), out newId))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        dao.Setup(x => x.NewsArticle_Update(It.IsAny<NewsArticleUpdate_DbReq>(), It.IsAny<string>()))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        var service = new SystemManageService(dao.Object);
        const string payload = "<p>hello</p><img src=x onerror=alert(1)>";
        await service.NewsArticle_Insert(new NewsArticleInsert_RequestData { Title = "test", ContentHTML = payload });
        await service.NewsArticle_Update(new NewsArticleUpdate_RequestData { ArticleID = 1, Title = "test", ContentHTML = payload });
        dao.Verify(x => x.NewsArticle_Insert(It.Is<NewsArticleInsert_DbReq>(r => r.ContentHTML.Contains("<p>hello</p>") && !r.ContentHTML.Contains("onerror")), It.IsAny<string>(), out newId), Times.Once);
        dao.Verify(x => x.NewsArticle_Update(It.Is<NewsArticleUpdate_DbReq>(r => r.ContentHTML.Contains("<p>hello</p>") && !r.ContentHTML.Contains("onerror")), It.IsAny<string>()), Times.Once);
    }
}
