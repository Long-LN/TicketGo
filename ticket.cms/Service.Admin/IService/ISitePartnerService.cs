using Lib.Utils;
using Model.Admin;

namespace Service.Admin.IService
{
    /// <summary>
    /// Nghiệp vụ quản lý đối tác tiêu biểu hiển thị trên trang chủ
    /// </summary>
    public interface ISitePartnerService
    {
        /// <summary>
        /// Lấy danh sách đối tác có phân trang
        /// </summary>
        Task<DataResponsive<SitePartnerGetList_ResponseData>> GetListSitePartner(SitePartnerGetList_RequestData requestData);
        /// <summary>
        /// Lấy chi tiết một đối tác để điền form Sửa
        /// </summary>
        Task<DataResponsive<SitePartnerGetDetail_ResponseData>> GetDetailSitePartner(SitePartnerGetDetail_RequestData requestData);
        /// <summary>
        /// Thêm đối tác mới sau khi kiểm tra logo
        /// </summary>
        Task<DataResponsive<SitePartnerInsert_ResponseData>> InsertSitePartner(SitePartnerInsert_RequestData requestData);
        /// <summary>
        /// Sửa đối tác; đổi logo thì xóa logo cũ trên S3
        /// </summary>
        Task<DataResponsive> UpdateSitePartner(SitePartnerUpdate_RequestData requestData);
        /// <summary>
        /// Xóa mềm đối tác và xóa logo của nó trên S3
        /// </summary>
        Task<DataResponsive> DeleteSitePartner(SitePartnerDelete_RequestData requestData);
    }
}
