using DataAccess.Ticket.DTO;
using System;
using System.Collections.Generic;
using System.Text;

namespace DataAccess.Ticket.DAO;

public interface IGateWebDAO
{
    int Authentication(string username, string password);
    UserFunction? CheckPermission(int userID, string actionName);
    GateWebConfirmCheckInResponse ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData);
    GateWebLoginResponse GateWebLogin(GateWebLoginRequest requestData);
    GateWebLogoutResponse GateWebLogout(string accessToken);
    GateWebValidateTicketQRResponseDto GateWebValidateTicketQR(string qrCodeHash, int scheduleId);
    GateWebValidateTokenResponse GateWebValidateToken(GateWebValidateTokenRequest requestData);
    List<GateWebScheduleDto> GetActiveSchedules(string keyword);
    Users GetByUsername(string username);
    List<GateWebCheckInHistoryDto> GetCheckInHistory(int scheduleId, string keyword);
    GateWebScheduleStatsResponse GetScheduleStats(int scheduleId);
}
