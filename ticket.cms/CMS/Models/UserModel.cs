namespace CMS.Models
{
    public class UserResponse
    {
        public bool Success { get; set; }
        public string UserName { get; set; }
        public string Message { get; set; }
    }

    public enum UserPermission
    {
        IsGrant,
        IsInsert,
        IsUpdate,
        IsDelete,
        IsRead
    }
}
