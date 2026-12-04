namespace CMS.Models
{
    using DashboardOverviewResponse = APIClient.Ticket.Admin.Models.ResponseData.ClientResponse.TicketAPIsAdmin.DashboardOverview;

    public class DashboardFilterOptionViewModel
    {
        public int Value { get; set; }
        public string Text { get; set; } = string.Empty;
    }

    public class DashboardPageViewModel
    {
        public int SelectedYear { get; set; }
        public int SelectedMonth { get; set; }
        public List<DashboardFilterOptionViewModel> YearOptions { get; set; } = new List<DashboardFilterOptionViewModel>();
        public List<DashboardFilterOptionViewModel> MonthOptions { get; set; } = new List<DashboardFilterOptionViewModel>();
    }

    public class DashboardManagerPartialViewModel
    {
        public int SelectedYear { get; set; }
        public int SelectedMonth { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public DashboardOverviewResponse? Overview { get; set; }
    }
}
