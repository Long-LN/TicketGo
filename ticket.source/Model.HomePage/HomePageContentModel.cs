using Lib.Utils;
using System.ComponentModel.DataAnnotations;

namespace Model.HomePage
{
    public class HomePageGetContentRequestData
    {
        [Range(1, 12, ErrorMessage = "Số chương trình phải từ 1 đến 12.")]
        public int ShowLimit { get; set; } = 4;

        [Range(1, 12, ErrorMessage = "Số tin tức phải từ 1 đến 12.")]
        public int NewsLimit { get; set; } = 3;

        [Range(1, int.MaxValue, ErrorMessage = "Danh mục chương trình không hợp lệ.")]
        public int? CategoryID { get; set; }
    }

    public class HomePageContentModel
    {
        public DataResponsive<List<HomePageBannerModel>> Banners { get; set; } = new();
        public DataResponsive<List<HomePageShowModel>> Shows { get; set; } = new();
        public Dictionary<int, DataResponsive<HomePageShowDetailModel>> ShowDetails { get; set; } = new();
        public DataResponsive<List<HomePageNewsModel>> News { get; set; } = new();
        public DataResponsive<List<HomePageSitePartnerModel>> Partners { get; set; } = new();
        public bool IsPartial { get; set; }
    }
}
