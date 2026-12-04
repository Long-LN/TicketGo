using System;
using System.Collections.Generic;

namespace Model.HomePage
{


    /// <summary>
    /// Model cấu trúc 1 thẻ Show để đưa lên danh sách Trang Chủ B2C UI.
    /// </summary>
    public class HomePageShowModel
    {
        public int? DisplayScheduleId { get; set; }
        public string? ScheduleStatus { get; set; }
        public string? ScheduleStatusLabel { get; set; }
        public bool CanBook { get; set; }
        public string? TargetAudience { get; set; }
        public int? NearestScheduleId { get; set; }
        /// <summary>
        /// Mã định dạng ID.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Mã hệ thống dạng Text, ví dụ: THE-KINGS.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// Tên Show: Ký sự Nhà vua biển cả.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Mô tả chi tiết HTML.
        /// </summary>
        public string Description { get; set; }
        public string ShortDescription { get; set; }
        public string ListCategoryName { get; set; }

        /// <summary>
        /// URL banner ngang thiết kế kích thước tỷ lệ chuẩn 16:9.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// URL thumbnail vuông tỷ lệ 1:1.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Thời lượng biểu diễn chuẩn của Show (Tính bằng Phút).
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Trạng thái thẻ Show (Hiển thị online hoặc Đang mở bán).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Vé nhỏ nhất có giá này. Thường "Chỉ từ: ".
        /// </summary>
        public long? MinPrice { get; set; }

        /// <summary>
        /// Tổng số khung giờ diễn sắp diễn ra và trực tiếp Đang mở Bán vé.
        /// </summary>
        public int OpenSaleScheduleCount { get; set; }

        /// <summary>
        /// Lịch diễn sắp diễn ra sớm nhất còn đang online cho khách.
        /// </summary>
        public DateTime? NearestScheduleTime { get; set; }
    }

    /// <summary>
    /// Model Box/Card Order Invoice lịch sử mua vé ở Trang cá nhân khách.
    /// </summary>
    public class HomePageMyOrderModel
    {
        /// <summary>
        /// ID Invoice Order.
        /// </summary>
        public long OrderID { get; set; }

        /// <summary>
        /// Mã Code giao dịch Payment tham chiếu tới PG/Ví LegacyPayment.
        /// </summary>
        public string PaymentCode { get; set; }

        /// <summary>
        /// Show biểu diễn mà khách mua vé để đi xem.
        /// </summary>
        public string ShowName { get; set; }
        public int? Duration { get; set; }

        /// <summary>
        /// Thời điểm schedule mà khách mua.
        /// </summary>
        public DateTime ScheduleTime { get; set; }

        /// <summary>
        /// Thời điểm tạo giỏ hàng.
        /// </summary>
        public DateTime OrderTime { get; set; }

        /// <summary>
        /// Tiền tạm tính trước khi áp dụng chiết khấu voucher/khuyến mại.
        /// </summary>
        public long SubtotalAmount { get; set; }

        /// <summary>
        /// Tổng tiền được hệ thống giảm.
        /// </summary>
        public long DiscountAmount { get; set; }

        /// <summary>
        /// Số tiền Khách hàng đã Trả cho PG / Wallet.
        /// </summary>
        public long TotalAmount { get; set; }

        /// <summary>
        /// Current state / Trạng thái Đơn hiện hành (VD: PAID).
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Đơn khách mua bao nhiêu ghế / vé.
        /// </summary>
        public int TotalTickets { get; set; }
    }

    /// <summary>
    /// Thông tin Model Hồ sơ My Profile của đối tượng KH B2C.
    /// </summary>
    public class HomePageMyProfileModel
    {
        /// <summary>
        /// Mã số account định danh.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Mã chữ UID của account.
        /// </summary>
        public string UserCode { get; set; }

        /// <summary>
        /// Họ và Tên.
        /// </summary>
        public string Fullname { get; set; }

        /// <summary>
        /// E-mail contact chính.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Mobile Phone liên kết nhận OTP.
        /// </summary>
        public string Phone { get; set; }

        /// <summary>
        /// Ngày tháng năm sinh để phục vụ Marketing Automation.
        /// </summary>
        public DateTime? DoB { get; set; }

