using Lib.Utils;
using System;
using System.Collections.Generic;

namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientResponse
    {
        public partial class CircusAPIs
        {
            public class TicketScheduleItemPriceModel
            {
                public string SeatType { get; set; }
                public decimal BasePrice { get; set; }
                public decimal DynamicPrice { get; set; }
                public int? AppliedRuleId { get; set; }
                public string Color { get; set; }
            }

            public partial class TicketScheduleDetailModel
            {
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowName { get; set; }
                public string Description { get; set; }
                public int? Duration { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public int HallId { get; set; }
                public string HallName { get; set; }
                public int? VenueId { get; set; }
                public string? VenueName { get; set; }
                public string? VenueAddr { get; set; }
                public int Capacity { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime EndTime { get; set; }
                public string Status { get; set; }
                public DateTime? OpenSaleTime { get; set; }
                public DateTime? CloseSaleTime { get; set; }
                public int AvailableSeats { get; set; }
                public int SoldSeats { get; set; }
            }

            public class TicketShowSeatMapResponse : DataResponsive<List<TicketShowSeatMapItemModel>>
            {
                public string BackgroundImageUrl { get; set; } = string.Empty;
            }

            public partial class TicketShowSeatMapItemModel
            {
                public int SeatID { get; set; }
                public long ShowSeatID { get; set; }
                public string RowName { get; set; }
                public int SeatNumber { get; set; }
                public string SeatType { get; set; }
                public string Color { get; set; }
                public long CurrentPrice { get; set; }
                public string SeatStatus { get; set; }
                public string HtmlCssClass { get; set; }
                public int GridRow { get; set; }
                public int GridColumn { get; set; }
                public decimal Pos_X { get; set; }
                public decimal Pos_Y { get; set; }
                public decimal Width { get; set; }
                public decimal Height { get; set; }
            }

            public class TicketShowSchedulesModel
            {
                public int ScheduleId { get; set; }
                public int ShowID { get; set; }
                public string ShowName { get; set; }
                public string PosterUrl { get; set; }
                public string AvatarUrl { get; set; }
                public DateTime StartTime { get; set; }
                public DateTime EndTime { get; set; }
                public DateTime? OpenSaleTime { get; set; }
                public DateTime? CloseSaleTime { get; set; }
                public int AvailableSeats { get; set; }
                public long? MinPrice { get; set; }
                public int? Duration { get; set; }
            }

            public class TicketCalculateVoucherResponse
            {
                public long? VoucherID { get; set; }
                public long DiscountAmount { get; set; }
            }

            public class TicketCheckoutResponse
            {
                public long? OutOrderID { get; set; }
                public string OutPaymentCode { get; set; }
                public string RedirectURL { get; set; }
                public Guid? OutOrderToken { get; set; }
            }

            public class TicketAffiliateResolveShortLinkResponse
            {
                public string TargetUrl { get; set; }
            }
        }
    }
}
