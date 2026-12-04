using Microsoft.AspNetCore.Mvc;

namespace WEB.Ticket.ViewComponents
{
    public class LoginModalViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}

