using APIClient.TicketAPIs.HomePage.Models;

namespace WEB.Ticket.Models;

public sealed class AboutViewModel
{
    public bool Local { get; set; }
    public bool ContentAvailable { get; set; }
    public string ContentHtml { get; set; } = "";
    public bool SectorsAvailable { get; set; }
    public bool StaffsAvailable { get; set; }
    public bool CapabilitiesAvailable { get; set; }
    public List<ClientResponse.CircusAPIs.HomePageBusinessSectorModel> Sectors { get; set; } = [];
    public List<ClientResponse.CircusAPIs.HomePageStaffModel> Staffs { get; set; } = [];
    public List<ClientResponse.CircusAPIs.HomePageSiteCapabilityModel> Capabilities { get; set; } = [];
}
