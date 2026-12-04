namespace WEB.Ticket.Models;

public sealed record ServiceSystemItem(
    int Id,
    string Slug,
    string Title,
    string Image,
    IReadOnlyList<string> Features);

public static class ServiceSystemContent
{
    public static readonly IReadOnlyList<ServiceSystemItem> Items =
    [
        new(1, "to-chuc-su-kien", "Tổ chức sự kiện", "event.png",
        [
            "Hội nghị & Hội thảo chuyên nghiệp",
            "Gala Dinner & Tri ân khách hàng",
            "Lễ Khai trương & Khánh thành",
            "Team Building doanh nghiệp",
            "Festival & Lễ hội nghệ thuật đại chúng"
        ]),
        new(2, "dan-dung-nghe-thuat", "Dàn dựng nghệ thuật", "art-direction.png",
        [
            "Đạo diễn & Tổng đạo diễn chương trình",
            "Biên đạo múa & Xiếc hình thể",
            "Biên kịch & Sáng tác kịch bản",
            "Thiết kế không gian sân khấu 3D",
            "Thiết kế hệ thống ánh sáng & Visual LED"
        ]),
        new(3, "cho-thue-san-khau-dia-diem", "Cho thuê sân khấu & địa điểm", "stage-rental.png",
        [
            "Nhà hát Tuổi Trẻ & Khán phòng cao cấp",
            "Thiết bị sự kiện & Khung giàn Truss",
            "Màn hình LED P2.5 indoor & outdoor",
            "Hệ thống âm thanh d&b audiotechnik",
            "Hệ thống ánh sáng sân khấu chuyên nghiệp"
        ]),
        new(4, "truyen-thong-media", "Truyền thông & Media", "media.png",
        [
            "Quay phim & Chụp ảnh sự kiện chuyên nghiệp",
            "Dịch vụ Livestream đa cầu truyền hình",
            "Sản xuất TVC quảng cáo & Phim doanh nghiệp",
            "Sản xuất Viral Video truyền thông",
            "Booking KOLs, MC & Nghệ sĩ nổi tiếng"
        ]),
        new(5, "giai-phap-phan-mem-doanh-nghiep", "Giải pháp phần mềm doanh nghiệp", "software.png",
        [
            "Phần mềm kế toán doanh nghiệp thông minh",
            "Hệ thống Hóa đơn điện tử khởi tạo từ máy tính tiền",
            "Chữ ký số doanh nghiệp & Chữ ký số HSM",
            "Giải pháp quản lý bán vé & Check-in QR Code"
        ]),
        new(6, "dao-tao-nghe-thuat-ky-nang", "Đào tạo nghệ thuật & kỹ năng", "training.png",
        [
            "Đào tạo Diễn viên kịch & MC chuyên nghiệp",
            "Đào tạo Trang điểm cá nhân cơ bản",
            "Đào tạo Trang điểm cá nhân nâng cao",
            "Các khóa học phát sinh mở rộng theo nhu cầu"
        ])
    ];
}
