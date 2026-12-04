using APIClient.Ticket.CDN.IAPIClient;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;
using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using ClosedXML.Excel;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OfficeOpenXml;
using OpenTelemetry.Trace;
using System.Data;
using System.Drawing;
using System.Globalization;
using static APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;
using static Pipelines.Sockets.Unofficial.SocketConnection;
using Request = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin;

namespace CMS.Controllers
{
    public class SystemManageController : Controller
    {
        private readonly IMediaClient? _mediaClient;
        private readonly IUsersLogDAO _usersLogDAO;
        private readonly ISystemManageClient _systemManageClient;
        private readonly IOptionsMonitor<ImageUrlOptions> _imageUrlOptionsMonitor;
        private readonly IConfiguration _configuration;

        public SystemManageController(
            IUsersLogDAO usersLogDAO,
            ISystemManageClient systemManageClient,
            IOptionsMonitor<ImageUrlOptions> imageUrlOptionsMonitor,
            IConfiguration configuration,
            IMediaClient? mediaClient = null)
        {
            _usersLogDAO = usersLogDAO;
            _systemManageClient = systemManageClient;
            _imageUrlOptionsMonitor = imageUrlOptionsMonitor;
            _configuration = configuration;
            _mediaClient = mediaClient;
        }

        #region Sơ đồ rạp
        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        public IActionResult HallManage()
        {
            return View();
        }

        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        public async Task<IActionResult> HallManage_Partial(string keyWord, string status, int pageIndex, int pageSize, int venueId = 0, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var response = new Response.HallManageGetList();
            if (ModelState[nameof(fromDate)]?.Errors.Count > 0 || ModelState[nameof(toDate)]?.Errors.Count > 0 || fromDate > toDate)
            {
                ViewBag.ErrorMessage = "Khoảng thời gian không hợp lệ. Từ ngày không được sau đến ngày.";
                return PartialView(response);
            }
            try
            {
                var requestData = new Request.HallManageGetList
                {
                    Keyword = keyWord,
                    VenueId = venueId,
                    Status = status,
                    FromDate = fromDate,
                    ToDate = toDate,
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 10 : pageSize
                };

                var result = await _systemManageClient.HallManage_GetListResponse(requestData);
                if (result.ResponseCode <= 0)
                {
                    ViewBag.ErrorMessage = string.IsNullOrWhiteSpace(result.Description) ? EResponseCode.FAIL.Name : result.Description;
                    ViewBag.ResponseCode = result.ResponseCode;
                }
                else
                {
                    response = result.Data ?? response;
                }
                ViewBag.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
                ViewBag.PageSize = pageSize <= 0 ? 10 : pageSize;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.ErrorMessage = EResponseCode.EXCEPTION.Name;
                ViewBag.ResponseCode = EResponseCode.EXCEPTION.Id;
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> HallManage_Info(int hallID, int type, [FromServices] IVenueClient venueClient)
        {
            if (type < 1 || type > 3 || (type == 1 && hallID != 0) || (type != 1 && hallID <= 0))
            {
                return BadRequest();
            }
            if ((type == 1 && !IdentityHelper.Permission.IsInsert) || (type == 2 && !IdentityHelper.Permission.IsUpdate))
            {
                return Forbid();
            }

            var response = new Response.HallManageGetByID();
            try
            {
                ViewData["ViewType"] = type;

                if (hallID > 0)
                {
                    var request = new Request.HallManageGetByID
                    {
                        HallID = hallID
                    };

                    var result = await _systemManageClient.HallManage_GetByIdResponse(request);
                    if (result.ResponseCode <= 0)
                    {
                        return BadRequest(result);
                    }
                    response = result.Data;
                    if (response?.HallManageDetail == null)
                    {
                        return NotFound();
                    }
                    var detail = response.HallManageDetail;
                    var canEdit = detail.AllowedActions != null
                        ? detail.AllowedActions.Split(',').Any(action => action.Trim().Equals("EDIT", StringComparison.OrdinalIgnoreCase))
                        : detail.DisplayStatus == "UNUSED" || detail.DisplayStatus == "CHUA_SD";
                    if (type == 2 && !canEdit)
                    {
                        return BadRequest();
                    }
                }
                var venues = await venueClient.GetDropdown();
                ViewBag.Venues = venues.Data ?? new List<APIClient.Ticket.Admin.Models.VenueDropdownItem>();
                ViewBag.VenueLoadFailed = venues.ResponseCode != 1;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return StatusCode(502);
            }
            return PartialView(response);
        }

        [HttpGet]
        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        public async Task<IActionResult> HallManage_MetadataLocal(int hallId)
        {
            if (!_configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            if (hallId <= 0)
            {
                return BadRequest();
            }
            var result = await _systemManageClient.HallManage_GetByIdResponse(new Request.HallManageGetByID { HallID = hallId });
            if (result.ResponseCode != 1 || result.Data?.HallManageDetail == null)
            {
                return StatusCode(502, result);
            }
            var hall = result.Data.HallManageDetail;
            return Json(new DataResponsive<APIClient.Ticket.Admin.Models.HallMetadataRequest>().returnData(
                new APIClient.Ticket.Admin.Models.HallMetadataRequest { HallId = hall.HallId, HallName = hall.HallName, Note = hall.Note }, 1));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        [AllowPermission("HallManage", UserPermission.IsUpdate)]
        public async Task<IActionResult> HallManage_UpdateMetadataLocal(APIClient.Ticket.Admin.Models.HallMetadataRequest request)
        {
            if (!_configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }
            var result = await _systemManageClient.HallManage_UpdateMetadataLocal(new APIClient.Ticket.Admin.Models.HallMetadataRequest
            {
                HallId = request.HallId,
                HallName = request.HallName,
                Note = request.Note,
                UpdatedBy = IdentityHelper.Username
            });
            if (result.ResponseCode == 1)
            {
                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP(),
                    Description = $"Tài khoản {IdentityHelper.Username} cập nhật tên/ghi chú rạp {request.HallId} thành công"
                });
            }
            return Json(result);
        }

        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> HallManage_DownloadTemplate(int hallId = 0)
        {
            try
            {
                var seats = new List<Response.SeatMapViewDto>();
                if (hallId > 0)
                {
                    var response = await _systemManageClient.Hall_GetSeatMapResponse(new Request.HallGetSeatMap
                    {
                        HallID = hallId
                    });
                    if (response.ResponseCode <= 0)
                    {
                        return BadRequest(response);
                    }
                    seats = response.Data?.SeatMapViews ?? new List<Response.SeatMapViewDto>();
                }

                using var workbook = new XLWorkbook();
                var worksheet = workbook.Worksheets.Add("DanhSachGhe");
                var headers = new[]
                {
                    "STT", "Hàng ghế", "Vị trí ghế", "Loại ghế",
                    "Tọa độ X", "Tọa độ Y", "Chiều rộng ghế", "Chiều cao ghế"
                };

                for (var column = 0; column < headers.Length; column++)
                {
                    worksheet.Cell(1, column + 1).Value = headers[column];
                }

                var headerRange = worksheet.Range(1, 1, 1, headers.Length);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Font.FontColor = XLColor.White;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#007BFF");
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                worksheet.SheetView.FreezeRows(1);
                worksheet.Column(1).Width = 10;
                worksheet.Columns(2, 3).Width = 14;
                worksheet.Column(4).Width = 24;
                worksheet.Columns(5, 8).Width = 16;

                for (var index = 0; index < seats.Count; index++)
                {
                    var row = index + 2;
                    var seat = seats[index];
                    worksheet.Cell(row, 1).Value = index + 1;
                    worksheet.Cell(row, 2).Value = seat.RowName;
                    worksheet.Cell(row, 3).Value = seat.SeatNumber;
                    worksheet.Cell(row, 4).Value = seat.SeatType;
                    worksheet.Cell(row, 5).Value = seat.Pos_X;
                    worksheet.Cell(row, 6).Value = seat.Pos_Y;
                    worksheet.Cell(row, 7).Value = seat.Width;
                    worksheet.Cell(row, 8).Value = seat.Height;
                }

                if (seats.Count > 0)
                {
                    worksheet.Range(1, 1, seats.Count + 1, headers.Length).SetAutoFilter();
                }

                var guide = workbook.Worksheets.Add("HuongDan");
                guide.Cell("A1").Value = "Hướng dẫn nhập sơ đồ ghế";
                guide.Cell("A1").Style.Font.Bold = true;
                guide.Cell("A1").Style.Font.FontSize = 14;
                guide.Cell("A3").Value = "Mỗi dòng trong sheet DanhSachGhe tương ứng một ghế.";
                guide.Cell("A4").Value = "Hàng ghế, Vị trí ghế và Loại ghế là bắt buộc; loại ghế phải trùng với loại đã khai báo trên giao diện.";
                guide.Cell("A5").Value = "Tọa độ và kích thước có thể để trống; hệ thống sẽ tự sắp xếp ghế trên sơ đồ.";
                guide.Column(1).Width = 110;

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var fileName = seats.Count > 0
                    ? $"So_Do_Ghe_Rap_{hallId}_{DateTime.Now:yyyyMMddHHmmss}.xlsx"
                    : "Mau_Import_So_Do_Ghe.xlsx";
                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return BadRequest("Không thể tạo file mẫu sơ đồ ghế.");
            }
        }

        [HttpGet]
        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        public async Task<IActionResult> ExportToExcel(int hallId)
        {
            try
            {

                var requestData = new Request.HallGetSeatMap
                {
                    HallID = hallId
                };
                var result = await _systemManageClient.Hall_GetSeatMapResponse(requestData);
                if (result.ResponseCode <= 0)
                {
                    return Json(new { success = false, ResponseCode = result.ResponseCode, message = result.Description });
                }
                var responseData = result.Data;

                if (responseData == null || responseData.SeatMapViews.Count == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy dữ liệu sơ đồ ghế để xuất file Excel!"
                    });
                }

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("DanhSachGhe");
                    var currentRow = 1;


                    worksheet.Cell(currentRow, 1).Value = "STT";
                    worksheet.Cell(currentRow, 2).Value = "Hàng ghế";
                    worksheet.Cell(currentRow, 3).Value = "Vị trí ghế";
                    worksheet.Cell(currentRow, 4).Value = "Loại ghế";
                    worksheet.Cell(currentRow, 5).Value = "Tọa độ X";
                    worksheet.Cell(currentRow, 6).Value = "Tọa độ Y";
                    worksheet.Cell(currentRow, 7).Value = "Chiều rộng ghế";
                    worksheet.Cell(currentRow, 8).Value = "Chiều cao ghế";

                    worksheet.Column(1).Width = 10;
                    worksheet.Column(2).Width = 10;
                    worksheet.Column(3).Width = 10;
                    worksheet.Column(4).Width = 25;
                    worksheet.Column(5).Width = 10;
                    worksheet.Column(6).Width = 10;
                    worksheet.Column(7).Width = 10;
                    worksheet.Column(8).Width = 10;

                    var headerRange = worksheet.Range(1, 1, 1, 8);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                    int stt = 1;
                    foreach (var item in responseData.SeatMapViews)
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = stt++;
                        worksheet.Cell(currentRow, 2).Value = item.RowName;
                        worksheet.Cell(currentRow, 3).Value = item.SeatNumber;
                        worksheet.Cell(currentRow, 4).Value = item.SeatType;
                        worksheet.Cell(currentRow, 5).Value = item.Pos_X;
                        worksheet.Cell(currentRow, 6).Value = item.Pos_Y;
                        worksheet.Cell(currentRow, 7).Value = item.Width;
                        worksheet.Cell(currentRow, 8).Value = item.Height;
                    }

                    worksheet.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();

                        string fileName = $"Danh_Sach_Ghe_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return BadRequest("Đã xảy ra lỗi khi xuất file Excel.");
            }
        }

