using System.Security.Claims;
using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.CDN.IAPIClient;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Moq;
using Newtonsoft.Json;
using Service.Admin.Service;
using Xunit;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Security.Tests;

public class HallMediaLifecycleTests
{
    private const string Root = "https://media.test/bucket/Ticket/";
    private const string OldUrl = Root + "CMS-Editor/old.png";
    private const string NewUrl = Root + "CMS-Editor/new.png";

    private sealed class Flow
    {
        public readonly List<string> Calls = new();
        public readonly Mock<ISystemManageDAO> Dao = new(MockBehavior.Strict);
        public readonly Mock<ISystemManageClient> Client = new(MockBehavior.Strict);
        public readonly Mock<IMediaClient> Media = new(MockBehavior.Strict);
        public readonly CMS.Controllers.SystemManageController Controller;
        public int SaveCode = 1;
        public int ImportCode = 1;
        public int UploadCode = 1;
        public int DeleteCode = 1;
        public bool ThrowSave;
        public bool ThrowUpload;
        public bool ThrowDelete;
        public bool ThrowTransport;
        public bool MissingSaveResponse;
        public int NewId = 42;
        public int VenueId = 7;
        public int ReconciliationCode = 1;
        public int? ReconciliationHallId = 42;
        public string? ReconciliationUrl = OldUrl;
        public bool ThrowReconciliation;
        public bool ThrowBackgroundReadback;
        public bool BackgroundStillInUse;
        public bool MissingReconciliationData;
        public string Logs = "";
        public string? CanonicalUrl = OldUrl;
        public string UploadUrl = NewUrl;
        public HallSaveWizard_DbReq? Saved;