        /// <summary>
        /// Giới tính Nam = 1, Nữ = 0.
        /// </summary>
        public byte? Gender { get; set; }

        /// <summary>
        /// Mốc tài khoản tham gia ứng dụng.
        /// </summary>
        public DateTime? CreateAt { get; set; }
    }

    /// <summary>
    /// Layout cho thẻ Chi tiết 1 chiếc vé Điện tử (E-Ticket) có gắn QR CheckIn.
    /// </summary>
    public class HomePageMyTicketModel
    {
        public long OrderID { get; set; }
        public string PaymentCode { get; set; }
        public string ShowName { get; set; }
        public string HallName { get; set; }
        public DateTime ScheduleTime { get; set; }
        public DateTime OrderTime { get; set; }
        public long TotalAmount { get; set; }
        public string Status { get; set; }
        public int? TicketCount { get; set; }
    }

    public class HomePageTicketDetailModel
    {
        public long OrderID { get; set; }
        public string PaymentCode { get; set; }
        public DateTime OrderTime { get; set; }
        public long TotalAmount { get; set; }
        public long DiscountAmount { get; set; }
        public string OrderStatus { get; set; }
        public string PaymentMethod { get; set; }
        public string ShowName { get; set; }
        public string HallName { get; set; }
        public DateTime ScheduleTime { get; set; }
        public DateTime? ScheduleEndTime { get; set; }
        public long TicketID { get; set; }
        public string QRCodeHash { get; set; }
        public short CheckInStatus { get; set; }
        public DateTime? CheckInTime { get; set; }
        public string RowName { get; set; }
        public int SeatNumber { get; set; }
        public string SeatLabel { get; set; }
        public string SeatTypeName { get; set; }
        public string SeatTypeColor { get; set; }
        public long? BasePrice { get; set; }
        public long? SeatDiscount { get; set; }
        public long? FinalPrice { get; set; }
    }

    /// <summary>
    /// 
    /// </summary>
    public class HomePageScheduleCalendarPerformDateModel
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public DateTime OpenSaleTime { get; set; }
        public DateTime CloseSaleTime { get; set; }
        public int ScheduleId { get; set; }
        public int ShowID { get; set; }
        public int AvailableSeats { get; set; }
        public long MinPrice { get; set; }
        public string ShowName { get; set; }
        public int? Duration { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
    }

    /// <summary>
    /// Thẻ Schedule List được render dưới phần Lịch tổng.
    /// </summary>
    public class HomePageScheduleCalendarScheduleModel
    {
        /// <summary>
        /// Id Schedule của Calendar Item.
        /// </summary>
        public int ScheduleId { get; set; }

        /// <summary>
        /// Reference tới thẻ Show chính.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Tên Show đính kèm.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Banner đính kèm của Master List.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// Avatar Vuông đính kèm của Master Show.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Ngày giờ Bắt đầu múa rối.
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Ngày giờ Show giải tán.
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// Countdown/Time mở online bán website.
        /// </summary>
        public DateTime? OpenSaleTime { get; set; }

        /// <summary>
        /// Overtime Time Đóng website khóa ghế trống.
        /// </summary>
        public DateTime? CloseSaleTime { get; set; }

        /// <summary>
        /// Cấu hình số ghế đang còn để hiển thị Sold Out báo trước.
        /// </summary>
        public int AvailableSeats { get; set; }

        /// <summary>
        /// Cấu hình Giá rẻ nhất.
        /// </summary>
        public long? MinPrice { get; set; }
        public int? Duration { get; set; }
    }

    /// <summary>
    /// Model Trang chi tiết Full Information Theatrics Show Event.
    /// </summary>
    public class HomePageShowDetailModel
    {
        public int? DisplayScheduleId { get; set; }
        public string? ScheduleStatus { get; set; }
        public string? ScheduleStatusLabel { get; set; }
        public bool CanBook { get; set; }
        public string? TargetAudience { get; set; }
        public string? NearestHallName { get; set; }
        public List<string> HallNames { get; set; } = new();
        /// <summary>
        /// ID.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Text định danh thân thiện.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// Tên Vở kịch/Xiếc biểu diễn.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Nội dung Rich Text Box Editor bài content.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Nội dung Brief (Tóm tắt đoạn văn).
        /// </summary>
        public string ShortDescription { get; set; }

