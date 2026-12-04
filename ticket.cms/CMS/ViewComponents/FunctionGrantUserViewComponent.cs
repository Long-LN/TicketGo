using CMS.Models;
using Microsoft.AspNetCore.Mvc;

namespace CMS.ViewComponents
{
    [ViewComponent(Name = "FunctionGrantUser")]
    public class FunctionGrantUserViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(FunctionGrantUserModel functionGrantUserModel)
        {
            return View("FunctionGrantUser", functionGrantUserModel);
        }
    }
}