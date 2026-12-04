using DataAccess.Ticket.DTO;
using Lib.Utils;
using Model.AppCheckIn;
using WEB.CheckIn.Models;

namespace WEB.CheckIn.Services;

public interface IGateWebServiceClient
{
    // Đăng nhập
    Task<DataResponsive<GateWebLoginResponse>> GateWebLogin(GateWebLoginRequestData requestData);

    // Đăng xuất
    Task<DataResponsive<GateWebLogoutResponse>> GateWebLogout(GateWebLogoutRequestData requestData);

    // Lấy danh sách suất diễn đang hoạt động
    Task<DataResponsive<List<GateWebScheduleDto>>> GetActiveSchedules(GateWebGetActiveSchedulesRequestData requestData);

    // Kiểm tra vé qua mã QR
    Task<DataResponsive<GateWebValidateTicketQRResponseDto>> GateWebValidateTicketQR(GateWebValidateTicketQRRequestData requestData);

    // Xác nhận Check-in
    Task<DataResponsive<GateWebConfirmCheckInResponse>> ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData);

    // Thống kê suất diễn
    Task<DataResponsive<GateWebScheduleStatsResponse>> GetScheduleStats(GateWebGetScheduleStatsRequestData requestData);

    // Lịch sử check-in
    Task<DataResponsive<List<GateWebCheckInHistoryDto>>> GetCheckInHistory(GateWebGetCheckInHistoryRequestData requestData);
    Task<DataResponsive<Users>> GetAccountInfo(GetAccountInfoRequestData requestData);
    Task<DataResponsive<GetScheduleDetailResultResponse>?> GetScheduleDetail(int scheduleId);
}
