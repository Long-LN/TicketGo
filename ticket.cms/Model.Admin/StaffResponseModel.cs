namespace Model.Admin
{
    public class StaffGeneralInfo
    {
        public int StaffID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class StaffInfo
    {
        public int StaffID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class StaffGetList_ResponseData
    {
        public int TotalRecords { get; set; }
        public List<StaffGeneralInfo> Staffs { get; set; } = new();
    }

    public class StaffGetDetail_ResponseData
    {
        public StaffInfo? StaffInfo { get; set; }
    }

    public class StaffInsert_ResponseData
    {
        public int NewStaffID { get; set; }
    }
}
