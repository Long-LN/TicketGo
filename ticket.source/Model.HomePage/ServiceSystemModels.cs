using Lib.Utils;
using Lib.Utils.Models;
using System.ComponentModel.DataAnnotations;

namespace Model.HomePage
{
    public class ServiceSystemListRequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Trang dữ liệu phải lớn hơn 0.")]
        public int PageIndex { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Số dịch vụ mỗi trang phải từ 1 đến 100.")]
        public int PageSize { get; set; } = 6;
    }

    public class ServiceSystemDetailRequestData
    {
        [Range(1, int.MaxValue, ErrorMessage = "Mã dịch vụ phải lớn hơn 0.")]
        public int ServiceId { get; set; }
    }

    public class SiteServiceModel
    {
        public int ServiceId { get; set; }
        public int? Position { get; set; }
        public string? Icon { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? Content { get; set; }
        public string? DetailContent { get; set; }
        public string? Hotline { get; set; }
        public string? Zalo { get; set; }
        public bool HasRegister { get; set; }
        public string? LinkCta { get; set; }
        public string? ActionType { get; set; }
    }

    public class ServiceSystemContentModel
    {
        public DataResponsive<List<HomePageBannerModel>> Banners { get; set; } = new();
        public DataResponsive<PagingResponse<SiteServiceModel>> Services { get; set; } = new();
        public bool IsPartial { get; set; }
    }
}
