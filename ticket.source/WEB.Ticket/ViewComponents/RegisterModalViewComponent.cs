using Microsoft.AspNetCore.Mvc;

namespace WEB.Ticket.ViewComponents
{
    public class RegisterModalViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke() => View();
    }
}
