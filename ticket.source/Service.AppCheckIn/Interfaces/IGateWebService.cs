using DataAccess.Ticket.DTO;
using Lib.Utils;
using Model.AppCheckIn;

namespace Service.AppCheckIn.Interfaces;

public interface IGateWebService
{
    Task<DataResponsive<GateWebConfirmCheckInResponse>> ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData);
    Task<DataResponsive<GateWebLoginResponse>> GateWebLogin(GateWebLoginRequestData requestData);
    Task<DataResponsive<GateWebLogoutResponse>> GateWebLogout(GateWebLogoutRequestData requestData);
    Task<DataResponsive<GateWebValidateTicketQRResponseDto>> GateWebValidateTicketQR(GateWebValidateTicketQRRequestData requestData);
    Task<DataResponsive<GateWebValidateTokenResponse>> GateWebValidateToken(GateWebValidateTokenRequestData requestData);
    Task<DataResponsive<Users>> GetAccountInfo(string userName);
    Task<DataResponsive<List<GateWebScheduleDto>>> GetActiveSchedules(GateWebGetActiveSchedulesRequestData requestData);
    Task<DataResponsive<List<GateWebCheckInHistoryDto>>> GetCheckInHistory(GateWebGetCheckInHistoryRequestData requestData);
    Task<DataResponsive<GetScheduleDetailResultResponse>> GetScheduleDetail(int scheduleId);
    Task<DataResponsive<GateWebScheduleStatsResponse>> GetScheduleStats(GateWebGetScheduleStatsRequestData requestData);
}
