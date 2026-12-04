using APIClient.Ticket.Admin.IAPIClient;
using AdminTicketRequest = APIClient.Ticket.Admin.Models.RequestData.ClientRequest;
using AdminTicketResponse = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse;
using ClosedXML.Excel;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Linq;

namespace CMS.Controllers
{
    public class TicketController : Controller
    {
        private readonly ITicketClient ticketClient;

        public TicketController(ITicketClient ticketClient)
        {
            this.ticketClient = ticketClient;
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public IActionResult WebOrders()
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            ViewBag.VnpayOfflineEnabled = Config.configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled");
            return View();
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> WebCancellationRequests(int page = 1, CancellationToken cancellationToken = default)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            Response.Headers.CacheControl = "no-store";
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().CancellationRequestsAsync(page, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DecideWebCancellation([FromBody] LocalWebCancellationDecision? request, CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            Response.Headers.CacheControl = "no-store";
            if (request == null || !ModelState.IsValid)
            {
                return BadRequest();
            }
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().DecideCancellationAsync(request, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> WebGateGrants(CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().GateGrantsAsync(cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetWebGateGrant([FromBody] LocalWebGateGrant? request, CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            if (request == null || !ModelState.IsValid) return BadRequest();
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().SetGateGrantAsync(request, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeWebTicket([FromBody] LocalWebTicketRevoke? request, CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            if (request == null || !ModelState.IsValid) return BadRequest();
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().RevokeAsync(request, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> WebOrderVnpayAttempt(Guid orderId, CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled") || !Config.configuration.GetValue<bool>("Ticket:Local:VnpayOfflineEnabled"))
            {
                return NotFound();
            }
            Response.Headers.CacheControl = "no-store";
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().VnpayAttemptAsync(orderId, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> WebOrderList(int page = 1, CancellationToken cancellationToken = default)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            if (!ModelState.IsValid) return BadRequest();
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().ListAsync(page, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmWebOrder([FromBody] LocalWebOrderConfirmation? request, CancellationToken cancellationToken)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")) return NotFound();
            Response.Headers.CacheControl = "no-store";
            if (!ModelState.IsValid || request == null) return BadRequest();
            var result = await HttpContext.RequestServices.GetRequiredService<ILocalWebOrderClient>().ConfirmAsync(request, cancellationToken);
            return StatusCode(result.Status, result.Result);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeTicketLocal([FromForm] AdminTicketRequest.TicketAPIsAdmin.TicketRevokeLocal requestData)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                return Json(new DataResponsive().returnData(-2, "Thông tin vé không hợp lệ."));
            }
            requestData.ActionBy = IdentityHelper.Username;
            return Json(await ticketClient.RevokeTicketLocal(requestData));
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        public async Task<IActionResult> TicketManager()
        {
            var model = new TicketManagerViewModel();
            try
            {
                model.ShowOptions = await LoadShowOptions();
                model.ScheduleOptions = await LoadScheduleOptions(null);
                var statusOptions = await LoadStatusOptions();
                model.OrderStatusOptions = statusOptions.OrderStatuses;
                model.TransactionStatusOptions = statusOptions.TransactionStatuses;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return View(model);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        public async Task<IActionResult> TicketGetList(
            string? keyword,
            string? fromDate,
            string? toDate,
            int? showId,
            int? scheduleId,
            string? customerType,
            string? orderStatus,
            string? transactionStatus,
            int pageIndex = 1,
            int pageSize = 20)
        {
            var localOperations = Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
            var parsedFrom = ParseDate(fromDate);
            var parsedTo = ParseDate(toDate);
            if (localOperations && (!ModelState.IsValid || (!string.IsNullOrWhiteSpace(fromDate) && !parsedFrom.HasValue) || (!string.IsNullOrWhiteSpace(toDate) && !parsedTo.HasValue) || parsedFrom > parsedTo || (showId.HasValue && showId < 0) || (scheduleId.HasValue && scheduleId < 0)))
            {
                return BadRequest();
            }
            if (localOperations && parsedTo.HasValue)
            {
                parsedTo = parsedTo.Value.Date.AddDays(1).AddSeconds(-1);
            }
            var model = new TicketListViewModel
            {
                Keyword = keyword ?? string.Empty,
                FromDate = fromDate ?? string.Empty,
                ToDate = toDate ?? string.Empty,
                ShowId = showId,
                ScheduleId = scheduleId,
                CustomerType = customerType ?? string.Empty,
                OrderStatus = orderStatus ?? string.Empty,
                TransactionStatus = transactionStatus ?? string.Empty,
                PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                PageSize = pageSize <= 0 ? 20 : pageSize
            };

            try
            {
                var apiData = await ticketClient.GetListTicket(new AdminTicketRequest.TicketAPIsAdmin.TicketGetList
                {
                    Keyword = model.Keyword,
                    FromDate = parsedFrom,
                    ToDate = parsedTo,
                    ShowId = model.ShowId,
                    ScheduleId = model.ScheduleId,
                    CustomerType = model.CustomerType,
                    OrderStatus = model.OrderStatus,
                    TransactionStatus = model.TransactionStatus,
                    PageIndex = model.PageIndex,
                    PageSize = model.PageSize
                });

                if (localOperations && apiData == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway);
                }
                if (apiData != null)
                {
                    model.TotalRecords = apiData.TotalRecords;
                    if (apiData.Tickets != null)
                    {
                        model.Tickets = apiData.Tickets.Select(x => new TicketListItemViewModel
                        {
                            OrderId = x.OrderId,
                            CreatedAt = x.CreatedAt,
                            FinishedAt = x.FinishedAt,
                            OrderCode = x.OrderCode ?? string.Empty,
                            TransactionCode = x.TransactionCode ?? string.Empty,
                            PartnerCode = x.PartnerCode ?? string.Empty,
                            ShowName = x.ShowName ?? string.Empty,
                            ScheduleText = x.ScheduleText ?? string.Empty,
                            CustomerType = x.CustomerType ?? string.Empty,
                            CustomerName = x.CustomerName ?? string.Empty,
                            CustomerEmail = x.CustomerEmail ?? string.Empty,
                            CustomerPhone = x.CustomerPhone ?? string.Empty,
                            SeatNames = x.SeatNames ?? string.Empty,
                            SeatCount = x.SeatCount,
                            SubtotalAmount = x.SubtotalAmount,
                            DiscountAmount = x.DiscountAmount,
                            CommissionAmount = x.CommissionAmount,
                            TotalAmount = x.TotalAmount,
                            OrderAmount = x.OrderAmount,
                            PaymentFee = x.PaymentFee,
                            FinalAmount = x.FinalAmount,
                            PaymentMethod = x.PaymentMethod ?? string.Empty,
                            Description = x.Description ?? string.Empty,
                            OrderStatus = x.OrderStatus ?? string.Empty,
                            TransactionStatus = x.TransactionStatus ?? string.Empty,
                            Reason = x.Reason ?? string.Empty,
                            CanCancel = x.CanCancel,
                            CanRefund = x.CanRefund
                        }).ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return PartialView(model);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<IActionResult> TicketExportExcel(
            string? keyword,
            string? fromDate,
            string? toDate,
            int? showId,
            int? scheduleId,
            string? customerType,
            string? orderStatus,
            string? transactionStatus)
        {
            var localOperations = Config.configuration.GetValue<bool>("Ticket:Local:Enabled");
            var exportPageSize = localOperations ? 500 : 10000;
            const int maxExportRecords = 100000;
            var parsedFrom = ParseDate(fromDate);
            var parsedTo = ParseDate(toDate);
            if (localOperations && (!ModelState.IsValid || (!string.IsNullOrWhiteSpace(fromDate) && !parsedFrom.HasValue) || (!string.IsNullOrWhiteSpace(toDate) && !parsedTo.HasValue) || parsedFrom > parsedTo))
            {
                return BadRequest();
            }
            if (localOperations && parsedTo.HasValue)
            {
                parsedTo = parsedTo.Value.Date.AddDays(1).AddSeconds(-1);
            }

            try
            {
                var request = new AdminTicketRequest.TicketAPIsAdmin.TicketGetList
                {
                    Keyword = keyword ?? string.Empty,
                    FromDate = parsedFrom,
                    ToDate = parsedTo,
                    ShowId = showId,
                    ScheduleId = scheduleId,
                    CustomerType = customerType ?? string.Empty,
                    OrderStatus = orderStatus ?? string.Empty,
                    TransactionStatus = transactionStatus ?? string.Empty,
                    PageIndex = 1,
                    PageSize = exportPageSize
                };

                var tickets = new List<AdminTicketResponse.TicketAPIsAdmin.TicketListItemDto>();
                while (tickets.Count < maxExportRecords)
                {
                    var apiData = await ticketClient.GetListTicket(request);
                    if (localOperations && apiData == null)
                    {
                        return StatusCode(StatusCodes.Status502BadGateway);
                    }
                    if (localOperations && apiData.TotalRecords > maxExportRecords)
                    {
                        return BadRequest("Bộ lọc vượt 100.000 đơn; hãy thu hẹp khoảng ngày.");
                    }
                    var pageRows = apiData?.Tickets ?? new List<AdminTicketResponse.TicketAPIsAdmin.TicketListItemDto>();
                    tickets.AddRange(pageRows);
                    if (localOperations && tickets.Select(ticket => ticket.OrderId).Distinct().Count() != tickets.Count)
                    {
                        return StatusCode(StatusCodes.Status502BadGateway);
                    }

                    if (pageRows.Count < exportPageSize || apiData == null || tickets.Count >= apiData.TotalRecords)
                    {
                        if (localOperations && tickets.Count != apiData.TotalRecords)
                        {
                            return StatusCode(StatusCodes.Status502BadGateway);
                        }
                        break;
                    }

                    request.PageIndex++;
                }

                if (tickets.Count == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy dữ liệu để xuất file Excel!"
                    });
                }

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("QuanLyVe");
                    var currentRow = 1;

                    var headers = new[]
                    {
                        "STT",
                        "Thời gian khởi tạo",
                        "Thời gian kết thúc",
                        "Mã đơn vé",
                        "Mã giao dịch",
                        "Show diễn",
                        "Lịch diễn",
                        "Loại KH",
                        "Khách hàng",
                        "SĐT khách hàng",
                        "Email khách hàng",
                        "Số ghế",
                        "Số lượng ghế",
                        "Giá trị đơn hàng",
                        "Chiết khấu",
                        "Hoa hồng",
                        "Thành tiền",
                        "Phương thức thanh toán",
                        "Trạng thái đơn hàng",
                        "Trạng thái giao dịch",
                        "Lý do"
                    };

                    var titleRange = worksheet.Range(currentRow, 1, currentRow, headers.Length).Merge();
                    titleRange.Value = "DANH SÁCH QUẢN LÝ VÉ";
                    titleRange.Style.Font.Bold = true;
                    titleRange.Style.Font.FontSize = 16;
                    titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    worksheet.Row(currentRow).Height = 30;
                    currentRow++;

                    for (var i = 0; i < headers.Length; i++)
                    {
                        worksheet.Cell(currentRow, i + 1).Value = headers[i];
                    }

                    var headerRange = worksheet.Range(currentRow, 1, currentRow, headers.Length);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F2F2F2");
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                    headerRange.Style.Alignment.WrapText = true;

                    currentRow++;
                    var startDataRow = currentRow;
                    var stt = 1;

                    foreach (var ticket in tickets)
                    {
                        worksheet.Cell(currentRow, 1).Value = stt++;
                        worksheet.Cell(currentRow, 2).Value = ticket.CreatedAt.HasValue ? ticket.CreatedAt.Value.ToString("dd/MM/yyyy HH:mm") : string.Empty;
                        worksheet.Cell(currentRow, 3).Value = ticket.FinishedAt.HasValue ? ticket.FinishedAt.Value.ToString("dd/MM/yyyy HH:mm") : string.Empty;
                        worksheet.Cell(currentRow, 4).Value = ticket.OrderCode ?? string.Empty;
                        worksheet.Cell(currentRow, 5).Value = ticket.TransactionCode ?? string.Empty;
                        worksheet.Cell(currentRow, 6).Value = ticket.ShowName ?? string.Empty;
                        worksheet.Cell(currentRow, 7).Value = ticket.ScheduleText ?? string.Empty;
                        worksheet.Cell(currentRow, 8).Value = ticket.CustomerType ?? string.Empty;
                        worksheet.Cell(currentRow, 9).Value = ticket.CustomerName ?? string.Empty;
                        worksheet.Cell(currentRow, 10).Value = ticket.CustomerPhone ?? string.Empty;
                        worksheet.Cell(currentRow, 11).Value = ticket.CustomerEmail ?? string.Empty;
                        worksheet.Cell(currentRow, 12).Value = ticket.SeatNames ?? string.Empty;
                        worksheet.Cell(currentRow, 13).Value = ticket.SeatCount;
                        worksheet.Cell(currentRow, 14).Value = ticket.SubtotalAmount;
                        worksheet.Cell(currentRow, 15).Value = ticket.DiscountAmount;
                        worksheet.Cell(currentRow, 16).Value = ticket.CommissionAmount;
                        worksheet.Cell(currentRow, 17).Value = ticket.TotalAmount;
                        worksheet.Cell(currentRow, 18).Value = ticket.PaymentMethod ?? string.Empty;
                        worksheet.Cell(currentRow, 19).Value = ticket.OrderStatus ?? string.Empty;
                        worksheet.Cell(currentRow, 20).Value = ticket.TransactionStatus ?? string.Empty;
                        worksheet.Cell(currentRow, 21).Value = ticket.Reason ?? string.Empty;

                        var rowRange = worksheet.Range(currentRow, 1, currentRow, headers.Length);
                        rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                        currentRow++;
                    }

                    worksheet.Range(startDataRow, 14, currentRow - 1, 17).Style.NumberFormat.Format = "#,##0";
                    worksheet.Columns().AdjustToContents();
                    worksheet.SheetView.FreezeRows(2);

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        stream.Position = 0;
                        var content = stream.ToArray();

                        var fileName = $"QuanLyVe_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new
                {
                    success = false,
                    message = "Đã xảy ra lỗi khi xuất file Excel."
                });
            }
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        [HttpGet]
        public async Task<JsonResult> TicketGetSchedules(int? showId)
        {
            try
            {
                var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
                {
                    ShowId = showId.HasValue && showId.Value > 0 ? showId.Value : null
                });

                if (scheduleResponse == null)
                {
                    return Json(new
                    {
                        ResponseCode = -1,
                        Description = "Không thể tải lịch diễn.",
                        Data = BuildDefaultScheduleOptions()
                    });
                }

                if (scheduleResponse.ResponseCode <= 0)
                {
                    return Json(new
                    {
                        ResponseCode = scheduleResponse.ResponseCode,
                        Description = string.IsNullOrWhiteSpace(scheduleResponse.Description)
                            ? "Không thể tải lịch diễn."
                            : scheduleResponse.Description,
                        Data = BuildDefaultScheduleOptions()
                    });
                }

                var options = MapScheduleOptions(scheduleResponse.Data?.Schedules)
                    .Select(x => new
                    {
                        x.Value,
                        x.Text,
                        x.ShowId
                    })
                    .ToList();

                return Json(new
                {
                    ResponseCode = scheduleResponse.ResponseCode,
                    Description = scheduleResponse.Description ?? string.Empty,
                    Data = options
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new
                {
                    ResponseCode = -99,
                    Description = "Không thể tải lịch diễn.",
                    Data = BuildDefaultScheduleOptions()
                });
            }
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsRead)]
        public async Task<IActionResult> TicketDetail(long orderId)
        {
            if (orderId <= 0)
            {
                return RedirectToAction("TicketManager");
            }

            var model = new TicketDetailPageViewModel { OrderId = orderId };
            try
            {
                var detail = await ticketClient.GetDetailTicket(new AdminTicketRequest.TicketAPIsAdmin.TicketGetDetail
                {
                    OrderId = orderId
                });

                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled") && detail == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway);
                }

                if (detail?.TicketInfo == null)
                {
                    return RedirectToAction("TicketManager");
                }

                var ticketInfo = detail.TicketInfo;
                model.TicketInfo = new TicketDetailViewModel
                {
                    CreatedAt = ticketInfo.CreatedAt,
                    FinishedAt = ticketInfo.FinishedAt,
                    OrderCode = ticketInfo.OrderCode ?? string.Empty,
                    TransactionCode = ticketInfo.TransactionCode ?? string.Empty,
                    PartnerCode = ticketInfo.PartnerCode ?? string.Empty,
                    ShowName = ticketInfo.ShowName ?? string.Empty,
                    ScheduleText = ticketInfo.ScheduleText ?? string.Empty,
                    CustomerName = ticketInfo.CustomerName ?? string.Empty,
                    CustomerEmail = ticketInfo.CustomerEmail ?? string.Empty,
                    CustomerPhone = ticketInfo.CustomerPhone ?? string.Empty,
                    SeatCount = ticketInfo.SeatCount,
                    SubtotalAmount = ticketInfo.SubtotalAmount,
                    TotalAmount = ticketInfo.TotalAmount,
                    OrderAmount = ticketInfo.OrderAmount,
                    PaymentFee = ticketInfo.PaymentFee,
                    FinalAmount = ticketInfo.FinalAmount,
                    PaymentMethod = ticketInfo.PaymentMethod ?? string.Empty,
                    Description = ticketInfo.Description ?? string.Empty,
                    OrderStatus = ticketInfo.OrderStatus ?? string.Empty,
                    TransactionStatus = ticketInfo.TransactionStatus ?? string.Empty,
                    Reason = ticketInfo.Reason ?? string.Empty
                };

                if (detail.SeatHistories != null)
                {
                    model.SeatHistories = detail.SeatHistories.Select(x => new TicketSeatHistoryViewModel
                    {
                        Stt = x.Stt,
                        TicketId = x.TicketId,
                        QRCodeHash = x.QRCodeHash,
                        TicketStatus = x.TicketStatus,
                        CanRevoke = x.CanRevoke,
                        LastAction = x.LastAction,
                        LastActionAt = x.LastActionAt,
                        LastActionBy = x.LastActionBy,
                        TicketCode = x.TicketCode ?? string.Empty,
                        SeatType = x.SeatType ?? string.Empty,
                        SeatPosition = x.SeatPosition ?? string.Empty,
                        Amount = x.Amount,
                        CheckInStatusText = x.CheckInStatusText ?? string.Empty,
                        CheckInTime = x.CheckInTime,
                        CheckInStaff = x.CheckInStaff ?? string.Empty
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return View(model);
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> TicketCancel(long orderId, string reason)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return Json(new DataResponsive().returnData(-2, "Hủy đơn và hoàn tiền chưa được mở trong môi trường local."));
            }
            try
            {
                var detail = await ticketClient.GetDetailTicket(new AdminTicketRequest.TicketAPIsAdmin.TicketGetDetail
                {
                    OrderId = orderId
                });

                if (TryParseScheduleDateTime(detail?.TicketInfo?.ScheduleText, out var scheduleTime)
                    && GetGmtPlus7Now() >= scheduleTime.AddMinutes(-30))
                {
                    return Json(new
                    {
                        ResponseCode = -1,
                        Description = "Không thể hủy vé trước lịch diễn ít hơn 30 phút"
                    });
                }

                var response = await ticketClient.CancelTicket(new AdminTicketRequest.TicketAPIsAdmin.TicketCancel
                {
                    OrderId = orderId,
                    Reason = reason ?? string.Empty,
                    ActionBy = User?.Identity?.Name ?? "cms"
                });

                if (response == null)
                {
                    return Json(new { ResponseCode = -1, Description = "Không thể hủy đơn vé." });
                }

                var gatewayRefundFailed = response.ResponseCode < 0
                    && string.Equals(response.Data?.RefundState, "FAILED", StringComparison.OrdinalIgnoreCase)
                    && response.Data?.GatewayResponseCode.HasValue == true;

                var responseCode = gatewayRefundFailed ? 1 : response.ResponseCode;
                var description = response.ResponseCode > 0
                    ? "Yêu cầu hủy vé thành công"
                    : gatewayRefundFailed
                    ? "Hủy vé thành công nhưng hoàn tiền qua cổng thanh toán thất bại."
                    : string.IsNullOrWhiteSpace(response.Description) || response.ResponseCode < 0
                    ? "Không thể hủy đơn vé."
                    : response.Description;

                return Json(new
                {
                    ResponseCode = responseCode,
                    Description = description,
                    RefundState = response.Data?.RefundState ?? string.Empty,
                    GatewayResponseCode = response.Data?.GatewayResponseCode,
                    GatewayResponseMessage = response.Data?.GatewayResponseMessage ?? string.Empty,
                    OrderStatus = response.Data?.OrderStatus ?? string.Empty,
                    TransactionStatus = response.Data?.TransactionStatus ?? string.Empty,
                    Reason = response.Data?.Reason ?? string.Empty,
                    EmailState = response.Data?.EmailState ?? string.Empty,
                    EmailMessage = response.Data?.EmailMessage ?? string.Empty
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new { ResponseCode = -99, Description = "Hệ thống đang bận. Vui lòng quay lại sau." });
            }
        }

        [Authorize]
        [AllowPermission("TicketManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> TicketRefundFailed(long orderId, string reason)
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return Json(new DataResponsive().returnData(-2, "Hoàn tiền chưa được mở trong môi trường local."));
            }
            try
            {
                var response = await ticketClient.RefundFailedTicket(new AdminTicketRequest.TicketAPIsAdmin.TicketRefundFailed
                {
                    OrderId = orderId,
                    Reason = reason ?? string.Empty,
                    ActionBy = User?.Identity?.Name ?? "cms"
                });

                if (response == null)
                {
                    return Json(new { ResponseCode = -1, Description = "Không thể khởi tạo hoàn tiền." });
                }

                var refundState = response.Data?.RefundState ?? string.Empty;
                var fallbackDescription = refundState switch
                {
                    "COMPLETED" => "Hoàn tiền thành công.",
                    "PENDING" => "Yêu cầu hoàn tiền đang được xử lý.",
                    _ => response.ResponseCode > 0 ? "Khởi tạo hoàn tiền thành công." : "Không thể khởi tạo hoàn tiền."
                };

                return Json(new
                {
                    ResponseCode = response.ResponseCode,
                    Description = response.ResponseCode > 0
                        ? "Yêu cầu hoàn tiền thành công"
                        : string.IsNullOrWhiteSpace(response.Description) || response.ResponseCode < 0
                        ? fallbackDescription
                        : response.Description,
                    RefundState = refundState,
                    GatewayResponseCode = response.Data?.GatewayResponseCode,
                    GatewayResponseMessage = response.Data?.GatewayResponseMessage ?? string.Empty,
                    OrderStatus = response.Data?.OrderStatus ?? string.Empty,
                    TransactionStatus = response.Data?.TransactionStatus ?? string.Empty,
                    Reason = response.Data?.Reason ?? string.Empty,
                    EmailState = response.Data?.EmailState ?? string.Empty,
                    EmailMessage = response.Data?.EmailMessage ?? string.Empty
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new { ResponseCode = -99, Description = "Hệ thống đang bận. Vui lòng quay lại sau." });
            }
        }

        private async Task<List<TicketFilterOptionViewModel>> LoadShowOptions()
        {
            var result = new List<TicketFilterOptionViewModel>();
            var showResponse = await ticketClient.GetTicketShowDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketShowDropdown
            {
                Keyword = string.Empty
            });

            if (showResponse?.ResponseCode > 0 && showResponse.Data?.Shows != null)
            {
                result = MapShowOptions(showResponse.Data.Shows);
            }

            return result;
        }

        private async Task<List<TicketFilterOptionViewModel>> LoadScheduleOptions(int? showId)
        {
            var result = new List<TicketFilterOptionViewModel>();
            var scheduleResponse = await ticketClient.GetTicketScheduleDropdown(new AdminTicketRequest.TicketAPIsAdmin.TicketScheduleDropdown
            {
                ShowId = showId.HasValue && showId.Value > 0 ? showId.Value : null
            });

            if (scheduleResponse?.ResponseCode > 0 && scheduleResponse.Data?.Schedules != null)
            {
                result = MapScheduleOptions(scheduleResponse.Data.Schedules);
            }

            return result;
        }

        private async Task<(List<TicketFilterOptionViewModel> OrderStatuses, List<TicketFilterOptionViewModel> TransactionStatuses)> LoadStatusOptions()
        {
            var response = await ticketClient.GetTicketStatusOptions(new AdminTicketRequest.TicketAPIsAdmin.TicketStatusOptions());
            if (response?.ResponseCode > 0 && response.Data != null)
            {
                return (
                    MapStatusOptions(response.Data.OrderStatuses),
                    MapStatusOptions(response.Data.TransactionStatuses));
            }

            return (new List<TicketFilterOptionViewModel>(), new List<TicketFilterOptionViewModel>());
        }

        private static List<TicketFilterOptionViewModel> MapShowOptions(IEnumerable<AdminTicketResponse.TicketAPIsAdmin.TicketShowDropdownItemDto> shows)
        {
            return (shows ?? Enumerable.Empty<AdminTicketResponse.TicketAPIsAdmin.TicketShowDropdownItemDto>())
                .OrderBy(x => x.ShowName)
                .Select(x => new TicketFilterOptionViewModel
                {
                    Value = x.ShowId.ToString(),
                    Text = string.IsNullOrWhiteSpace(x.ShowCode)
                        ? (x.ShowName ?? string.Empty)
                        : $"{x.ShowCode} - {x.ShowName}",
                    ShowId = x.ShowId
                })
                .ToList();
        }

        private static List<TicketFilterOptionViewModel> MapScheduleOptions(IEnumerable<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>? schedules)
        {
            return (schedules ?? Enumerable.Empty<AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto>())
                .Where(x => x.ScheduleId > 0)
                .OrderBy(x => x.StartTime ?? DateTime.MaxValue)
                .ThenBy(x => x.ShowName)
                .Select(x => new TicketFilterOptionViewModel
                {
                    Value = x.ScheduleId.ToString(),
                    Text = ResolveScheduleOptionText(x),
                    ShowId = x.ShowId
                })
                .ToList();
        }

        private static List<TicketFilterOptionViewModel> MapStatusOptions(IEnumerable<AdminTicketResponse.TicketAPIsAdmin.TicketStatusOptionDto>? statuses)
        {
            return (statuses ?? Enumerable.Empty<AdminTicketResponse.TicketAPIsAdmin.TicketStatusOptionDto>())
                .Where(x => !string.IsNullOrWhiteSpace(x.Value))
                .Select(x => new TicketFilterOptionViewModel
                {
                    Value = x.Value ?? string.Empty,
                    Text = x.Text ?? string.Empty
                })
                .ToList();
        }

        private static List<TicketFilterOptionViewModel> BuildDefaultScheduleOptions()
        {
            return new List<TicketFilterOptionViewModel>();
        }

        private static string FormatScheduleOptionText(DateTime? startTime, DateTime? endTime)
        {
            if (!startTime.HasValue)
            {
                return string.Empty;
            }

            var startText = startTime.Value.ToString("dd/MM/yyyy HH:mm");
            return endTime.HasValue
                ? $"{startText} - {endTime.Value:dd/MM/yyyy HH:mm}"
                : startText;
        }

        private static string ResolveScheduleOptionText(AdminTicketResponse.TicketAPIsAdmin.TicketScheduleDropdownItemDto schedule)
        {
            var dateText = FormatScheduleOptionText(schedule.StartTime, schedule.EndTime);
            if (!string.IsNullOrWhiteSpace(dateText))
            {
                return dateText;
            }

            if (!string.IsNullOrWhiteSpace(schedule.ShowName))
            {
                return schedule.ShowName;
            }

            return schedule.ScheduleId.ToString();
        }

        private static DateTime? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateYmd))
            {
                return dateYmd;
            }

            if (DateTime.TryParseExact(value.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateVi))
            {
                return dateVi;
            }

            return null;
        }

        private static bool TryParseScheduleDateTime(string value, out DateTime scheduleTime)
        {
            return DateTime.TryParseExact(
                value?.Trim(),
                "dd/MM/yyyy HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out scheduleTime);
        }

        private static DateTime GetGmtPlus7Now()
        {
            return DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime;
        }
    }
}
