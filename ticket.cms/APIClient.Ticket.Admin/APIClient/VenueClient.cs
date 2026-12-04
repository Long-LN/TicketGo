using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Newtonsoft.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
namespace APIClient.Ticket.Admin.APIClient;

/// <summary>
/// Gọi API quản lý địa điểm và trả dữ liệu kèm mã lỗi ứng dụng.
/// </summary>
public class VenueClient : IVenueClient, IApiClient, IHttpClientConfigurable
{
    private readonly HttpClient httpClient;
    public VenueClient(HttpClient httpClient, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        Configure(httpClient, configuration);
    }
    public void Configure(HttpClient client, IConfiguration configuration)
    {
        var url = configuration["APIClient:TicketAPIsAdmin"];
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException("APIClient:TicketAPIsAdmin: URL is not configured.");
        }
        client.BaseAddress = new Uri(url);
    }
    public async Task<DataResponsive<VenueListResponse>> GetList(VenueListRequest request)
    {
        var result = await Send<VenueListResponse>(request, "GetVenueList");
        if (result.ResponseCode == 1 && result.Data?.Venues == null)
        {
            return new DataResponsive<VenueListResponse>().returnData(EResponseCode.EXCEPTION);
        }
        return result;
    }
    public async Task<DataResponsive<VenueDetailResponse>> GetById(VenueIdRequest request)
    {
        var result = await Send<VenueDetailResponse>(request, "GetVenueById");
        if (result.ResponseCode == 1 && result.Data?.Venue == null)
        {
            return new DataResponsive<VenueDetailResponse>().returnData(EResponseCode.EXCEPTION);
        }
        return result;
    }
    public Task<DataResponsive<List<VenueDropdownItem>>> GetDropdown()
    {
        return Send<List<VenueDropdownItem>>(new { }, "GetVenueDropdown");
    }
    public Task<DataResponsive<VenueSaveResponse>> Save(VenueSaveRequest request)
    {
        return Send<VenueSaveResponse>(request, "SaveVenue");
    }
    public Task<DataResponsive> Delete(VenueIdRequest request)
    {
        return Post<DataResponsive>(request, "DeleteVenue");
    }

    /// <summary>
    /// Gửi yêu cầu và coi phản hồi thành công thiếu dữ liệu là lỗi, giữ nguyên phản hồi thất bại.
    /// </summary>
    private async Task<DataResponsive<T>> Send<T>(object request, string action)
    {
        var result = await Post<DataResponsive<T>>(request, action);
        if (result.ResponseCode == 1 && result.Data == null)
        {
            return new DataResponsive<T>().returnData(EResponseCode.EXCEPTION);
        }
        return result;
    }

    /// <summary>
    /// Gửi JSON bằng POST và giữ phản hồi lỗi ứng dụng có mã âm kể cả khi HTTP báo lỗi.
    /// </summary>
    private async Task<T> Post<T>(object request, string action) where T : ResponseData, new()
    {
        try
        {
            using var body = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync("v1.0/" + action, body);
            var result = JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync());
            // Giữ lỗi ứng dụng có cấu trúc ngay cả khi HTTP báo lỗi.
            if (result != null && (response.IsSuccessStatusCode || result.ResponseCode < 0))
            {
                return result;
            }
        }
        catch (Exception ex) { NLogLogger.PublishException(ex); }
        return new T { ResponseCode = EResponseCode.EXCEPTION.Id, Description = EResponseCode.EXCEPTION.Name };
    }
}
