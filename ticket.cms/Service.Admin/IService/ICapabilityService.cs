using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    /// <summary>
    /// Nghiệp vụ quản lý năng lực và chứng chỉ hiển thị trên trang chủ
    /// </summary>
    public interface ICapabilityService
    {
        /// <summary>
        /// Lấy danh sách năng lực có phân trang
        /// </summary>
        Task<DataResponsive<CapabilityGetList_ResponseData>> GetListCapability(CapabilityGetList_RequestData requestData);
        /// <summary>
        /// Lấy chi tiết một năng lực để điền form Sửa
        /// </summary>
        Task<DataResponsive<CapabilityGetDetail_ResponseData>> GetDetailCapability(CapabilityGetDetail_RequestData requestData);
        /// <summary>
        /// Thêm năng lực mới sau khi kiểm tra ảnh và link CTA
        /// </summary>
        Task<DataResponsive<CapabilityInsert_ResponseData>> InsertCapability(CapabilityInsert_RequestData requestData);
        /// <summary>
        /// Sửa năng lực; đổi ảnh thì xóa ảnh cũ trên S3
        /// </summary>
        Task<DataResponsive> UpdateCapability(CapabilityUpdate_RequestData requestData);
        /// <summary>
        /// Xóa mềm năng lực và xóa ảnh của nó trên S3
        /// </summary>
        Task<DataResponsive> DeleteCapability(CapabilityDelete_RequestData requestData);
    }
}
