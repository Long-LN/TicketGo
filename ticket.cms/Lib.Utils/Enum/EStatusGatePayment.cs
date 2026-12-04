using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Enum
{
    public class EStatusGatePayment : Enumeration<EStatusGatePayment, int>
    {
        public static readonly EStatusGatePayment INIT =
            new EStatusGatePayment(0, "FAILED", "Giao dịch ở trạng thái khởi tạo");

        public static readonly EStatusGatePayment SUCCESS =
            new EStatusGatePayment(1, "SUCCESS", "Giao dịch thành công");

        public static readonly EStatusGatePayment PENDING_REVIEW =
            new EStatusGatePayment(7, "SUSPECT", "Tài khoản thanh toán của khách hàng đã bị trừ tiền nhưng tài khoản của Merchant chưa được cộng tiền. Bộ phận quản trị thanh toán của Legacy sẽ duyệt để quyết định giao dịch thành công hay thất bại");

        public static readonly EStatusGatePayment FAILED =
            new EStatusGatePayment(-1, "FAILED", "Giao dịch thất bại");

        public static readonly EStatusGatePayment USER_CANCEL =
            new EStatusGatePayment(-9, "FAILED", "Khách hàng tự hủy giao dịch");

        public static readonly EStatusGatePayment ADMIN_CANCEL =
            new EStatusGatePayment(-3, "FAILED", "Quản trị Legacy hủy giao dịch");

        public static readonly EStatusGatePayment INVALID_CARD =
            new EStatusGatePayment(-4, "FAILED", "Thẻ/tài khoản không đủ điều kiện giao dịch (Đang bị khóa, chưa đăng ký thanh toán online …)");

        public static readonly EStatusGatePayment INSUFFICIENT_FUNDS =
            new EStatusGatePayment(-5, "FAILED", "Số dư tài khoản khách hàng (Ví LegacyPayment, tài khoản ngân hàng) không đủ để thực hiện giao dịch");

        public static readonly EStatusGatePayment Legacy_ERROR =
            new EStatusGatePayment(-6, "FAILED", "Lỗi giao dịch tại Legacy");

        public static readonly EStatusGatePayment INVALID_PAY_INFO =
            new EStatusGatePayment(-7, "FAILED", "Khách hàng nhập sai thông tin thanh toán ( Sai thông tin tài khoản hoặc sai OTP)");

        public static readonly EStatusGatePayment LIMIT_EXCEEDED =
            new EStatusGatePayment(-8, "FAILED", "Quá hạn mức giao dịch trong ngày");

        public static readonly EStatusGatePayment AMOUNT_TOO_SMALL =
            new EStatusGatePayment(-22, "FAILED", "Số tiền thanh toán đơn hàng quá nhỏ");

        public static readonly EStatusGatePayment INVALID_CURRENCY =
            new EStatusGatePayment(-24, "FAILED", "Đơn vị tiền tệ thanh toán đơn hàng không hợp lệ");

        public static readonly EStatusGatePayment MERCHANT_NOT_FOUND =
            new EStatusGatePayment(-25, "FAILED", "Tài khoản LegacyPayment nhận tiền của Merchant không tồn tại.");

        public static readonly EStatusGatePayment MISSING_PARAM =
            new EStatusGatePayment(-28, "FAILED", "Thiếu tham số bắt buộc phải có trong một đơn hàng thanh toán online");

        public static readonly EStatusGatePayment INVALID_PARAM =
            new EStatusGatePayment(-29, "FAILED", "Tham số request không hợp lệ");

        public static readonly EStatusGatePayment DUPLICATE_TRANS =
            new EStatusGatePayment(-21, "SUSPECT", "Trùng mã giao dịch, Có thể do xử lý duplicate không tốt nên mạng chậm hoặc khách hàng nhấn F5 bị, hoặc cơ chế sinh mã GD của đối tác không tốt nên sinh bị trùng, đối tác cần kiểm tra lại để biết kết quả cuối cùng của giao dịch này");

        public static readonly EStatusGatePayment WEBSITE_NOT_EXIST =
            new EStatusGatePayment(-23, "SUSPECT", "WebsiteID không tồn tại");

        public static readonly EStatusGatePayment UNKNOWN_ERROR =
            new EStatusGatePayment(-99, "SUSPECT", "Lỗi chưa rõ nguyên nhân và chưa biết trạng thái giao dịch. Cần kiểm tra để biết giao dịch thành công hay thất bại");

        public EStatusGatePayment(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
