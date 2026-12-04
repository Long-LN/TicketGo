namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class TicketGetItemsForSaleRequest
            {
                public long ScheduleId { get; set; }
            }

            public class TicketGetScheduleDetailRequest
            {
                public int ScheduleId { get; set; }
            }

            public partial class TicketGetShowSeatMapRequest
            {
                public int ScheduleId { get; set; }
            }

            public class TicketGetShowSchedulesRequest
            {
                public int ShowID { get; set; }
            }

            public class TicketCalculateVoucherRequest
            {
                public string VoucherCode { get; set; }
                public long Subtotal { get; set; }
                public long? CustomerID { get; set; }
            }

            public class TicketRequestRefundRequest
            {
                public long OrderID { get; set; }
                public long CustomerID { get; set; }
                public string Reason { get; set; }
            }

            public class TicketCheckoutItemModel
            {
                public int ItemID { get; set; }
                public int? VariantID { get; set; }
                public int Quantity { get; set; }
                public long Price { get; set; }
            }

            public class TicketCheckoutRequest
            {
                public int ScheduleId { get; set; }
                public long UserId { get; set; }
                public string ReturnURL { get; set; }
                public string BuyerName { get; set; }
                public string BuyerPhone { get; set; }
                public string BuyerEmail { get; set; }
                public string VoucherCode { get; set; }
                public string AffiliateCode { get; set; }
                public System.Collections.Generic.List<int> Seats { get; set; }
                public System.Collections.Generic.List<TicketCheckoutItemModel> Items { get; set; }
            }

            public class TicketAffiliateTrackClickRequest
            {
                public string AffiliateCode { get; set; }
                public int? ShowID { get; set; }
                public string IPAddress { get; set; }
                public string UserAgent { get; set; }
            }

            public class TicketAffiliateResolveShortLinkRequest
            {
                public string ShortCode { get; set; }
            }
        }
    }
}
