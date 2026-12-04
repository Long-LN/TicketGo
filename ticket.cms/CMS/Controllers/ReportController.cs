using Azure;
using Azure.Core;
using ClosedXML.Excel;
using CMS.Controllers.Common;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Lib.Utils;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using APIClient.Ticket.Admin.APIClient;
using APIClient.Ticket.Admin.IAPIClient;
using Request = APIClient.Ticket.Admin.Models.ClientRequest.TicketAPIsAdmin;
using Response = APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.CodeAnalysis.Operations;
using Newtonsoft.Json;
using System.Globalization;
using System.Reactive.Concurrency;
using static DataAccess.Ticket.DTO.CategoryDTO;
using static Lib.Utils.Enum.Enums;

using AdminTicketRequest = APIClient.Ticket.Admin.Models.RequestData.ClientRequest;
using AdminTicketResponse = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse;

namespace CMS.Controllers
{
    public class ReportController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private CommonLib CommonLib = new CommonLib();
        private readonly IReportClient reportClient;
        private readonly IShowClient showClient;
        private readonly IScheduleClient scheduleClient;
        private readonly ITicketClient ticketClient;

        public ReportController(
            ILogger<HomeController> logger,
            IReportClient reportClient,
            IShowClient showClient,
            IScheduleClient scheduleClient,
            ITicketClient ticketClient)
        {
            _logger = logger;
            this.reportClient = reportClient;
            this.showClient = showClient;
            this.scheduleClient = scheduleClient;
            this.ticketClient = ticketClient;
        }

