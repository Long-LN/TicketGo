using System.ComponentModel.DataAnnotations;
using System.Net;
using APIClient.Ticket.Admin.APIClient;
using APIs.Admin.Controllers;
using APIs.Admin.Helpers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils.Helper;
using Lib.Utils.InternalAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;

namespace Security.Tests;

public sealed class SiteServiceApiTests
{
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//example.com/path")]
    [InlineData("http://example.com/path")]
    [InlineData("/\\evil.com")]
    [InlineData("/%5Cevil.com")]
    [InlineData("/%2fevil.com")]
    [InlineData("https://user:pass@example.com/path")]
    [InlineData("https://example.com\\@evil.com")]
    public void RejectsUnsafeCtaLinks(string link)
    {
        var request = new SiteServiceInsert_RequestData
        {
            Title = "Dịch vụ", LinkCta = link
        };

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Theory]
    [InlineData("/dich-vu/chi-tiet")]
    [InlineData("https://example.com/chi-tiet")]
    public void AcceptsSafeCtaLinks(string link)
    {
        var request = new SiteServiceInsert_RequestData
        {
            Title = "Dịch vụ", LinkCta = link
        };

        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Fact]
    public void AllC12ActionsRequireInternalKey()
    {
        Assert.Single(typeof(SiteServiceController).GetCustomAttributes(typeof(CmsInternalApiKeyAttribute), true));
        var actions = new[] { "SiteService_GetList", "SiteService_GetById", "SiteService_Insert",
            "SiteService_Update", "SiteService_Delete", "SiteService_BatchReorder" };
        foreach (var action in actions) Assert.NotNull(typeof(SiteServiceController).GetMethod(action));
        foreach (var action in actions.Skip(2))
            Assert.Single(typeof(SiteServiceController).GetMethod(action)!
                .GetCustomAttributes(typeof(CmsActorAttribute), true));
        Assert.Null(typeof(SiteServiceInsert_RequestData).GetProperty("CreatedBy"));
        Assert.Null(typeof(SiteServiceInsert_RequestData).GetProperty("Position"));
        Assert.Null(typeof(SiteServiceUpdate_RequestData).GetProperty("UpdatedBy"));
        Assert.Null(typeof(SiteServiceDelete_RequestData).GetProperty("DeletedBy"));
    }

    [Fact]
    public void ActorAssertionRequiresCorrectSecretActionAndFreshTimestamp()
    {
        const string secret = "12345678901234567890123456789012";
        var now = DateTimeOffset.UtcNow;
        var assertion = CmsActorAssertion.Create(secret, 7, "editor", "SiteService_Insert", now);

        Assert.True(CmsActorAssertion.TryValidate(secret, assertion, "SiteService_Insert", now, out var actor));
        Assert.Equal("editor", actor);
        Assert.False(CmsActorAssertion.TryValidate(secret, assertion, "SiteService_Delete", now, out _));
        Assert.False(CmsActorAssertion.TryValidate("different-secret-1234567890123456", assertion,
            "SiteService_Insert", now, out _));
        Assert.False(CmsActorAssertion.TryValidate(secret, assertion, "SiteService_Insert",
            now.AddMinutes(2), out _));
        Assert.False(CmsActorAssertion.TryValidate(secret, assertion + "x", "SiteService_Insert", now, out _));
    }

