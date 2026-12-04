using Model.Admin;

namespace APIs.Admin.Helpers;

// Every permitted route is explicit. New API actions stay closed until reviewed here.
internal static class LocalAdminPermission
{
    internal sealed record Rule(string Function, string Operation);
    private static readonly Dictionary<string, Rule[]> Rules = new(StringComparer.Ordinal);

    static LocalAdminPermission()
    {
        Add("Dashboard", "DashboardManager", "Read", "GetDashboardOverview", "GetDashboardSalesVelocity", "GetDashboardOccupancyHeatmap", "GetDashboardChannelDemographics");
        Add("Report", "ReportSalesSummary", "Read", "GetSalesSummary");
        Add("Report", "ReportSalesDetail", "Read", "GetSalesDetail");
        Add("Report", "ReportCancelDetail", "Read", "GetCancelDetail");
        Add("Show", "ShowManager", "Read", "GetListShow", "GetDetailShow", "GetShowCategories");
        Add("Show", "ShowManager", "Insert", "InsertShow");
        Add("Show", "ShowManager", "Update", "UpdateShow", "ChangeStatus", "AssignCategories", "RemoveCategories", "ReplaceCategories");
        Add("Show", "ShowManager", "Delete", "DeleteShow");
        Add("Schedule", "ScheduleManager", "Read", "GetScheduleById", "GetScheduleCalendar", "GetScheduleList", "GetPriceHistory", "GetSeatMapJson", "GetItemsForSaleBySchedule");
        Add("Schedule", "ScheduleManager", "Insert", "InsertSchedule");
        Add("Schedule", "ScheduleManager", "Update", "UpdateSchedule", "ChangeScheduleStatus", "CancelSchedule", "LockSeats", "SetPrice");
        Add("Schedule", "ScheduleManager", "Delete", "DeleteSchedule");
        Add("Venue", "VenueManager", "Read", "GetVenueList", "GetVenueById", "GetVenueDropdown");
        Add("Venue", "HallManage", "Read", "GetVenueDropdown");
        Add("Venue", "ScheduleManager", "Read", "GetVenueDropdown");
        Add("SystemManage", "HallManage", "Read", "HallManage_GetList", "HallManage_GetById", "Hall_GetSeatMap", "HallSeatType_GetByHall");
        Add("SystemManage", "ScheduleManager", "Read", "HallManage_GetList", "HallManage_GetById", "Hall_GetSeatMap", "HallSeatType_GetByHall");
        Add("SystemManage", "HallManage", "Insert", "HallManage_Insert");
        Add("SystemManage", "HallManage", "Update", "HallManage_Update", "Hall_ImportSeatMap", "Hall_UpdateSeatCoordinates", "HallManage_ChangeStatus");
        Add("SystemManage", "HallManage", "Update", "HallManage_UpdateMetadataLocal");
        Add("SystemManage", "HallManage", "Delete", "HallManage_Delete");
        Add("Venue", "VenueManager", "Delete", "DeleteVenue");
        Add("SystemManage", "NewsManage", "Read", "NewsArticle_GetList", "NewsArticle_GetById", "News_GetTree");
        Add("SystemManage", "NewsManage", "Insert", "NewsArticle_Insert");
        Add("SystemManage", "NewsManage", "Update", "NewsArticle_Update", "NewsArticle_ToggleStatus");
        Add("SystemManage", "NewsManage", "Delete", "NewsArticle_Delete");
        Add("SystemManage", "NewsCategoryManage", "Read", "NewsCategory_GetList", "NewsCategory_GetById");
        Add("SystemManage", "NewsManage", "Read", "NewsCategory_GetList");
        Add("SystemManage", "NewsCategoryManage", "Insert", "NewsCategory_Insert");
        Add("SystemManage", "NewsCategoryManage", "Update", "NewsCategory_Update", "NewsCategory_ToggleStatus");
        Add("SystemManage", "NewsCategoryManage", "Delete", "NewsCategory_Delete");
        Add("SystemManage", "BannerManage", "Read", "GetListBanner", "GetDetailBanner", "GetBannerCategories");
        Add("SystemManage", "BannerManage", "Insert", "InsertBanner");
        Add("SystemManage", "BannerManage", "Update", "UpdateBanner", "ToggleBannerStatus", "ToggleBannerCategoryStatus", "BatchSaveBanners");
        // Eligibility only: the action filter requires every I/U/D operation actually requested.
        Add("SystemManage", "BannerManage", "Insert", "BatchSaveBanners");
        Add("SystemManage", "BannerManage", "Delete", "BatchSaveBanners");
        Add("SystemManage", "BannerManage", "Delete", "DeleteBanner", "DeleteBannerCategory");
        Add("SystemManage", "StaffSponsorManage", "Read", "GetListStaff", "GetDetailStaff", "GetListSponsor", "GetDetailSponsor", "GetListSitePartner", "GetDetailSitePartner");
        Add("SystemManage", "StaffSponsorManage", "Insert", "InsertStaff", "InsertSponsor", "InsertSitePartner");
        Add("SystemManage", "StaffSponsorManage", "Update", "UpdateStaff", "UpdateSponsor", "UpdateSitePartner");
        Add("SystemManage", "StaffSponsorManage", "Delete", "DeleteStaff", "DeleteSponsor", "DeleteSitePartner");
        Add("SystemManage", "CapabilityManage", "Read", "GetListCapability", "GetDetailCapability");
        Add("SystemManage", "CapabilityManage", "Insert", "InsertCapability");
        Add("SystemManage", "CapabilityManage", "Update", "UpdateCapability");
        Add("SystemManage", "CapabilityManage", "Delete", "DeleteCapability");
        Add("SystemManage", "ContactSubmissionManage", "Read", "GetAllContact");
        Add("SystemManage", "ContactSubmissionManage", "Update", "UpdateContact");
        Add("About", "AboutManage", "Read", "GetAbout");
        Add("About", "AboutManage", "Update", "UpdateAbout");
        Add("ContactSubmission", "ContactSubmissionManage", "Read", "GetList", "GetById");
        Add("ContactSubmission", "ContactSubmissionManage", "Update", "UpdateStatus");
        Add("ContactSubmission", "ContactSubmissionManage", "Delete", "Delete");
        Add("BusinessSector", "BusinessSectorManage", "Read", "BusinessSector_GetList", "BusinessSector_GetById");
        Add("BusinessSector", "BusinessSectorManage", "Insert", "BusinessSector_Insert");
        Add("BusinessSector", "BusinessSectorManage", "Update", "BusinessSector_Update");
        Add("BusinessSector", "BusinessSectorManage", "Delete", "BusinessSector_Delete");
        Add("SiteService", "SiteServiceManage", "Read", "SiteService_GetList", "SiteService_GetById");
        Add("SiteService", "SiteServiceManage", "Insert", "SiteService_Insert");
        Add("SiteService", "SiteServiceManage", "Update", "SiteService_Update", "SiteService_BatchReorder");
        Add("SiteService", "SiteServiceManage", "Delete", "SiteService_Delete");
        Add("User", "UserManager", "Read", "GetListUser", "GetUserById", "GetUserOrderHistory");
        Add("User", "UserManager", "Insert", "InsertUser");
        Add("User", "UserManager", "Update", "UpdateUser", "ChangeUserStatus", "ResetUserPassword", "BatchUpdateUserLimit");
        Add("User", "UserManager", "Delete", "DeleteUser");
        Add("Ticket", "TicketManager", "Read", "GetTicketShowDropdown", "GetTicketScheduleDropdown", "GetTicketStatusOptions", "GetListTicket", "GetDetailTicket");
        Add("Ticket", "TicketManager", "Update", "RevokeTicketLocal");
        Add("LocalWebOrders", "TicketManager", "Read", "GetLocalWebOrders", "GetLocalWebVnpayAttempt");
        Add("LocalWebOrders", "TicketManager", "Update", "ConfirmLocalWebOrder");
        Add("LocalWebOrders", "TicketManager", "Read", "GetLocalWebGateGrants");
        Add("LocalWebOrders", "TicketManager", "Update", "SetLocalWebGateGrant");
        Add("LocalWebOrders", "TicketManager", "Update", "RevokeLocalWebTicket");
        Add("LocalWebOrders", "TicketManager", "Read", "GetLocalWebCancellationRequests");
        Add("LocalWebOrders", "TicketManager", "Update", "DecideLocalWebCancellation");
        Add("Voucher", "VoucherManagement", "Read", "GetList", "GetById", "GetUsageHistory", "GetAudienceMembers");
        Add("Voucher", "VoucherManagement", "Update", "ChangeStatus", "ToggleVisible");
        Add("Voucher", "VoucherManagement", "Delete", "Delete");
        Add("Category", "ShowManager", "Read", "GetListCategory");
        Add("Category", "NewsManage", "Read", "GetListCategory");
        Add("Item", "ScheduleManager", "Read", "GetItemListAll");
        Add("Location", "VenueManager", "Read", "Location_GetCountries", "Location_GetProvinces", "Location_GetWards");
        Add("Location", "HallManage", "Read", "Location_GetCountries", "Location_GetProvinces", "Location_GetWards");
        Add("Location", "UserManager", "Read", "Location_GetCountries", "Location_GetProvinces", "Location_GetWards");
    }

