namespace APIClient.TicketAPIs.HomePage.Models
{
    public partial class ClientRequest
    {
        public partial class CircusAPIs
        {
            public class HomePageCalculateVoucher
            {
                public string VoucherCode { get; set; }
                public long Subtotal { get; set; }
                public long? CustomerID { get; set; }
            }

            public class HomePageGetHomeShows
            {
                public int Limit { get; set; } = 10;
                public int? CategoryID { get; set; }
            }

            public class HomePageGetMyOrders
            {
                public long CustomerID { get; set; }
                public string Status { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 10;
            }

            public class HomePageGetMyProfile
            {
                public int? UserId { get; set; }
                public string UserCode { get; set; }
                public string Email { get; set; }
                public string Phone { get; set; }
            }

            public class HomePageGetMyTickets
            {
                public long CustomerID { get; set; }
                public long OrderID { get; set; }
            }

            public class HomePageGetTicketDetail
            {
                public long CustomerID { get; set; }
                public long OrderID { get; set; }
            }

            public class HomePageGetOrderById
            {
                public long? OrderID { get; set; }
                public string PaymentCode { get; set; }
            }

            public class HomePageGetOrderFullDetail
            {
                public Guid OrderToken { get; set; }
            }

            public class HomePageGetShowDetail
            {
                public int ShowID { get; set; }
            }



            public class HomePageGetUpcomingShows
            {
                public int Limit { get; set; } = 8;
            }

            public class HomePageGetScheduleCalendar
            {
                public int Year { get; set; }
                public int Month { get; set; }
                public int? ShowID { get; set; }
            }

            public class HomePageRequestRefund
            {
                public long OrderID { get; set; }
                public long CustomerID { get; set; }
                public string Reason { get; set; }
            }

            public class HomePageGetShowListActive
            {
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 12;
                public int? CategoryID { get; set; }
                public string Keyword { get; set; }
                public int? ProvinceId { get; set; }
                public int? VenueId { get; set; }
                public DateTime? ShowDate { get; set; }
                public DateTime? FromDate { get; set; }
                public DateTime? ToDate { get; set; }
            }

            public class HomePageGetVenueDropdown
            {
                public int? ProvinceId { get; set; }
            }

            public class HomePageOrderPaymentUpdate
            {
                public string PaymentCode { get; set; }
                public string TransCodeGateway { get; set; }
                public long Amount { get; set; }
                public string GatewayStatus { get; set; }
                public string ResponsePayload { get; set; }
            }

            public class HomePageCheckoutSeatModel
            {
                public int ShowSeatID { get; set; }
                public long Price { get; set; }
            }

            public class HomePageCheckoutItemModel
            {
                public int ItemID { get; set; }
                public int? VariantID { get; set; }
                public int Quantity { get; set; }
                public long Price { get; set; }
            }

            public class HomePageCheckout
            {
                public int ScheduleId { get; set; }
                public List<HomePageCheckoutSeatModel> Seats { get; set; }
                public List<HomePageCheckoutItemModel> Items { get; set; }
            }
            public class HomePageGetMostViewedNews
            {
                public bool ExcludeStandaloneCategories { get; set; }
                public int? Limit { get; set; } = 2;
                public int? CategoryID { get; set; }
            }

            public class HomePageGetLatestNews
            {
                public int Limit { get; set; } = 4;
            }

            public class HomePageGetNewsById
            {
                public int ArticleID { get; set; }
            }

            public class HomePageGetNewsList
            {
                public bool NewsOnly { get; set; }
                public string? SubTag { get; set; }
                public bool ExcludeStandaloneCategories { get; set; }
                public int? CategoryID { get; set; }
                public int PageIndex { get; set; } = 1;
                public int PageSize { get; set; } = 10;
                public int? LimitPerCategory { get; set; }
            }

            public class HomePageGetShowListForDropdown
            {
                public string Keyword { get; set; }
            }

            public class HomePageGetActiveBannersByPage
            {
                public string PageCode { get; set; }
            }
        }
    }
}
