using Microsoft.Extensions.Configuration;

namespace CMS.Helpers;

// Only this detail action changes its read permission in local mode; deploy keeps its existing Update rule.
public class VenueDetailPermissionFilter : AllowPermissionFilter
{
    public VenueDetailPermissionFilter(IConfiguration configuration)
        : base("VenueManager", configuration.GetValue<bool>("Ticket:Local:Enabled") ? ["IsRead"] : ["IsUpdate"])
    {
    }
}
