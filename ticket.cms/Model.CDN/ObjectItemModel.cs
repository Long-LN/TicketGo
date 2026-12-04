using System;

namespace Model.CDN
{
    public class ObjectItemModel
    {
        public string ObjectName { get; set; } = null!;
        public string Url { get; set; } = null!;
        public ulong Size { get; set; }
        public DateTime? LastModified { get; set; }
        public bool IsDir { get; set; }
    }
}
