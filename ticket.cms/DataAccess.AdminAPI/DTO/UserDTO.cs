using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess.AdminAPI.DTO
{
    public class Users
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
        public bool IsAdministrator { get; set; }
        public DateTime CreatedTime { get; set; }
        public string CreatedUser { get; set; }
        public bool Status { get; set; }
        public bool IsLock { get; set; } //0:mở , 1:đóng
    }

    public sealed class GroupUser
    {
        public int GroupID { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public bool Status { get; set; }
        public DateTime CreatedTime { get; set; }
        public int Counter { get; set; }
    }
}
