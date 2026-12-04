namespace DataAccess.Ticket.DTO;

public sealed class SiteServiceDto
{
    public int ServiceId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Content { get; set; }
    public string? DetailContent { get; set; }
    public string? LinkCta { get; set; }
    public string? Hotline { get; set; }
    public string? Zalo { get; set; }
    public bool HasRegister { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class SiteServiceListRequest
{
    public string? Keyword { get; set; }
    public string? ActionType { get; set; }
    public string? Status { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
}

public sealed class SiteServiceSaveRequest
{
    public int ServiceId { get; set; }
    public int? Position { get; set; }
    public string? Icon { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Content { get; set; }
    public string? DetailContent { get; set; }
    public string? LinkCta { get; set; }
    public string? Hotline { get; set; }
    public string? Zalo { get; set; }
    public bool HasRegister { get; set; }
    public string? ActionType { get; set; }
    public string AuditUser { get; set; } = string.Empty;
}

public sealed class SiteServiceReorderRequest
{
    public int ServiceId { get; set; }
    public int Position { get; set; }
}

public sealed class SiteServiceListResult
{
    public int TotalRecords { get; set; }
    public List<SiteServiceDto> Services { get; set; } = new();
}

public sealed class SiteServiceInsertResult : BaseActionResponse
{
    public int NewServiceId { get; set; }
}
