using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.AppCheckIn;
using Service.AppCheckIn.Interfaces;

namespace Service.AppCheckIn.Services;

public class GateWebService : IGateWebService
{
    private readonly IGateWebDAO _gateDAO;
    private readonly IPartnerOrderDAO orderDAO;

    public GateWebService(IGateWebDAO gateDAO, IPartnerOrderDAO orderDAO)
    {
        this._gateDAO = gateDAO;
        this.orderDAO = orderDAO;
    }

    public async Task<DataResponsive<GateWebLoginResponse>> GateWebLogin(GateWebLoginRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebLoginResponse>();
        try
        {
            var checkLogin = _gateDAO.Authentication(requestData.UserName, requestData.Password);
            if (checkLogin <= 0)
            {
                responseData.returnData(EResponseCode.ACCOUNT_INCORRECT_PASSWORD, "Thông tin tài khoản hoặc mật khẩu không chính xác");
                return responseData;
            }
            var reqDB = new GateWebLoginRequest
            {
                UserID = 0,
                UserName = requestData.UserName,
                GateCode = Config.GetAppsetting("GateCode"),
                ClientIP = requestData.ClientIP,
                TokenExpireHours = requestData.TokenExpireHours
            };

            var result = _gateDAO.GateWebLogin(reqDB);
            if (result.ResponseCode <= 0)
            {
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }

            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GateWebLogoutResponse>> GateWebLogout(GateWebLogoutRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebLogoutResponse>();
        try
        {
            if (string.IsNullOrEmpty(requestData.AccessToken))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Token không hợp lệ");
                return responseData;
            }
            var result = _gateDAO.GateWebLogout(requestData.AccessToken);
            if (result.ResponseCode <= 0)
            {
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GateWebValidateTokenResponse>> GateWebValidateToken(GateWebValidateTokenRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebValidateTokenResponse>();
        try
        {
            if (string.IsNullOrEmpty(requestData.AccessToken))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Token không được để trống");
                return responseData;
            }
            var reqDB = new GateWebValidateTokenRequest
            {
                AccessToken = requestData.AccessToken
            };
            var result = _gateDAO.GateWebValidateToken(reqDB);
            if (result.ResponseCode <= 0)
            {
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GateWebValidateTicketQRResponseDto>> GateWebValidateTicketQR(GateWebValidateTicketQRRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebValidateTicketQRResponseDto>();
        try
        {
            if (string.IsNullOrEmpty(requestData.QRCodeHash))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mã QR không được để trống");
                return responseData;
            }

            var result = _gateDAO.GateWebValidateTicketQR(requestData.QRCodeHash, requestData.ScheduleId);

            // Nếu mã lỗi <= 0 (theo logic Procedure của bạn: -1, -2, -3, -4, -99)
            if (result.ResponseCode <= 0)
            {
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }

            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GateWebConfirmCheckInResponse>> ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebConfirmCheckInResponse>();
        try
        {
            // Kiểm tra logic nghiệp vụ cơ bản trước khi xuống DB
            if (requestData.TicketID <= 0 || requestData.ScheduleId <= 0)
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Thông tin vé hoặc suất diễn không hợp lệ");
                return responseData;
            }
            var result = _gateDAO.ConfirmTicketCheckIn(requestData);
            if (result.ResponseCode <= 0)
            {
                // Trường hợp -2: Vé vừa bị check-in bởi thiết bị khác (Race Condition)
                // Trường hợp -1: Không tồn tại
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }

            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<List<GateWebScheduleDto>>> GetActiveSchedules(GateWebGetActiveSchedulesRequestData requestData)
    {
        var responseData = new DataResponsive<List<GateWebScheduleDto>>();
        try
        {
            var result = _gateDAO.GetActiveSchedules(requestData.Keyword);
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<List<GateWebCheckInHistoryDto>>> GetCheckInHistory(GateWebGetCheckInHistoryRequestData requestData)
    {
        var responseData = new DataResponsive<List<GateWebCheckInHistoryDto>>();
        try
        {
            // Kiểm tra ScheduleId bắt buộc
            if (requestData.ScheduleId <= 0)
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng chọn suất diễn để xem lịch sử");
                return responseData;
            }
            var result = _gateDAO.GetCheckInHistory(requestData.ScheduleId, requestData.Keyword);
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GateWebScheduleStatsResponse>> GetScheduleStats(GateWebGetScheduleStatsRequestData requestData)
    {
        var responseData = new DataResponsive<GateWebScheduleStatsResponse>();
        try
        {
            if (requestData.ScheduleId <= 0)
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Mã suất diễn không hợp lệ");
                return responseData;
            }
            var result = _gateDAO.GetScheduleStats(requestData.ScheduleId);
            if (result.ResponseCode <= 0)
            {
                responseData.returnData(result.ResponseCode, result.ResponseMessage);
                return responseData;
            }
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<Users>> GetAccountInfo(string userName)
    {
        var responseData = new DataResponsive<Users>();
        try
        {
            if (string.IsNullOrEmpty(userName))
            {
                responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Tên tài khoản không được để trống");
                return responseData;
            }
            var result = _gateDAO.GetByUsername(userName);
            if (result == null)
            {
                responseData.returnData(EResponseCode.ACCOUNT_NOT_EXISTS, "Tài khoản không tồn tại");
                return responseData;
            }
            return responseData.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            responseData.returnData(EResponseCode.EXCEPTION);
            return responseData;
        }
    }
    public async Task<DataResponsive<GetScheduleDetailResultResponse>> GetScheduleDetail(int scheduleId)
    {
        var response = new DataResponsive<GetScheduleDetailResultResponse>();
        try
        {
            var result = orderDAO.GetScheduleDetailForSaleResult(scheduleId);
            return response.returnData(result, EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            response.returnData(EResponseCode.EXCEPTION);
            return response;

        }
    }
}