    [Fact]
    public void ApiRejectsMissingActorAndUsesSignedActor()
    {
        const string secret = "12345678901234567890123456789012";
        var http = new DefaultHttpContext();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalApi:SiteServiceActorSigningKey"] = secret
        }).Build();
        var context = new AuthorizationFilterContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());
        var filter = new CmsActorFilter("SiteService_Insert", config);

        filter.OnAuthorization(context);
        Assert.IsType<UnauthorizedResult>(context.Result);

        http.Request.Headers[CmsActorAssertion.HeaderName] = CmsActorAssertion.Create(
            secret, 7, "editor", "SiteService_Insert", DateTimeOffset.UtcNow);
        context.Result = null;
        filter.OnAuthorization(context);
        Assert.Null(context.Result);
        Assert.Equal("editor", CmsActorFilter.GetActor(http));
    }

    [Fact]
    public async Task ClientSendsActorInHeaderWithoutAuditFieldInBody()
    {
        var handler = new RecordingHandler();
        using var http = new HttpClient(handler);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["APIClient:TicketAPIsAdmin"] = "https://admin-api.test/",
            ["InternalApi:BannerMutationKey"] = "12345678901234567890123456789012"
        }).Build();
        var client = new SystemManageClient(http, config);

        var result = await client.SiteService_Insert(new Request.SiteServiceInsert { Title = "Dịch vụ" }, "signed-actor");

        Assert.True(result.Status);
        Assert.Equal("signed-actor", handler.ActorHeader);
        Assert.DoesNotContain("CreatedBy", handler.Body);
        Assert.DoesNotContain("UpdatedBy", handler.Body);
        Assert.DoesNotContain("DeletedBy", handler.Body);
        Assert.DoesNotContain("Position", handler.Body);
    }

    [Fact]
    public async Task ListPreservesTotalRecordsAndMapsRows()
    {
        var dao = new Mock<ISiteServiceDAO>();
        dao.Setup(x => x.GetList(It.Is<SiteServiceListRequest>(r =>
            r.PageIndex == 2 && r.PageSize == 20 && r.Status == null)))
            .Returns(new SiteServiceListResult
            {
                TotalRecords = 21,
                Services = new() { new SiteServiceDto
                { ServiceId = 4, Title = "Dịch vụ A", Status = "ACTIVE", Icon = "SiteService/icon.png" } }
            });
        var service = CreateService(dao.Object);

        var result = await service.GetList(new SiteServiceGetList_RequestData
        {
            PageIndex = 2, PageSize = 20, Status = "ALL"
        });

        Assert.True(result.Status);
        Assert.Equal(21, result.Data.TotalRecords);
        var item = Assert.Single(result.Data.Services);
        Assert.Equal(4, item.ServiceId);
        Assert.Equal(ContentSecurityTests.Root + "SiteService/icon.png", item.Icon);
    }

    [Fact]
    public async Task InsertReturnsProcedureResultAndNewId()
    {
        var dao = new Mock<ISiteServiceDAO>();
        dao.Setup(x => x.Insert(It.Is<SiteServiceSaveRequest>(r =>
            r.Title == "Dịch vụ A" && r.AuditUser == "editor" && r.Position == null)))
            .Returns(new SiteServiceInsertResult { NewServiceId = 6, ResponseCode = 1, ResponseMessage = "OK" });
        var service = CreateService(dao.Object);

        var result = await service.Insert(new SiteServiceInsert_RequestData
        {
            Title = " Dịch vụ A "
        }, " editor ");

        Assert.True(result.Status);
        Assert.Equal(6, result.Data.NewServiceId);
    }

    [Fact]
    public async Task InsertPassesNewContentFieldsAndDefaultRegistrationToDao()
    {
        var dao = new Mock<ISiteServiceDAO>();
        dao.Setup(x => x.Insert(It.Is<SiteServiceSaveRequest>(r =>
            r.Content == "Tóm tắt" && r.DetailContent == "<p>Chi tiết</p>" && r.HasRegister)))
            .Returns(new SiteServiceInsertResult { NewServiceId = 7, ResponseCode = 1 });

        var result = await CreateService(dao.Object).Insert(new SiteServiceInsert_RequestData
        {
            Title = "Dịch vụ", Content = "Tóm tắt", DetailContent = "<p>Chi tiết</p>"
        }, "editor");

        Assert.True(result.Status);
        Assert.Equal(7, result.Data.NewServiceId);
    }

    [Fact]
    public async Task ReorderPassesWholeListAndActorToDao()
    {
        var dao = new Mock<ISiteServiceDAO>();
        dao.Setup(x => x.BatchReorder(It.Is<IReadOnlyList<SiteServiceReorderRequest>>(items =>
            items.Count == 2 && items[0].ServiceId == 1 && items[0].Position == 2 &&
            items[1].ServiceId == 2 && items[1].Position == 1), "editor"))
            .Returns(new BaseActionResponse { ResponseCode = 1, ResponseMessage = "OK" });
        var result = await CreateService(dao.Object).BatchReorder(new SiteServiceBatchReorder_RequestData
        {
            Items = new() { new() { ServiceId = 1, Position = 2 }, new() { ServiceId = 2, Position = 1 } }
        }, " editor ");

        Assert.True(result.Status);
        dao.VerifyAll();
    }

    [Fact]
    public void ReorderRejectsEmptyOrDuplicatePositions()
    {
        static bool IsValid(SiteServiceBatchReorder_RequestData request) => Validator.TryValidateObject(
            request, new ValidationContext(request), new List<ValidationResult>(), true);

        Assert.False(IsValid(new SiteServiceBatchReorder_RequestData()));
        Assert.False(IsValid(new SiteServiceBatchReorder_RequestData
        {
            Items = new() { new() { ServiceId = 1, Position = 1 }, new() { ServiceId = 2, Position = 1 } }
        }));
    }

    [Theory]
    [InlineData("fa-star")]
    [InlineData("https://evil.example/SiteService/icon.png")]
    [InlineData("https://storage.example/bucket/Ticket/NewsArticle/icon.png")]
    public async Task InsertRejectsIconOutsideServiceImageFolder(string icon)
    {
        var dao = new Mock<ISiteServiceDAO>();
        var result = await CreateService(dao.Object).Insert(new SiteServiceInsert_RequestData
        { Title = "Dịch vụ", Icon = icon }, "editor");

        Assert.False(result.Status);
        dao.Verify(x => x.Insert(It.IsAny<SiteServiceSaveRequest>()), Times.Never);
    }

    [Fact]
    public async Task InsertAcceptsUploadedServiceIcon()
    {
        var dao = new Mock<ISiteServiceDAO>();
        dao.Setup(x => x.Insert(It.IsAny<SiteServiceSaveRequest>()))
            .Returns(new SiteServiceInsertResult { ResponseCode = 1, NewServiceId = 3 });
        var icon = ContentSecurityTests.Root + "SiteService/icon.png";

        var result = await CreateService(dao.Object).Insert(new SiteServiceInsert_RequestData
        { Title = "Dịch vụ", Icon = icon }, "editor");

        Assert.True(result.Status);
        dao.Verify(x => x.Insert(It.Is<SiteServiceSaveRequest>(request => request.Icon == icon)), Times.Once);
    }

    private static SiteServiceService CreateService(ISiteServiceDAO dao)
    {
        var options = new Mock<IOptionsMonitor<ImageUrlOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new ImageUrlOptions
        { ImageRootUrl = ContentSecurityTests.Root });
        return new SiteServiceService(dao, options.Object);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? ActorHeader { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ActorHeader = request.Headers.GetValues(CmsActorAssertion.HeaderName).Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"Status\":true,\"ResponseCode\":1,\"Data\":{\"NewServiceId\":8}}")
            };
        }
    }
}
