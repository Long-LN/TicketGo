using CMS.Helpers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace Security.Tests;

public class BannerApiRegressionTests
{
    [Theory]
    [InlineData("Banner_BatchSave")]
    [InlineData("BannerCategory_ToggleStatus")]
    [InlineData("BannerCategory_Delete")]
    [InlineData("Banner_Insert")]
    [InlineData("Banner_Update")]
    [InlineData("Banner_Delete")]
    [InlineData("Banner_ToggleStatus")]
    public void CmsMutationsRequireCsrfAndSerializeWrites(string action)
    {
        var method = typeof(CMS.Controllers.SystemManageController).GetMethod(action)!;
        Assert.Single(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true));
        Assert.Single(method.GetCustomAttributes(typeof(BannerWriteLockAttribute), true));
    }

    [Fact]
    public void RevisionDetectsConcurrentInsertEditDeleteReorderAndStatusChange()
    {
        var category = new Response.BannerCategoryInfo { CategoryID = 1, CategoryCode = "HOME", Status = "ACTIVE" };
        var a = new Response.BannerGeneralInfo { BannerID = 1, Position = 1, BannerName = "A", ImageUrl = "https://cdn.example/Banner/a.png" };
        var b = new Response.BannerGeneralInfo { BannerID = 2, Position = 2, BannerName = "B" };
        var original = BannerRevision.Create(category, new[] { a });
        Assert.NotEqual(original, BannerRevision.Create(category, new[] { a, b }));
        Assert.NotEqual(original, BannerRevision.Create(category, Array.Empty<Response.BannerGeneralInfo>()));
        a.BannerName = "Edited";
        Assert.NotEqual(original, BannerRevision.Create(category, new[] { a }));
        a.BannerName = "A";
        a.Position = 2;
        Assert.NotEqual(original, BannerRevision.Create(category, new[] { a }));
        a.Position = 1;
        category.Status = "HIDDEN";
        Assert.NotEqual(original, BannerRevision.Create(category, new[] { a }));
        Assert.Equal(BannerRevision.Create(category, new[] { a, b }), BannerRevision.Create(category, new[] { b, a }));
    }

    private static BannerService Service(IBannerDAO dao)
    {
        var options = new Mock<IOptionsMonitor<ImageUrlOptions>>();
        options.Setup(x => x.CurrentValue).Returns(new ImageUrlOptions { ImageRootUrl = "https://cdn.example/media" });
        return new BannerService(dao, options.Object);
    }

    [Theory]
    [InlineData("http://cdn.example/media/Banner/a.png")]
    [InlineData("https://other.example/media/Banner/a.png")]
    [InlineData("https://cdn.example/media/SiteService/a.png")]
    [InlineData("https://cdn.example/media/Banner/a.svg")]
    [InlineData("https://cdn.example/media/Banner/../a.png")]
    [InlineData("https://cdn.example/media/Banner/a.png?x=1")]
    [InlineData("")]
    public async Task InvalidImageNeverReachesInsertOrBatchDao(string url)
    {
        var dao = new Mock<IBannerDAO>(MockBehavior.Strict);
        var service = Service(dao.Object);
        var insert = await service.InsertBanner(new BannerInsert_RequestData
        { CategoryCode = "HOME", BannerName = "Test", BannerType = "IMAGE", ImageUrl = url, CreatedBy = "editor", Position = 1 });
        Assert.False(insert.Status);
        var batch = await service.BatchSaveBanners(new BannerBatchSave_RequestData
        {
            CategoryCode = "HOME", UpdatedBy = "editor",
            Banners = new() { new BannerBatchItem_RequestData { BannerName = "Test", BannerType = "IMAGE", ImageUrl = url } }
        });
        Assert.False(batch.Status);
        if (!string.IsNullOrEmpty(url))
        {
            var update = await service.UpdateBanner(new BannerUpdate_RequestData
            { BannerID = 1, BannerName = "Test", BannerType = "IMAGE", ImageUrl = url, UpdatedBy = "editor", Position = 1 });
            Assert.False(update.Status);
        }
        dao.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ValidBannerImageReachesDao()
    {
        var dao = new Mock<IBannerDAO>(MockBehavior.Strict);
        dao.Setup(x => x.InsertBanner(It.Is<InsertBannerRequest>(r => r.ImageUrl == "https://cdn.example/media/Banner/a.png")))
            .Returns(new InsertBannerResponse { NewBannerID = 7, ResponseCode = 1 });
        var result = await Service(dao.Object).InsertBanner(new BannerInsert_RequestData
        { CategoryCode = "HOME", BannerName = "Test", BannerType = "IMAGE", ImageUrl = "https://cdn.example/media/Banner/a.png", CreatedBy = "editor", Position = 1 });
        Assert.True(result.Status);
        Assert.Equal(7, result.Data.NewBannerID);
        dao.VerifyAll();
    }
}
