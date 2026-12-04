using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models.RequestData;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Controllers;
using CMS.Models;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Model.Admin;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

// All collaborators are in memory. No real Redis, CDN, database or remote calls.
public sealed class ContentMediaTests
{
    private const string Root = "https://media.fixture.invalid/Ticket/";
    private const string Url = Root + "SiteService/owned.png";
    private readonly MemoryStore store = new();
    private readonly Mock<IMediaClient> media = new(MockBehavior.Strict);
    private readonly Mock<IOptionsMonitor<ImageUrlOptions>> options = new();

    public ContentMediaTests()
    {
        options.SetupGet(x => x.CurrentValue).Returns(new ImageUrlOptions { ImageRootUrl = Root });
    }

    private ContentMediaService Service()
    {
        return new ContentMediaService(store, () => media.Object, options.Object);
    }

    [Theory]
    [InlineData("Banner")]
    [InlineData("SiteService")]
    [InlineData("BusinessSector")]
    public async Task OwnedPendingUploadCanBeDiscardedAndRetried(string folder)
    {
        var service = Service();
        var url = Root + folder + "/owned.png";
        media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == url)))
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        Assert.Equal(1, (await service.Register(url, folder, "owner")).ResponseCode);
        Assert.Equal(1, (await service.Register(url, folder, "owner")).ResponseCode);
        Assert.True((await service.Register(url, folder, "other")).ResponseCode < 0);
        Assert.True((await service.Discard(url, folder, "other")).ResponseCode < 0);
        Assert.Equal(1, (await service.Discard(url, folder, "owner")).ResponseCode);
        Assert.Equal(1, (await service.Discard(url, folder, "owner")).ResponseCode);
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Once);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ProtectForSave(new[] { url }));
    }

    [Theory]
    [InlineData(Root + "SiteService/owned.png", "Banner")]
    [InlineData(Root + "Staff/owned.png", "Staff")]
    [InlineData("https://other.fixture.invalid/Ticket/SiteService/owned.png", "SiteService")]
    [InlineData(Root + "SiteService/../Banner/owned.png", "SiteService")]
    [InlineData(Root + "SiteService/owned.png?x=1", "SiteService")]
    public async Task InvalidIdentityCannotRegisterOrDiscard(string url, string folder)
    {
        var service = Service();
        Assert.True((await service.Register(url, folder, "owner")).ResponseCode < 0);
        Assert.True((await service.Discard(url, folder, "owner")).ResponseCode < 0);
        Assert.Empty(store.Values);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveProtectionIsPermanentAndLegacyImagesAreNeverClaimed()
    {
        var service = Service();
        Assert.Equal(1, (await service.Register(Url, "SiteService", "owner")).ResponseCode);
        await service.ProtectForSave(new[] { Url, Url });
        await service.ProtectForSave(new[] { Url });
        Assert.True((await service.Discard(Url, "SiteService", "owner")).ResponseCode < 0);
        Assert.True((await service.Register(Url, "SiteService", "owner")).ResponseCode < 0);
        var legacy = Root + "SiteService/legacy.png";
        Assert.True((await service.Discard(legacy, "SiteService", "owner")).ResponseCode < 0);
        await service.ProtectForSave(new[] { legacy });
        Assert.True((await service.Register(legacy, "SiteService", "owner")).ResponseCode < 0);
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnknownDeleteRetainsDeletingStateAndAllowsOnlyDeleteRetry(bool throwTransport)
    {
        var service = Service();
        await service.Register(Url, "SiteService", "owner");
        var setup = media.SetupSequence(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()));
        if (throwTransport)
        {
            setup.ThrowsAsync(new IOException("Fixture lost CDN response."));
        }
        else
        {
            setup.ReturnsAsync((DataResponsive)null!);
        }
        setup.ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        Assert.True((await service.Discard(Url, "SiteService", "owner")).ResponseCode < 0);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ProtectForSave(new[] { Url }));
        Assert.True((await service.Register(Url, "SiteService", "owner")).ResponseCode < 0);
        Assert.Equal(1, (await service.Discard(Url, "SiteService", "owner")).ResponseCode);
    }

    [Fact]
    public async Task DeleteInFlightPreventsSaveBeforePhysicalDeleteCompletes()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<DataResponsive>(TaskCreationOptions.RunContinuationsAsynchronously);
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .Returns(() => { entered.SetResult(); return finished.Task; });
        var service = Service();
        await service.Register(Url, "SiteService", "owner");
        var discard = service.Discard(Url, "SiteService", "owner");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ProtectForSave(new[] { Url }));
        finished.SetResult(new DataResponsive().returnData(EResponseCode.SUCCESS));
        Assert.Equal(1, (await discard).ResponseCode);
    }

    [Fact]
    public async Task SaveWinningCompareExchangePreventsPendingDiscard()
    {
        var service = Service();
        await service.Register(Url, "SiteService", "owner");
        store.BeforeExchange = async value =>
        {
            if (value.Contains("Deleting"))
            {
                store.BeforeExchange = null;
                await service.ProtectForSave(new[] { Url });
            }
        };
        Assert.True((await service.Discard(Url, "SiteService", "owner")).ResponseCode < 0);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AmbiguousDatabaseWriteNeverReleasesMediaProtection()
    {
        var service = Service();
        await service.Register(Url, "SiteService", "owner");
        var dao = new Mock<ISiteServiceDAO>(MockBehavior.Strict);
        dao.Setup(x => x.Insert(It.IsAny<SiteServiceSaveRequest>())).Throws(new IOException("Fixture unknown DB commit."));
        var business = new SiteServiceService(dao.Object, options.Object, service);
        var result = await business.Insert(new SiteServiceInsert_RequestData { Icon = Url, Title = "fixture" }, "owner");
        Assert.True(result.ResponseCode < 0);
        dao.Verify(x => x.Insert(It.IsAny<SiteServiceSaveRequest>()), Times.Once);
        Assert.True((await service.Discard(Url, "SiteService", "owner")).ResponseCode < 0);
        media.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RedisFailureStopsDatabaseWrite()
    {
        var service = Service();
        var dao = new Mock<ISiteServiceDAO>(MockBehavior.Strict);
        store.FailRead = true;
        var business = new SiteServiceService(dao.Object, options.Object, service);
        var result = await business.Insert(new SiteServiceInsert_RequestData { Icon = Url, Title = "fixture" }, "owner");
        Assert.True(result.ResponseCode < 0);
        dao.VerifyNoOtherCalls();
        media.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LostRegistrationResponseHasOwnerBoundRecoveryReceipt(bool registerCommitted)
    {
        SetIdentity(7, "owner");
        var service = Service();
        var client = new Mock<IContentMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.UploadImage(It.IsAny<MediaRequest.UploadImageRequestData>()))
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS, "", Url));
        client.Setup(x => x.Register(It.IsAny<ContentMediaRequestData>())).Returns(async (ContentMediaRequestData request) =>
        {
            if (registerCommitted)
            {
                await service.Register(request.FullPath, request.FilePath, request.Actor);
            }
            throw new IOException("Fixture lost Admin response.");
        });
        client.Setup(x => x.Discard(It.IsAny<ContentMediaRequestData>())).Returns((ContentMediaRequestData request) =>
            service.Discard(request.FullPath, request.FilePath, request.Actor));
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync(new DataResponsive().returnData(EResponseCode.SUCCESS));
        var controller = new ContentMediaController(media.Object, client.Object, new EphemeralDataProtectionProvider());
        var result = Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(await controller.Upload(new Model.CDN.UploadImageRequestData { FilePath = "SiteService" })).Value);
        Assert.True(result.ResponseCode < 0);
        Assert.StartsWith("recovery:", result.Extend);
        var receipt = result.Extend["recovery:".Length..];
        var recovery = new ContentMediaRecoveryRequest { FilePath = "SiteService", Receipt = receipt };
        SetIdentity(8, "other");
        Assert.True(Code(await controller.Recover(recovery)) < 0);
        SetIdentity(7, "owner");
        Assert.True(Code(await controller.Recover(new ContentMediaRecoveryRequest { FilePath = "Banner", Receipt = receipt })) < 0);
        Assert.True(Code(await controller.Recover(new ContentMediaRecoveryRequest { FilePath = "SiteService", Receipt = receipt + "invalid" })) < 0);
        // A later Register response succeeds; both "committed but lost" and "not committed" recover safely.
        client.Setup(x => x.Register(It.IsAny<ContentMediaRequestData>())).Returns((ContentMediaRequestData request) =>
            service.Register(request.FullPath, request.FilePath, request.Actor));
        Assert.Equal(1, Code(await controller.Recover(recovery)));
        Assert.Equal(1, Code(await controller.Recover(recovery)));
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), Times.Once);
    }

    private static int Code(IActionResult result)
    {
        return Assert.IsType<DataResponsive>(Assert.IsType<JsonResult>(result).Value).ResponseCode;
    }

    private static void SetIdentity(int id, string username)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserData", JsonConvert.SerializeObject(new Users { UserID = id, Username = username })) }, "fixture"))
        };
        CMS.Helpers.AppContext.Configure(new HttpContextAccessor { HttpContext = http });
    }

    private sealed class MemoryStore : IContentMediaStore
    {
        public Dictionary<string, string> Values { get; } = new();
        public Func<string, Task>? BeforeExchange { get; set; }
        public bool FailRead { get; set; }

        public Task<string?> Read(string key)
        {
            if (FailRead)
            {
                throw new IOException("Fixture Redis unavailable.");
            }
            return Task.FromResult(Values.GetValueOrDefault(key));
        }

        public async Task<bool> CompareExchange(string key, string? expected, string value)
        {
            if (BeforeExchange != null)
            {
                await BeforeExchange(value);
            }
            if (Values.GetValueOrDefault(key) != expected)
            {
                return false;
            }
            Values[key] = value;
            return true;
        }
    }
}
