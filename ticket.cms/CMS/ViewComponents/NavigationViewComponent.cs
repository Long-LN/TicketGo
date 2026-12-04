using Microsoft.AspNetCore.Mvc;

namespace CMS.ViewComponents
{
    [ViewComponent(Name = "Navigation")]
    public class NavigationViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {

            return View("Navigation");
        }
    }
}
