using System;
using System.Collections.Generic;

namespace Lib.Utils.Models;

public class PagingResponse<T>
{
    public List<T> Items { get; set; } = new List<T>();

    public int TotalRecords { get; set; }

    public int PageIndex { get; set; }

    public int PageSize { get; set; }

    public int TotalPages
    {
        get
        {
            if (PageSize <= 0) return 0;
            return (int)Math.Ceiling((double)TotalRecords / PageSize);
        }
    }

    public bool HasPreviousPage => PageIndex > 1;

    public bool HasNextPage => PageIndex < TotalPages;
}
public class PagingRequest : RequestData
{
    public int PageIndex { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}