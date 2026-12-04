using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    /// <summary>
    /// Đọc, ghi bảng đối tác tiêu biểu (SitePartners) qua các SP CMS_SP_SitePartner_*
    /// </summary>
    public interface ISitePartnerDAO
    {
        /// <summary>
        /// Lấy danh sách đối tác có phân trang
        /// </summary>
        GetSitePartnerListResponse GetSitePartnerList(GetSitePartnerListRequest requestData);

        /// <summary>
        /// Lấy một đối tác theo mã, không có thì SitePartnerInfo = null
        /// </summary>
        GetSitePartnerByIdResponse GetSitePartnerById(GetSitePartnerByIdRequest requestData);

        /// <summary>
        /// Thêm đối tác mới, trả mã vừa tạo và mã kết quả của SP
        /// </summary>
        InsertSitePartnerResponse InsertSitePartner(InsertSitePartnerRequest requestData);

        /// <summary>
        /// Sửa đối tác, trả mã kết quả của SP (≤ 0 là lỗi)
        /// </summary>
        BaseActionResponse UpdateSitePartner(UpdateSitePartnerRequest requestData);

        /// <summary>
        /// Xóa mềm đối tác, trả mã kết quả của SP (≤ 0 là lỗi)
        /// </summary>
        BaseActionResponse DeleteSitePartner(DeleteSitePartnerRequest requestData);
    }
}
