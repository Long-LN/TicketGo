using Azure;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Model.AppCheckIn;
using System.Net.Http.Headers;

namespace WEB.CheckIn.Services;

public class GateWebServiceClientImpl : IGateWebServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public GateWebServiceClientImpl(HttpClient httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;

        // Đọc URL từ file appsettings.json
        var baseUrl = configuration.GetSection("URLs:APIsCheckInUrl").Value;
        if (!string.IsNullOrEmpty(baseUrl))
        {
            _httpClient.BaseAddress = new Uri(baseUrl);
        }
    }

    // Hàm bổ trợ để gắn Token vào Header trước mỗi request (trừ Login)
    private void AddAuthHeader()
    {
        var token = _httpContextAccessor.HttpContext?.Session.GetString("AccessToken");
        if (!string.IsNullOrEmpty(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<DataResponsive<GateWebLoginResponse>> GateWebLogin(GateWebLoginRequestData requestData)
    {
        // Login không cần Header Token
        var response = await _httpClient.PostAsJsonAsync("Login", requestData);
        return await response.Content.ReadFromJsonAsync<DataResponsive<GateWebLoginResponse>>();
    }

    public async Task<DataResponsive<GateWebConfirmCheckInResponse>> ConfirmTicketCheckIn(GateWebConfirmCheckInRequestData requestData)
    {
        AddAuthHeader();
        var response = await _httpClient.PostAsJsonAsync("ConfirmCheckIn", requestData);
        return await response.Content.ReadFromJsonAsync<DataResponsive<GateWebConfirmCheckInResponse>>();
    }
    public async Task<DataResponsive<GateWebLogoutResponse>> GateWebLogout(GateWebLogoutRequestData requestData)
    {
        AddAuthHeader();
        var response = await _httpClient.PostAsJsonAsync("Logout", requestData);
        return await response.Content.ReadFromJsonAsync<DataResponsive<GateWebLogoutResponse>>();
    }

    public async Task<DataResponsive<List<GateWebScheduleDto>>> GetActiveSchedules(GateWebGetActiveSchedulesRequestData requestData)
    {
        AddAuthHeader();
        // Chuyển đối tượng Request thành QueryString cho HttpGet
        var url = $"GetActiveSchedules?Keyword={requestData.Keyword}";
        return await _httpClient.GetFromJsonAsync<DataResponsive<List<GateWebScheduleDto>>>(url);
    }
    public async Task<DataResponsive<List<GateWebCheckInHistoryDto>>> GetCheckInHistory(GateWebGetCheckInHistoryRequestData requestData)
    {
        AddAuthHeader();
        var url = $"GetCheckInHistory?ScheduleId={requestData.ScheduleId}&Keyword={requestData.Keyword ?? string.Empty}";
        return await _httpClient.GetFromJsonAsync<DataResponsive<List<GateWebCheckInHistoryDto>>>(url);
    }
    public async Task<DataResponsive<GateWebScheduleStatsResponse>> GetScheduleStats(GateWebGetScheduleStatsRequestData requestData)
    {
        AddAuthHeader();
        var url = $"GetScheduleStats?ScheduleId={requestData.ScheduleId}";
        return await _httpClient.GetFromJsonAsync<DataResponsive<GateWebScheduleStatsResponse>>(url);
    }
    public async Task<DataResponsive<GateWebValidateTicketQRResponseDto>> GateWebValidateTicketQR(GateWebValidateTicketQRRequestData requestData)
    {
        AddAuthHeader();
        var response = await _httpClient.PostAsJsonAsync("ValidateTicketQR", requestData);
        return await response.Content.ReadFromJsonAsync<DataResponsive<GateWebValidateTicketQRResponseDto>>();
    }
    public async Task<DataResponsive<GateWebValidateTokenResponse>> GateWebValidateToken(GateWebValidateTokenRequestData requestData)
    {
        AddAuthHeader();
        var response = await _httpClient.PostAsJsonAsync("ValidateToken", requestData);
        return await response.Content.ReadFromJsonAsync<DataResponsive<GateWebValidateTokenResponse>>();
    }
    public async Task<DataResponsive<Users>> GetAccountInfo(GetAccountInfoRequestData requestData)
    {
        AddAuthHeader();
        var url = $"GetAccountInfo?UserName={requestData.UserName}&RequestID={requestData.RequestID}";
        var response = await _httpClient.GetFromJsonAsync<DataResponsive<Users>>(url);
        return response ?? new DataResponsive<Users>();
    }
    public async Task<DataResponsive<GetScheduleDetailResultResponse>?> GetScheduleDetail(int scheduleId)
    {
        AddAuthHeader();
        var url = $"GetScheduleDetail?scheduleId={scheduleId}";
        var response = await _httpClient.GetFromJsonAsync<DataResponsive<GetScheduleDetailResultResponse>>(url);
        return response ?? new DataResponsive<GetScheduleDetailResultResponse>();
    }
}
