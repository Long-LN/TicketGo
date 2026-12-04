using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Models;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Model.Admin;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class ShowMediaLifecycleTests
{
    private const string Root = ContentSecurityTests.Root;
    private readonly IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = Root }).Build();

    public ShowMediaLifecycleTests()
    {
        Config.configuration = configuration;
    }

    [Fact]
    public async Task DirectApiPreservesWebpAcrossInsertReadbackAndUnchangedUpdate()
    {
        var state = new ShowDto
        {
            ShowID = 7, ShowCode = "S1", ShowName = "Show", Status = "DRAFT",
            AvatarUrl = Root + "Shows/S1/avatar.webp", PosterUrl = Root + "Shows/S1/poster.webp",
            GalleryJson = JsonConvert.SerializeObject(new[] { new { ImageUrl = Root + "Shows/S1/gallery.webp" },
                new { ImageUrl = Root + "Shows/S1/gallery.png" }, new { ImageUrl = "https://external.test/untrusted.webp" } }),
            Description = "<img src='" + Root + "CMS-Editor/description.webp' onerror='alert(1)'>"
        };
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = state });
        dao.Setup(x => x.InsertShow(It.Is<InsertShowRequest>(r => r.AvatarUrl == state.AvatarUrl
            && r.PosterUrl == state.PosterUrl && r.GalleryUrlsJson!.Contains(Root + "Shows/S1/gallery.webp")
            && !r.Description.Contains("description.webp") && !r.Description.Contains("onerror"))))
            .Returns(new InsertShowResponse { ResponseCode = 1, NewShowID = 7 });
        dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.AvatarUrl == state.AvatarUrl
            && r.PosterUrl == state.PosterUrl && r.GalleryUrlsJson == null)))
            .Returns(new BaseActionResponse { ResponseCode = 1 });
        var service = new ShowService(dao.Object, media.Object);
        var insert = await service.InsertShow(new ShowInsert_RequestData
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarUrl = state.AvatarUrl, PosterUrl = state.PosterUrl,
            GalleryUrlsJson = new() { Root + "Shows/S1/gallery.webp", Root + "Shows/S1/gallery.png" }, Description = state.Description
        });
        Assert.Equal(1, insert.ResponseCode);
        var read = await service.GetDetailShow(new ShowGetDetail_RequestData { ShowID = 7 });
        Assert.Equal(1, read.ResponseCode);
        Assert.Equal(state.AvatarUrl, read.Data.ShowInfo.AvatarUrl);
        Assert.Equal(state.PosterUrl, read.Data.ShowInfo.PosterUrl);
        Assert.Equal(new[] { Root + "Shows/S1/gallery.webp", Root + "Shows/S1/gallery.png" }, read.Data.ShowInfo.GalleryUrlsJson);
        Assert.DoesNotContain("description.webp", read.Data.ShowInfo.Description);
        Assert.DoesNotContain("onerror", read.Data.ShowInfo.Description);
        var update = await service.UpdateShow(new ShowUpdate_RequestData
        {
            ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarUrl = state.AvatarUrl, PosterUrl = state.PosterUrl, GalleryUrlsJson = null
        });
        Assert.Equal(1, update.ResponseCode);
        dao.VerifyAll();
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CmsWebpAvatarPosterAndMixedGalleryRemainDistinctAndDescriptionIsSanitized()
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        Request.ShowInsert? saved = null;
        show.Setup(client => client.InsertShow(It.IsAny<Request.ShowInsert>())).ReturnsAsync((Request.ShowInsert request) =>
        {
            saved = request;
            return new DataResponsive<Response.ShowInsert>().returnData(EResponseCode.SUCCESS);
        });
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var uploadIndex = 0;
        media.Setup(client => client.UploadMultiImage(It.Is<MediaRequest.UploadMultiImageRequestData>(request => request.Files.Count == 1)))
            .ReturnsAsync((MediaRequest.UploadMultiImageRequestData request) => new[]
            {
                new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong:
                    Root + "Shows/S1/upload-" + ++uploadIndex + Path.GetExtension(request.Files[0].FileName))
            });
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new SaveShowModel
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "avatar.webp"),
            PosterImage = new FormFile(Stream.Null, 0, 1, "poster", "poster.webp"),
            PostersImage = new[] { new FormFile(Stream.Null, 0, 1, "gallery", "gallery.webp"),
                new FormFile(Stream.Null, 0, 1, "gallery", "gallery.png"), new FormFile(Stream.Null, 0, 1, "gallery", "gallery.jpg") },
            Description = "<p><img src='" + Root + "CMS-Editor/description.webp' onerror='alert(1)'></p><script>alert(1)</script>"
        }));
        Assert.True(Assert.IsType<DataResponsive<Response.ShowInsert>>(result.Value).ResponseCode > 0);
        Assert.NotNull(saved);
        Assert.Equal(Root + "Shows/S1/upload-1.webp", saved.AvatarUrl);
        Assert.Equal(Root + "Shows/S1/upload-2.webp", saved.PosterUrl);
        Assert.Equal(new[] { Root + "Shows/S1/upload-3.webp", Root + "Shows/S1/upload-4.png", Root + "Shows/S1/upload-5.jpg" }, saved.GalleryUrlsJson);
        Assert.DoesNotContain("description.webp", saved.Description);
        Assert.DoesNotContain("onerror", saved.Description);
        Assert.DoesNotContain("<script", saved.Description);
        media.Verify(client => client.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Exactly(5));
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("avatar")]
    [InlineData("poster")]
    [InlineData("gallery")]
    public async Task CmsRejectsSvgInEveryShowUploadFieldBeforeMediaOrSave(string field)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var request = new SaveShowModel { ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 } };
        var file = new FormFile(Stream.Null, 0, 1, "File", "image.svg");
        if (field == "avatar") { request.AvatarImage = file; }
        else if (field == "poster") { request.PosterImage = file; }
        else { request.PostersImage = new[] { file }; }
        var result = Assert.IsType<JsonResult>(await CreateController(show.Object, media.Object, services).InsertShow(request));
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        media.VerifyNoOtherCalls();
        show.VerifyNoOtherCalls();
    }

    private static ShowDto PersistedShow()
    {
        return new ShowDto
        {
            ShowID = 7, ShowCode = "S1", Status = "DRAFT", AvatarUrl = Root + "Shows/S1/avatar.png",
            PosterUrl = Root + "Shows/S1/poster.png",
            GalleryJson = JsonConvert.SerializeObject(new[]
            {
                new { ImageID = 1, ImageUrl = Root + "Shows/S1/gallery.png", DisplayOrder = 1 },
                new { ImageID = 2, ImageUrl = Root + "Shows/S1/gallery.png", DisplayOrder = 2 },
                new { ImageID = 3, ImageUrl = "https://external.test/image.png", DisplayOrder = 3 }
            })
        };
    }

    private static ShowUpdate_RequestData UpdateRequest()
    {
        return new ShowUpdate_RequestData
        {
            ShowID = 7, ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarUrl = Root + "Shows/S1/avatar.png", PosterUrl = Root + "Shows/S1/poster.png"
        };
    }

    [Fact]
    public async Task UnchangedMediaAndNullGalleryDoNotDeleteAnything()
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = PersistedShow() });
        dao.Setup(x => x.UpdateShow(It.Is<UpdateShowRequest>(r => r.GalleryUrlsJson == null)))
            .Returns(new BaseActionResponse { ResponseCode = 1 });

        var result = await new ShowService(dao.Object, media.Object).UpdateShow(UpdateRequest());

        Assert.Equal(1, result.ResponseCode);
        media.VerifyNoOtherCalls();
        dao.VerifyAll();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpdateDeletesOnlyObsoleteMediaAfterReadback(bool removeAllGallery)
    {
        var old = PersistedShow();
        var calls = new List<string>();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(() =>
        {
            calls.Add("read");
            return new GetShowByIdResponse { ResponseCode = 1, ShowInfo = old };
        });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns((UpdateShowRequest saved) =>
        {
            calls.Add("write");
            old.AvatarUrl = saved.AvatarUrl;
            old.PosterUrl = saved.PosterUrl;
            old.GalleryJson = JsonConvert.SerializeObject(saved.GalleryUrlsJson!.Select(url => new { ImageUrl = url }));
            return new BaseActionResponse { ResponseCode = 1, ResponseMessage = "saved" };
        });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData r) =>
            {
                calls.Add(r.FullPath);
                return new DataResponsive().returnData(EResponseCode.SUCCESS);
            });
        var request = UpdateRequest();
        request.AvatarUrl = Root + "Shows/S1/gallery.png";
        request.PosterUrl = Root + "Shows/S1/new.png";
        request.GalleryUrlsJson = removeAllGallery ? new() : new() { Root + "Shows/S1/avatar.png" };

        var result = await new ShowService(dao.Object, media.Object).UpdateShow(request);

        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("saved", result.Description);
        Assert.Equal(new[] { "read", "write" }, calls.Take(2));
        Assert.Equal(new[] { "read", "write", "read" }, calls.Take(3));
        var expectedDeleted = removeAllGallery ? new[] { Root + "Shows/S1/avatar.png", Root + "Shows/S1/poster.png" }
            : new[] { Root + "Shows/S1/poster.png" };
        Assert.Equal(expectedDeleted, calls.Skip(3));
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Exactly(expectedDeleted.Length));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedUpdateNeverDeletesOldMedia(bool throws)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = PersistedShow() });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns(() =>
        {
            if (throws)
            {
                throw new InvalidOperationException("database unavailable");
            }
            return new BaseActionResponse { ResponseCode = -2 };
        });
        var request = UpdateRequest();
        request.GalleryUrlsJson = new();
        var result = await new ShowService(dao.Object, media.Object).UpdateShow(request);
        Assert.True(result.ResponseCode < 0);
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-2)]
    public async Task DeleteCleansOwnedImagesOnlyAfterSuccessfulMutation(int code)
    {
        var calls = new List<string>();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(() =>
        {
            calls.Add("read");
            return new GetShowByIdResponse { ResponseCode = 1, ShowInfo = PersistedShow() };
        });
        dao.Setup(x => x.DeleteShow(It.IsAny<DeleteShowRequest>())).Returns(() =>
        {
            calls.Add("delete");
            return new BaseActionResponse { ResponseCode = code };
        });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData r) =>
            {
                calls.Add(r.FullPath);
                return new DataResponsive().returnData(EResponseCode.SUCCESS);
            });
        var result = await new ShowService(dao.Object, media.Object).DeleteShow(new() { ShowID = 7 });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal(new[] { "read", "delete" }, calls.Take(2));
        Assert.Equal(code > 0 ? 5 : 2, calls.Count);
        Assert.Equal(calls.Count, calls.Distinct().Count());
        Assert.All(calls.Skip(2), url => Assert.StartsWith(Root, url));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("failed")]
    [InlineData("missing")]
    [InlineData("throws")]
    public async Task DeleteCannotProceedWithoutCanonicalPreRead(string mode)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(() =>
        {
            if (mode == "throws")
            {
                throw new InvalidOperationException("read failed");
            }
            return mode == "null" ? null! : new GetShowByIdResponse { ResponseCode = mode == "failed" ? -2 : 1 };
        });
        Assert.True((await new ShowService(dao.Object, media.Object).DeleteShow(new() { ShowID = 7 })).ResponseCode < 0);
        dao.Verify(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()), Times.Once());
        dao.VerifyNoOtherCalls();
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("throws")]
    [InlineData("null")]
    [InlineData("failed")]
    [InlineData("wrong-id")]
    [InlineData("malformed-gallery")]
    [InlineData("still-in-use")]
    public async Task UncertainOrStillInUseReadbackRetainsOldMedia(string mode)
    {
        var old = PersistedShow();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var reads = 0;
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns(() =>
        {
            if (++reads == 1) { return new GetShowByIdResponse { ResponseCode = 1, ShowInfo = old }; }
            if (mode == "throws") { throw new IOException("read unavailable"); }
            if (mode == "null") { return null!; }
            return new GetShowByIdResponse
            {
                ResponseCode = mode == "failed" ? -2 : 1,
                ShowInfo = new ShowDto
                {
                    ShowID = mode == "wrong-id" ? 8 : 7,
                    AvatarUrl = old.AvatarUrl, PosterUrl = old.PosterUrl,
                    GalleryJson = mode == "malformed-gallery" ? "invalid" : old.GalleryJson
                }
            };
        });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>()))
            .Returns(new BaseActionResponse { ResponseCode = 1, ResponseMessage = "saved" });
        var request = UpdateRequest();
        request.AvatarUrl = ""; request.PosterUrl = ""; request.GalleryUrlsJson = new();
        var result = await new ShowService(dao.Object, media.Object).UpdateShow(request);
        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("saved", result.Description);
        Assert.Equal(2, reads);
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("avatar")]
    [InlineData("poster")]
    [InlineData("gallery")]
    public async Task SuccessfulReplacementOrGalleryRemovalDeletesOnlyTheObsoleteObject(string field)
    {
        var state = PersistedShow();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(() => new GetShowByIdResponse { ResponseCode = 1, ShowInfo = state });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns((UpdateShowRequest saved) =>
        {
            state.AvatarUrl = saved.AvatarUrl;
            state.PosterUrl = saved.PosterUrl;
            if (saved.GalleryUrlsJson != null)
            {
                state.GalleryJson = JsonConvert.SerializeObject(saved.GalleryUrlsJson.Select(url => new { ImageUrl = url }));
            }
            return new BaseActionResponse { ResponseCode = 1 };
        });
        var removed = Root + "Shows/S1/" + field + ".png";
        media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(request => request.FullPath == removed)))
            .ReturnsAsync(new DataResponsive().returnData(1, "deleted"));
        var request = UpdateRequest();
        if (field == "avatar") { request.AvatarUrl = Root + "Shows/S1/new.webp"; }
        else if (field == "poster") { request.PosterUrl = Root + "Shows/S1/new.webp"; }
        else { request.GalleryUrlsJson = new(); }
        Assert.Equal(1, (await new ShowService(dao.Object, media.Object).UpdateShow(request)).ResponseCode);
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Once());
        media.VerifyAll();
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("CMS-Editor/shared.png")]
    [InlineData("Shows/OTHER/shared.png")]
    public async Task DeleteRetainsLibraryAndOtherShowReferences(string sharedPath)
    {
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(new GetShowByIdResponse { ResponseCode = 1, ShowInfo = new ShowDto
            {
                ShowID = 7, ShowCode = "S1", AvatarUrl = Root + sharedPath,
                PosterUrl = Root + sharedPath, GalleryJson = "[]"
            } });
        dao.Setup(x => x.DeleteShow(It.IsAny<DeleteShowRequest>())).Returns(new BaseActionResponse { ResponseCode = 1 });
        Assert.Equal(1, (await new ShowService(dao.Object, media.Object).DeleteShow(new() { ShowID = 7 })).ResponseCode);
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task CleanupErrorsPreserveSuccessfulMutationAndContinue(bool delete, bool throws)
    {
        var state = PersistedShow();
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>()))
            .Returns(() => new GetShowByIdResponse { ResponseCode = 1, ShowInfo = state });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns(() =>
        {
            state = new ShowDto { ShowID = 7, ShowCode = "S1", GalleryJson = "[]" };
            return new BaseActionResponse { ResponseCode = 1 };
        });
        dao.Setup(x => x.DeleteShow(It.IsAny<DeleteShowRequest>())).Returns(new BaseActionResponse { ResponseCode = 1 });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync(() =>
            {
                if (throws) { throw new IOException("cleanup unavailable"); }
                return new DataResponsive().returnData(-1, "cleanup rejected");
            });
        var request = UpdateRequest();
        request.AvatarUrl = ""; request.PosterUrl = ""; request.GalleryUrlsJson = new();
        var service = new ShowService(dao.Object, media.Object);
        var result = delete ? await service.DeleteShow(new() { ShowID = 7 }) : await service.UpdateShow(request);
        Assert.Equal(1, result.ResponseCode);
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Exactly(3));
    }

    private CMS.Controllers.ShowController CreateController(IShowClient show, IMediaClient media, IServiceProvider services)
    {
        var http = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = 7, Username = "editor" }))
            }, "test"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
        return new CMS.Controllers.ShowController(show, media, Mock.Of<ICategoryClient>())
        {
            ControllerContext = new() { HttpContext = http }
        };
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(-2, true)]
    [InlineData(-3, true)]
    [InlineData(-99, true)]
    [InlineData(-600, true)]
    [InlineData(-404, true)]
    [InlineData(-6699, false)]
    [InlineData(-8899, false)]
    [InlineData(-7, false)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public async Task CmsClassifiesSaveOutcomeAndCleansOnlyCurrentUploads(int code, bool cleanup)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var response = new DataResponsive<Response.ShowInsert>().returnData(code, "save result");
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>())).ReturnsAsync(response);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/new.png") });
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ThrowsAsync(new HttpRequestException("cleanup unavailable"));
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new()
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarUrl = Root + "Shows/S1/client.png", GalleryUrlsJson = new() { Root + "Shows/S1/retained.png" },
            AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png")
        }));
        Assert.Same(response, result.Value);
        media.Verify(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == Root + "Shows/S1/new.png")), cleanup ? Times.Once() : Times.Never());
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CmsRetainsUploadsOnNullOrThrownSaveOutcome(bool throws)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var save = show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>()));
        if (throws)
        {
            save.ThrowsAsync(new TaskCanceledException("timeout after send"));
        }
        else
        {
            save.ReturnsAsync((DataResponsive<Response.ShowInsert>)null!);
        }
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/new.png") });
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        var request = new SaveShowModel
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png")
        };
        if (throws)
        {
            await Assert.ThrowsAsync<TaskCanceledException>(() => controller.InsertShow(request));
        }
        else
        {
            Assert.Null(Assert.IsType<JsonResult>(await controller.InsertShow(request)).Value);
        }
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LaterUploadFailureCleansEarlierConfirmedUploadOnly(bool throws)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        var sequence = media.SetupSequence(x => x.UploadMultiImage(It.Is<MediaRequest.UploadMultiImageRequestData>(r => r.Files.Count == 1)))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + "Shows/S1/new.png") });
        if (throws)
        {
            sequence.ThrowsAsync(new HttpRequestException("upload failed"));
        }
        else
        {
            sequence.ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.FAIL) });
        }
        media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == Root + "Shows/S1/new.png")))
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.FAIL));
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        var result = Assert.IsType<JsonResult>(await controller.InsertShow(new()
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png"),
            PosterImage = new FormFile(Stream.Null, 0, 1, "poster", "poster.png")
        }));
        Assert.Equal(throws ? EResponseCode.EXCEPTION.Id : EResponseCode.FAIL.Id, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        show.VerifyNoOtherCalls();
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Once());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CmsEditPreservesGalleryMeaningAndNeverCleansAnotherAttempt(bool removeGallery)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        show.Setup(x => x.GetDetailShowResult(It.IsAny<Request.ShowGetDetail>()))
            .ReturnsAsync(new DataResponsive<Response.ShowGetDetail>().returnData(new Response.ShowGetDetail
            {
                ShowInfo = new()
                {
                    ShowID = 7, Status = "DRAFT", AvatarUrl = Root + "Shows/S1/old-avatar.png",
                    PosterUrl = Root + "Shows/S1/old-poster.png", GalleryUrlsJson = new() { Root + "Shows/S1/old-gallery.png" }
                }
            }, EResponseCode.SUCCESS));
        var saved = new List<Request.ShowUpdate>();
        show.Setup(x => x.UpdateShow(It.IsAny<Request.ShowUpdate>())).ReturnsAsync((Request.ShowUpdate r) =>
        {
            saved.Add(r);
            return new DataResponsive().returnData(saved.Count == 1 ? 1 : -2, "save result");
        });
        var uploadNumber = 0;
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>())).ReturnsAsync(() =>
            new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: Root + $"Shows/S1/new-{++uploadNumber}.png") });
        var deleted = new List<string>();
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData r) =>
            {
                deleted.Add(r.FullPath);
                return new DataResponsive().returnData(EResponseCode.SUCCESS);
            });
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            var result = Assert.IsType<JsonResult>(await controller.UpdateShow(new()
            {
                ShowID = 7, ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
                AvatarUrl = Root + "Shows/S1/old-avatar.png", GalleryChanged = removeGallery,
                PosterImage = new FormFile(Stream.Null, 0, 1, "poster", "poster.png")
            }));
            Assert.Equal(attempt == 1 ? 1 : -2, Assert.IsType<DataResponsive>(result.Value).ResponseCode);
        }
        Assert.Equal(new[] { Root + "Shows/S1/new-2.png" }, deleted);
        Assert.All(saved, r =>
        {
            Assert.Equal(Root + "Shows/S1/old-avatar.png", r.AvatarUrl);
            if (removeGallery)
            {
                Assert.Empty(r.GalleryUrlsJson!);
            }
            else
            {
                Assert.Null(r.GalleryUrlsJson);
            }
        });
        Assert.Equal(Root + "Shows/S1/new-2.png", saved[1].PosterUrl);
    }

    [Theory]
    [InlineData("https://external.test/image.png")]
    [InlineData(Root + "Shows/S1/client.png")]
    public async Task CmsNeverReclaimsExternalOrClientSuppliedPaths(string uploadedUrl)
    {
        var show = new Mock<IShowClient>(MockBehavior.Strict);
        show.Setup(x => x.InsertShow(It.IsAny<Request.ShowInsert>()))
            .ReturnsAsync(new DataResponsive<Response.ShowInsert>().returnData(-2, "rejected"));
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()))
            .ReturnsAsync(new[] { new DataResponsive().returnData(EResponseCode.SUCCESS, thongTinMoRong: uploadedUrl) });
        using var services = new ServiceCollection().AddSingleton(configuration).BuildServiceProvider();
        var controller = CreateController(show.Object, media.Object, services);
        await controller.InsertShow(new()
        {
            ShowCode = "S1", ShowName = "Show", CategoryIdsJson = new() { 1 },
            AvatarUrl = Root + "Shows/S1/client.png",
            AvatarImage = new FormFile(Stream.Null, 0, 1, "avatar", "image.png")
        });
        media.Verify(x => x.UploadMultiImage(It.IsAny<MediaRequest.UploadMultiImageRequestData>()), Times.Once());
        media.VerifyNoOtherCalls();
    }

}
