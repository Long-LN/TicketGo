using Lib.Utils.Models;

namespace Model.CDN
{
    public class GetListObjectRequestData : RequestData
    {
        public string Prefix { get; set; } = "Ticket/CMS-Editor/";
        public int MaxKeys { get; set; } = 1000;
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool Recursive { get; set; } = false;
    }

    public class ObjectPagedListResponseData
    {
        public List<ObjectItemModel> Items { get; set; } = new();
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}
