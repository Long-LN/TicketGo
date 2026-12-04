using CMS.Controllers.Common;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Web;

namespace CMS.ViewComponents
{

    [ViewComponent(Name = "Menu")]
    public class MenuViewComponent : ViewComponent
    {
        private readonly IFunctionsDAO functionsDAO;

        public MenuViewComponent(IFunctionsDAO functionsDAO)
        {
            this.functionsDAO = functionsDAO;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var functions = new List<Functions>();
            if (IdentityHelper.IsAdministrator)
                functions = functionsDAO.SelectAllFunctionID(-1, string.Empty, 1, 1);
            else
                functions = functionsDAO.GetListFunctionByUserID(IdentityHelper.UserID, -1);

            // Older permission databases can still contain the retired CMS functions.
            var retiredActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ManagePartner", "DiscountPolicy", "DebtLimit", "DebtPartner",
                "DebtPaymentHistory", "DynamicPriceRule", "Policy", "ReportPartnerSummary",
                "ContactManage"
            };
            functions.RemoveAll(function => retiredActions.Contains(function.ActionName ?? string.Empty)
                || retiredActions.Contains((function.Url ?? string.Empty).Split('?', '#')[0].TrimEnd('/').Split('/').Last()));
            return View("Menu", functions);
        }
    }

    
}
