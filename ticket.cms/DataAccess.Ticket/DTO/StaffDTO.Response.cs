namespace DataAccess.Ticket.DTO
{
    public class StaffDto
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

    public class GetStaffListResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public List<StaffDto> Staffs { get; set; } = new();
    }

    public class GetStaffByIdResponse : BaseActionResponse
    {
        public int TotalRecords { get; set; }
        public StaffDto? StaffInfo { get; set; }
    }

    public class InsertStaffResponse : BaseActionResponse
    {
        public int NewStaffID { get; set; }
    }
}