    private static void Add(string controller, string function, string operation, params string[] actions)
    {
        foreach (var action in actions)
        {
            var key = controller + "/" + action;
            Rules.TryGetValue(key, out var existing);
            Rules[key] = (existing ?? []).Append(new Rule(function, operation)).ToArray();
        }
    }

    internal static Rule[] Resolve(string controller, string action, IEnumerable<object?> arguments)
    {
        var values = arguments.ToArray();
        if (controller == "Venue" && action == "SaveVenue")
        {
            var request = values.OfType<VenueSaveRequest>().SingleOrDefault();
            return request == null ? [] : [new("VenueManager", request.VenueID == 0 ? "Insert" : "Update")];
        }
        if (controller == "Voucher" && action == "Save")
        {
            var request = values.OfType<VoucherSaveRequestModel>().SingleOrDefault();
            return request == null ? [] : [new("VoucherManagement", request.VoucherID == 0 ? "Insert" : "Update")];
        }
        if (controller == "ContentMedia" && action is "ContentMedia_Register" or "ContentMedia_Discard")
        {
            var request = values.OfType<ContentMediaActor_RequestData>().SingleOrDefault();
            var function = request?.FilePath switch
            {
                "Banner" => "BannerManage",
                "SiteService" => "SiteServiceManage",
                "BusinessSector" => "BusinessSectorManage",
                _ => null
            };
            // Discard uses the existing media ownership state machine after permission checks.
            return function == null ? [] : [new(function, "Insert"), new(function, "Update")];
        }
        return Rules.TryGetValue(controller + "/" + action, out var rules) ? rules : [];
    }
}