        #region Báo cáo tổng hợp
        private DataAccess.Ticket.DTO.ReportSalesSummaryResponse MapReportSalesSummaryResponse(APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin.ReportSalesSummaryResponse source)
        {
            var response = new DataAccess.Ticket.DTO.ReportSalesSummaryResponse();
            if (source == null) return response;
            
            if (source.Footer != null)
            {
                response.Footer = new DataAccess.Ticket.DTO.ReportSalesSummaryFooter
                {
                    TotalSchedules = source.Footer.TotalSchedules,
                    SumTotalOrderCount = source.Footer.SumTotalOrderCount,
                    SumPaidOrderCount = source.Footer.SumPaidOrderCount,
                    SumCanceledOrderCount = source.Footer.SumCanceledOrderCount,
                    SumTotalSeatCount = source.Footer.SumTotalSeatCount,
                    SumPaidSeatCount = source.Footer.SumPaidSeatCount,
                    SumCanceledSeatCount = source.Footer.SumCanceledSeatCount,
                    SumCheckedInSeats = source.Footer.SumCheckedInSeats,
                    SumNotCheckedInSeats = source.Footer.SumNotCheckedInSeats,
                    SumTotalRevenue = source.Footer.SumTotalRevenue
                };
            }

            if (source.GridData != null)
            {
                foreach (var item in source.GridData)
                {
                    response.GridData.Add(new DataAccess.Ticket.DTO.ReportSalesSummary
                    {
                        ScheduleId = item.ScheduleId,
                        StartTime = item.StartTime,
                        ShowName = item.ShowName,
                        TotalOrderCount = item.TotalOrderCount,
                        PaidOrderCount = item.PaidOrderCount,
                        CanceledOrderCount = item.CanceledOrderCount,
                        TotalSeatCount = item.TotalSeatCount,
                        PaidSeatCount = item.PaidSeatCount,
                        CanceledSeatCount = item.CanceledSeatCount,
                        CheckedInSeats = item.CheckedInSeats,
                        NotCheckedInSeats = item.NotCheckedInSeats,
                        OccupancyRate = item.OccupancyRate,
                        TotalRevenue = item.TotalRevenue
                    });
                }
            }
            return response;
        }
        [Authorize]
        [AllowPermission("ReportSalesSummary", UserPermission.IsRead)]
        public async Task<IActionResult> ReportSalesSummary()
        {
            ViewBag.FromDate = DateTime.Now.AddDays(-7);
            ViewBag.ToDate = DateTime.Now;
            try
            {
                var showResponse = await ticketClient.GetTicketShowDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketShowDropdown
                {
                    Keyword = string.Empty
                });
                ViewBag.Shows = showResponse?.ResponseCode > 0 && showResponse.Data?.Shows != null
                    ? showResponse.Data.Shows
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketShowDropdownItemDto>();

                var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
                {
                    ShowId = null
                });
                ViewBag.Schedules = scheduleResponse?.ResponseCode > 0 && scheduleResponse.Data?.Schedules != null
                    ? scheduleResponse.Data.Schedules
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>();
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View();
        }

        [Authorize]
        [AllowPermission("ReportSalesSummary", UserPermission.IsRead)]
        public async Task<IActionResult> ReportSalesSummary_Partial(string fromDate, string toDate, int? showID, int? scheduleID, string? keyWord, int pageIndex, int pageSize)
        {
            var response = new ReportSalesSummaryResponse();
            try
            {
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                scheduleID = scheduleID <= 0 ? null : scheduleID;
                var req = new Request.ReportSalesSummary { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = pageIndex, PageSize = pageSize };
                var res = await reportClient.GetSalesSummary(req);
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    response = MapReportSalesSummaryResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                    response = new ReportSalesSummaryResponse();
                }


                if (code < 0)
                {
                    NLogLogger.LogInfo($"{logID} | ReportSalesSummary code: {code} | message: {message}");
                }
                ViewBag.TotalRecords = totalRecords <= 0 ? 1 : totalRecords;
                ViewBag.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
                ViewBag.PageSize = pageSize <= 0 ? 20 : pageSize;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("ReportSalesSummary", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> ReportSalesSummary_ExportToExcel(string fromDate, string toDate, int? showID, int? scheduleID, string? keyWord)
        {
            var data = new List<ReportSalesSummary>();
            try
            {
                // 1. Lấy dữ liệu từ Database (Ví dụ lấy danh sách ghế của rạp)
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                var pageSize = 10000;
                scheduleID = scheduleID <= 0 ? null : scheduleID;
                var req = new Request.ReportSalesSummary { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = 1, PageSize = pageSize };
                var res = await reportClient.GetSalesSummary(req);
                ReportSalesSummaryResponse? responseData = null;
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    responseData = MapReportSalesSummaryResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                }
                if (responseData == null)
                {
                    responseData = new ReportSalesSummaryResponse();
                }

                // 3. Xử lý nếu dữ liệu lớn
                data = responseData.GridData;
                int totalPage = 0;
                if (totalRecords > 0)
                {
                    totalPage = (int)(totalRecords / pageSize);
                    if (totalRecords % pageSize > 0) { totalPage += 1; }
                }
                NLogLogger.LogInfo(logID + " |ReportSalesSummary_ExportToExcel totalPage:" + totalPage);
                
                if (totalPage > 1)
                {
                    for (int i = 2; i <= totalPage; i++)
                    {
                        var loopReq = new Request.ReportSalesSummary { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = i, PageSize = pageSize };
                        var loopRes = await reportClient.GetSalesSummary(loopReq);
                        if (loopRes?.Data?.Data != null && loopRes.Data.Data.GridData.Any())
                        {
                            var resultTask = MapReportSalesSummaryResponse(loopRes.Data.Data);
                            data.AddRange(resultTask.GridData);
                        }
                    }
                }

                // Không còn block kiểm tra !data.Any() vì muốn in ra Header/Footer dù ko có data

                // 4. Nếu có dữ liệu, thực hiện tạo file Excel
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("BaoCao");
                    var currentRow = 1;

                    // --- 1. TIÊU ĐỀ CHÍNH (Dòng 1) ---
                    var titleRange = worksheet.Range(currentRow, 1, currentRow, 16).Merge();
                    titleRange.Value = "BÁO CÁO TỔNG HỢP DOANH THU";
                    titleRange.Style.Font.Bold = true;
                    titleRange.Style.Font.FontSize = 16;
                    titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Row(currentRow).Height = 30;
                    currentRow++; // Chuyển xuống dòng 2 để bắt đầu làm Header bảng

                    // --- 2. TẠO HEADER BẢNG (Dòng 2 & 3) ---
                    // STT, Show diễn, Lịch diễn (Merge dọc 2 hàng)
                    worksheet.Range(currentRow, 1, currentRow + 1, 1).Merge().Value = "STT";
                    worksheet.Range(currentRow, 2, currentRow + 1, 2).Merge().Value = "Show diễn";
                    worksheet.Range(currentRow, 3, currentRow + 1, 3).Merge().Value = "Lịch diễn";

                    // Nhóm Đơn vé
                    worksheet.Range(currentRow, 4, currentRow, 6).Merge().Value = "Đơn vé";
                    worksheet.Cell(currentRow + 1, 4).Value = "Tổng số đơn vé";
                    worksheet.Cell(currentRow + 1, 5).Value = "Số đơn thành công";
                    worksheet.Cell(currentRow + 1, 6).Value = "Số đơn hủy";

                    // Nhóm Số ghế
                    worksheet.Range(currentRow, 7, currentRow, 9).Merge().Value = "Số ghế";
                    worksheet.Cell(currentRow + 1, 7).Value = "Tổng số ghế đã bán";
                    worksheet.Cell(currentRow + 1, 8).Value = "Số ghế thành công";
                    worksheet.Cell(currentRow + 1, 9).Value = "Số ghế hủy";

                    // Nhóm Check-in
                    worksheet.Range(currentRow, 10, currentRow, 12).Merge().Value = "Check-in";
                    worksheet.Cell(currentRow + 1, 10).Value = "Số ghế check-in thành công";
                    worksheet.Cell(currentRow + 1, 11).Value = "Số ghế không check-in";

                    // Nhóm loại khách hàng
                    worksheet.Cell(currentRow + 1, 12).Value = "Tỷ lệ lấp đầy (%)";

                    // Nhóm Doanh thu
                    worksheet.Range(currentRow, 13, currentRow + 1, 13).Merge().Value = "Tổng doanh thu";

                    // Style cho Header
                    var headerRange = worksheet.Range(currentRow, 1, currentRow + 1, 13);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    headerRange.Style.Alignment.WrapText = true;

                    currentRow += 2; // Bắt đầu đổ dữ liệu từ dòng 4
                    int startDataRow = currentRow;

                    // --- 3. ĐỔ DỮ LIỆU VÀO BODY ---
                    int stt = 1;
                    foreach (var item in data)
                    {
                        worksheet.Cell(currentRow, 1).Value = stt++;
                        worksheet.Cell(currentRow, 2).Value = item.ShowName;
                        worksheet.Cell(currentRow, 3).Value = item.StartTime.ToString("dd/MM/yyyy HH:mm:ss");

                        // Gán giá trị kiểu số (Number) thay vì String để Excel hiểu được dữ liệu
                        worksheet.Cell(currentRow, 4).Value = item.TotalOrderCount;
                        worksheet.Cell(currentRow, 5).Value = item.PaidOrderCount;
                        worksheet.Cell(currentRow, 6).Value = item.CanceledOrderCount;

                        worksheet.Cell(currentRow, 7).Value = item.TotalSeatCount;
                        worksheet.Cell(currentRow, 8).Value = item.PaidSeatCount;
                        worksheet.Cell(currentRow, 9).Value = item.CanceledSeatCount;

                        worksheet.Cell(currentRow, 10).Value = item.CheckedInSeats;
                        worksheet.Cell(currentRow, 11).Value = item.NotCheckedInSeats;

                        worksheet.Cell(currentRow, 12).Value = item.OccupancyRate;
                        worksheet.Cell(currentRow, 13).Value = item.TotalRevenue;

                        // Kẻ bảng cho dòng hiện tại
                        var rowRange = worksheet.Range(currentRow, 1, currentRow, 13);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                        currentRow++;
                    }

                    // --- 3.5. THÊM DÒNG FOOTER TỔNG HỢP ---
                    if (responseData.Footer != null)
                    {
                        var footerRow = currentRow;
                        worksheet.Cell(footerRow, 1).Value = "TỔNG CỘNG:";
                        worksheet.Range(footerRow, 1, footerRow, 3).Merge();
                        worksheet.Range(footerRow, 1, footerRow, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Range(footerRow, 1, footerRow, 13).Style.Font.Bold = true;
                        worksheet.Range(footerRow, 1, footerRow, 13).Style.Fill.BackgroundColor = XLColor.LightGoldenrodYellow;

                        worksheet.Cell(footerRow, 4).Value = responseData.Footer.SumTotalOrderCount;
                        worksheet.Cell(footerRow, 5).Value = responseData.Footer.SumPaidOrderCount;
                        worksheet.Cell(footerRow, 6).Value = responseData.Footer.SumCanceledOrderCount;

                        worksheet.Cell(footerRow, 7).Value = responseData.Footer.SumTotalSeatCount;
                        worksheet.Cell(footerRow, 8).Value = responseData.Footer.SumPaidSeatCount;
                        worksheet.Cell(footerRow, 9).Value = responseData.Footer.SumCanceledSeatCount;

                        worksheet.Cell(footerRow, 10).Value = responseData.Footer.SumCheckedInSeats;
                        worksheet.Cell(footerRow, 11).Value = responseData.Footer.SumNotCheckedInSeats;

                        worksheet.Cell(footerRow, 12).Value = "-";
                        worksheet.Cell(footerRow, 13).Value = responseData.Footer.SumTotalRevenue;
                        
                        var rowRange = worksheet.Range(footerRow, 1, footerRow, 16);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                        currentRow++;
                    }

                    // --- 4. ĐỊNH DẠNG SAU KHI ĐỔ DỮ LIỆU ---
                    // Định dạng dấu phân cách hàng nghìn (#,##0) cho các cột số (từ cột 4 đến 16)
                    worksheet.Range(startDataRow, 4, currentRow - 1, 13).Style.NumberFormat.Format = "#,##0";

                    // Tự động căn chỉnh độ rộng cột
                    worksheet.Columns().AdjustToContents();

                    // Cố định Header (Freeze Panes) để khi cuộn xuống vẫn thấy tiêu đề
                    worksheet.SheetView.FreezeRows(3);

                    // 5. Xuất file
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        stream.Position = 0;
                        var content = stream.ToArray();

                        string fileName = $"Bao_Cao_Tong_Hop_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nếu có
                NLogLogger.PublishException(ex);
                return BadRequest("Đã xảy ra lỗi khi xuất file Excel.");
            }
        }
        #endregion


        #region Báo cáo chi tiết bán vé
        private ReportSalesDetailResponse MapReportSalesDetailResponse(APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin.ReportSalesDetailResponse source)
        {
            var response = new ReportSalesDetailResponse();
            if (source == null) return response;
            
            if (source.Footer != null)
            {
                response.Footer = new ReportSalesDetailFooter
                {
                    TotalRecords = source.Footer.TotalRecords,
                    SumSeatCount = source.Footer.SumSeatCount,
                    SumOrderValue = source.Footer.SumOrderValue,
                    SumFeeAmount = source.Footer.SumFeeAmount,
                    SumDiscountAmount = source.Footer.SumDiscountAmount,
                    SumFinalAmount = source.Footer.SumFinalAmount
                };
            }

            if (source.GridData != null)
            {
                foreach (var item in source.GridData)
                {
                    response.GridData.Add(new ReportSalesDetail
                    {
                        STT = item.STT,
                        OrderTime = item.OrderTime,
                        OrderTimeStr = item.OrderTimeStr,
                        OrderCode = item.OrderCode,
                        TransactionCode = item.TransactionCode,
                        ShowName = item.ShowName,
                        HallName = item.HallName,
                        ScheduleTime = item.ScheduleTime,
                        ScheduleTimeStr = item.ScheduleTimeStr,
                        CustomerName = item.CustomerName,
                        CustomerEmail = item.CustomerEmail,
                        CustomerPhone = item.CustomerPhone,
                        SeatCount = item.SeatCount,
                        SeatNames = item.SeatNames,
                        OrderValue = item.OrderValue,
                        FeeAmount = item.FeeAmount,
                        VoucherCode = item.VoucherCode,
                        DiscountAmount = item.DiscountAmount,
                        FinalAmount = item.FinalAmount,
                        PaymentMethod = item.PaymentMethod,
                        Description = item.Description
                    });
                }
            }
            return response;
        }

        [Authorize]
        [AllowPermission("ReportSalesDetail", UserPermission.IsRead)]
        public async Task<IActionResult> ReportSalesDetail()
        {
            ViewBag.FromDate = DateTime.Now.AddDays(-7);
            ViewBag.ToDate = DateTime.Now;
            try
            {
                var showResponse = await ticketClient.GetTicketShowDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketShowDropdown
                {
                    Keyword = string.Empty
                });
                ViewBag.Shows = showResponse?.ResponseCode > 0 && showResponse.Data?.Shows != null
                    ? showResponse.Data.Shows
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketShowDropdownItemDto>();

                var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
                {
                    ShowId = null
                });
                ViewBag.Schedules = scheduleResponse?.ResponseCode > 0 && scheduleResponse.Data?.Schedules != null
                    ? scheduleResponse.Data.Schedules
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>();
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View();
        }

        /// <summary>
        /// AJAX endpoint: trả về danh sách lịch diễn theo showID để render cascade dropdown
        /// </summary>
        [Authorize]
        [AllowPermission("ReportSalesDetail", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> GetSchedulesByShow(int? showID)
        {
            try
            {
                var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
                {
                    ShowId = showID.HasValue && showID.Value > 0 ? showID.Value : null
                });
                var schedules = scheduleResponse?.ResponseCode > 0 && scheduleResponse.Data?.Schedules != null
                    ? scheduleResponse.Data.Schedules
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>();

                return Json(schedules.Select(s => new
                {
                    value = s.ScheduleId,
                    text = s.StartTime.HasValue ? s.StartTime.Value.ToString("dd/MM/yyyy HH:mm") : string.Empty
                }));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new List<object>());
            }
        }

        [Authorize]
        [AllowPermission("ReportSalesDetail", UserPermission.IsRead)]
        public async Task<IActionResult> ReportSalesDetail_Partial(string fromDate, string toDate, int? showID, int? scheduleID, string? keyWord, int pageIndex, int pageSize)
        {
            var response = new ReportSalesDetailResponse();
            try
            {
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                scheduleID = scheduleID <= 0 ? null : scheduleID;
                var req = new Request.ReportSalesDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = pageIndex, PageSize = pageSize };
                var res = await reportClient.GetSalesDetail(req);
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    response = MapReportSalesDetailResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                    response = new ReportSalesDetailResponse();
                }


                if (code <= 0)
                {
                    NLogLogger.LogInfo($"{logID} | ReportSalesDetail code: {code} | message: {message}");
                }

                ViewBag.ErrorCode = code;
                ViewBag.ErrorMessage = message;
                ViewBag.TotalRecords = totalRecords <= 0 ? 1 : totalRecords;
                ViewBag.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
                ViewBag.PageSize = pageSize <= 0 ? 20 : pageSize;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("ReportSalesDetail", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> ReportSalesDetail_ExportToExcel(string fromDate, string toDate, int? showID, int? scheduleID, string? keyWord)
        {
            var data = new List<ReportSalesDetail>();
            try
            {
                // 1. Lấy dữ liệu từ Database (Ví dụ lấy danh sách ghế của rạp)
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                scheduleID = scheduleID <= 0 ? null : scheduleID;
                var pageSize = 10000;
                var req = new Request.ReportSalesDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = 1, PageSize = pageSize };
                var res = await reportClient.GetSalesDetail(req);
                ReportSalesDetailResponse? responseData = null;
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    responseData = MapReportSalesDetailResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                }
                if (responseData == null)
                {
                    responseData = new ReportSalesDetailResponse();
                }


                // 3. Xử lý nếu dữ liệu lớn
                data = responseData.GridData;
                int totalPage = 0;
                if (totalRecords > 0)
                {
                    totalPage = (int)(totalRecords / pageSize);
                    if (totalRecords % pageSize > 0) { totalPage += 1; }
                }
                NLogLogger.LogInfo(logID + " |ReportSalesDetail_ExportToExcel totalPage:" + totalPage);
                if (totalPage > 1)
                {
                    for (int i = 2; i <= totalPage; i++)
                    {
                        var loopReq = new Request.ReportSalesDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, KeyWord = keyWord, PageIndex = i, PageSize = pageSize };
                        var loopRes = await reportClient.GetSalesDetail(loopReq);
                        if (loopRes?.Data?.Data != null && loopRes.Data.Data.GridData.Any())
                        {
                            var resultTask = MapReportSalesDetailResponse(loopRes.Data.Data);
                            data.AddRange(resultTask.GridData);
                        }
                    }
                }

                // 4. Nếu có dữ liệu (hoặc không có, vẫn in ra Header/Footer), thực hiện tạo file Excel
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("BaoCao");

                    // 1. TẠO TIÊU ĐỀ LỚN (Dòng 1)
                    var titleRange = worksheet.Range(1, 1, 1, 18).Merge();
                    titleRange.Value = "BÁO CÁO CHI TIẾT BÁN VÉ";
                    titleRange.Style.Font.Bold = true;
                    titleRange.Style.Font.FontSize = 16;
                    titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Row(1).Height = 30; // Tăng chiều cao cho dòng tiêu đề chính

                    // 2. THIẾT LẬP HEADER BẢNG (Dòng 2)
                    var currentRow = 2;
                    string[] headers = {
                        "STT", "Thời gian", "Mã đơn vé", "Mã giao dịch",
                        "Show diễn", "Rạp diễn", "Lịch diễn", "Khách hàng", "Email KH",
                        "SĐT KH", "Số lượng ghế", "Giá trị đơn hàng", "Phí (VNĐ)", "Mã Voucher", "Giảm giá",
                        "Thành tiền (VNĐ)", "Phương thức thanh toán", "Mô tả"
                    };

                    for (int i = 0; i < headers.Length; i++)
                    {
                        var cell = worksheet.Cell(currentRow, i + 1);
                        cell.Value = headers[i];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; // Kẻ viền cho tiêu đề
                    }

                    // 3. ĐỔ DỮ LIỆU VÀO BODY (Bắt đầu từ dòng 3)
                    int startDataRow = currentRow + 1;

                    foreach (var item in data)
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = item.STT;
                        worksheet.Cell(currentRow, 2).Value = !string.IsNullOrEmpty(item.OrderTimeStr) ? item.OrderTimeStr : item.OrderTime.ToString("dd/MM/yyyy HH:mm:ss");
                        worksheet.Cell(currentRow, 3).Value = item.OrderCode;
                        worksheet.Cell(currentRow, 4).Value = item.TransactionCode;
                        worksheet.Cell(currentRow, 5).Value = item.ShowName;
                        worksheet.Cell(currentRow, 6).Value = item.HallName;
                        worksheet.Cell(currentRow, 7).Value = !string.IsNullOrEmpty(item.ScheduleTimeStr) ? item.ScheduleTimeStr : item.ScheduleTime?.ToString("dd/MM/yyyy HH:mm:ss");
                        worksheet.Cell(currentRow, 8).Value = item.CustomerName;
                        worksheet.Cell(currentRow, 9).Value = item.CustomerEmail;
                        worksheet.Cell(currentRow, 10).Value = item.CustomerPhone;

                        // Lưu ý: Gán giá trị kiểu số trực tiếp để Excel có thể tính toán (SUM, AVG)
                        worksheet.Cell(currentRow, 11).Value = item.SeatCount;
                        worksheet.Cell(currentRow, 12).Value = item.OrderValue;
                        worksheet.Cell(currentRow, 13).Value = item.FeeAmount;
                        worksheet.Cell(currentRow, 14).Value = item.VoucherCode;
                        worksheet.Cell(currentRow, 15).Value = item.DiscountAmount;
                        worksheet.Cell(currentRow, 16).Value = item.FinalAmount;

                        worksheet.Cell(currentRow, 17).Value = item.PaymentMethod;
                        worksheet.Cell(currentRow, 18).Value = item.Description;
                    }

                    // 3.5. THÊM DÒNG FOOTER TỔNG HỢP
                    if (responseData.Footer != null)
                    {
                        currentRow++;
                        var footerRow = currentRow;
                        worksheet.Cell(footerRow, 1).Value = "TỔNG CỘNG:";
                        worksheet.Range(footerRow, 1, footerRow, 10).Merge();
                        worksheet.Range(footerRow, 1, footerRow, 10).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Range(footerRow, 1, footerRow, 18).Style.Font.Bold = true;
                        worksheet.Range(footerRow, 1, footerRow, 18).Style.Fill.BackgroundColor = XLColor.LightGoldenrodYellow;

                        worksheet.Cell(footerRow, 11).Value = responseData.Footer.SumSeatCount;
                        decimal sumOrderValue = 0;
                        decimal.TryParse(responseData.Footer.SumOrderValue, out sumOrderValue);
                        worksheet.Cell(footerRow, 12).Value = sumOrderValue;
                        worksheet.Cell(footerRow, 13).Value = responseData.Footer.SumFeeAmount;
                        
                        worksheet.Cell(footerRow, 15).Value = responseData.Footer.SumDiscountAmount;
                        worksheet.Cell(footerRow, 16).Value = responseData.Footer.SumFinalAmount;

                        worksheet.Range(footerRow, 11, footerRow, 16).Style.NumberFormat.Format = "#,##0";
                    }

                    // 4. ĐỊNH DẠNG BẢNG & SỐ
                    if (currentRow >= startDataRow)
                    {
                        var dataRange = worksheet.Range(2, 1, currentRow, 18);
                        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin; // Kẻ toàn bộ lưới bảng
                        dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                        // Định dạng số có dấu phân cách hàng nghìn cho các cột tiền (chỉ cho phần data)
                        if (currentRow > startDataRow || (currentRow == startDataRow && data.Count > 0)) {
                            worksheet.Range(startDataRow, 11, currentRow, 11).Style.NumberFormat.Format = "#,##0";
                            worksheet.Range(startDataRow, 13, currentRow, 13).Style.NumberFormat.Format = "#,##0";
                            worksheet.Range(startDataRow, 15, currentRow, 16).Style.NumberFormat.Format = "#,##0";
                        }
                    }

                    // 5. HOÀN THIỆN
                    worksheet.Columns().AdjustToContents(); // Tự động giãn rộng cột
                    worksheet.SheetView.FreezeRows(2);     // Cố định dòng tiêu đề chính và tiêu đề bảng

                    // 6. XUẤT FILE
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        stream.Position = 0; // Reset vị trí stream trước khi trả về
                        var content = stream.ToArray();

                        string fileName = $"Bao_Cao_Chi_Tiet_Ban_Ve_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nếu có
                NLogLogger.PublishException(ex);
                return BadRequest("Đã xảy ra lỗi khi xuất file Excel.");
            }
        }
        #endregion

        private ReportCancelDetailResponse MapReportCancelDetailResponse(APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin.ReportCancelDetailResponse source)
        {
            var response = new ReportCancelDetailResponse();
            if (source == null) return response;
            
            if (source.Footer != null)
            {
                response.Footer = new ReportCancelDetailFooter
                {
                    TotalRecords = source.Footer.TotalRecords,
                    TotalSeatCount = source.Footer.TotalSeatCount,
                    TotalOrderValue = source.Footer.TotalOrderValue,
                    TotalFeeAmount = source.Footer.TotalFeeAmount,
                    TotalFinalAmount = source.Footer.TotalFinalAmount
                };
            }

            if (source.GridData != null)
            {
                foreach (var item in source.GridData)
                {
                    response.GridData.Add(new ReportCancelDetail
                    {
                        STT = item.STT,
                        PurchaseTime = item.PurchaseTime,
                        CancelTime = item.CancelTime,
                        OrderCode = item.OrderCode,
                        ShowName = item.ShowName,
                        ScheduleTime = item.ScheduleTime,
                        CustomerName = item.CustomerName,
                        CustomerEmail = item.CustomerEmail,
                        CustomerPhone = item.CustomerPhone,
                        SeatCount = item.SeatCount,
                        OrderValue = item.OrderValue,
                        FeeAmount = item.FeeAmount,
                        FinalAmount = item.FinalAmount,
                        PaymentMethod = item.PaymentMethod,
                        Description = item.Description,
                        CancelType = item.CancelType,
                        CancelReason = item.CancelReason
                    });
                }
            }
            return response;
        }

        #region Báo cáo chi tiết hủy vé
        [Authorize]
        [AllowPermission("ReportCancelDetail", UserPermission.IsRead)]
        public async Task<IActionResult> ReportCancelDetail()
        {
            ViewBag.FromDate = DateTime.Now.AddDays(-7);
            ViewBag.ToDate = DateTime.Now;
            try
            {
                var showResponse = await ticketClient.GetTicketShowDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketShowDropdown
                {
                    Keyword = string.Empty
                });
                ViewBag.Shows = showResponse?.ResponseCode > 0 && showResponse.Data?.Shows != null
                    ? showResponse.Data.Shows
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketShowDropdownItemDto>();

                var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
                {
                    ShowId = null
                });
                ViewBag.Schedules = scheduleResponse?.ResponseCode > 0 && scheduleResponse.Data?.Schedules != null
                    ? scheduleResponse.Data.Schedules
                    : new List<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>();
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return View();
        }

        [Authorize]
        [AllowPermission("ReportCancelDetail", UserPermission.IsRead)]
        public async Task<IActionResult> ReportCancelDetail_Partial(string fromDate, string toDate, int? showID, int? scheduleID, string? cancelType, string? keyword, int pageIndex, int pageSize)
        {
            var response = new ReportCancelDetailResponse();
            try
            {
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                scheduleID = scheduleID <= 0 ? null : scheduleID;

                var req = new Request.ReportCancelDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, CancelType = cancelType, KeyWord = keyword, PageIndex = pageIndex, PageSize = pageSize };
                var res = await reportClient.GetCancelDetail(req);
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    response = MapReportCancelDetailResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                    response = new ReportCancelDetailResponse();
                }


                if (code <= 0)
                {
                    NLogLogger.LogInfo($"{logID} | ReportCancelDetail code: {code} | message: {message}");
                }

                ViewBag.TotalRecords = totalRecords <= 0 ? 1 : totalRecords;
                ViewBag.PageIndex = pageIndex <= 0 ? 1 : pageIndex;
                ViewBag.PageSize = pageSize <= 0 ? 20 : pageSize;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }
            return PartialView(response);
        }

        [Authorize]
        [AllowPermission("ReportCancelDetail", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> ReportCancelDetail_ExportToExcel(string fromDate, string toDate, int? showID, int? scheduleID, string? cancelType, string? keyword)
        {
            var data = new List<ReportCancelDetail>();
            try
            {
                string[] dateFormats = { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" };
                var fDate = DateTime.Now.AddDays(-7);
                var tDate = DateTime.Now;
                if (!string.IsNullOrEmpty(fromDate))
                {
                    if (DateTime.TryParseExact(fromDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
                    {
                        fDate = parsedFrom;
                    }
                }

                if (!string.IsNullOrEmpty(toDate))
                {
                    if (DateTime.TryParseExact(toDate, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
                    {
                        tDate = parsedTo.TimeOfDay == TimeSpan.Zero ? parsedTo.Date.AddDays(1).AddTicks(-1) : parsedTo;
                    }
                }

                var logID = DateTime.Now.Ticks.ToString();
                var totalRecords = 0;
                var code = 0;
                var message = "";
                showID = showID <= 0 ? null : showID;
                scheduleID = scheduleID <= 0 ? null : scheduleID;
                var pageSize = 10000;

                var req = new Request.ReportCancelDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, CancelType = cancelType, KeyWord = keyword, PageIndex = 1, PageSize = pageSize };
                var res = await reportClient.GetCancelDetail(req);
                ReportCancelDetailResponse? responseData = null;
                if (res != null && res.Data != null) {
                    totalRecords = res.Data.TotalRecords;
                    code = res.ResponseCode;
                    message = res.Description;
                    responseData = MapReportCancelDetailResponse(res.Data.Data);
                } else {
                    code = res != null ? res.ResponseCode : -1;
                    if (res != null && !string.IsNullOrEmpty(res.Description)) message = res.Description;
                }
                if (responseData == null)
                {
                    responseData = new ReportCancelDetailResponse();
                }


                data = responseData.GridData;
                int totalPage = 0;
                if (totalRecords > 0)
                {
                    totalPage = (int)(totalRecords / pageSize);
                    if (totalRecords % pageSize > 0) { totalPage += 1; }
                }
                NLogLogger.LogInfo(logID + " |ReportCancelDetail_ExportToExcel totalPage:" + totalPage);
                if (totalPage > 1)
                {
                    for (int i = 2; i <= totalPage; i++)
                    {
                        var loopReq = new Request.ReportCancelDetail { FromDate = fDate, ToDate = tDate, ShowID = showID, ScheduleID = scheduleID, CancelType = cancelType, KeyWord = keyword, PageIndex = i, PageSize = pageSize };
                        var loopRes = await reportClient.GetCancelDetail(loopReq);
                        if (loopRes?.Data?.Data != null && loopRes.Data.Data.GridData.Any())
                        {
                            var resultTask = MapReportCancelDetailResponse(loopRes.Data.Data);
                            data.AddRange(resultTask.GridData);
                        }
                    }
                }

                // Tạo file Excel với OpenXML / ClosedXML
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("BaoCao");
                    var currentRow = 1;

                    // 1. TIÊU ĐỀ BÁO CÁO (Dòng 1)
                    var titleCell = worksheet.Range(currentRow, 1, currentRow, 18).Merge();
                    titleCell.Value = "BÁO CÁO CHI TIẾT HỦY VÉ";
                    titleCell.Style.Font.Bold = true;
                    titleCell.Style.Font.FontSize = 16;
                    titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Row(currentRow).Height = 30;
                    currentRow++;

                    // 2. HEADER BẢNG (Dòng 2)
                    string[] headers = {
                        "STT", "Thời gian mua vé", "Thời gian hủy vé", "Mã đơn vé", "Show diễn",
                        "Lịch diễn", "Khách hàng", "Email KH", "SĐT KH",
                        "Số lượng ghế", "Giá trị đơn hàng", "Phí (VNĐ)", "Thành tiền (VNĐ)",
                        "Phương thức thanh toán", "Mô tả", "Loại hủy", "Lý do hủy vé"
                    };

                    for (int i = 0; i < headers.Length; i++)
                    {
                        var cell = worksheet.Cell(currentRow, i + 1);
                        cell.Value = headers[i];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }

                    // 3. BODY DỮ LIỆU
                    int stt = 1;
                    int startDataRow = currentRow + 1;

                    foreach (var item in data)
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = stt++;
                        worksheet.Cell(currentRow, 2).Value = !string.IsNullOrEmpty(item.PurchaseTime) ? item.PurchaseTime : "";
                        worksheet.Cell(currentRow, 3).Value = !string.IsNullOrEmpty(item.CancelTime) ? item.CancelTime : "";
                        worksheet.Cell(currentRow, 4).Value = item.OrderCode;
                        worksheet.Cell(currentRow, 5).Value = item.ShowName;
                        worksheet.Cell(currentRow, 6).Value = !string.IsNullOrEmpty(item.ScheduleTime) ? item.ScheduleTime : "";
                        worksheet.Cell(currentRow, 7).Value = item.CustomerName;
                        worksheet.Cell(currentRow, 8).Value = item.CustomerEmail;
                        worksheet.Cell(currentRow, 9).Value = item.CustomerPhone;
                        worksheet.Cell(currentRow, 10).Value = item.SeatCount;
                        worksheet.Cell(currentRow, 11).Value = item.OrderValue;
                        worksheet.Cell(currentRow, 12).Value = item.FeeAmount;
                        worksheet.Cell(currentRow, 13).Value = item.FinalAmount;
                        worksheet.Cell(currentRow, 14).Value = item.PaymentMethod;
                        worksheet.Cell(currentRow, 15).Value = item.Description;
                        worksheet.Cell(currentRow, 16).Value = item.CancelType;
                        worksheet.Cell(currentRow, 17).Value = item.CancelReason;

                        var rowRange = worksheet.Range(currentRow, 1, currentRow, 18);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    }

                    // 4. FOOTER KPI TỔNG HỢP
                    if (responseData.Footer != null)
                    {
                        var footerRow = currentRow + 1;
                        worksheet.Cell(footerRow, 1).Value = "TỔNG CỘNG:";
                        worksheet.Range(footerRow, 1, footerRow, 9).Merge();
                        worksheet.Range(footerRow, 1, footerRow, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Range(footerRow, 1, footerRow, 18).Style.Font.Bold = true;
                        worksheet.Range(footerRow, 1, footerRow, 18).Style.Fill.BackgroundColor = XLColor.LightGoldenrodYellow;

                        worksheet.Cell(footerRow, 10).Value = responseData.Footer.TotalSeatCount;
                        worksheet.Cell(footerRow, 11).Value = responseData.Footer.TotalOrderValue;
                        worksheet.Cell(footerRow, 12).Value = responseData.Footer.TotalFeeAmount;
                        worksheet.Cell(footerRow, 13).Value = responseData.Footer.TotalFinalAmount;

                        var footerRange = worksheet.Range(footerRow, 1, footerRow, 18);
                        footerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        footerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                        currentRow = footerRow;
                    }

                    // Kẻ viền và định dạng số
                    if (currentRow >= startDataRow)
                    {
                        worksheet.Range(startDataRow, 10, currentRow, 13).Style.NumberFormat.Format = "#,##0";
                    }

                    worksheet.Columns().AdjustToContents();
                    worksheet.SheetView.FreezeRows(2);

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        stream.Position = 0;
                        var content = stream.ToArray();
                        string fileName = $"Bao_Cao_Chi_Tiet_Huy_Ve_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return BadRequest("Đã xảy ra lỗi khi xuất file Excel.");
            }
        }
        #endregion

    }
}
