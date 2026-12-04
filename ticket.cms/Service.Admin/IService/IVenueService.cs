using System.Collections.Generic;
using Lib.Utils;
using Model.Admin;
namespace Service.Admin.IService;
/// <summary>
/// Cung cấp các thao tác tra cứu và quản lý địa điểm tổ chức show.
/// </summary>
public interface IVenueService
{
    DataResponsive<VenueListResponse> GetList(VenueListRequest request);
    DataResponsive<VenueDetailResponse> GetById(VenueIdRequest request);
    DataResponsive<List<VenueDropdownItem>> GetDropdown();
    /// <summary>
    /// Lưu thông tin địa điểm và xử lý yêu cầu đổi trạng thái.
    /// </summary>
    /// <remarks>Hai bước lưu thông tin và đổi trạng thái không thuộc cùng một giao dịch; thông tin có thể đã lưu dù đổi trạng thái thất bại.</remarks>
    DataResponsive<VenueSaveResponse> Save(VenueSaveRequest request);
    /// <summary>Xóa địa điểm chưa hoạt động và chưa có rạp.</summary>
    DataResponsive Delete(VenueIdRequest request);
}
