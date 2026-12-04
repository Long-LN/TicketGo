using DataAccess.AdminAPI.DTO;

namespace CMS.Models
{
    public class MenuChildModel
    {
        public Functions Func { get; set; }
        public List<Functions> AllFunctions { get; set; }
    }
}