        /// <summary>
        /// Thời lượng trung bình.
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Background Top Banner Detail Page.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// Avatar Cover Thumbnail nhỏ.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Link Video Youtube Media Player nhúng trang chi tiết.
        /// </summary>
        public string TrailerUrl { get; set; }

        /// <summary>
        /// Director Author Nhà Sản xuất - Đạo diễn.
        /// </summary>
        public string Director { get; set; }

        /// <summary>
        /// Dàn diễn viên casting biểu diễn Cast/Performers.
        /// </summary>
        public string Performers { get; set; }

        /// <summary>
        /// Thông tin Status hiển thị Web/Active.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Event Schedule Opening diễn ra.
        /// </summary>
        public DateTime? ExpectedStartDate { get; set; }

        /// <summary>
        /// Event Schedule Last diễn ra.
        /// </summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>
        /// Mức giá chung (MinPrice).
        /// </summary>
        public long? MinPrice { get; set; }

        /// <summary>
        /// Array List mảng Image URLs (Carousel bộ sưu tập ảnh Gallery).
        /// </summary>
        public List<string> GalleryData { get; set; }

        /// <summary>
        /// Array các object tags chuyên mục Category map.
        /// </summary>
        public List<HomePageShowCategoryModel> CategoryData { get; set; }

        /// <summary>
        /// Array object JSON chứa thông tin những lịch sẽ có sẵn để mua.
        /// </summary>
        public List<dynamic> SchedulesData { get; set; }
        public DateTime? NearestScheduleTime { get; set; }

        public string SubTitle { get; set; }
        public string Producer { get; set; }
        public string SuitableVenue { get; set; }
        public string WorkOrigin { get; set; }
        public List<HomePageShowCoreValueModel> CoreValuesData { get; set; }
        public List<HomePageShowRoleModel> RolesData { get; set; }
        public bool IsOpenSale { get; set; }
    }

    public class HomePageShowCoreValueModel
    {
        public string Text { get; set; }
        public string Icon { get; set; }
    }

    public class HomePageShowRoleModel
    {
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
    }

    /// <summary>
    /// Model màn hình Popup Modal chọn lịch đặt vé SeatMap.
    /// </summary>
    public class HomePageShowSchedulesModel
    {
        /// <summary>
        /// ID Show Master.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Tên Show diễn.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Nội dung mô tả sự kiện.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Mô tả ngắn / Subtitle.
        /// </summary>
        public string ShortDescription { get; set; }

        /// <summary>
        /// Thời lượng Show (Phút).
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Hình Banner Poster Modal.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// Ảnh Icon/Avatar.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Trailer Youtube cho PopOver Media.
        /// </summary>
        public string TrailerUrl { get; set; }

        /// <summary>
        /// Đạo diễn điều hành.
        /// </summary>
        public string Director { get; set; }

        /// <summary>
        /// Dàn sao Castings, Diễn viên chính.
        /// </summary>
        public string Performers { get; set; }

        /// <summary>
        /// Trạng thái.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Ngày phát sóng số bắt đầu.
        /// </summary>
        public DateTime? ExpectedStartDate { get; set; }

        /// <summary>
        /// Lịch chiếu chuỗi kết thúc.
        /// </summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>
        /// Mảng dữ liệu bộ sưu tập ảnh Gallery Modal.
        /// </summary>
        public object GalleryData { get; set; }

        /// <summary>
        /// Mảng Collection/List Schedule Dropdown Picker thả xuống chọn Thời Gian Suất Diễn.
        /// </summary>
        public object SchedulesData { get; set; }
    }

    /// <summary>
    /// Hiển thị Carousel "Sắp Ra Mắt" trên Homepage (Section list of Upcoming).
    /// </summary>
    public class HomePageUpcomingShowModel
    {
        /// <summary>
        /// Thẻ Master.
        /// </summary>
        public int ShowID { get; set; }

        /// <summary>
        /// Slug Url.
        /// </summary>
        public string ShowCode { get; set; }

        /// <summary>
        /// Name of the act.
        /// </summary>
        public string ShowName { get; set; }

        /// <summary>
        /// Text Tối màu tóm tắt kích thích Upcoming.
        /// </summary>
        public string ShortDescription { get; set; }

