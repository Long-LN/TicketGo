using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Lib.Utils;
using Lib.Utils.Models;
using Model.Admin;

namespace Service.Admin.IService
{
    /// <summary>Quản lý nội dung show và điều phối thu hồi ảnh sau khi lưu thành công.</summary>
    public interface IShowService
    {
        Task<DataResponsive> AssignCategories(ShowCategoryAction_RequestData requestData);
        Task<DataResponsive> ChangeStatus(ShowChangeStatus_RequestData requestData);
        /// <summary>Xóa show rồi thu hồi ảnh đủ điều kiện; lỗi thu hồi không đổi kết quả xóa.</summary>
        Task<DataResponsive> DeleteShow(ShowDelete_RequestData requestData);
        Task<DataResponsive<ShowGetDetail_ResponseData>> GetDetailShow(ShowGetDetail_RequestData requestData);
        Task<DataResponsive<ShowGetList_ResponseData>> GetListShow(ShowGetList_RequestData requestData);
        Task<DataResponsive<ShowGetCategories_ResponseData>> GetShowCategories(ShowGetCategories_RequestData requestData);
        Task<DataResponsive<ShowInsert_ResponseData>> InsertShow(ShowInsert_RequestData requestData);
        Task<DataResponsive> RemoveCategories(ShowCategoryAction_RequestData requestData);
        Task<DataResponsive> ReplaceCategories(ShowCategoryAction_RequestData requestData);
        /// <summary>Cập nhật nội dung; giữ trạng thái hiện tại và chỉ thu hồi ảnh cũ sau khi xác nhận lưu.</summary>
        Task<DataResponsive> UpdateShow(ShowUpdate_RequestData requestData);
    }
}
