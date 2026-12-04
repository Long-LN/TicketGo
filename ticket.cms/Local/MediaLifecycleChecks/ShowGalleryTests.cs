using APIClient.Ticket.CDN.IAPIClient;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace MediaLifecycleChecks;

// No real database, CDN or HTTP calls. Two shows share one stored object.
public sealed class ShowGalleryTests
{
    private const string Root = "https://media.fixture.invalid/Ticket/";
    private const string Shared = Root + "Shows/S1/shared.png";

    [Theory]
    [InlineData(false, "avatar", true)]
    [InlineData(false, "poster", true)]
    [InlineData(false, "gallery", true)]
    [InlineData(true, "avatar", true)]
    [InlineData(true, "poster", true)]
    [InlineData(true, "gallery", true)]
    [InlineData(false, "avatar", false)]
    [InlineData(false, "poster", false)]
    [InlineData(false, "gallery", false)]
    [InlineData(true, "avatar", false)]
    [InlineData(true, "poster", false)]
    [InlineData(true, "gallery", false)]
    [InlineData(false, "avatar", null)]
    [InlineData(false, "poster", null)]
    [InlineData(false, "gallery", null)]
    [InlineData(true, "avatar", null)]
    [InlineData(true, "poster", null)]
    [InlineData(true, "gallery", null)]
    public async Task RemovingOneShowRetainsSharedObjectOnlyInLocalMode(bool delete, string role, bool? local)
    {
        var values = new Dictionary<string, string?>
        {
            ["ImageUrlOptions:ImageRootUrl"] = Root
        };
        if (local.HasValue)
        {
            values["Ticket:Local:Enabled"] = local.Value.ToString();
        }
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var shows = new Dictionary<int, ShowDto>
        {
            [7] = new ShowDto
            {
                ShowID = 7, ShowCode = "S1", Status = "DRAFT",
                AvatarUrl = role == "avatar" ? Shared : null,
                PosterUrl = role == "poster" ? Shared : null,
                GalleryJson = JsonConvert.SerializeObject(role == "gallery" ? new[] { new { ImageUrl = Shared } } : Array.Empty<object>())
            },
            [8] = new ShowDto { ShowID = 8, ShowCode = "S2", AvatarUrl = Shared, GalleryJson = "[]" }
        };
        var dao = new Mock<IShowDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetShowById(It.IsAny<GetShowByIdRequest>())).Returns((GetShowByIdRequest request) =>
            new GetShowByIdResponse { ResponseCode = 1, ShowInfo = shows[request.ShowID] });
        dao.Setup(x => x.UpdateShow(It.IsAny<UpdateShowRequest>())).Returns((UpdateShowRequest request) =>
        {
            shows[request.ShowID] = new ShowDto { ShowID = request.ShowID, ShowCode = "S1", Status = "DRAFT", GalleryJson = "[]" };
            return new BaseActionResponse { ResponseCode = 1 };
        });
        dao.Setup(x => x.DeleteShow(It.IsAny<DeleteShowRequest>())).Returns(new BaseActionResponse { ResponseCode = 1 });
        var objects = new HashSet<string> { Shared };
        var media = new Mock<IMediaClient>(MockBehavior.Strict);
        media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
            .ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData request) =>
            {
                objects.Remove(request.FullPath);
                return new DataResponsive().returnData(1, "deleted");
            });
        var service = new ShowService(dao.Object, media.Object);
        var result = delete ? await service.DeleteShow(new ShowDelete_RequestData { ShowID = 7 })
            : await service.UpdateShow(new ShowUpdate_RequestData
            {
                ShowID = 7, ShowCode = "S1", ShowName = "Fixture", CategoryIdsJson = new() { 1 }, GalleryUrlsJson = new()
            });

        Assert.Equal(1, result.ResponseCode);
        Assert.Equal(Shared, shows[8].AvatarUrl);
        Assert.Equal(local == true, objects.Contains(shows[8].AvatarUrl!));
        media.Verify(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()), local == true ? Times.Never() : Times.Once());
    }
}
