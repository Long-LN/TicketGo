namespace DataAccess.Ticket.DTO
{
    public class GetStaffListRequest
    {
        public string? Keyword { get; set; }
        public string? Status { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class InsertStaffRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Description { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
    }

    public class GetStaffByIdRequest
    {
        public int StaffID { get; set; }
    }

    public class UpdateStaffRequest
    {
        public int StaffID { get; set; }
        public string? FullName { get; set; }
        public string? Title { get; set; }
        public int DisplayOrder { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Description { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class DeleteStaffRequest
    {
        public int StaffID { get; set; }
        public string DeletedBy { get; set; } = string.Empty;
    }
}
