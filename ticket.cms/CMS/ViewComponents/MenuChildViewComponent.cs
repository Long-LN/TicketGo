using CMS.Models;
using DataAccess.AdminAPI.DTO;
using Microsoft.AspNetCore.Mvc;

namespace CMS.ViewComponents
{
    [ViewComponent(Name = "MenuChild")]
    public class MenuChildViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(MenuChildModel data)
        {
            return View("MenuChild", data);
        }
    }
}
