namespace Model.Admin
{
    public class AboutInfo
    {
        public int ContentID { get; set; }
        public string ContentHTML { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
    }

    public class AboutGet_ResponseData
    {
        public AboutInfo? AboutInfo { get; set; }
    }
}