        [Authorize]
        [AllowPermission("HallManage", UserPermission.IsRead)]
        [HttpPost]
        public IActionResult HallManage_ImportExcel(IFormFile fileImport)
        {
            var localOperations = _configuration.GetValue<bool>("Ticket:Local:Enabled");
            try
            {
                if (fileImport == null || fileImport.Length == 0)
                {
                    return Json(new { success = false, message = "File không hợp lệ hoặc trống." });
                }

                var extension = Path.GetExtension(fileImport.FileName).ToLower();
                if (extension != ".xlsx" && extension != ".xls")
                {
                    return Json(new { success = false, message = "Định dạng file không hỗ trợ." });
                }
                if (localOperations && (extension != ".xlsx" || fileImport.Length > 10 * 1024 * 1024))
                {
                    return Json(new { success = false, message = "Vui lòng dùng file XLSX không quá 10MB; chuyển file XLS sang XLSX trước khi nhập." });
                }

                var listGhe = new List<SeatViewModel>();
                var duplicateChecker = new HashSet<string>(); // Lưu trữ cặp Row-Position để check trùng

                ExcelPackage.License.SetNonCommercialPersonal("ExportHallManage");

                using (var stream = new MemoryStream())
                {
                    fileImport.CopyTo(stream);
                    using (var package = new ExcelPackage(stream))
                    {
                        var worksheet = package.Workbook.Worksheets.FirstOrDefault();
                        if (worksheet == null || worksheet.Dimension == null)
                        {
                            return Json(new { success = false, message = "File trống." });
                        }

                        var rowCount = worksheet.Dimension.Rows;
                        if (localOperations && (rowCount > 10001 || worksheet.Dimension.Columns < 8
                            || Enumerable.Range(1, 8).Any(column => string.IsNullOrWhiteSpace(worksheet.Cells[1, column].Text))))
                        {
                            return Json(new { success = false, message = "File phải có đủ 8 cột theo mẫu và không quá 10.000 ghế." });
                        }

                        for (int row = 2; row <= rowCount; row++)
                        {
                            var sttRaw = worksheet.Cells[row, 1].Value;
                            var rowValue = worksheet.Cells[row, 2].Value?.ToString()?.Trim();
                            var posValue = worksheet.Cells[row, 3].Value?.ToString()?.Trim();
                            var typeValue = worksheet.Cells[row, 4].Value?.ToString()?.Trim();
                            var x = worksheet.Cells[row, 5].Value?.ToString()?.Trim();
                            var y = worksheet.Cells[row, 6].Value?.ToString()?.Trim();
                            var w = worksheet.Cells[row, 7].Value?.ToString()?.Trim();
                            var h = worksheet.Cells[row, 8].Value?.ToString()?.Trim();

                            if (string.IsNullOrEmpty(rowValue) && string.IsNullOrEmpty(posValue))
                            {
                                continue;
                            }

                            _ = int.TryParse(x, out var posX);
                            _ = int.TryParse(y, out var posY);
                            _ = int.TryParse(w, out var width);
                            _ = int.TryParse(h, out var height);
                            if (localOperations)
                            {
                                if (string.IsNullOrWhiteSpace(rowValue) || rowValue.Length > 5
                                    || !int.TryParse(posValue, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0
                                    || string.IsNullOrWhiteSpace(typeValue) || typeValue.Length > 50)
                                {
                                    return Json(new { success = false, message = $"Hàng {row}: hàng ghế, số ghế hoặc loại ghế không hợp lệ." });
                                }
                                if ((!string.IsNullOrWhiteSpace(x) && !int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out posX))
                                    || (!string.IsNullOrWhiteSpace(y) && !int.TryParse(y, NumberStyles.Integer, CultureInfo.InvariantCulture, out posY))
                                    || (!string.IsNullOrWhiteSpace(w) && (!int.TryParse(w, NumberStyles.Integer, CultureInfo.InvariantCulture, out width) || width <= 0))
                                    || (!string.IsNullOrWhiteSpace(h) && (!int.TryParse(h, NumberStyles.Integer, CultureInfo.InvariantCulture, out height) || height <= 0)))
                                {
                                    return Json(new { success = false, message = $"Hàng {row}: tọa độ phải là số nguyên, kích thước phải là số nguyên dương." });
                                }
                            }

                            var seat = new SeatViewModel
                            {
                                STT = (sttRaw != null && int.TryParse(sttRaw.ToString(), out int s)) ? s : row - 1,
                                Row = rowValue ?? string.Empty,
                                Positon = posValue ?? string.Empty,
                                SeatType = typeValue ?? string.Empty,
                                Pos_X = posX,
                                Pos_Y = posY,
                                Width = width > 0 ? width : 17,
                                Height = height > 0 ? height : 17,
                                IsDuplicate = false
                            };

                            if (!string.IsNullOrEmpty(rowValue) && !string.IsNullOrEmpty(posValue))
                            {
                                string key = $"{rowValue.ToUpper()}-{posValue.ToUpper()}";
                                if (duplicateChecker.Contains(key))
                                {
                                    seat.IsDuplicate = true;
                                    seat.ErrorMessage = "Trùng vị trí ghế";
                                }
                                else
                                {
                                    duplicateChecker.Add(key);
                                }
                            }

                            listGhe.Add(seat);
                        }
                    }
                }

                return Json(new { success = true, data = listGhe });
            }
            catch (Exception ex)
            {
                if (localOperations)
                {
                    NLogLogger.PublishException(ex);
                    return Json(new { success = false, message = "Không đọc được file XLSX. Vui lòng dùng đúng mẫu và kiểm tra nội dung file." });
                }
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        [AllowPermission("HallManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> HallManage_Insert(HallManageInsert_Req req)
        {
            var responseData = new ResponseData();
            string? uploadedBackgroundUrl = null;
            string? backgroundHash = null;
            var atomicReplayHallId = 0;
            var saveStarted = false;
            var metadataDefinitelyNotPersisted = false;
            var metadataSaveAmbiguous = false;
            try
            {
                if (!ModelState.IsValid)
                {

                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => $"{e.Message}"));
                    return Json(responseData);
                }

                if (_configuration.GetValue<bool>("Ticket:Local:Enabled")
                    && (!Guid.TryParse(req.SaveKey, out _) || string.IsNullOrWhiteSpace(req.CoordinatesJson)))
                {
                    return Json(new ResponseData { ResponseCode = -60, Description = "Thiếu mã lưu hoặc tọa độ ghế. Vui lòng mở lại rạp." });
                }
                // Chỉ dùng ảnh đã đọc từ máy chủ hoặc ảnh vừa tải, không tin URL ẩn trong form.
                if (req.BackgroundImage != null)
                {
                    if (_configuration.GetValue<bool>("Ticket:Local:Enabled"))
                    {
                        await using var backgroundStream = req.BackgroundImage.OpenReadStream();
                        backgroundHash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(backgroundStream));
                    }
                    var upload = await UploadHallBackground(req.BackgroundImage, null);
                    if (upload.ResponseCode <= 0)
                    {
                        return Json(upload);
                    }
                    uploadedBackgroundUrl = upload.Extend;
                }

                var requestData = new Request.HallManageInsert
                {
                    SaveKey = req.SaveKey,
                    CoordinatesJson = req.CoordinatesJson,
                    BackgroundHash = backgroundHash,
                    VenueId = req.VenueId,
                    HallName = req.HallName,
                    Capacity = req.Capacity,
                    Scale = req.Scale,
                    BackgroundImageUrl = uploadedBackgroundUrl,
                    SeatTypesJson = req.SeatTypesJson,
                    SeatsJson = req.SeatsJson,
                    Note = req.Note,
                    CreatedBy = IdentityHelper.Username
                };

                saveStarted = true;
                metadataSaveAmbiguous = true;
                var response = await _systemManageClient.HallManage_Insert(requestData);
                metadataSaveAmbiguous = response == null || response.ResponseCode <= 0
                    && (response.Extend == "HALL_METADATA_AMBIGUOUS" || response.Extend == "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                metadataDefinitelyNotPersisted = response?.ResponseCode <= 0
                    && (response.Extend == "HALL_METADATA_NOT_PERSISTED" || response.Extend == "HALL_METADATA_INPUT_REJECTED" || response.Extend == "HALL_ATOMIC_REQUEST_CONFLICT");
                if (response?.ResponseCode > 0 && response.Extend == "HALL_ATOMIC_REPLAY")
                {
                    atomicReplayHallId = response.Data?.NewHallID ?? 0;
                }
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                responseData.Extend = response.ResponseCode > 0 ? response.Data?.NewHallID.ToString() : response.Extend;
                if (response.ResponseCode > 0 && response.Extend != "HALL_ATOMIC_REPLAY")
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} Tạo rạp " + req.HallName + " thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
            finally
            {
                if (uploadedBackgroundUrl != null && atomicReplayHallId > 0)
                {
                    await ReconcileReplayedHallBackground(atomicReplayHallId, uploadedBackgroundUrl);
                }
                else if (uploadedBackgroundUrl != null && (!saveStarted || metadataDefinitelyNotPersisted))
                {
                    await CleanupTransientHallBackground(uploadedBackgroundUrl);
                }
                else if (uploadedBackgroundUrl != null && metadataSaveAmbiguous)
                {
                    LogHallBackgroundRisk(0, "SAVE_OUTCOME_UNAVAILABLE", "AMBIGUOUS_CREATE_UPLOAD_RETAINED",
                        uploadedBackgroundUrl, "NO_AUTHORITATIVE_HALL_ID");
                }
            }
        }

        [AllowPermission("HallManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> HallManage_Update(HallManageUpdate_Req req)
        {
            var responseData = new ResponseData();
            string? uploadedBackgroundUrl = null;
            string? backgroundHash = null;
            var atomicReplay = false;
            var saveStarted = false;
            var metadataDefinitelyNotPersisted = false;
            var metadataSaveAmbiguous = false;
            try
            {
                if (!ModelState.IsValid)
                {

                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => $"{e.Message}"));
                    return Json(responseData);
                }

                if (_configuration.GetValue<bool>("Ticket:Local:Enabled")
                    && (!Guid.TryParse(req.SaveKey, out _) || string.IsNullOrWhiteSpace(req.CoordinatesJson)))
                {
                    return Json(new ResponseData { ResponseCode = -60, Description = "Thiếu mã lưu hoặc tọa độ ghế. Vui lòng mở lại rạp." });
                }
                // Chỉ dùng ảnh đã đọc từ máy chủ hoặc ảnh vừa tải, không tin URL ẩn trong form.
                if (req.BackgroundImage != null)
                {
                    if (_configuration.GetValue<bool>("Ticket:Local:Enabled"))
                    {
                        await using var backgroundStream = req.BackgroundImage.OpenReadStream();
                        backgroundHash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(backgroundStream));
                    }
                    var canonical = await _systemManageClient.HallManage_GetByIdResponse(new Request.HallManageGetByID { HallID = req.HallID });
                    if (canonical == null || canonical.ResponseCode <= 0 || canonical.Data?.HallManageDetail?.HallId != req.HallID)
                    {
                        return Json(new DataResponsive().returnData(canonical?.ResponseCode > 0 ? EResponseCode.FAIL.Id : canonical?.ResponseCode ?? EResponseCode.EXCEPTION.Id,
                            canonical?.Description ?? "Không thể đọc ảnh nền đã lưu. Chưa lưu rạp."));
                    }
                    var upload = await UploadHallBackground(req.BackgroundImage, canonical.Data.HallManageDetail.BackgroundImageUrl);
                    if (upload.ResponseCode <= 0)
                    {
                        return Json(upload);
                    }
                    uploadedBackgroundUrl = upload.Extend;
                }

                var requestData = new Request.HallManageUpdate
                {
                    SaveKey = req.SaveKey,
                    CoordinatesJson = req.CoordinatesJson,
                    BackgroundHash = backgroundHash,
                    SeatMapEditIntentJson = req.SeatMapEditIntentJson,
                    HallId = req.HallID,
                    VenueId = req.VenueId,
                    TempHallId = req.TempHallId,
                    HallName = req.HallName,
                    Capacity = req.Capacity,
                    Scale = req.Scale,
                    BackgroundImageUrl = uploadedBackgroundUrl,
                    SeatTypesJson = req.SeatTypesJson,
                    SeatsJson = req.SeatsJson,
                    Note = req.Note,
                    UpdatedBy = IdentityHelper.Username
                };

                saveStarted = true;
                metadataSaveAmbiguous = true;
                var response = await _systemManageClient.HallManage_Update(requestData);
                metadataSaveAmbiguous = response == null || response.ResponseCode <= 0
                    && (response.Extend == "HALL_METADATA_AMBIGUOUS" || response.Extend == "HALL_METADATA_AMBIGUOUS_UNSETTLED");
                metadataDefinitelyNotPersisted = response?.ResponseCode <= 0
                    && (response.Extend == "HALL_METADATA_NOT_PERSISTED" || response.Extend == "HALL_METADATA_INPUT_REJECTED" || response.Extend == "HALL_ATOMIC_REQUEST_CONFLICT");
                atomicReplay = response?.ResponseCode > 0 && response.Extend == "HALL_ATOMIC_REPLAY";
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                responseData.Extend = response.Extend;
                if (response.ResponseCode > 0 && response.Extend != "HALL_ATOMIC_REPLAY")
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} Sửa rạp " + req.HallName + " thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
            finally
            {
                if (uploadedBackgroundUrl != null && atomicReplay)
                {
                    await ReconcileReplayedHallBackground(req.HallID, uploadedBackgroundUrl);
                }
                else if (uploadedBackgroundUrl != null && (!saveStarted || metadataDefinitelyNotPersisted))
                {
                    await CleanupTransientHallBackground(uploadedBackgroundUrl, req.HallID);
                }
                else if (uploadedBackgroundUrl != null && metadataSaveAmbiguous && req.HallID > 0)
                {
                    await ReconcileAmbiguousHallBackground(req.HallID, uploadedBackgroundUrl);
                }
            }
        }

        private async Task ReconcileReplayedHallBackground(int hallId, string uploadedUrl)
        {
            try
            {
                var canonical = await _systemManageClient.HallManage_GetByIdResponse(new Request.HallManageGetByID { HallID = hallId });
                if (canonical?.ResponseCode <= 0 || canonical?.Data?.HallManageDetail?.HallId != hallId)
                {
                    LogHallBackgroundRisk(hallId, "REPLAY", "REPLAY_UPLOAD_RETAINED", uploadedUrl, "CANONICAL_READ_UNAVAILABLE");
                    return;
                }
                var root = _configuration["ImageUrlOptions:ImageRootUrl"];
                if (!ContentSecurity.TryGetMediaPath(uploadedUrl, root, out var uploadedPath)
                    || !uploadedPath.StartsWith("CMS-Editor/", StringComparison.Ordinal)
                    || !ContentSecurity.TryGetMediaPath(canonical.Data.HallManageDetail.BackgroundImageUrl, root, out var persistedPath))
                {
                    LogHallBackgroundRisk(hallId, "REPLAY", "REPLAY_UPLOAD_RETAINED", uploadedUrl, "CANONICAL_PATH_UNAVAILABLE");
                    return;
                }
                if (uploadedPath != persistedPath)
                {
                    // The upload has a new server-generated UUID; the committed replay did not reference it.
                    await CleanupTransientHallBackground(uploadedUrl, hallId, "ATOMIC_REPLAY_UPLOAD_NOT_REFERENCED");
                }
            }
            catch (Exception ex)
            {
                LogHallBackgroundRisk(hallId, "REPLAY", "REPLAY_UPLOAD_RETAINED", uploadedUrl, "CANONICAL_READ_FAILED", errorType: ex.GetType().Name);
            }
        }

        /// <summary>
        /// Khi chưa rõ kết quả lưu, đọc lại để ghi nhận trạng thái; giữ ảnh mới khi chưa xác minh an toàn tham chiếu.
        /// </summary>
        private async Task ReconcileAmbiguousHallBackground(int hallId, string uploadedUrl)
        {
            try
            {
                var root = _configuration["ImageUrlOptions:ImageRootUrl"];
                if (!ContentSecurity.TryGetMediaPath(uploadedUrl, root, out var uploadedPath)
                    || !uploadedPath.StartsWith("CMS-Editor/", StringComparison.Ordinal))
                {
                    LogHallBackgroundRisk(hallId, "RECONCILIATION", "AMBIGUOUS_SAVE_RECONCILIATION_FAILED",
                        uploadedUrl, "UNUSABLE_UPLOAD");
                    return;
                }
                var canonical = await _systemManageClient.HallManage_GetByIdResponse(new Request.HallManageGetByID { HallID = hallId });
                var detail = canonical?.Data?.HallManageDetail;
                if (canonical?.ResponseCode != EResponseCode.SUCCESS.Id || detail?.HallId != hallId
                    || !ContentSecurity.TryGetMediaPath(detail.BackgroundImageUrl, root, out var currentPath))
                {
                    LogHallBackgroundRisk(hallId, "RECONCILIATION", "AMBIGUOUS_SAVE_RECONCILIATION_FAILED",
                        uploadedUrl, "CANONICAL_READ_UNUSABLE", canonical?.ResponseCode);
                    return;
                }
                if (uploadedPath == currentPath)
                {
                    LogHallBackgroundRisk(hallId, "RECONCILIATION", "AMBIGUOUS_SAVE_RECONCILED",
                        uploadedUrl, "CANONICAL_EQUALS_NEW");
                    return;
                }
                LogHallBackgroundRisk(hallId, "RECONCILIATION", "AMBIGUOUS_UPLOAD_RETAINED",
                    uploadedUrl, "CANONICAL_DIFFERS_FROM_NEW");
            }
            catch (Exception ex)
            {
                LogHallBackgroundRisk(hallId, "RECONCILIATION", "AMBIGUOUS_SAVE_RECONCILIATION_FAILED",
                    uploadedUrl, "CANONICAL_READ_FAILED", errorType: ex.GetType().Name);
            }
        }

        private void LogHallBackgroundRisk(int hallId, string stage, string reason, string uploadedUrl,
            string reconciliation, int? responseCode = null, string? errorType = null)
        {
            try
            {
                ContentSecurity.TryGetMediaPath(uploadedUrl, _configuration["ImageUrlOptions:ImageRootUrl"], out var path);
                NLogLogger.LogInfo(JsonConvert.SerializeObject(new
                {
                    Event = "C02_BACKGROUND_MEDIA", HallId = hallId > 0 ? (int?)hallId : null,
                    Stage = stage, Reason = reason, Ownership = reconciliation switch
                    {
                        "CANONICAL_EQUALS_NEW" => "NEW_PERSISTED",
                        "DEFINITE_NON_PERSISTENCE" => "NEW_TRANSIENT",
                        _ => "NEW_PERSISTENCE_UNKNOWN"
                    },
                    ManagedPath = string.IsNullOrEmpty(path) ? null : path,
                    Reconciliation = reconciliation, ResponseCode = responseCode, ErrorType = errorType
                }));
            }
            catch
            {
                // Lỗi ghi log không được đổi kết quả lưu hoặc thu hồi ảnh.
            }
        }

        /// <summary>
        /// Tải ảnh nền và kiểm tra đường dẫn trả về thuộc thư mục tải mới, khác ảnh đã lưu của rạp.
        /// </summary>
        private async Task<DataResponsive> UploadHallBackground(IFormFile file, string? canonicalOldUrl)
        {
            if (file.Length <= 0 || file.Length > 10 * 1024 * 1024
                || !new[] { ".png", ".jpg", ".jpeg", ".webp", ".svg" }.Contains(Path.GetExtension(file.FileName).ToLowerInvariant())
                || Path.GetExtension(file.FileName).Equals(".svg", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(file.ContentType?.Split(';')[0].Trim(), "image/svg+xml", StringComparison.OrdinalIgnoreCase))
            {
                return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng chọn ảnh PNG, JPG, JPEG, WebP tĩnh hoặc SVG không quá 10MB.");
            }
            try
            {
                var upload = await _mediaClient!.UploadImage(new MediaRequest.UploadImageRequestData
                {
                    AllowSvg = true,
                    File = file, FilePath = "CMS-Editor", FileName = Guid.NewGuid().ToString("N")
                });
                var root = _configuration["ImageUrlOptions:ImageRootUrl"];
                if (upload == null || upload.ResponseCode <= 0)
                {
                    return new DataResponsive().returnData(upload?.ResponseCode ?? EResponseCode.EXCEPTION.Id,
                        upload?.Description ?? "Tải ảnh nền thất bại. Chưa lưu rạp.");
                }
                if (!ContentSecurity.TryGetMediaPath(upload.Extend, root, out var uploadedPath)
                    || !uploadedPath.StartsWith("CMS-Editor/", StringComparison.Ordinal)
                    || ContentSecurity.TryGetMediaPath(canonicalOldUrl, root, out var oldPath) && uploadedPath == oldPath)
                {
                    return new DataResponsive().returnData(EResponseCode.FAIL, "Không nhận được ảnh nền mới hợp lệ. Chưa lưu rạp.");
                }
                if (upload.Extend.Length > 500 || !ContentSecurity.IsImageUrl(upload.Extend, root, allowSvg: true, allowWebp: true))
                {
                    await CleanupTransientHallBackground(upload.Extend);
                    return new DataResponsive().returnData(EResponseCode.FAIL, "URL ảnh nền không hợp lệ. Chưa lưu rạp.");
                }
                return upload;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Tải ảnh nền thất bại. Chưa lưu rạp.");
            }
        }

        /// <summary>
        /// Thử xóa ảnh tải mới trong thư mục CMS-Editor khi luồng gọi đã xác định cần thu hồi.
        /// </summary>
        private async Task CleanupTransientHallBackground(string uploadedUrl, int hallId = 0, string cleanupReason = "DEFINITE_NON_PERSISTENCE")
        {
            try
            {
                if (!ContentSecurity.TryGetMediaPath(uploadedUrl, _configuration["ImageUrlOptions:ImageRootUrl"], out var path)
                    || !path.StartsWith("CMS-Editor/", StringComparison.Ordinal))
                {
                    return;
                }
                var result = await _mediaClient!.DeleteObject(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = uploadedUrl });
                if (result == null || result.ResponseCode <= 0)
                {
                    LogHallBackgroundRisk(hallId, "TRANSIENT_CLEANUP", "TRANSIENT_MEDIA_DELETE_FAILED",
                        uploadedUrl, cleanupReason, result?.ResponseCode);
                }
            }
            catch (Exception ex)
            {
                LogHallBackgroundRisk(hallId, "TRANSIENT_CLEANUP", "TRANSIENT_MEDIA_DELETE_FAILED",
                    uploadedUrl, cleanupReason, errorType: ex.GetType().Name);
            }
        }

        [AllowPermission("HallManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> HallManage_ChangeStatus(int hallId, string action)
        {
            var responseData = new ResponseData();
            try
            {
                if (hallId <= 0 || (action != "OPEN" && action != "CLOSE"))
                {
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.HallManageChangeStatus
                {
                    HallId = hallId,
                    Action = action,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.HallManage_ChangeStatus(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    var message = action == "OPEN" ? "Mở" : "Đóng";
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} {message} rạp " + hallId + " thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("HallManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> HallManage_Delete(int hallId)
        {
            var responseData = new ResponseData();
            try
            {
                if (hallId <= 0)
                {
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.HallManageDelete
                {
                    HallId = hallId,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.HallManage_Delete(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} Xóa rạp " + hallId + " thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("HallManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> HallManage_UpdateSeatCoordinates(int hallId, string coordinatesJson)
        {
            var responseData = new ResponseData();
            try
            {
                if (hallId <= 0 || string.IsNullOrEmpty(coordinatesJson))
                {
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.HallUpdateSeatCoordinates
                {
                    HallId = hallId,
                    CoordinatesJson = coordinatesJson,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.Hall_UpdateSeatCoordinates(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} cập nhật tọa độ sơ đồ rạp {hallId} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        #region Quản lý tin tức
        [Authorize]
        [AllowPermission("NewsManage", UserPermission.IsRead)]
        public async Task<IActionResult> NewsManage()
        {
            try
            {
                // Load danh sách danh mục cho dropdown filter
                var request = new Request.NewsCategoryGetList
                {
                    Status = null,
                    PageIndex = 1,
                    PageSize = 100000
                };
                var response = await _systemManageClient.NewsCategory_GetList(request);
                if (response?.ResponseCode != EResponseCode.SUCCESS.Id || response.Data?.NewsCategories == null)
                {
                    ViewBag.Categories = new List<Response.NewsCategoryDto>();
                    ViewBag.CategoriesError = string.IsNullOrWhiteSpace(response?.Description)
                        ? "Không thể tải danh mục tin tức. Vui lòng tải lại trang."
                        : response.Description;
                    return View();
                }

                ViewBag.Categories = response.Data.NewsCategories;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.Categories = new List<Response.NewsCategoryDto>();
                ViewBag.CategoriesError = "Không thể tải danh mục tin tức. Vui lòng tải lại trang.";
            }
            return View();
        }

        [Authorize]
        [AllowPermission("NewsManage", UserPermission.IsRead)]
        public async Task<IActionResult> NewsManage_Partial(string keyWord, int? categoryID, string status, string fromDate, string toDate, int pageIndex, int pageSize)
        {
            var response = new Response.NewsArticleGetList();
            ViewBag.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
            ViewBag.PageSize = pageSize <= 0 ? 20 : pageSize;
            ViewBag.TotalRecords = 0;
            try
            {
                DateTime? parsedFromDate = null;
                DateTime? parsedToDate = null;
                if (!string.IsNullOrWhiteSpace(fromDate))
                {
                    if (!DateTime.TryParseExact(fromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fd))
                    {
                        ViewBag.ErrorMessage = "Từ ngày không hợp lệ.";
                        return PartialView(response);
                    }

                    parsedFromDate = fd.Date;
                }

                if (!string.IsNullOrWhiteSpace(toDate))
                {
                    if (!DateTime.TryParseExact(toDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var td))
                    {
                        ViewBag.ErrorMessage = "Đến ngày không hợp lệ.";
                        return PartialView(response);
                    }

                    parsedToDate = td.Date.AddDays(1).AddSeconds(-1);
                }

                if (parsedFromDate > parsedToDate)
                {
                    ViewBag.ErrorMessage = "Từ ngày không được sau đến ngày.";
                    return PartialView(response);
                }

                var requestData = new Request.NewsArticleGetList
                {
                    Keyword = keyWord,
                    CategoryID = categoryID,
                    Status = status,
                    FromDate = parsedFromDate,
                    ToDate = parsedToDate,
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 20 : pageSize
                };

                var apiResponse = await _systemManageClient.NewsArticle_GetList(requestData);
                if (apiResponse?.ResponseCode != EResponseCode.SUCCESS.Id || apiResponse.Data == null)
                {
                    ViewBag.ErrorMessage = apiResponse?.Description ?? "Không thể tải danh sách bài viết.";
                    return PartialView(response);
                }

                response = apiResponse.Data;
                ViewBag.TotalRecords = response.TotalRecords;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.ErrorMessage = "Không thể tải danh sách bài viết.";
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("NewsCategoryManage", UserPermission.IsRead)]
        public IActionResult NewsCategoryManage()
        {
            return View();
        }

        [Authorize]
        [AllowPermission("NewsCategoryManage", UserPermission.IsRead)]
        public async Task<IActionResult> NewsCategoryManage_Partial(string? keyword, string? status, int pageIndex = 1, int pageSize = 50)
        {
            var response = new Response.NewsCategoryGetList();
            var normalizedPageIndex = pageIndex <= 0 ? 1 : pageIndex;
            var normalizedPageSize = pageSize <= 0 ? 50 : pageSize;
            try
            {
                var requestData = new Request.NewsCategoryGetList
                {
                    Keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
                    Status = string.IsNullOrWhiteSpace(status) ? null : status.Trim(),
                    PageIndex = normalizedPageIndex,
                    PageSize = normalizedPageSize
                };

                var apiResponse = await _systemManageClient.NewsCategory_GetList(requestData);
                if (apiResponse?.ResponseCode != EResponseCode.SUCCESS.Id || apiResponse.Data == null)
                {
                    ViewBag.ErrorMessage = apiResponse?.Description ?? "Không thể tải danh sách danh mục bài viết.";
                    ViewBag.TotalRecords = response.TotalRecords;
                    ViewBag.PageIndex = normalizedPageIndex;
                    ViewBag.PageSize = normalizedPageSize;
                    return PartialView(response);
                }

                response = apiResponse.Data;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.ErrorMessage = "Không thể tải danh sách danh mục bài viết.";
            }

            ViewBag.TotalRecords = response.TotalRecords;
            ViewBag.PageIndex = normalizedPageIndex;
            ViewBag.PageSize = normalizedPageSize;
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("NewsCategoryManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> NewsCategory_Info(int categoryID)
        {
            var model = new NewsCategoryModel();
            try
            {
                if (categoryID > 0)
                {
                    var response = await _systemManageClient.NewsCategory_GetById(new Request.NewsCategoryGetById
                    {
                        CategoryID = categoryID
                    });
                    var category = response?.Data?.NewsCategory;
                    if (response?.ResponseCode != EResponseCode.SUCCESS.Id || category == null)
                    {
                        model.ErrorMessage = response?.Description ?? "Không tìm thấy danh mục bài viết.";
                        return PartialView(model);
                    }

                    model = new NewsCategoryModel
                    {
                        CategoryID = category.CategoryID,
                        CategoryName = category.CategoryName,
                        Slug = category.Slug ?? string.Empty,
                        SubTags = category.SubTags,
                        Status = category.Status,
                        IsProtect = category.IsProtect
                    };
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                model.ErrorMessage = "Không thể tải thông tin danh mục bài viết.";
            }
            return PartialView(model);
        }

        [Authorize]
        [AllowPermission("NewsManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> NewsArticle_Info(int articleID)
        {
            var responseData = new Response.NewsArticleGetById();
            Task<DataResponsive<Response.NewsArticleGetById>>? articleTask = null;

            try
            {
                var request = new Request.NewsCategoryGetList
                {
                    Status = null,
                    PageIndex = 1,
                    PageSize = 100000
                };

                var categoryTask = _systemManageClient.NewsCategory_GetList(request);
                if (articleID > 0)
                {
                    var requestData = new Request.NewsArticleGetById
                    {
                        ArticleID = articleID
                    };
                    articleTask = _systemManageClient.NewsArticle_GetById(requestData);
                    await Task.WhenAll(categoryTask, articleTask);
                }

                var response = await categoryTask;
                if (response?.ResponseCode != EResponseCode.SUCCESS.Id || response.Data?.NewsCategories == null)
                {
                    ViewBag.ErrorMessage = string.IsNullOrWhiteSpace(response?.Description)
                        ? "Không thể tải danh mục tin tức. Vui lòng thử lại."
                        : response.Description;
                    return PartialView(responseData);
                }
                ViewBag.Categories = response.Data.NewsCategories;

                if (articleID > 0)
                {
                    if (articleTask == null)
                    {
                        ViewBag.ErrorMessage = "Không thể tải thông tin bài viết.";
                        return PartialView(responseData);
                    }

                    var apiResponse = await articleTask;
                    if (apiResponse?.ResponseCode != EResponseCode.SUCCESS.Id || apiResponse.Data?.NewsArticle == null)
                    {
                        ViewBag.ErrorMessage = apiResponse?.Description ?? "Không tìm thấy bài viết.";
                        return PartialView(responseData);
                    }

                    responseData = apiResponse.Data;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.ErrorMessage = "Không thể tải thông tin bài viết.";
            }
            return PartialView(responseData);
        }

        [AllowPermission("NewsCategoryManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> NewsCategory_Insert(NewsCategoryInsert_Req req)
        {
            var responseData = new DataResponsive();
            try
            {
                req.CategoryName = req.CategoryName?.Trim();
                req.SubTags = string.IsNullOrWhiteSpace(req.SubTags) ? null : req.SubTags.Trim();
                var normalizedName = Config.ConvertUCS2(req.CategoryName ?? string.Empty).ToLowerInvariant();
                var slug = System.Text.RegularExpressions.Regex.Replace(normalizedName, "[^a-z0-9]+", "-").Trim('-');
                req.Slug = slug.Length <= 200 ? slug : slug[..200].TrimEnd('-');
                if (string.IsNullOrWhiteSpace(req.CategoryName))
                {
                    ModelState.AddModelError(nameof(req.CategoryName), "Tên chuyên mục không được để trống");
                }

                if (!ModelState.IsValid)
                {
                    // Lấy danh sách tất cả các lỗi kèm tên trường
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    // In ra Console hoặc trả về thông báo chi tiết
                    return Json(responseData.returnData(EResponseCode.FAIL.Id, string.Join("; ", errors.Select(e => $"{e.Message}"))));
                }

                var requestData = new Request.NewsCategoryInsert
                {
                    CategoryName = req.CategoryName,
                    Slug = req.Slug,
                    SubTags = req.SubTags,
                    Status = req.IsActive ? "ACTIVE" : "HIDDEN",
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsCategory_Insert(requestData);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(responseData.returnData(response));
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Tạo chuyên mục " + req.CategoryName + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(responseData.returnData(response));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau"));
            }
        }

        [AllowPermission("NewsCategoryManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> NewsCategory_Update(NewsCategoryUpdate_Req req)
        {
            var responseData = new DataResponsive();
            try
            {
                req.CategoryName = req.CategoryName?.Trim();
                req.Slug = string.IsNullOrWhiteSpace(req.Slug) ? null : req.Slug.Trim();
                req.SubTags = string.IsNullOrWhiteSpace(req.SubTags) ? null : req.SubTags.Trim();
                if (string.IsNullOrWhiteSpace(req.CategoryName))
                {
                    ModelState.AddModelError(nameof(req.CategoryName), "Tên chuyên mục không được để trống");
                }

                if (!ModelState.IsValid)
                {
                    // Lấy danh sách tất cả các lỗi kèm tên trường
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    // In ra Console hoặc trả về thông báo chi tiết
                    return Json(responseData.returnData(EResponseCode.FAIL.Id, string.Join("; ", errors.Select(e => $"{e.Message}"))));
                }

                var requestData = new Request.NewsCategoryUpdate
                {
                    CategoryID = req.CategoryID,
                    CategoryName = req.CategoryName,
                    Slug = req.Slug,
                    SubTags = req.SubTags,
                    Status = null,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsCategory_Update(requestData);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(responseData.returnData(response));
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Sửa chuyên mục " + req.CategoryID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(responseData.returnData(response));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau"));
            }
        }

        [AllowPermission("NewsCategoryManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> NewsCategory_ToggleStatus(int categoryID)
        {
            var responseData = new DataResponsive();
            try
            {
                if (categoryID <= 0)
                {
                    return Json(responseData.returnData(EResponseCode.FAIL, "Dữ liệu đầu vào không hợp lệ!"));
                }

                var requestData = new Request.NewsCategoryToggleStatus
                {
                    CategoryID = categoryID,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsCategory_ToggleStatus(requestData);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(responseData.returnData(response));
                }

                var message = "Thay đổi trạng thái";
                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} {message} chuyên mục " + categoryID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(responseData.returnData(response));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau"));
            }
        }

        [AllowPermission("NewsCategoryManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> NewsCategory_Delete(int categoryID)
        {
            var responseData = new DataResponsive();
            try
            {
                if (categoryID <= 0)
                {
                    return Json(responseData.returnData(EResponseCode.FAIL, "Dữ liệu đầu vào không hợp lệ!"));
                }

                var requestData = new Request.NewsCategoryDelete
                {
                    CategoryID = categoryID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsCategory_Delete(requestData);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(responseData.returnData(response));
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Xóa chuyên mục " + categoryID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(responseData.returnData(response));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau"));
            }
        }

        [AllowPermission("NewsManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> NewsArticle_Insert(NewsArticleInsert_Req req)
        {
            var responseData = new DataResponsive();
            // Giữ JSON contract của CMS bằng cách map về ResponseData tại mỗi return.
            try
            {
                if (!ModelState.IsValid)
                {
                    // Lấy danh sách tất cả các lỗi kèm tên trường
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    // In ra Console hoặc trả về thông báo chi tiết
                    // Giữ nguyên cả thông báo rỗng của ModelState.
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE.Id, string.Join("; ", errors.Select(e => $"{e.Message}")));
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                if (!DateTime.TryParseExact(req.PublishAt, "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var publishedAt))
                {
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE, "Ngày đăng không hợp lệ.");
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                var requestData = new Request.NewsArticleInsert
                {
                    Title = req.Title,
                    SubTag = req.SubTag,
                    Description = req.Description,
                    CategoryID = req.CategoryID,
                    ThumbnailUrl = req.ThumbnailUrl,
                    ContentHTML = req.ContentHTML,
                    PublishedAt = publishedAt,
                    Status = req.Status ?? "ACTIVE",
                    SeoTitle = req.SeoTitle,
                    Slug = req.Slug,
                    SeoKeyword = req.SeoKeyword,
                    SeoDescription = req.SeoDescription,
                    SeoImage = string.IsNullOrWhiteSpace(req.SeoImage) ? req.ThumbnailUrl : req.SeoImage,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsArticle_Insert(requestData);
                responseData.returnData(response);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Tạo tin tức " + req.Title + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau");
                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
        }

        [AllowPermission("NewsManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> NewsArticle_Update(NewsArticleUpdate_Req req)
        {
            var responseData = new DataResponsive();
            // Giữ JSON contract của CMS bằng cách map về ResponseData tại mỗi return.
            try
            {
                if (req.CategoryID.HasValue && req.CategoryID.Value != -1 && req.CategoryID.Value <= 0)
                {
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE, "Chuyên mục không hợp lệ.");
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                if (!ModelState.IsValid)
                {
                    // Lấy danh sách tất cả các lỗi kèm tên trường
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    // In ra Console hoặc trả về thông báo chi tiết
                    // Giữ nguyên cả thông báo rỗng của ModelState.
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE.Id, string.Join("; ", errors.Select(e => $"{e.Message}")));
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                if (!DateTime.TryParseExact(req.PublishAt, "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var publishedAt))
                {
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE, "Ngày đăng không hợp lệ.");
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                var requestData = new Request.NewsArticleUpdate
                {
                    ArticleID = req.ArticleID,
                    Title = req.Title,
                    SubTag = req.SubTag,
                    Description = req.Description,
                    CategoryID = req.CategoryID,
                    ThumbnailUrl = req.ThumbnailUrl,
                    ContentHTML = req.ContentHTML,
                    PublishedAt = publishedAt,
                    Status = req.Status,
                    SeoTitle = req.SeoTitle,
                    Slug = req.Slug,
                    SeoKeyword = req.SeoKeyword,
                    SeoDescription = req.SeoDescription,
                    SeoImage = string.IsNullOrWhiteSpace(req.SeoImage) ? req.ThumbnailUrl : req.SeoImage,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsArticle_Update(requestData);
                responseData.returnData(response);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Sửa tin tức " + req.ArticleID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau");
                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
        }

        [AllowPermission("NewsManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> NewsArticle_ToggleStatus(int articleID)
        {
            var responseData = new DataResponsive();
            // Giữ JSON contract của CMS bằng cách map về ResponseData tại mỗi return.
            try
            {
                if (articleID <= 0)
                {
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE, "Dữ liệu đầu vào không hợp lệ!");
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                var requestData = new Request.NewsArticleToggleStatus
                {
                    ArticleID = articleID,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsArticle_ToggleStatus(requestData);
                responseData.returnData(response);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                var message = "Thay đổi trạng thái";
                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} {message} tin tức " + articleID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau");
                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
        }

        [AllowPermission("NewsManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> NewsArticle_Delete(int articleID)
        {
            var responseData = new DataResponsive();
            // Giữ JSON contract của CMS bằng cách map về ResponseData tại mỗi return.
            try
            {
                if (articleID <= 0)
                {
                    responseData.returnData(EResponseCode.INPUT_INVALID_DATABASE, "Dữ liệu đầu vào không hợp lệ!");
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                var requestData = new Request.NewsArticleDelete
                {
                    ArticleID = articleID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.NewsArticle_Delete(requestData);
                responseData.returnData(response);
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new ResponseData
                    {
                        ResponseCode = responseData.ResponseCode,
                        Description = responseData.Description
                    });
                }

                _usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = $"Tài khoản {IdentityHelper.Username} Xóa tin tức " + articleID + " thành công",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });

                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION_DATABASE, "Hệ thống đang bận. Vui lòng quay lại sau");
                return Json(new ResponseData
                {
                    ResponseCode = responseData.ResponseCode,
                    Description = responseData.Description
                });
            }
        }

        #endregion


        #region Quản lý banner
        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        public IActionResult BannerManage()
        {
            ViewBag.ImageRootUrl = _imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;
            return View();
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        public async Task<IActionResult> BannerManage_Partial(string keyWord, string status, string categoryCode, int pageIndex = 1)
        {
            var model = new BannerManageViewModel { PageIndex = Math.Max(1, pageIndex) };
            try
            {
                var categoryData = await _systemManageClient.GetBannerCategories(new Request.BannerCategoryList
                {
                    Keyword = keyWord,
                    Status = status,
                    PageIndex = 1,
                    PageSize = 100
                });
                if (categoryData == null || categoryData.ResponseCode != EResponseCode.SUCCESS.Id || categoryData.Data == null)
                {
                    model.LoadFailed = true;
                    return PartialView(model);
                }
                var categories = (categoryData.Data.Categories ?? new())
                    .Where(category => IsBannerCategoryCode(category.CategoryCode) &&
                        (string.IsNullOrWhiteSpace(categoryCode) || categoryCode == "ALL" ||
                         string.Equals(category.CategoryCode, categoryCode, StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(category => category.DisplayOrder)
                    .ToList();
                model.PageIndex = Math.Min(model.PageIndex,
                    Math.Max(1, (categories.Count + model.PageSize - 1) / model.PageSize));
                Response.Headers["X-Total-Records"] = categories.Count.ToString();
                Response.Headers["X-Page-Index"] = model.PageIndex.ToString();

                foreach (var category in categories
                    .Skip((model.PageIndex - 1) * model.PageSize)
                    .Take(model.PageSize))
                {
                    var row = new BannerCategoryRowViewModel { Category = category };
                    try
                    {
                        var images = await _systemManageClient.GetListBanner(new Request.BannerGetList
                        {
                            CategoryCode = category.CategoryCode,
                            BannerType = "IMAGE",
                            PageIndex = 1,
                            PageSize = 3
                        });
                        if (images?.ResponseCode == EResponseCode.SUCCESS.Id && images.Data != null)
                        {
                            row.ImageCount = images.Data.TotalRecords;
                            row.Previews = images.Data.Banners ?? new();
                        }
                        else
                        {
                            row.LoadFailed = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        NLogLogger.PublishException(ex);
                        row.LoadFailed = true;
                    }
                    model.Categories.Add(row);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                model.LoadFailed = true;
            }

            return PartialView(model);
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> BannerManage_CategoryItems(string categoryCode, int pageIndex = 1)
        {
            if (!IsBannerCategoryCode(categoryCode))
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            try
            {
                var response = await _systemManageClient.GetListBanner(new Request.BannerGetList
                {
                    CategoryCode = categoryCode,
                    BannerType = "IMAGE",
                    PageIndex = Math.Max(1, pageIndex),
                    PageSize = 100
                });
                if (response == null)
                {
                    NLogLogger.LogWarning("BannerManage_CategoryItems: Admin API không trả phản hồi hợp lệ.");
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> BannerManage_Snapshot(string categoryCode)
        {
            if (!IsBannerCategoryCode(categoryCode))
            {
                return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            try
            {
                var categories = await _systemManageClient.GetBannerCategories(new Request.BannerCategoryList
                { PageIndex = 1, PageSize = 100 });
                if (categories == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (categories.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive<BannerSnapshot_ResponseData>().returnData(categories));
                }
                if (categories.Data?.Categories == null)
                {
                    NLogLogger.LogWarning("BannerManage_Snapshot: Admin API không trả danh sách danh mục hợp lệ.");
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                var category = categories.Data.Categories.FirstOrDefault(x => x.CategoryCode == categoryCode);
                if (category == null)
                {
                    return NotFound(new DataResponsive().returnData(EResponseCode.DATA_NOT_FOUND));
                }
                var banners = new List<Response.BannerGeneralInfo>();
                int total;
                var pageIndex = 1;
                do
                {
                    var page = await _systemManageClient.GetListBanner(new Request.BannerGetList
                    { CategoryCode = categoryCode, PageIndex = pageIndex++, PageSize = 100 });
                    if (page == null)
                    {
                        return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                    }
                    if (page.ResponseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Json(new DataResponsive<BannerSnapshot_ResponseData>().returnData(page));
                    }
                    if (page.Data?.Banners == null)
                    {
                        return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                    }
                    banners.AddRange(page.Data.Banners);
                    total = page.Data.TotalRecords;
                } while (banners.Count < total && pageIndex <= 20);
                if (total > 2000)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner vượt giới hạn tải."));
                }
                if (banners.Count != total)
                {
                    NLogLogger.LogWarning("BannerManage_Snapshot: số bản ghi Admin API trả về không khớp TotalRecords.");
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                var images = banners.Where(x => x.BannerType == "IMAGE").OrderBy(x => x.Position).ToList();
                return Json(new DataResponsive<BannerSnapshot_ResponseData>().returnData(new BannerSnapshot_ResponseData
                {
                    Banners = images,
                    TotalRecords = images.Count,
                    CategoryStatus = category.Status,
                    Revision = BannerRevision.Create(category, banners)
                }, EResponseCode.SUCCESS));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> BannerManage_Categories()
        {
            try
            {
                var response = await _systemManageClient.GetBannerCategories(new Request.BannerCategoryList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                if (response == null)
                {
                    NLogLogger.LogWarning("BannerManage_Categories: Admin API không trả phản hồi hợp lệ.");
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return StatusCode(StatusCodes.Status500InternalServerError, new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("BannerManage")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Banner_BatchSave(BannerBatchSave_Req req)
        {
            if (!ModelState.IsValid)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner không hợp lệ."));
            }
            if (req.Banners == null)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner không được để trống."));
            }
            if (req.Banners.Any(x => x == null))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner chứa mục không hợp lệ."));
            }
            if (req.Banners.GroupBy(x => x.BannerID).Any(x => x.Key > 0 && x.Count() > 1))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mã banner trong danh sách không được trùng nhau."));
            }

            try
            {
                var existing = new List<Response.BannerGeneralInfo>();
                var pageIndex = 1;
                int totalRecords;
                do
                {
                    var page = await _systemManageClient.GetListBanner(new Request.BannerGetList
                    {
                        CategoryCode = req.CategoryCode,
                        PageIndex = pageIndex++,
                        PageSize = 100
                    });
                    if (page != null && page.ResponseCode != EResponseCode.SUCCESS.Id)
                    {
                        return Json(new DataResponsive().returnData(page));
                    }
                    if (page?.Data?.Banners == null)
                    {
                        NLogLogger.LogWarning("Banner_BatchSave: Admin API không trả danh sách banner hợp lệ.");
                        return new JsonResult(new DataResponsive().returnData(EResponseCode.EXCEPTION))
                        {
                            StatusCode = StatusCodes.Status502BadGateway
                        };
                    }
                    existing.AddRange(page.Data.Banners);
                    totalRecords = page.Data.TotalRecords;
                } while (existing.Count < totalRecords && pageIndex <= 20);
                if (existing.Count < totalRecords || existing.Count > 2000)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh sách banner vượt giới hạn tải."));
                }
                if (existing.Any(x => !string.Equals(x.BannerType, "IMAGE", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(x.BannerType, "VIDEO", StringComparison.OrdinalIgnoreCase)))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh mục chứa loại banner chưa được hỗ trợ."));
                }

                var images = existing.Where(x => string.Equals(x.BannerType, "IMAGE", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(x => x.Position).ToList();
                var imageIds = images.Select(x => x.BannerID).ToHashSet();

                var categories = await _systemManageClient.GetBannerCategories(new Request.BannerCategoryList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                if (categories != null && categories.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive().returnData(categories));
                }
                if (categories?.Data?.Categories == null)
                {
                    NLogLogger.LogWarning("Banner_BatchSave: Admin API không trả danh sách danh mục hợp lệ.");
                    return new JsonResult(new DataResponsive().returnData(EResponseCode.EXCEPTION))
                    {
                        StatusCode = StatusCodes.Status502BadGateway
                    };
                }
                var category = categories.Data.Categories.FirstOrDefault(x =>
                    string.Equals(x.CategoryCode, req.CategoryCode, StringComparison.OrdinalIgnoreCase));
                if (category == null)
                {
                    return new JsonResult(new DataResponsive().returnData(EResponseCode.DATA_NOT_FOUND))
                    {
                        StatusCode = StatusCodes.Status404NotFound
                    };
                }

                var submittedIds = req.Banners.Where(x => x.BannerID > 0).Select(x => x.BannerID).ToHashSet();
                if (!string.Equals(req.ExpectedRevision, BannerRevision.Create(category, existing), StringComparison.Ordinal))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.DATA_CHANGED));
                }

                if (req.Banners.Any(x => x.BannerID > 0 && !imageIds.Contains(x.BannerID)))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Banner ảnh không thuộc danh mục hiện tại."));
                }
                // Tách quyền thêm/xóa và trạng thái danh mục khỏi thay đổi của các banner ảnh còn lại.
                var needsInsert = req.Banners.Any(x => x.BannerID == 0);
                var needsDelete = images.Any(x => !submittedIds.Contains(x.BannerID));
                var categoryStatusChanged = !string.Equals(category.Status, req.CategoryStatus, StringComparison.OrdinalIgnoreCase);

                // Chỉ so thứ tự các ảnh được giữ lại; ảnh mới/xóa đã được kiểm tra riêng ở trên.
                var currentImageOrder = images.Where(x => submittedIds.Contains(x.BannerID))
                    .Select(x => x.BannerID).ToList();
                var submittedImageOrder = req.Banners.Where(x => x.BannerID > 0)
                    .Select(x => x.BannerID).ToList();
                var imageOrderChanged = !currentImageOrder.SequenceEqual(submittedImageOrder);

                // So trực tiếp từng trường để không bỏ qua khác biệt null, chuỗi rỗng hoặc khoảng trắng.
                var imageContentChanged = false;
                var contentChanges = new List<string>();
                foreach (var item in req.Banners.Where(x => x.BannerID > 0))
                {
                    var current = images.First(x => x.BannerID == item.BannerID);
                    var bannerNameChanged = !string.Equals(current.BannerName, item.BannerName);
                    var titleChanged = !string.Equals(current.Title, item.Title);
                    var buttonUrlChanged = !string.Equals(current.ButtonUrl, item.ButtonUrl);
                    var imageUrlChanged = !string.Equals(current.ImageUrl, item.ImageUrl);
                    var sloganChanged = !string.Equals(current.Slogan, item.Slogan);
                    var descriptionChanged = !string.Equals(current.Description, item.Description);
                    var buttonTextChanged = !string.Equals(current.ButtonText, item.ButtonText);
                    var bannerShapeChanged = !string.Equals(current.BannerShape, item.BannerShape);
                    var patternImageUrlChanged = !string.Equals(current.PatternImageUrl, item.PatternImageUrl);
                    var redirectUrlChanged = !string.Equals(current.RedirectUrl, item.RedirectUrl);

                    var fieldChanges = new[]
                    {
                        (Field: nameof(item.BannerName), Changed: bannerNameChanged),
                        (Field: nameof(item.Title), Changed: titleChanged),
                        (Field: nameof(item.ButtonUrl), Changed: buttonUrlChanged),
                        (Field: nameof(item.ImageUrl), Changed: imageUrlChanged),
                        (Field: nameof(item.Slogan), Changed: sloganChanged),
                        (Field: nameof(item.Description), Changed: descriptionChanged),
                        (Field: nameof(item.ButtonText), Changed: buttonTextChanged),
                        (Field: nameof(item.BannerShape), Changed: bannerShapeChanged),
                        (Field: nameof(item.PatternImageUrl), Changed: patternImageUrlChanged),
                        (Field: nameof(item.RedirectUrl), Changed: redirectUrlChanged)
                    };
                    var changedFields = fieldChanges.Where(x => x.Changed).Select(x => x.Field).ToList();
                    var bannerContentChanged = changedFields.Count > 0;
                    if (bannerContentChanged)
                    {
                        imageContentChanged = true;
                        contentChanges.Add($"BannerID={item.BannerID}: {string.Join(",", changedFields)}");
                    }
                }

                // Tổng hợp sau khi kiểm tra từng nhóm để giữ nguyên cách quyết định quyền sửa.
                var imageNeedsUpdate = imageOrderChanged || imageContentChanged;
                var needsUpdate = categoryStatusChanged || imageNeedsUpdate;
                if (needsUpdate)
                {
                    // Một log tổng hợp các thay đổi phát hiện được, chỉ ghi ID/tên trường, không ghi giá trị.
                    NLogLogger.LogInfo($"Banner_BatchSave phát hiện thay đổi: CategoryID={category.CategoryID}; " +
                        $"CategoryStatusChanged={categoryStatusChanged}; ImageOrderChanged={imageOrderChanged}; " +
                        $"ImageContentChanged={imageContentChanged}; Fields=[{string.Join("; ", contentChanges)}]" +
                        (imageOrderChanged
                            ? $"; ImageOrder=[{string.Join(",", currentImageOrder)}] -> [{string.Join(",", submittedImageOrder)}]"
                            : string.Empty));
                }
                var permission = IdentityHelper.Permission;
                if (needsInsert && !permission.IsInsert)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.PERMISSION_DENIED));
                }
                if (needsDelete && !permission.IsDelete)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.PERMISSION_DENIED));
                }
                if (needsUpdate && !permission.IsUpdate)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.PERMISSION_DENIED));
                }
                if (!needsInsert && !needsDelete && !needsUpdate)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.SUCCESS, "Không có thay đổi cần lưu."));
                }
                if (categoryStatusChanged && !needsInsert && !needsDelete && !imageNeedsUpdate)
                {
                    var statusResult = await _systemManageClient.ToggleBannerCategoryStatus(new Request.BannerCategoryAction
                    {
                        CategoryID = category.CategoryID,
                        UpdatedBy = IdentityHelper.Username
                    });
                    if (statusResult == null)
                    {
                        NLogLogger.LogWarning("Banner_BatchSave: chưa xác nhận được kết quả đổi trạng thái danh mục từ Admin API.");
                        return new JsonResult(new DataResponsive().returnData(EResponseCode.EXCEPTION))
                        {
                            StatusCode = StatusCodes.Status502BadGateway
                        };
                    }
                    return Json(statusResult);
                }

                // The batch procedure receives the complete category. Retain video rows
                // in their original slots while applying the image order from the modal.
                var pendingImages = new Queue<Request.BannerBatchItem>(req.Banners.Select(x => new Request.BannerBatchItem
                {
                    BannerID = x.BannerID,
                    BannerName = x.BannerName,
                    Title = x.Title,
                    BannerType = "IMAGE",
                    ImageUrl = x.ImageUrl,
                    VideoUrl = null,
                    RedirectUrl = x.RedirectUrl,
                    ButtonUrl = x.ButtonUrl,
                    Slogan = x.Slogan,
                    Description = x.Description,
                    ButtonText = x.ButtonText,
                    BannerShape = x.BannerShape,
                    PatternImageUrl = x.PatternImageUrl
                }));
                var batchItems = new List<Request.BannerBatchItem>();
                foreach (var current in existing.OrderBy(x => x.Position))
                {
                    if (string.Equals(current.BannerType, "VIDEO", StringComparison.OrdinalIgnoreCase))
                    {
                        batchItems.Add(new Request.BannerBatchItem
                        {
                            BannerID = current.BannerID,
                            BannerName = current.BannerName,
                            Title = current.Title,
                            BannerType = "VIDEO",
                            ImageUrl = current.ImageUrl,
                            VideoUrl = current.VideoUrl,
                            RedirectUrl = current.RedirectUrl,
                            ButtonUrl = current.ButtonUrl,
                            Slogan = current.Slogan,
                            Description = current.Description,
                            ButtonText = current.ButtonText,
                            BannerShape = current.BannerShape,
                            PatternImageUrl = current.PatternImageUrl
                        });
                    }
                    else if (pendingImages.Count > 0)
                    {
                        batchItems.Add(pendingImages.Dequeue());
                    }
                }
                batchItems.AddRange(pendingImages);

                var result = await _systemManageClient.BatchSaveBanners(new Request.BannerBatchSave
                {
                    CategoryCode = req.CategoryCode,
                    CategoryStatus = req.CategoryStatus,
                    UpdatedBy = IdentityHelper.Username,
                    Banners = batchItems
                });
                if (result == null)
                {
                    NLogLogger.LogWarning("Banner_BatchSave: chưa xác nhận được kết quả lưu từ Admin API.");
                    return new JsonResult(new DataResponsive().returnData(EResponseCode.EXCEPTION))
                    {
                        StatusCode = StatusCodes.Status502BadGateway
                    };
                }
                return Json(result);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return new JsonResult(new DataResponsive().returnData(EResponseCode.EXCEPTION))
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> BannerCategory_ToggleStatus(int categoryID)
        {
            if (categoryID <= 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh mục không hợp lệ."));
            }
            try
            {
                var result = await _systemManageClient.ToggleBannerCategoryStatus(new Request.BannerCategoryAction
                {
                    CategoryID = categoryID,
                    UpdatedBy = IdentityHelper.Username
                });
                return Json(result);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsDelete)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> BannerCategory_Delete(int categoryID)
        {
            if (categoryID <= 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh mục không hợp lệ."));
            }
            try
            {
                var categories = await _systemManageClient.GetBannerCategories(new Request.BannerCategoryList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                if (categories == null || (categories.ResponseCode == EResponseCode.SUCCESS.Id && categories.Data == null))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (categories.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive().returnData(categories));
                }
                var category = categories.Data.Categories.FirstOrDefault(x => x.CategoryID == categoryID);
                if (category == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.DATA_NOT_FOUND, "Danh mục không tồn tại."));
                }
                var legacyVideos = await _systemManageClient.GetListBanner(new Request.BannerGetList
                {
                    CategoryCode = category.CategoryCode,
                    BannerType = "VIDEO",
                    PageIndex = 1,
                    PageSize = 1
                });
                if (legacyVideos != null && legacyVideos.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive().returnData(legacyVideos));
                }
                if (legacyVideos?.Data == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION, "Không kiểm tra được dữ liệu banner hiện có."));
                }
                if (legacyVideos.Data.TotalRecords > 0)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Danh mục còn video cũ; không thể xóa từ CMS ảnh."));
                }
                var result = await _systemManageClient.DeleteBannerCategory(new Request.BannerCategoryAction
                {
                    CategoryID = categoryID,
                    UpdatedBy = IdentityHelper.Username
                });
                return Json(result);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        private static bool IsBannerCategoryCode(string? value)
        {
            return value is "HOME" or "ABOUT" or "ART_PRODUCTS" or "SERVICES" or "NEWS";
        }

        [Authorize]
        [AllowPermission("BannerManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> BannerManage_Info(int bannerID)
        {
            if (bannerID > 0)
            {
                var response = await _systemManageClient.GetDetailBanner(new Request.BannerGetDetail
                {
                    BannerID = bannerID
                });
                if (response == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway, new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (response.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive().returnData(response));
                }
                if (string.Equals(response.Data?.BannerInfo?.BannerType, "VIDEO", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Banner video cũ không thể chỉnh sửa trong CMS."));
                }
                if (response.Data?.BannerInfo != null)
                {
                    return RedirectToAction(nameof(BannerManage), new { categoryCode = response.Data.BannerInfo.CategoryCode });
                }
            }
            return RedirectToAction(nameof(BannerManage));
        }

        [AllowPermission("BannerManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Banner_Insert(BannerInsert_Req req)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        string.Join("; ", errors.Select(e => e.Message))));
                }

                var requestData = new Request.BannerInsert
                {
                    CategoryCode = req.CategoryCode,
                    BannerName = req.BannerName,
                    Title = req.Title,
                    BannerType = "IMAGE",
                    Position = req.Position,
                    ImageUrl = req.ImageUrl,
                    VideoUrl = null,
                    RedirectUrl = req.RedirectUrl,
                    ButtonUrl = req.ButtonUrl,
                    Slogan = req.Slogan,
                    Description = req.Description,
                    ButtonText = req.ButtonText,
                    BannerShape = req.BannerShape,
                    PatternImageUrl = req.PatternImageUrl,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.InsertBanner(requestData);
                if (response == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (response.ResponseCode == EResponseCode.SUCCESS.Id)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} tạo banner {req.BannerName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [AllowPermission("BannerManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Banner_Update(BannerUpdate_Req req)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        string.Join("; ", errors.Select(e => e.Message))));
                }

                var existingBanner = await _systemManageClient.GetDetailBanner(new Request.BannerGetDetail
                {
                    BannerID = req.BannerID
                });
                if (existingBanner == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (existingBanner.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return Json(new DataResponsive().returnData(existingBanner));
                }
                if (existingBanner.Data?.BannerInfo == null ||
                    !string.Equals(existingBanner.Data.BannerInfo.BannerType, "IMAGE", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                        "Chỉ có thể cập nhật banner ảnh trong CMS."));
                }

                var requestData = new Request.BannerUpdate
                {
                    BannerID = req.BannerID,
                    BannerName = req.BannerName,
                    Title = req.Title,
                    BannerType = "IMAGE",
                    Position = req.Position,
                    ImageUrl = req.ImageUrl,
                    VideoUrl = string.Empty,
                    RedirectUrl = req.RedirectUrl,
                    ButtonUrl = req.ButtonUrl,
                    Slogan = req.Slogan,
                    Description = req.Description,
                    ButtonText = req.ButtonText,
                    BannerShape = req.BannerShape,
                    PatternImageUrl = req.PatternImageUrl,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.UpdateBanner(requestData);
                if (response == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
                }
                if (response.ResponseCode == EResponseCode.SUCCESS.Id)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} sửa banner {req.BannerName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [AllowPermission("BannerManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Banner_Delete(int bannerID)
        {
            try
            {
                if (bannerID <= 0)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
                }

                var requestData = new Request.BannerDelete
                {
                    BannerID = bannerID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.DeleteBanner(requestData);
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa banner {bannerID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [AllowPermission("BannerManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Banner_ToggleStatus(int bannerID)
        {
            try
            {
                if (bannerID <= 0)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
                }

                var requestData = new Request.BannerToggleStatus
                {
                    BannerID = bannerID,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.ToggleBannerStatus(requestData);
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} thay đổi trạng thái banner {bannerID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }
        #endregion

        #region Quản lý bộ máy nhân sự
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        public IActionResult StaffSponsorManage()
        {
            return View();
        }

        /// <summary>
        /// Trả các dòng bảng nhân sự; API lỗi thì báo "không tải được dữ liệu" thay vì bảng rỗng
        /// </summary>
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        public async Task<IActionResult> StaffManage_Partial(int pageIndex = 1, int pageSize = 100)
        {
            var response = new Response.StaffGetList();
            try
            {
                var requestData = new Request.StaffGetList
                {
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 100 : pageSize
                };

                response = await _systemManageClient.GetListStaff(requestData);
                if (response == null)
                {
                    NLogLogger.LogWarning($"StaffManage_Partial | PageIndex={requestData.PageIndex} | API không trả dữ liệu");
                    ViewBag.LoadError = true;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.LoadError = true;
            }

            return PartialView(response);
        }

        /// <summary>
        /// Trả form Thêm/Sửa nhân sự kèm các vị trí đã có người; sửa bản ghi không tồn tại thì trả 404
        /// </summary>
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> StaffManage_Info(int staffID)
        {
            var response = new Response.StaffGetDetail();
            try
            {
                ViewBag.ImageRootUrl = _imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;

                var listResponse = await _systemManageClient.GetListStaff(new Request.StaffGetList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                var usedPositions = new Dictionary<int, string>();
                if (listResponse != null && listResponse.Staffs != null)
                {
                    foreach (var item in listResponse.Staffs)
                    {
                        if (item.StaffID == staffID)
                        {
                            continue;
                        }

                        if (usedPositions.ContainsKey(item.DisplayOrder))
                        {
                            continue;
                        }

                        usedPositions.Add(item.DisplayOrder, item.FullName);
                    }
                }
                ViewBag.UsedPositions = usedPositions;

                if (staffID > 0)
                {
                    var requestData = new Request.StaffGetDetail
                    {
                        StaffID = staffID
                    };

                    response = await _systemManageClient.GetDetailStaff(requestData);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            if (staffID > 0 && (response == null || response.StaffInfo == null))
            {
                NLogLogger.LogWarning($"StaffManage_Info | staffID={staffID} | không tìm thấy nhân sự, trả 404");
                return NotFound();
            }

            return PartialView(response);
        }

        [AllowPermission("StaffSponsorManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Staff_Insert(StaffInsert_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    return Json(responseData);
                }

                var requestData = new Request.StaffInsert
                {
                    FullName = req.FullName,
                    Title = req.Title,
                    DisplayOrder = req.DisplayOrder,
                    AvatarUrl = req.AvatarUrl,
                    Description = req.Description,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.InsertStaff(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} tạo nhân sự {req.FullName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Lưu thông tin nhân sự đã sửa và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("StaffSponsorManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Staff_Update(StaffUpdate_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    NLogLogger.LogWarning($"Staff_Update | dữ liệu không hợp lệ: {responseData.Description}");
                    return Json(responseData);
                }

                var requestData = new Request.StaffUpdate
                {
                    StaffID = req.StaffID,
                    FullName = req.FullName,
                    Title = req.Title,
                    DisplayOrder = req.DisplayOrder,
                    AvatarUrl = req.AvatarUrl,
                    Description = req.Description,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.UpdateStaff(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} sửa nhân sự {req.FullName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Xóa mềm nhân sự và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("StaffSponsorManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Staff_Delete(int staffID)
        {
            var responseData = new ResponseData();
            try
            {
                if (staffID <= 0)
                {
                    NLogLogger.LogWarning($"Staff_Delete | staffID={staffID} | mã không hợp lệ");
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.StaffDelete
                {
                    StaffID = staffID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.DeleteStaff(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa nhân sự {staffID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        #region Quản lý đối tác tài trợ
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        public async Task<IActionResult> SponsorManage_Partial(int pageIndex = 1, int pageSize = 100)
        {
            var response = new Response.SponsorGetList();
            try
            {
                var requestData = new Request.SponsorGetList
                {
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 100 : pageSize
                };

                response = await _systemManageClient.GetListSponsor(requestData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> SponsorManage_Info(int sponsorID)
        {
            var response = new Response.SponsorGetDetail();
            try
            {
                ViewBag.ImageRootUrl = _imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;

                var listResponse = await _systemManageClient.GetListSponsor(new Request.SponsorGetList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                ViewBag.UsedPositions = (listResponse?.Sponsors ?? new List<Response.SponsorGeneralInfo>())
                    .Where(x => x.SponsorID != sponsorID)
                    .GroupBy(x => x.DisplayOrder)
                    .ToDictionary(g => g.Key, g => g.First().SponsorName);

                if (sponsorID > 0)
                {
                    var requestData = new Request.SponsorGetDetail
                    {
                        SponsorID = sponsorID
                    };

                    response = await _systemManageClient.GetDetailSponsor(requestData);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return PartialView(response);
        }

        [AllowPermission("StaffSponsorManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Sponsor_Insert(SponsorInsert_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    return Json(responseData);
                }

                var requestData = new Request.SponsorInsert
                {
                    SponsorName = req.SponsorName,
                    DisplayOrder = req.DisplayOrder,
                    LogoUrl = req.LogoUrl,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.InsertSponsor(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} tạo đối tác {req.SponsorName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("StaffSponsorManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Sponsor_Update(SponsorUpdate_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    return Json(responseData);
                }

                var requestData = new Request.SponsorUpdate
                {
                    SponsorID = req.SponsorID,
                    SponsorName = req.SponsorName,
                    DisplayOrder = req.DisplayOrder,
                    LogoUrl = req.LogoUrl
                };

                var response = await _systemManageClient.UpdateSponsor(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} sửa đối tác {req.SponsorName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("StaffSponsorManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Sponsor_Delete(int sponsorID)
        {
            var responseData = new ResponseData();
            try
            {
                if (sponsorID <= 0)
                {
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.SponsorDelete
                {
                    SponsorID = sponsorID
                };

                var response = await _systemManageClient.DeleteSponsor(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa đối tác {sponsorID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        #region Quản lý đối tác tiêu biểu
        /// <summary>
        /// Trả các dòng bảng đối tác tiêu biểu; API lỗi thì báo "không tải được dữ liệu" thay vì bảng rỗng
        /// </summary>
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        public async Task<IActionResult> SitePartnerManage_Partial(int pageIndex = 1, int pageSize = 100)
        {
            var response = new Response.SitePartnerGetList();
            try
            {
                var requestData = new Request.SitePartnerGetList
                {
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 100 : pageSize
                };

                response = await _systemManageClient.GetListSitePartner(requestData);
                if (response == null)
                {
                    NLogLogger.LogWarning($"SitePartnerManage_Partial | PageIndex={requestData.PageIndex} | API không trả dữ liệu");
                    ViewBag.LoadError = true;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.LoadError = true;
            }

            return PartialView(response);
        }

        /// <summary>
        /// Trả form Thêm/Sửa đối tác kèm các vị trí đã có đối tác; sửa bản ghi không tồn tại thì trả 404
        /// </summary>
        [Authorize]
        [AllowPermission("StaffSponsorManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> SitePartnerManage_Info(int partnerID)
        {
            var response = new Response.SitePartnerGetDetail();
            try
            {
                ViewBag.ImageRootUrl = _imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;

                var listResponse = await _systemManageClient.GetListSitePartner(new Request.SitePartnerGetList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                var usedPositions = new Dictionary<int, string>();
                if (listResponse != null && listResponse.SitePartners != null)
                {
                    foreach (var item in listResponse.SitePartners)
                    {
                        if (item.PartnerID == partnerID)
                        {
                            continue;
                        }

                        if (usedPositions.ContainsKey(item.DisplayOrder))
                        {
                            continue;
                        }

                        usedPositions.Add(item.DisplayOrder, item.PartnerName);
                    }
                }
                ViewBag.UsedPositions = usedPositions;

                if (partnerID > 0)
                {
                    var requestData = new Request.SitePartnerGetDetail
                    {
                        PartnerID = partnerID
                    };

                    response = await _systemManageClient.GetDetailSitePartner(requestData);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            if (partnerID > 0 && (response == null || response.SitePartnerInfo == null))
            {
                NLogLogger.LogWarning($"SitePartnerManage_Info | partnerID={partnerID} | không tìm thấy đối tác, trả 404");
                return NotFound();
            }

            return PartialView(response);
        }

        /// <summary>
        /// Thêm đối tác tiêu biểu mới và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("StaffSponsorManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> SitePartner_Insert(SitePartnerInsert_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    NLogLogger.LogWarning($"SitePartner_Insert | dữ liệu không hợp lệ: {responseData.Description}");
                    return Json(responseData);
                }

                var requestData = new Request.SitePartnerInsert
                {
                    PartnerName = req.PartnerName,
                    DisplayOrder = req.DisplayOrder,
                    LogoUrl = req.LogoUrl,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.InsertSitePartner(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} tạo đối tác tiêu biểu {req.PartnerName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Lưu thông tin đối tác đã sửa và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("StaffSponsorManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> SitePartner_Update(SitePartnerUpdate_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    NLogLogger.LogWarning($"SitePartner_Update | dữ liệu không hợp lệ: {responseData.Description}");
                    return Json(responseData);
                }

                var requestData = new Request.SitePartnerUpdate
                {
                    PartnerID = req.PartnerID,
                    PartnerName = req.PartnerName,
                    DisplayOrder = req.DisplayOrder,
                    LogoUrl = req.LogoUrl,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.UpdateSitePartner(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} sửa đối tác tiêu biểu {req.PartnerName} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Xóa mềm đối tác và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("StaffSponsorManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> SitePartner_Delete(int partnerID)
        {
            var responseData = new ResponseData();
            try
            {
                if (partnerID <= 0)
                {
                    NLogLogger.LogWarning($"SitePartner_Delete | partnerID={partnerID} | mã không hợp lệ");
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.SitePartnerDelete
                {
                    PartnerID = partnerID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.DeleteSitePartner(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa đối tác tiêu biểu {partnerID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        #region Quản lý năng lực và chứng chỉ
        /// <summary>
        /// Trang Quản lý năng lực và chứng chỉ
        /// </summary>
        [Authorize]
        [AllowPermission("CapabilityManage", UserPermission.IsRead)]
        public IActionResult CapabilityManage()
        {
            return View();
        }

        /// <summary>
        /// Trả các dòng bảng năng lực; API lỗi thì báo "không tải được dữ liệu" thay vì bảng rỗng
        /// </summary>
        [Authorize]
        [AllowPermission("CapabilityManage", UserPermission.IsRead)]
        public async Task<IActionResult> CapabilityManage_Partial(int pageIndex = 1, int pageSize = 100)
        {
            var response = new Response.CapabilityGetList();
            try
            {
                var requestData = new Request.CapabilityGetList
                {
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 100 : pageSize
                };

                response = await _systemManageClient.GetListCapability(requestData);
                if (response == null)
                {
                    NLogLogger.LogWarning($"CapabilityManage_Partial | PageIndex={requestData.PageIndex} | API không trả dữ liệu");
                    ViewBag.LoadError = true;
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                ViewBag.LoadError = true;
            }

            return PartialView(response);
        }

        /// <summary>
        /// Trả form Thêm/Sửa năng lực kèm các vị trí đã có năng lực; sửa bản ghi không tồn tại thì trả 404
        /// </summary>
        [Authorize]
        [AllowPermission("CapabilityManage", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> CapabilityManage_Info(int capabilityID)
        {
            var response = new Response.CapabilityGetDetail();
            try
            {
                ViewBag.ImageRootUrl = _imageUrlOptionsMonitor.CurrentValue.ImageRootUrl;

                var listResponse = await _systemManageClient.GetListCapability(new Request.CapabilityGetList
                {
                    PageIndex = 1,
                    PageSize = 100
                });
                var usedPositions = new Dictionary<int, string>();
                if (listResponse != null && listResponse.Capabilities != null)
                {
                    foreach (var item in listResponse.Capabilities)
                    {
                        if (item.CapabilityID == capabilityID)
                        {
                            continue;
                        }

                        if (!item.Position.HasValue)
                        {
                            continue;
                        }

                        if (usedPositions.ContainsKey(item.Position.Value))
                        {
                            continue;
                        }

                        usedPositions.Add(item.Position.Value, item.Title);
                    }
                }
                ViewBag.UsedPositions = usedPositions;

                if (capabilityID > 0)
                {
                    var requestData = new Request.CapabilityGetDetail
                    {
                        CapabilityID = capabilityID
                    };

                    response = await _systemManageClient.GetDetailCapability(requestData);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            if (capabilityID > 0 && (response == null || response.CapabilityInfo == null))
            {
                NLogLogger.LogWarning($"CapabilityManage_Info | capabilityID={capabilityID} | không tìm thấy năng lực, trả 404");
                return NotFound();
            }

            return PartialView(response);
        }

        /// <summary>
        /// Thêm năng lực mới và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("CapabilityManage", UserPermission.IsInsert)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Capability_Insert(CapabilityInsert_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    NLogLogger.LogWarning($"Capability_Insert | dữ liệu không hợp lệ: {responseData.Description}");
                    return Json(responseData);
                }

                var requestData = new Request.CapabilityInsert
                {
                    Position = req.Position,
                    Icon = req.Icon,
                    Title = req.Title,
                    Description = req.Description,
                    LinkCta = req.LinkCta,
                    CreatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.InsertCapability(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} tạo năng lực {req.Title} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Lưu thông tin năng lực đã sửa và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("CapabilityManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Capability_Update(CapabilityUpdate_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    NLogLogger.LogWarning($"Capability_Update | dữ liệu không hợp lệ: {responseData.Description}");
                    return Json(responseData);
                }

                var requestData = new Request.CapabilityUpdate
                {
                    CapabilityID = req.CapabilityID,
                    Position = req.Position,
                    Icon = req.Icon,
                    Title = req.Title,
                    Description = req.Description,
                    LinkCta = req.LinkCta,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.UpdateCapability(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} sửa năng lực {req.Title} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        /// <summary>
        /// Xóa mềm năng lực và ghi nhật ký thao tác
        /// </summary>
        [AllowPermission("CapabilityManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        public async Task<JsonResult> Capability_Delete(int capabilityID)
        {
            var responseData = new ResponseData();
            try
            {
                if (capabilityID <= 0)
                {
                    NLogLogger.LogWarning($"Capability_Delete | capabilityID={capabilityID} | mã không hợp lệ");
                    responseData.ResponseCode = -60;
                    responseData.Description = "Dữ liệu đầu vào không hợp lệ!";
                    return Json(responseData);
                }

                var requestData = new Request.CapabilityDelete
                {
                    CapabilityID = capabilityID,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.DeleteCapability(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa năng lực {capabilityID} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        [Authorize]
        [AllowPermission("ContactSubmissionManage", UserPermission.IsRead)]
        public async Task<IActionResult> ContactSubmissionManage()
        {
            var viewModel = CreateContactManageInfoViewModel("CUSTOMER");
            try
            {
                var response = await _systemManageClient.GetAllContact(new Request.ContactGetAll());
                var section = BuildContactSection(response?.Contacts, "CUSTOMER");
                viewModel = MapContactManageInfo(section);
            }
            catch (Exception ex)
            {
                // Ignore error, use default
            }
            return View(viewModel);
        }

        [Authorize]
        [AllowPermission("ContactSubmissionManage", UserPermission.IsRead)]
        public async Task<IActionResult> ContactSubmissionManage_Partial(Model.Admin.ContactSubmissionGetList_RequestData request)
        {
            var response = new Response.ContactSubmissionGetListResponse();
            try
            {
                var apiRequest = new Request.ContactSubmissionGetList
                {
                    Keyword = request.Keyword,
                    FormType = request.FormType,
                    Status = request.Status,
                    FromDate = request.FromDate,
                    ToDate = request.ToDate,
                    PageIndex = request.PageIndex <= 0 ? 1 : request.PageIndex,
                    PageSize = request.PageSize <= 0 ? 20 : request.PageSize
                };

                response = await _systemManageClient.ContactSubmission_GetList(apiRequest);
                if (response == null) 
                {
                    response = new Response.ContactSubmissionGetListResponse();
                }
                if (response.Submissions == null) 
                {
                    response.Submissions = new List<APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin.ContactSubmissionViewModel>();
                }
                
                ViewBag.PageIndex = apiRequest.PageIndex;
                ViewBag.PageSize = apiRequest.PageSize;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("ContactSubmissionManage", UserPermission.IsRead)]
        [HttpPost]
        public async Task<JsonResult> ContactSubmission_GetList(string keyword, string formType, string status, int pageIndex, int pageSize)
        {
            var responseData = new DataResponsive<Response.ContactSubmissionGetListResponse>();
            try
            {
                var requestData = new Request.ContactSubmissionGetList
                {
                    Keyword = keyword,
                    FormType = formType ?? "ALL",
                    Status = status ?? "ALL",
                    PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                    PageSize = pageSize <= 0 ? 20 : pageSize
                };

                var response = await _systemManageClient.ContactSubmission_GetList(requestData);
                responseData.ResponseCode = 1;
                responseData.Data = response;
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("ContactSubmissionManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ContactSubmission_UpdateStatus(int submissionId, string status, string adminNote)
        {
            var responseData = new ResponseData();
            try
            {
                var requestData = new Request.ContactSubmissionUpdateStatus
                {
                    SubmissionId = submissionId,
                    Status = status ?? "PENDING",
                    AdminNote = adminNote ?? string.Empty,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.ContactSubmission_UpdateStatus(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;

                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} cập nhật trạng thái liên hệ form #{submissionId} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("ContactSubmissionManage", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ContactSubmission_Delete(int id)
        {
            var responseData = new ResponseData();
            try
            {
                var requestData = new Request.ContactSubmissionDelete
                {
                    SubmissionId = id,
                    DeletedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.ContactSubmission_Delete(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;

                if (response.ResponseCode > 0)
                {
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} xóa liên hệ form #{id} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        #region Thông tin liên hệ
        [AllowPermission("ContactSubmissionManage", UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> Contact_Update(ContactUpdate_Req req)
        {
            var responseData = new ResponseData();
            try
            {
                var normalizedContactType = NormalizeContactType(req.ContactType);
                if (string.IsNullOrWhiteSpace(normalizedContactType))
                {
                    responseData.ResponseCode = -60;
                    responseData.Description = "Loại liên hệ không hợp lệ!";
                    return Json(responseData);
                }

                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Where(x => x.Value.Errors.Count > 0)
                        .Select(x => new
                        {
                            FieldName = x.Key,
                            Message = x.Value.Errors.First().ErrorMessage
                        }).ToList();

                    responseData.ResponseCode = -60;
                    responseData.Description = string.Join("; ", errors.Select(e => e.Message));
                    return Json(responseData);
                }

                var requestData = new Request.ContactUpdate
                {
                    ContactType = normalizedContactType,
                    Representative = NormalizeContactText(req.Representative),
                    Phone = NormalizeContactText(req.Phone),
                    Fax = NormalizeContactText(req.Fax),
                    Email = NormalizeContactText(req.Email),
                    Address = NormalizeContactText(req.Address),
                    LinkGMap = string.Empty,
                    UpdatedBy = IdentityHelper.Username
                };

                var response = await _systemManageClient.UpdateContact(requestData);
                responseData.ResponseCode = response.ResponseCode;
                responseData.Description = response.Description;
                if (response.ResponseCode > 0)
                {
                    var contactTypeLabel = GetContactTypeLabel(normalizedContactType);
                    _usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = $"Tài khoản {IdentityHelper.Username} cập nhật thông tin liên hệ {contactTypeLabel} thành công",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        private static ContactManageSection_ViewModel CreateDefaultContactSection(string contactType)
        {
            var normalizedContactType = NormalizeContactType(contactType);
            return new ContactManageSection_ViewModel
            {
                ContactType = normalizedContactType,
                ContactTypeLabel = GetContactTypeLabel(normalizedContactType),
                SectionTitle = GetContactSectionTitle(normalizedContactType)
            };
        }

        private static ContactManageSection_ViewModel BuildContactSection(IEnumerable<Response.ContactInfo>? contacts, string contactType)
        {
            var normalizedContactType = NormalizeContactType(contactType);
            var viewModel = CreateDefaultContactSection(normalizedContactType);
            var contact = contacts?.FirstOrDefault(x => NormalizeContactType(x.ContactType) == normalizedContactType);
            if (contact == null)
            {
                return viewModel;
            }

            viewModel.ContactID = contact.ContactID;
            viewModel.Representative = contact.Representative ?? string.Empty;
            viewModel.Phone = contact.Phone ?? string.Empty;
            viewModel.Fax = contact.Fax ?? string.Empty;
            viewModel.Email = contact.Email ?? string.Empty;
            viewModel.Address = contact.Address ?? string.Empty;
            viewModel.UpdatedAt = contact.UpdatedAt;
            return viewModel;
        }

        private static ContactManageInfo_ViewModel CreateContactManageInfoViewModel(string contactType)
        {
            var normalizedContactType = NormalizeContactType(contactType);
            return new ContactManageInfo_ViewModel
            {
                ContactType = normalizedContactType,
                ContactTypeLabel = GetContactTypeLabel(normalizedContactType),
                SectionTitle = GetContactSectionTitle(normalizedContactType)
            };
        }

        private static ContactManageInfo_ViewModel MapContactManageInfo(ContactManageSection_ViewModel section)
        {
            return new ContactManageInfo_ViewModel
            {
                ContactType = section.ContactType,
                ContactTypeLabel = section.ContactTypeLabel,
                SectionTitle = section.SectionTitle,
                Representative = section.Representative,
                Phone = section.Phone,
                Fax = section.Fax,
                Email = section.Email,
                Address = section.Address
            };
        }

        private static string NormalizeContactType(string? contactType)
        {
            var normalized = string.IsNullOrWhiteSpace(contactType)
                ? string.Empty
                : contactType.Trim().ToUpperInvariant();

            return normalized == "CUSTOMER" || normalized == "PARTNER"
                ? normalized
                : string.Empty;
        }

        private static string NormalizeContactText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private static string GetContactTypeLabel(string contactType)
        {
            return NormalizeContactType(contactType) == "PARTNER" ? "Đại lý" : "Khách hàng";
        }

        private static string GetContactSectionTitle(string contactType)
        {
            return NormalizeContactType(contactType) == "PARTNER"
                ? "Thông tin liên hệ dành cho đại lý"
                : "Thông tin liên hệ dành cho khách hàng";
        }

    }
}
