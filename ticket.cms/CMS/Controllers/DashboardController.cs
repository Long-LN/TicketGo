using APIClient.Ticket.Admin.IAPIClient;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AdminRequest = APIClient.Ticket.Admin.Models.RequestData.ClientRequest.TicketAPIsAdmin;

namespace CMS.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private const string DashboardPermissionKey = "DashboardManager";

        private readonly IDashboardClient dashboardClient;

        public DashboardController(IDashboardClient dashboardClient)
        {
            this.dashboardClient = dashboardClient;
        }

        [AllowPermission(DashboardPermissionKey, UserPermission.IsRead)]
        public IActionResult Index(int? year, int? month)
        {
            var today = DateTime.Today;
            var selectedYear = NormalizeYear(year ?? today.Year);
            var selectedMonth = NormalizeMonth(month ?? today.Month);
            return View("~/Views/Dashboard/Index.cshtml", BuildPageModel(selectedYear, selectedMonth));
        }

        [AllowPermission(DashboardPermissionKey, UserPermission.IsRead)]
        public IActionResult DashboardManager(int? year, int? month)
        {
            var today = DateTime.Today;
            var selectedYear = NormalizeYear(year ?? today.Year);
            var selectedMonth = NormalizeMonth(month ?? today.Month);
            return View("~/Views/Dashboard/Index.cshtml", BuildPageModel(selectedYear, selectedMonth));
        }

        [HttpGet]
        [AllowPermission(DashboardPermissionKey, UserPermission.IsRead)]
        public async Task<JsonResult> Overview(int? year, int? month)
        {
            var today = DateTime.Today;
            var selectedYear = NormalizeYear(year ?? today.Year);
            var selectedMonth = NormalizeMonth(month ?? today.Month);

            try
            {
                var response = await dashboardClient.GetDashboardOverview(new AdminRequest.DashboardOverview
                {
                    Year = selectedYear,
                    Month = selectedMonth
                });

                if (response == null)
                {
                    return Json(new DataResponsive().returnData(-1, "Không thể tải dữ liệu dashboard."));
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(-99, "Hệ thống đang bận. Vui lòng quay lại sau."));
            }
        }

        private static DashboardPageViewModel BuildPageModel(int selectedYear, int selectedMonth)
        {
            var currentYear = DateTime.Today.Year;
            var startYear = currentYear - 4;
            var endYear = currentYear + 1;
            var model = new DashboardPageViewModel
            {
                SelectedYear = selectedYear,
                SelectedMonth = selectedMonth
            };

            for (var year = endYear; year >= startYear; year--)
            {
                model.YearOptions.Add(new DashboardFilterOptionViewModel
                {
                    Value = year,
                    Text = year.ToString()
                });
            }

            for (var month = 1; month <= 12; month++)
            {
                model.MonthOptions.Add(new DashboardFilterOptionViewModel
                {
                    Value = month,
                    Text = $"Tháng {month}"
                });
            }

            return model;
        }

        private static int NormalizeYear(int year)
        {
            var currentYear = DateTime.Today.Year;
            return year is >= 2000 and <= 3000 ? year : currentYear;
        }

        private static int NormalizeMonth(int month)
        {
            return month is >= 1 and <= 12 ? month : DateTime.Today.Month;
        }
    }
}
