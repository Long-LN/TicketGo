using CMS.Models;
using Microsoft.AspNetCore.Mvc;

namespace CMS.ViewComponents
{
    [ViewComponent(Name = "FunctionTree")]
    public class FunctionTreeViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(FunctionTreeModel functionTreeModel)
        {
            return View("FunctionTree", functionTreeModel);
        }
    }

    [ViewComponent(Name = "FunctionTreeOrder")]
    public class FunctionTreeOrderViewComponent : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync(FunctionTreeModel functionTreeModel)
        {
            return View("FunctionTreeOrder", functionTreeModel);
        }
    }
}
