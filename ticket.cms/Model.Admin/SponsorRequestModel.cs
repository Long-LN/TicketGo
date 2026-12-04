using System.ComponentModel.DataAnnotations;
using Lib.Utils.Models;

namespace Model.Admin
{
    public class SponsorGetList_RequestData : RequestData
    {
        public string? Status { get; set; }

        [Range(1, int.MaxValue)]
        public int PageIndex { get; set; } = 1;

        [Range(1, 200)]
        public int PageSize { get; set; } = 50;
    }

    public class SponsorInsert_RequestData : RequestData
    {
        public string SponsorName { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }

        [Range(1, int.MaxValue)]
        public int DisplayOrder { get; set; }

        public string CreatedBy { get; set; } = string.Empty;
    }

    public class SponsorGetDetail_RequestData : RequestData
    {
        [Range(1, int.MaxValue)]
        public int SponsorID { get; set; }
    }

    public class SponsorUpdate_RequestData : RequestData
    {
        [Range(1, int.MaxValue)]
        public int SponsorID { get; set; }

        public string? SponsorName { get; set; }
        public string? LogoUrl { get; set; }

        [Range(1, int.MaxValue)]
        public int DisplayOrder { get; set; }
    }

    public class SponsorDelete_RequestData : RequestData
    {
        [Range(1, int.MaxValue)]
        public int SponsorID { get; set; }
    }
}
