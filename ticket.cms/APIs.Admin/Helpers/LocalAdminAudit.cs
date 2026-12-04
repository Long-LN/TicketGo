using Model.Admin;

namespace APIs.Admin.Helpers;

// Set only actor audit fields; target customer/staff identifiers are never rewritten.
internal static class LocalAdminAudit
{
    internal static void Apply(object? argument, string username)
    {
        switch (argument)
        {
            case AboutUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case BannerCategoryAction_RequestData request:
                request.UpdatedBy = username;
                break;
            case BannerBatchSave_RequestData request:
                request.UpdatedBy = username;
                break;
            case BannerInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case BannerUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case BannerDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case BannerToggleStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case BusinessSectorInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case BusinessSectorUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case BusinessSectorDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case CapabilityInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case CapabilityUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case CapabilityDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case ContactUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case ContactSubmissionUpdateStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case ContactSubmissionDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case ContentMediaActor_RequestData request:
                request.Actor = username;
                break;
            case ScheduleCancel_RequestData request:
                request.ModifiedBy = username;
                break;
            case ScheduleChangeStatus_RequestData request:
                request.ModifiedBy = username;
                break;
            case ScheduleDelete_RequestData request:
                request.ModifiedBy = username;
                break;
            case ScheduleInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case ScheduleLockSeats_RequestData request:
                request.LockedBy = username;
                break;
            case ScheduleUnlockSeats_RequestData request:
                request.UnlockedBy = username;
                break;
            case ScheduleSetPrice_RequestData request:
                request.ModifiedBy = username;
                break;
            case ScheduleUpdate_RequestData request:
                request.ModifiedBy = username;
                break;
            case ScheduleUpdateStatus_RequestData request:
                request.ModifiedBy = username;
                break;
            case ShowInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case ShowUpdate_RequestData request:
                request.ModifiedBy = username;
                break;
            case ShowDelete_RequestData request:
                request.ModifiedBy = username;
                break;
            case ShowChangeStatus_RequestData request:
                request.ModifiedBy = username;
                break;
            case SitePartnerInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case SitePartnerUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case SitePartnerDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case SiteServiceInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case SiteServiceUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case SiteServiceDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case SiteServiceBatchReorder_RequestData request:
                request.UpdatedBy = username;
                break;
            case SponsorInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case StaffInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case StaffUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case StaffDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case HallManageInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case HallImportSeatMap_RequestData request:
                request.UpdatedBy = username;
                break;
            case HallManageUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case HallUpdateSeatCoordinates_RequestData request:
                request.UpdatedBy = username;
                break;
            case HallManageChangeStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case HallManageDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case NewsCategoryInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case NewsCategoryUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case NewsCategoryToggleStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case NewsCategoryDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case NewsArticleInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case NewsArticleUpdate_RequestData request:
                request.UpdatedBy = username;
                break;
            case NewsArticleToggleStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case NewsArticleDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case TicketCancel_RequestData request:
                request.ActionBy = username;
                break;
            case TicketRefundFailed_RequestData request:
                request.ActionBy = username;
                break;
            case UserInsert_RequestData request:
                request.CreatedBy = username;
                break;
            case TicketRevokeLocal_RequestData request:
                request.ActionBy = username;
                break;
            case UserChangeStatus_RequestData request:
                request.UpdatedBy = username;
                break;
            case UserResetPassword_RequestData request:
                request.UpdatedBy = username;
                break;
            case UserUpdate_RequestData request:
                request.ModifiedBy = username;
                break;
            case UserDelete_RequestData request:
                request.DeletedBy = username;
                break;
            case UserBatchUpdateLimit_RequestData request:
                request.UpdatedBy = username;
                break;
            case VenueSaveRequest request:
                request.UpdatedBy = username;
                break;
            case VenueIdRequest request:
                request.UpdatedBy = username;
                break;
            case VoucherChangeStatusRequestModel request:
                request.UserAction = username;
                break;
            case VoucherDeleteRequestModel request:
                request.UserAction = username;
                break;
            case VoucherToggleVisibleRequestModel request:
                request.UserAction = username;
                break;
            case VoucherSaveRequestModel request:
                request.UserAction = username;
                break;
        }
    }
}
