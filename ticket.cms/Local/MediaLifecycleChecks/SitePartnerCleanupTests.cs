using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Helper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

public sealed class SitePartnerCleanupTests
{
    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 1)]
    [InlineData(false, true, 1)]
    [InlineData(null, false, 1)]
    [InlineData(null, true, 1)]
    [InlineData(true, false, -3)]
    [InlineData(true, true, -3)]
    [InlineData(false, false, -3)]
    [InlineData(false, true, -3)]
    [InlineData(null, false, -3)]
    [InlineData(null, true, -3)]
    public async Task OnlyLocalRetainsPersistedLogosAndAllModesPreserveMutationResults(bool? local, bool delete, int code)
    {
        const string root = "https://media.fixture.invalid/Ticket/";
        const string shared = root + "SitePartner/shared.png";
        var values = new Dictionary<string, string?> { ["ImageUrlOptions:ImageRootUrl"] = root };
        if (local.HasValue)
        {
            values["Ticket:Local:Enabled"] = local.Value.ToString();
        }
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var options = new Mock<IOptionsMonitor<ImageUrlOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new ImageUrlOptions { ImageRootUrl = root });
        var dao = new Mock<ISitePartnerDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetSitePartnerById(It.Is<GetSitePartnerByIdRequest>(r => r.PartnerID == 7)))
            .Returns(new GetSitePartnerByIdResponse { ResponseCode = 1, TotalRecords = 1,
                SitePartnerInfo = new SitePartnerDto { PartnerID = 7, LogoUrl = shared } });
        dao.Setup(x => x.UpdateSitePartner(It.Is<UpdateSitePartnerRequest>(r => r.PartnerID == 7 && r.LogoUrl == root + "SitePartner/new.png")))
            .Returns(new BaseActionResponse { ResponseCode = code, ResponseMessage = "mutation-result" });
        dao.Setup(x => x.DeleteSitePartner(It.Is<DeleteSitePartnerRequest>(r => r.PartnerID == 7)))
            .Returns(new BaseActionResponse { ResponseCode = code, ResponseMessage = "mutation-result" });
        var objects = new HashSet<string> { shared };
        var otherPartnerLogo = shared;
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.DeleteObject(It.Is<MediaRequest.DeleteObjectByFullPathRequestData>(r => r.FullPath == shared)))
            .ReturnsAsync(() =>
            {
                objects.Remove(shared);
                return new DataResponsive().returnData(1, "deleted");
            });
        var service = new SitePartnerService(dao.Object, options.Object, media.Object);
        var result = delete ? await service.DeleteSitePartner(new SitePartnerDelete_RequestData { PartnerID = 7 })
            : await service.UpdateSitePartner(new SitePartnerUpdate_RequestData
            {
                PartnerID = 7, PartnerName = "Fixture", DisplayOrder = 1, LogoUrl = root + "SitePartner/new.png"
            });
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("mutation-result", result.Description);
        var shouldDelete = code > 0 && local != true;
        Assert.Equal(!shouldDelete, objects.Contains(otherPartnerLogo));
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), shouldDelete ? Times.Once() : Times.Never());
    }
}
