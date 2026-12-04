namespace DataAccess.Ticket.DTO;

public sealed class BusinessSectorDto
{
    public int SectorId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LinkCta { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class BusinessSectorListRequest
{
    public string? Keyword { get; set; }
    public string? Status { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
}

public sealed class BusinessSectorSaveRequest
{
    public int SectorId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LinkCta { get; set; }
    public string AuditUser { get; set; } = string.Empty;
}

public sealed class BusinessSectorListResult
{
    public int TotalRecords { get; set; }
    public List<BusinessSectorDto> Sectors { get; set; } = new();
}

public sealed class BusinessSectorInsertResult : BaseActionResponse
{
    public int NewSectorId { get; set; }
}