        /// <summary>
        /// Background Teaser Upcoming.
        /// </summary>
        public string PosterUrl { get; set; }

        /// <summary>
        /// Avatar Cover Upcoming Slider.
        /// </summary>
        public string AvatarUrl { get; set; }

        /// <summary>
        /// Length time (Phút).
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Sớm nhất công diễn - Coming on DD/MM.
        /// </summary>
        public DateTime? ExpectedStartDate { get; set; }

        /// <summary>
        /// Expired time - Off after DD/MM.
        /// </summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>
        /// Marker Label "UPCOMING".
        /// </summary>
        public string Status { get; set; }
    }

    public class HomePageShowActiveModel
    {
        public int ShowID { get; set; }
        public string ShowCode { get; set; }
        public string ShowName { get; set; }
        public string ShortDescription { get; set; }
        public string AvatarUrl { get; set; }
        public string PosterUrl { get; set; }
        public int? Duration { get; set; }
        public string Status { get; set; }
        public string TargetAudience { get; set; }
        public string Director { get; set; }
        public string Performers { get; set; }
        public DateTime? NextShowTime { get; set; }
        public string VenueName { get; set; }
        public string VenueAddr { get; set; }
        public string ProvinceName { get; set; }
        public int OpenSaleScheduleCount { get; set; }
        public long? MinPrice { get; set; }
    }

    public class HomePageBannerModel
    {
        public string? Title { get; set; }
        public string? Slogan { get; set; }
        public string? Description { get; set; }
        public string? ButtonText { get; set; }
        public string? ButtonUrl { get; set; }
        public string? BannerShape { get; set; }
        public string? PatternImageUrl { get; set; }
        public string? BannerType { get; set; }
        public string? VideoUrl { get; set; }
        public int BannerID { get; set; }
        public string BannerName { get; set; }
        public int Position { get; set; }
        public string ImageUrl { get; set; }
        public string RedirectUrl { get; set; }
    }

    public class HomePageNewsModel
    {
        public string? SubTag { get; set; }
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public string Slug { get; set; }
        public DateTime PublishedAt { get; set; }
        public string CreatedBy { get; set; }
        public long ViewCount { get; set; }
    }

    public class HomePageNewsDetailModel
    {
        public int ArticleID { get; set; }
        public int? CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string ThumbnailUrl { get; set; }
        public string ContentHTML { get; set; }
        public string SeoTitle { get; set; }
        public string SeoDescription { get; set; }
        public string SeoKeyword { get; set; }
        public string SeoImage { get; set; }
        public DateTime PublishedAt { get; set; }
    }

    public class HomePageNewsNextPrevModel
    {
        public int ArticleID { get; set; }
        public string Title { get; set; }
        public string ThumbnailUrl { get; set; }
    }

    public class HomePageNewsDetailNavModel
    {
        public HomePageNewsDetailModel Article { get; set; }
        public HomePageNewsNextPrevModel PrevArticle { get; set; }
        public HomePageNewsNextPrevModel NextArticle { get; set; }
    }

    public class HomePageNewsCategoryModel
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int ArticleCount { get; set; }
    }

    public class HomePageShowCategoryModel
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public int ShowCount { get; set; }
    }

    public class HomePageLocationDropdownModel
    {
        public int? ProvinceId { get; set; }
        public string ProvinceName { get; set; }
        public string RawProvinceName { get; set; }
        public string Code { get; set; }
        public string Type { get; set; }
        public int TotalVenues { get; set; }
        public int ActiveShowCount { get; set; }
    }

    public class HomePageVenueDropdownModel
    {
        public int VenueID { get; set; }
        public string VenueName { get; set; }
        public string VenueAddr { get; set; }
        public int? ProvinceId { get; set; }
        public string ProvinceName { get; set; }
        public int TotalHalls { get; set; }
        public int ActiveShowCount { get; set; }
    }

    public class HomePageShowDropdownModel
    {
        public int ShowID { get; set; }
        public string ShowCode { get; set; }
        public string ShowName { get; set; }
        public string Status { get; set; }
        public string PosterUrl { get; set; }
        public string AvatarUrl { get; set; }
        public string ShortDescription { get; set; }
    }
}
