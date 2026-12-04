using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    /// <summary>
    /// Đọc, ghi bảng năng lực và chứng chỉ (SiteCapability) qua các SP CMS_SP_SiteCapability_*
    /// </summary>
    public interface ICapabilityDAO
    {
        /// <summary>
        /// Lấy danh sách năng lực có phân trang
        /// </summary>
        GetCapabilityListResponse GetCapabilityList(GetCapabilityListRequest requestData);

        /// <summary>
        /// Lấy một năng lực theo mã, không có thì CapabilityInfo = null
        /// </summary>
        GetCapabilityByIdResponse GetCapabilityById(GetCapabilityByIdRequest requestData);

        /// <summary>
        /// Thêm năng lực mới, trả mã vừa tạo và mã kết quả của SP
        /// </summary>
        InsertCapabilityResponse InsertCapability(InsertCapabilityRequest requestData);

        /// <summary>
        /// Sửa năng lực, trả mã kết quả của SP (≤ 0 là lỗi)
        /// </summary>
        BaseActionResponse UpdateCapability(UpdateCapabilityRequest requestData);

        /// <summary>
        /// Xóa mềm năng lực, trả mã kết quả của SP (≤ 0 là lỗi)
        /// </summary>
        BaseActionResponse DeleteCapability(DeleteCapabilityRequest requestData);
    }
}