        public Flow()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ImageUrlOptions:ImageRootUrl"] = Root
            }).Build();
            Config.configuration = configuration;
            var permission = System.Text.Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(new UserFunction
            {
                IsRead = true, IsInsert = true, IsUpdate = true
            }));
            var session = new Mock<ISession>();
            session.Setup(x => x.TryGetValue(It.IsAny<string>(), out permission)).Returns(true);
            CMS.Helpers.AppContext.Configure(new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext
                {
                    Session = session.Object,
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim("UserData", "{\"UserID\":7,\"Username\":\"editor\"}")
                    }, "test"))
                }
            });
            CMS.Helpers.AppContext.Current.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            var readCode = 1;
            var readMessage = "read-ok";
            Dao.Setup(x => x.HallManage_GetById(42, It.IsAny<string>(), out readCode, out readMessage))
                .Returns(() =>
                {
                    if (Saved != null && SaveCode > 0 && !ThrowSave)
                    {
                        Calls.Add("background-readback");
                        if (ThrowBackgroundReadback)
                        {
                            throw new IOException("readback unavailable");
                        }
                        return new HallManageDetail { HallId = 42, BackgroundImageUrl = BackgroundStillInUse ? CanonicalUrl : Saved.BackgroundImageUrl };
                    }
                    Calls.Add("canonical-service-read");
                    return new HallManageDetail { HallId = 42, StoredStatus = "IN_USE", BackgroundImageUrl = CanonicalUrl, SeatMapJson = "[]" };
                });
            Dao.Setup(x => x.Hall_Save_Wizard(It.IsAny<HallSaveWizard_DbReq>(), It.IsAny<string>(), out It.Ref<int>.IsAny))
                .Returns((HallSaveWizard_DbReq request, string logId, out int newId) =>
                {
                    Calls.Add("save");
                    Saved = request;
                    newId = NewId;
                    if (ThrowSave)
                    {
                        throw new TimeoutException("ambiguous DAO outcome");
                    }
                    return new BaseActionResponse { ResponseCode = SaveCode, ResponseMessage = "save-result" };
                });
            Dao.Setup(x => x.Hall_ImportSeatMap(It.IsAny<HallImportSeatMap_DbReq>(), It.IsAny<string>()))
                .Returns((HallImportSeatMap_DbReq request, string logId) =>
                {
                    Calls.Add("import");
                    Assert.Equal(42, request.HallId);
                    Assert.Equal("SAVE", request.Mode);
                    Assert.Equal(Saved!.HallId == 0 ? "[]" : "[{\"RowName\":\"A\",\"SeatNumber\":1}]", request.SeatsJson);
                    return new BaseActionResponse { ResponseCode = ImportCode, ResponseMessage = "import-result" };
                });
            var service = new SystemManageService(Dao.Object, Media.Object);
            Client.Setup(x => x.HallManage_GetByIdResponse(It.IsAny<Request.HallManageGetByID>()))
                .ReturnsAsync(() =>
                {
                    if (Saved != null)
                    {
                        Calls.Add("reconciliation-read");
                        if (ThrowReconciliation)
                        {
                            throw new IOException("read failed with a sensitive query that must not be logged");
                        }
                        return new DataResponsive<Response.HallManageGetByID>().returnData(MissingReconciliationData ? null : new()
                        {
                            HallManageDetail = ReconciliationHallId == null ? null : new() { HallId = ReconciliationHallId.Value, BackgroundImageUrl = ReconciliationUrl }
                        }, ReconciliationCode, "reconciliation-result");
                    }
                    Calls.Add("canonical-cms-read");
                    return new DataResponsive<Response.HallManageGetByID>().returnData(new()
                    {
                        HallManageDetail = new() { HallId = 42, BackgroundImageUrl = CanonicalUrl }
                    }, EResponseCode.SUCCESS);
                });
            Client.Setup(x => x.HallManage_Insert(It.IsAny<Request.HallManageInsert>()))
                .Returns(async (Request.HallManageInsert request) =>
                {
                    var serviceRequest = JsonConvert.DeserializeObject<HallManageInsert_RequestData>(JsonConvert.SerializeObject(request))!;
                    var result = await service.HallManage_Insert(serviceRequest);
                    if (ThrowTransport)
                    {
                        throw new TimeoutException("ambiguous transport outcome");
                    }
                    return MissingSaveResponse ? null! : JsonConvert.DeserializeObject<DataResponsive<Response.HallManageInsert>>(JsonConvert.SerializeObject(result))!;
                });
            Client.Setup(x => x.HallManage_Update(It.IsAny<Request.HallManageUpdate>()))
                .Returns(async (Request.HallManageUpdate request) =>
                {
                    var serviceRequest = JsonConvert.DeserializeObject<HallManageUpdate_RequestData>(JsonConvert.SerializeObject(request))!;
                    var result = await service.HallManage_Update(serviceRequest);
                    if (ThrowTransport)
                    {
                        throw new TimeoutException("ambiguous transport outcome");
                    }
                    return MissingSaveResponse ? null! : result;
                });
            Media.Setup(x => x.UploadImage(It.IsAny<MediaRequest.UploadImageRequestData>()))
                .ReturnsAsync((MediaRequest.UploadImageRequestData request) =>
                {
                    Calls.Add("upload");
                    Assert.Equal("CMS-Editor", request.FilePath);
                    Assert.True(request.AllowSvg);
                    if (ThrowUpload)
                    {
                        throw new IOException("upload failed");
                    }
                    return new DataResponsive().returnData(UploadCode, "upload-result", UploadUrl);
                });
            Media.Setup(x => x.DeleteObject(It.IsAny<MediaRequest.DeleteObjectByFullPathRequestData>()))
                .ReturnsAsync((MediaRequest.DeleteObjectByFullPathRequestData request) =>
                {
                    Calls.Add("delete:" + request.FullPath);
                    if (ThrowDelete)
                    {
                        throw new IOException("cleanup failed");
                    }
                    return new DataResponsive().returnData(DeleteCode, "delete-result");
                });
            Controller = new CMS.Controllers.SystemManageController(new Mock<IUsersLogDAO>().Object,
                Client.Object, null!, configuration, Media.Object);
        }

        public async Task<ResponseData> Save(bool edit, bool image, string? submittedUrl = null, string fileName = "background.png")
        {
            var file = image ? new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "BackgroundImage", fileName) : null;
            if (file != null && Path.GetExtension(fileName).Equals(".svg", StringComparison.OrdinalIgnoreCase))
            {
                file.Headers = new HeaderDictionary();
                file.ContentType = "image/svg+xml";
            }
            var previousOutput = Console.Out;
            using var output = new StringWriter();
            Console.SetOut(output);
            try
            {
                var result = edit
                    ? await Controller.HallManage_Update(new HallManageUpdate_Req
                    {
                        HallID = 42, TempHallId = 42, VenueId = VenueId, HallName = "Hall", Scale = "350 chỗ",
                        Capacity = 1, BackgroundImageUrl = submittedUrl, BackgroundImage = file, SeatTypesJson = "[]", SeatsJson = "[{\"RowName\":\"A\",\"SeatNumber\":1}]",
                        SeatMapEditIntentJson = "{\"OriginalSeatKeys\":[],\"RemovedSeatKeys\":[]}"
                    })
                    : await Controller.HallManage_Insert(new HallManageInsert_Req
                    {
                        VenueId = VenueId, HallName = "Hall", Scale = "350 chỗ", Capacity = 350,
                        BackgroundImageUrl = submittedUrl, BackgroundImage = file, SeatTypesJson = "[]", SeatsJson = "[]"
                    });
                return Assert.IsAssignableFrom<ResponseData>(result.Value);
            }
            finally
            {
                Console.SetOut(previousOutput);
                Logs = output.ToString();
            }
        }
    }

    [Fact]
    public async Task CreateWithoutImageDoesNotUploadAndPersistsNull()
    {
        var flow = new Flow();
        Assert.True((await flow.Save(false, false)).ResponseCode > 0);
        Assert.Null(flow.Saved!.BackgroundImageUrl);
        Assert.Equal(0, flow.Saved.HallId);
        Assert.Equal("UNUSED", flow.Saved.Status);
        Assert.Equal(new[] { "save", "import" }, flow.Calls);
    }

    [Fact]
    public async Task CreateUploadUsesDurableUrlAndOriginalWizardMapping()
    {
        var flow = new Flow();
        Assert.True((await flow.Save(false, true)).ResponseCode > 0);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal(7, flow.Saved.VenueId);
        Assert.Equal("350 chỗ", flow.Saved.Scale);
        Assert.Equal(350, flow.Saved.Capacity);
        Assert.Equal("[]", flow.Saved.SeatTypesJson);
        Assert.Equal(new[] { "upload", "save", "import" }, flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UploadFailureStopsBeforeSave(bool transport)
    {
        var flow = new Flow { UploadCode = -1, ThrowUpload = transport };
        Assert.True((await flow.Save(false, true)).ResponseCode < 0);
        Assert.Null(flow.Saved);
        Assert.Equal(new[] { "upload" }, flow.Calls);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(-3)]
    [InlineData(-4)]
    [InlineData(-5)]
    [InlineData(-6)]
    [InlineData(-7)]
    [InlineData(-8)]
    [InlineData(-9)]
    [InlineData(-99)]
    public async Task CreateDefiniteNonPersistenceCleansUpUploadAndPreservesRejection(int code)
    {
        var flow = new Flow { SaveCode = code };
        var result = await flow.Save(false, true);
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("save-result", result.Description);
        Assert.Equal(new[] { "upload", "save", "delete:" + NewUrl }, flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FixedInputRejectionSafelyReclaimsUploadWithoutCallingAnyWriter(bool edit)
    {
        var flow = new Flow { VenueId = 0 };
        Assert.Equal(EResponseCode.INPUT_EMPTY_OR_INVALID.Id, (await flow.Save(edit, true)).ResponseCode);
        Assert.Contains("upload", flow.Calls);
        Assert.Contains("delete:" + NewUrl, flow.Calls);
        Assert.DoesNotContain("save", flow.Calls);
        Assert.DoesNotContain("import", flow.Calls);
        Assert.DoesNotContain("delete:" + OldUrl, flow.Calls);
    }

    [Fact]
    public async Task ServiceCanonicalReadRejectionCleansUpUploadWithoutCallingWriter()
    {
        var flow = new Flow();
        var code = EResponseCode.INPUT_EMPTY_OR_INVALID.Id;
        var message = "read-rejection";
        flow.Dao.Setup(x => x.HallManage_GetById(42, It.IsAny<string>(), out code, out message)).Returns((HallManageDetail?)null);
        Assert.Equal(code, (await flow.Save(true, true)).ResponseCode);
        Assert.Contains("upload", flow.Calls);
        Assert.DoesNotContain("save", flow.Calls);
        Assert.Single(flow.Calls.Where(x => x == "delete:" + NewUrl));
        Assert.DoesNotContain("delete:" + OldUrl, flow.Calls);
        Assert.DoesNotContain("reconciliation-read", flow.Calls);
    }

    [Theory]
    [InlineData(false, -8899)]
    [InlineData(true, -8899)]
    [InlineData(false, -6699)]
    [InlineData(true, -6699)]
    [InlineData(false, -555)]
    [InlineData(true, -555)]
    public async Task AmbiguousOrUnknownMetadataOutcomeRetainsUploadWhenCanonicalIsNew(bool edit, int code)
    {
        var flow = new Flow { SaveCode = code, ReconciliationUrl = NewUrl };
        Assert.Equal(code, (await flow.Save(edit, true)).ResponseCode);
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
        Assert.DoesNotContain("import", flow.Calls);
        Assert.Equal(edit ? 1 : 0, flow.Calls.Count(x => x == "reconciliation-read"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task ExceptionAfterSaveStartedNeverBlindlyDeletesNewUpload(bool edit, bool transport)
    {
        var flow = new Flow { ThrowSave = !transport, ThrowTransport = transport, ReconciliationUrl = NewUrl };
        Assert.True((await flow.Save(edit, true)).ResponseCode < 0);
        Assert.DoesNotContain("delete:" + NewUrl, flow.Calls);
        Assert.Equal(edit ? 1 : 0, flow.Calls.Count(x => x == "reconciliation-read"));
        if (!transport)
        {
            Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
            Assert.DoesNotContain("import", flow.Calls);
        }
    }

    [Fact]
    public async Task EditUnchangedPreservesCanonicalUrlWithoutUploadOrDelete()
    {
        var flow = new Flow();
        Assert.True((await flow.Save(true, false, "https://forged.test/old.png")).ResponseCode > 0);
        Assert.Equal(OldUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal(42, flow.Saved.HallId);
        Assert.Equal("IN_USE", flow.Saved.Status);
        Assert.Equal(new[] { "canonical-service-read", "save", "import" }, flow.Calls);
    }

    [Fact]
    public async Task EditReplacementDeletesObsoleteBackgroundAfterReadback()
    {
        var flow = new Flow();
        Assert.True((await flow.Save(true, true, "https://forged.test/old.png")).ResponseCode > 0);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal(new[] { "canonical-cms-read", "upload", "canonical-service-read", "save", "background-readback", "delete:" + flow.CanonicalUrl, "import" }, flow.Calls);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(-3)]
    [InlineData(-4)]
    [InlineData(-5)]
    [InlineData(-6)]
    [InlineData(-7)]
    [InlineData(-8)]
    [InlineData(-9)]
    [InlineData(-99)]
    public async Task EditDefiniteNonPersistenceCleansUpNewUploadAndKeepsOld(int code)
    {
        var flow = new Flow { SaveCode = code };
        var result = await flow.Save(true, true);
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("save-result", result.Description);
        Assert.DoesNotContain("delete:" + OldUrl, flow.Calls);
        Assert.Single(flow.Calls.Where(x => x == "delete:" + NewUrl));
        Assert.DoesNotContain("import", flow.Calls);
        Assert.DoesNotContain("reconciliation-read", flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ImportFailureAfterSuccessfulMetadataSaveNeverReclaimsNewImage(bool edit)
    {
        var flow = new Flow { ImportCode = -6 };
        Assert.Equal(-6, (await flow.Save(edit, true)).ResponseCode);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Contains("import", flow.Calls);
        Assert.DoesNotContain("delete:" + NewUrl, flow.Calls);
        Assert.DoesNotContain("reconciliation-read", flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CoordinateFailureAfterSuccessfulMetadataSaveNeverReclaimsNewImage(bool edit)
    {
        var flow = new Flow();
        flow.Client.Setup(x => x.Hall_UpdateSeatCoordinates(It.IsAny<Request.HallUpdateSeatCoordinates>()))
            .ReturnsAsync((Request.HallUpdateSeatCoordinates request) =>
            {
                flow.Calls.Add("coordinates");
                Assert.Equal(42, request.HallId);
                return new DataResponsive().returnData(-7, "coordinate failure");
            });
        Assert.True((await flow.Save(edit, true)).ResponseCode > 0);
        var result = await flow.Controller.HallManage_UpdateSeatCoordinates(42, "[]");
        Assert.Equal(-7, Assert.IsAssignableFrom<ResponseData>(result.Value).ResponseCode);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.True(flow.Calls.IndexOf("save") < flow.Calls.IndexOf("import"));
        Assert.True(flow.Calls.IndexOf("import") < flow.Calls.IndexOf("coordinates"));
        Assert.DoesNotContain("delete:" + NewUrl, flow.Calls);
        Assert.DoesNotContain("reconciliation-read", flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CleanupFailureDoesNotChangeSuccessfulReplacement(bool throws)
    {
        var flow = new Flow { DeleteCode = -1, ThrowDelete = throws };
        Assert.True((await flow.Save(true, true)).ResponseCode > 0);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal("import", flow.Calls.Last());
        Assert.Single(flow.Calls.Where(x => x == "delete:" + OldUrl));
        Assert.DoesNotContain("delete:" + NewUrl, flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InconclusiveOrStillReferencedBackgroundIsRetained(bool throws)
    {
        var flow = new Flow { ThrowBackgroundReadback = throws, BackgroundStillInUse = !throws };
        Assert.True((await flow.Save(true, true)).ResponseCode > 0);
        Assert.Contains("background-readback", flow.Calls);
        Assert.DoesNotContain(flow.Calls, call => call.StartsWith("delete:"));
        Assert.Equal("import", flow.Calls.Last());
    }

    [Theory]
    [InlineData("https://external.test/old.png")]
    [InlineData("/existing.png")]
    [InlineData(Root + "unknown/old.png")]
    [InlineData(Root + "CMS-Editor/../old.png")]
    public async Task UnmanagedOldUrlsAreNeverSentToDelete(string oldUrl)
    {
        var flow = new Flow { CanonicalUrl = oldUrl };
        Assert.True((await flow.Save(true, true)).ResponseCode > 0);
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
    }

    [Theory]
    [InlineData("blob:preview")]
    [InlineData("data:image/png;base64,AA")]
    [InlineData("C:\\Users\\test\\image.png")]
    [InlineData("file:///C:/image.png")]
    public async Task ClientPreviewUrlsNeverReachPersistence(string suppliedUrl)
    {
        var create = new Flow();
        Assert.True((await create.Save(false, false, suppliedUrl)).ResponseCode > 0);
        Assert.Null(create.Saved!.BackgroundImageUrl);
        var edit = new Flow();
        Assert.True((await edit.Save(true, false, suppliedUrl)).ResponseCode > 0);
        Assert.Equal(OldUrl, edit.Saved!.BackgroundImageUrl);
        Assert.DoesNotContain(edit.Calls, x => x == "upload" || x.StartsWith("delete:"));
    }

    [Theory]
    [InlineData("blob:upload")]
    [InlineData("data:image/png;base64,AA")]
    [InlineData("C:\\image.png")]
    [InlineData("https://external.test/new.png")]
    [InlineData(OldUrl)]
    public async Task NonDurableUnmanagedOrCanonicalUploadResultStopsBeforeSave(string returnedUrl)
    {
        var flow = new Flow { UploadUrl = returnedUrl };
        Assert.True((await flow.Save(true, true)).ResponseCode < 0);
        Assert.Null(flow.Saved);
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
    }

    [Fact]
    public async Task SuccessWithInvalidCreateIdKeepsPotentiallyPersistedBackground()
    {
        var flow = new Flow { NewId = 0 };
        Assert.True((await flow.Save(false, true)).ResponseCode < 0);
        Assert.Equal(new[] { "upload", "save" }, flow.Calls);
    }

    [Theory]
    [InlineData("background.gif")]
    [InlineData("background.exe")]
    public async Task UnsupportedFilesStopBeforeUploadOrSave(string name)
    {
        var flow = new Flow();
        Assert.True((await flow.Save(false, true, fileName: name)).ResponseCode < 0);
        Assert.Empty(flow.Calls);
    }

    [Theory]
    [InlineData("background.png")]
    [InlineData("background.jpg")]
    [InlineData("background.jpeg")]
    [InlineData("background.svg")]
    [InlineData("background.webp")]
    public async Task SupportedFilesKeepSuccessfulUploadFlow(string name)
    {
        var flow = new Flow();
        Assert.True((await flow.Save(false, true, fileName: name)).ResponseCode > 0);
        Assert.Equal(new[] { "upload", "save", "import" }, flow.Calls);
    }

    [Theory]
    [InlineData(false, "success")]
    [InlineData(true, "success")]
    [InlineData(false, "seat-failure")]
    [InlineData(true, "seat-failure")]
    [InlineData(false, "ambiguous")]
    [InlineData(true, "ambiguous")]
    public async Task WebpBackgroundPreservesReplacementAndPersistenceSafety(bool edit, string outcome)
    {
        var uploaded = Root + "CMS-Editor/new.webp";
        var flow = new Flow
        {
            CanonicalUrl = Root + "CMS-Editor/old.webp", UploadUrl = uploaded,
            ImportCode = outcome == "seat-failure" ? -1 : 1,
            ThrowTransport = outcome == "ambiguous", ReconciliationUrl = uploaded
        };
        var result = await flow.Save(edit, true, fileName: "background.webp");
        Assert.Equal(outcome == "success", result.ResponseCode > 0);
        Assert.Equal(uploaded, flow.Saved!.BackgroundImageUrl);
        Assert.DoesNotContain("delete:" + uploaded, flow.Calls);
        Assert.True(flow.Calls.IndexOf("upload") < flow.Calls.IndexOf("save"));
    }

    [Fact]
    public async Task UnchangedWebpBackgroundKeepsCanonicalReferenceWithoutMediaOperations()
    {
        var flow = new Flow { CanonicalUrl = Root + "CMS-Editor/persisted.webp" };
        Assert.True((await flow.Save(true, false)).ResponseCode > 0);
        Assert.Equal(flow.CanonicalUrl, flow.Saved!.BackgroundImageUrl);
        Assert.DoesNotContain(flow.Calls, call => call == "upload" || call.StartsWith("delete:"));
    }

    [Fact]
    public async Task SvgCreatePersistsManagedUrlAndUnchangedEditDoesNotUploadOrDelete()
    {
        var svgUrl = Root + "CMS-Editor/background.svg";
        var create = new Flow { UploadUrl = svgUrl };
        Assert.True((await create.Save(false, true, fileName: "background.svg")).ResponseCode > 0);
        Assert.Equal(svgUrl, create.Saved!.BackgroundImageUrl);
        var edit = new Flow { CanonicalUrl = svgUrl };
        Assert.True((await edit.Save(true, false, submittedUrl: "blob:ignored")).ResponseCode > 0);
        Assert.Equal(svgUrl, edit.Saved!.BackgroundImageUrl);
        Assert.DoesNotContain(edit.Calls, x => x == "upload" || x.StartsWith("delete:"));
    }

    [Theory]
    [InlineData(OldUrl, Root + "CMS-Editor/new.svg", "new.svg")]
    [InlineData(Root + "CMS-Editor/old.svg", NewUrl, "new.png")]
    public async Task SvgReplacementsDeleteObsoleteBackgroundAfterReadback(string oldUrl, string newUrl, string fileName)
    {
        var flow = new Flow { CanonicalUrl = oldUrl, UploadUrl = newUrl };
        Assert.True((await flow.Save(true, true, fileName: fileName)).ResponseCode > 0);
        Assert.Equal(newUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal(new[] { "canonical-cms-read", "upload", "canonical-service-read", "save", "background-readback", "delete:" + flow.CanonicalUrl, "import" }, flow.Calls);
    }

    [Fact]
    public async Task SvgWithIncorrectMimeStopsBeforeUploadOrSave()
    {
        var flow = new Flow();
        var result = await flow.Controller.HallManage_Insert(new HallManageInsert_Req
        {
            BackgroundImage = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "BackgroundImage", "background.svg")
            { Headers = new HeaderDictionary(), ContentType = "image/png" }
        });
        Assert.True(Assert.IsAssignableFrom<DataResponsive>(result.Value).ResponseCode < 0);
        Assert.Empty(flow.Calls);
    }

    [Fact]
    public async Task BackgroundLargerThanTenMegabytesStopsBeforeUploadOrSave()
    {
        var flow = new Flow();
        var result = await flow.Controller.HallManage_Insert(new HallManageInsert_Req
        {
            BackgroundImage = new FormFile(Stream.Null, 0, 10 * 1024 * 1024 + 1, "BackgroundImage", "background.png")
        });
        Assert.True(Assert.IsAssignableFrom<DataResponsive>(result.Value).ResponseCode < 0);
        Assert.Empty(flow.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EditAmbiguousCanonicalNewKeepsUploadWithoutRetryingSave(bool unsettledWriter)
    {
        var flow = new Flow { SaveCode = -555, ThrowSave = unsettledWriter, ReconciliationUrl = NewUrl };
        Assert.True((await flow.Save(true, true)).ResponseCode < 0);
        Assert.Single(flow.Calls.Where(x => x == "save"));
        Assert.Single(flow.Calls.Where(x => x == "reconciliation-read"));
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
        Assert.DoesNotContain("import", flow.Calls);
        Assert.Contains("CANONICAL_EQUALS_NEW", flow.Logs);
        Assert.Contains("NEW_PERSISTED", flow.Logs);
    }

    [Theory]
    [InlineData(-555, false)]
    [InlineData(-8899, false)]
    [InlineData(-6699, false)]
    [InlineData(-555, true)]
    public async Task EditAmbiguousCanonicalOldRetainsNewAfterOneRead(int code, bool throws)
    {
        var flow = new Flow { SaveCode = code, ThrowSave = throws };
        Assert.Equal(throws ? EResponseCode.EXCEPTION.Id : code, (await flow.Save(true, true)).ResponseCode);
        Assert.Equal(new[] { "canonical-cms-read", "upload", "canonical-service-read", "save", "reconciliation-read" }, flow.Calls);
        Assert.DoesNotContain("delete:" + OldUrl, flow.Calls);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public async Task EditAmbiguousCanonicalDifferentBackgroundDoesNotProveAbandonment(int deleteCode)
    {
        var otherUrl = Root + "CMS-Editor/other.png";
        var flow = new Flow { SaveCode = -555, ReconciliationUrl = otherUrl, DeleteCode = deleteCode };
        var result = await flow.Save(true, true);
        Assert.Equal(-555, result.ResponseCode);
        Assert.Equal("save-result", result.Description);
        Assert.Single(flow.Calls.Where(x => x == "reconciliation-read"));
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
        Assert.Single(flow.Calls.Where(x => x == "save"));
        Assert.Contains("CANONICAL_DIFFERS_FROM_NEW", flow.Logs);
        Assert.Contains("NEW_PERSISTENCE_UNKNOWN", flow.Logs);
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("ambiguous")]
    [InlineData("missing-data")]
    [InlineData("missing-detail")]
    [InlineData("wrong-hall")]
    [InlineData("missing-background")]
    [InlineData("external-background")]
    [InlineData("signed-background")]
    [InlineData("throw")]
    public async Task UnresolvedCanonicalReadKeepsUploadAndLogsSafeContext(string condition)
    {
        var flow = new Flow { SaveCode = -555 };
        switch (condition)
        {
            case "failed": flow.ReconciliationCode = -8899; break;
            case "ambiguous": flow.ReconciliationCode = 0; break;
            case "missing-data": flow.MissingReconciliationData = true; break;
            case "missing-detail": flow.ReconciliationHallId = null; break;
            case "wrong-hall": flow.ReconciliationHallId = 99; break;
            case "missing-background": flow.ReconciliationUrl = null; break;
            case "external-background": flow.ReconciliationUrl = "https://external.test/old.png"; break;
            case "signed-background": flow.ReconciliationUrl = OldUrl + "?auth=do-not-log"; break;
            case "throw": flow.ThrowReconciliation = true; break;
        }
        Assert.Equal(-555, (await flow.Save(true, true)).ResponseCode);
        Assert.Single(flow.Calls.Where(x => x == "reconciliation-read"));
        Assert.DoesNotContain(flow.Calls, x => x.StartsWith("delete:"));
        var logLine = Assert.Single(flow.Logs.Split('\n').Where(x => x.Contains("\"Reason\":\"AMBIGUOUS_SAVE_RECONCILIATION_FAILED\"")));
        var entry = Newtonsoft.Json.Linq.JObject.Parse(logLine[logLine.IndexOf('{')..]);
        Assert.Equal(42, (int)entry["HallId"]!);
        Assert.Equal("RECONCILIATION", (string?)entry["Stage"]);
        Assert.Equal("NEW_PERSISTENCE_UNKNOWN", (string?)entry["Ownership"]);
        Assert.Equal("CMS-Editor/new.png", (string?)entry["ManagedPath"]);
        Assert.DoesNotContain("do-not-log", logLine);
        Assert.DoesNotContain("sensitive query", logLine);
    }

    [Fact]
    public async Task CreateAmbiguousHasNoUnsafeLookupAndLogsRetainedUpload()
    {
        var flow = new Flow { SaveCode = -555 };
        Assert.Equal(-555, (await flow.Save(false, true)).ResponseCode);
        Assert.Equal(new[] { "upload", "save" }, flow.Calls);
        Assert.Contains("AMBIGUOUS_CREATE_UPLOAD_RETAINED", flow.Logs);
        Assert.Contains("NO_AUTHORITATIVE_HALL_ID", flow.Logs);
        Assert.Contains("NEW_PERSISTENCE_UNKNOWN", flow.Logs);
    }

    [Fact]
    public async Task CreateMissingResponseRetainsUploadWithoutLookup()
    {
        var flow = new Flow { MissingSaveResponse = true };
        Assert.True((await flow.Save(false, true)).ResponseCode < 0);
        Assert.Equal(new[] { "upload", "save", "import" }, flow.Calls);
        Assert.Contains("AMBIGUOUS_CREATE_UPLOAD_RETAINED", flow.Logs);
        Assert.Contains("NEW_PERSISTENCE_UNKNOWN", flow.Logs);
    }

    [Theory]
    [InlineData(false, NewUrl, false)]
    [InlineData(true, NewUrl, false)]
    [InlineData(false, OldUrl, false)]
    [InlineData(true, OldUrl, false)]
    public async Task MissingFinalApiResponseUsesOneCanonicalRead(bool missingResponse, string canonicalUrl, bool cleanup)
    {
        var flow = new Flow { ThrowTransport = !missingResponse, MissingSaveResponse = missingResponse, ReconciliationUrl = canonicalUrl };
        Assert.True((await flow.Save(true, true)).ResponseCode < 0);
        Assert.Single(flow.Calls.Where(x => x == "reconciliation-read"));
        Assert.Equal(cleanup ? 1 : 0, flow.Calls.Count(x => x == "delete:" + NewUrl));
        Assert.Single(flow.Calls.Where(x => x == "save"));
    }

    [Fact]
    public async Task DiagnosticMetadataFailureDoesNotChangeAmbiguousCreateOutcome()
    {
        var flow = new Flow { SaveCode = -555 };
        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(x => x["ImageUrlOptions:ImageRootUrl"]).Returns(() =>
        {
            if (flow.Calls.LastOrDefault() == "save")
            {
                throw new InvalidOperationException("diagnostic metadata failed");
            }
            return Root;
        });
        var controller = new CMS.Controllers.SystemManageController(new Mock<IUsersLogDAO>().Object,
            flow.Client.Object, null!, configuration.Object, flow.Media.Object);
        var result = Assert.IsAssignableFrom<ResponseData>((await controller.HallManage_Insert(new HallManageInsert_Req
        {
            VenueId = 7, HallName = "Hall", Scale = "350 chỗ", Capacity = 350, SeatTypesJson = "[]", SeatsJson = "[]",
            BackgroundImage = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "BackgroundImage", "background.png")
        })).Value);
        Assert.Equal(-555, result.ResponseCode);
        Assert.Equal("save-result", result.Description);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.Equal(new[] { "upload", "save" }, flow.Calls);
        configuration.VerifyGet(x => x["ImageUrlOptions:ImageRootUrl"], Times.Exactly(2));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task TransientCleanupFailureRetainsOriginalRejectionAndLogsObjectContext(bool inputRejected, bool throws)
    {
        var flow = new Flow { VenueId = inputRejected ? 0 : 7, SaveCode = -6, DeleteCode = -1, ThrowDelete = throws };
        var result = await flow.Save(true, true);
        Assert.Equal(inputRejected ? EResponseCode.INPUT_EMPTY_OR_INVALID.Id : -6, result.ResponseCode);
        Assert.Equal(inputRejected ? EResponseCode.INPUT_EMPTY_OR_INVALID.Name : "save-result", result.Description);
        Assert.Single(flow.Calls.Where(x => x == "delete:" + NewUrl));
        Assert.DoesNotContain("reconciliation-read", flow.Calls);
        Assert.Contains("TRANSIENT_MEDIA_DELETE_FAILED", flow.Logs);
        Assert.Contains("NEW_TRANSIENT", flow.Logs);
        Assert.Contains("CMS-Editor/new.png", flow.Logs);
    }

    [Fact]
    public async Task CanonicalEqualsUnchangedUrlIsNotDestructivelyDeleted()
    {
        var flow = new Flow { CanonicalUrl = NewUrl };
        Assert.True((await flow.Save(true, false)).ResponseCode > 0);
        Assert.Equal(NewUrl, flow.Saved!.BackgroundImageUrl);
        Assert.DoesNotContain(flow.Calls, x => x == "upload" || x == "reconciliation-read" || x.StartsWith("delete:"));
    }
}
