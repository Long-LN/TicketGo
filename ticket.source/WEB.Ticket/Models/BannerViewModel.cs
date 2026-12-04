namespace WEB.Ticket.Models
{
    public static class BannerCategoryCodes
    {
        public const string Home = "HOME";
        public const string About = "ABOUT";
        public const string ServiceSystem = "SERVICE_SYSTEM";
        public const string ShowIndex = "SHOW_INDEX";
        public const string ShowDetails = "SHOW_DETAILS";
        public const string InternalActivities = "INTERNAL_ACTIVITIES";
        public const string Recruitment = "RECRUITMENT";
        public const string InternalActivityDetails = "INTERNAL_ACTIVITY_DETAILS";
        public const string RecruitmentDetails = "RECRUITMENT_DETAILS";
        public const string ApplicationResult = "APPLICATION_RESULT";
        public const string NewsIndex = "NEWS_INDEX";
        public const string NewsDetail = "NEWS_DETAIL";
        public const string AccountProfile = "ACCOUNT_PROFILE";
        public const string TicketLink = "TICKET_LINK";
    }

    public sealed class BannerSlideModel
    {
        public required string ImageUrl { get; init; }
        public string? MobileImageUrl { get; init; }
        public required string AltText { get; init; }
        public string? RedirectUrl { get; init; }
        public string? Title { get; init; }
        public string? Slogan { get; init; }
        public string? Description { get; init; }
        public string? ButtonText { get; init; }
        public string? ButtonUrl { get; init; }
        public string? BannerShape { get; init; }
        public string? PatternImageUrl { get; init; }
    }

    public sealed class BannerViewModel
    {
        public required string CategoryBanerCode { get; init; }
        public required IReadOnlyList<BannerSlideModel> Slides { get; init; }
        public bool ShowHomeFallbackDecoration { get; init; }
        public string? HomeBannerMessage { get; init; }
        public string? DetailTitle { get; init; }
    }
}
