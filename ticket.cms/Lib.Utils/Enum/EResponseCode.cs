using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Enum
{
    public class EResponseCode : Enumeration<int>
    {
        #region CommonResponseCode
        /// <summary>
        /// Thành công
        /// </summary>
        public static readonly EResponseCode SUCCESS =
            new EResponseCode(1, "Thành công", "");
        /// <summary>
        /// "Tài khoản không cài đặt bảo mật thiết bị"
        /// </summary>
        public static readonly EResponseCode NOT_SETUP_DEVICE_SECURE =
            new EResponseCode(2, "Tài khoản không cài đặt bảo mật thiết bị", "");
        /// <summary>
        /// "Thiết bị đã được tin cậy"
        /// </summary>
        public static readonly EResponseCode IS_TRUST_DEVICE =
            new EResponseCode(3, "Thiết bị đã được tin cậy", "");
        /// <summary>
        /// Thất bại
        /// </summary>
        public static readonly EResponseCode FAIL =
            new EResponseCode(-1, "Thất bại", "");
        /// <summary>
        /// Số điện thoại không đúng định dạng hoặc không hợp lệ
        /// </summary>
        public static readonly EResponseCode MOBILE_INVALID =
            new EResponseCode(-34, "Số điện thoại không đúng định dạng hoặc không hợp lệ", "");
        /// <summary>
        /// Số điện thoại 11 số đã được chuyển đổi sang đầu 10 số
        /// </summary>
        public static readonly EResponseCode MOBILE_CONVERTED_PREFIX =
            new EResponseCode(-35, "Số điện thoại 11 số đã được chuyển đổi sang đầu 10 số", "");
        /// <summary>
        /// Địa chỉ Email không đúng định dạng hoặc không hợp lệ
        /// </summary>
        public static readonly EResponseCode EMAIL_INVALID =
            new EResponseCode(-42, "Địa chỉ Email không đúng định dạng hoặc không hợp lệ", "");
        /// <summary>
        /// Dịch vụ ko hợp lệ
        /// </summary>
        public static readonly EResponseCode SERVICE_INVALID =
            new EResponseCode(-100, "Dịch vụ ko hợp lệ", "");
        /// <summary>
        /// Không tìm thấy dữ liệu
        /// </summary>
        public static readonly EResponseCode DATA_NOT_FOUND =
            new EResponseCode(-404, "Không tìm thấy dữ liệu", "");
        /// <summary>
        /// Người dùng không có quyền thực hiện thao tác
        /// </summary>
        public static readonly EResponseCode PERMISSION_DENIED =
            new EResponseCode(-403, "Bạn không có quyền thực hiện thao tác này.", "");
        /// <summary>
        /// Dữ liệu đã thay đổi kể từ khi người dùng tải để chỉnh sửa
        /// </summary>
        public static readonly EResponseCode DATA_CHANGED =
            new EResponseCode(-409, "Dữ liệu đã được thay đổi bởi thao tác khác. Vui lòng tải lại trước khi lưu.", "");
        /// <summary>
        /// Dữ liệu đầu vào bắt buộc bị để trống hoặc không hợp lệ
        /// </summary>
        public static readonly EResponseCode INPUT_EMPTY_OR_INVALID =
            new EResponseCode(-600, "Dữ liệu đầu vào bắt buộc bị để trống hoặc không hợp lệ", "");
        /// <summary>
        /// Chữ ký ko hợp lệ hoặc hết hạn
        /// </summary>
        public static readonly EResponseCode SIGN_INVALID =
            new EResponseCode(-1002, "Chữ ký ko hợp lệ hoặc hết hạn", "");
        /// <summary>
        /// Dữ liệu hết hạn
        /// </summary>
        public static readonly EResponseCode DATA_EXPIRED =
            new EResponseCode(-1003, "Dữ liệu hết hạn", "");
        /// <summary>
        /// Lỗi trong quá trình kết nối DB (dùng trong DataAccess)
        /// </summary>
        public static readonly EResponseCode EXCEPTION_DATABASE_CONNECT =
            new EResponseCode(-8899, "Lỗi không xác định khi kết nối dữ liệu", "Lỗi trong quá trình kết nối DB (dùng trong DataAccess)");
        /// <summary>
        /// Lỗi trong quá trình xử lý (dùng trong api, services)
        /// </summary>
        public static readonly EResponseCode EXCEPTION =
            new EResponseCode(-6699, "Lỗi không xác định khi kết nối máy chủ", "Lỗi trong quá trình xử lý (dùng trong api, services)");
        /// <summary>
        /// Lỗi trong quá trình xử lý (Trả code -969)
        /// </summary>
        public static readonly EResponseCode EXCEPTION_969 =
            new EResponseCode(-969, "Có lỗi trong quá trình xử lý, vui lòng quay lại sau", "");
        /// <summary>
        /// Mã lỗi không tồn tại. Database trả mã lỗi không trùng với bất kỳ mã lỗi nào đã khai báo trong EResponseCode
        /// </summary>
        public static readonly EResponseCode RESPONSE_CODE_NOT_EXIST =
            new EResponseCode(-99999, "N/A", "Mã lỗi không tồn tại");
        #endregion

        #region AccountResponseCode
        public static readonly EResponseCode ACCOUNT_DEFAULT_ERROR =
            new EResponseCode(-8001, "Có lỗi xảy ra", "Lỗi thất bại chung cho tài khoản");
        /// <summary>
        /// Tài khoản cần cài đặt bảo mật để tiếp tục
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NEED_SETUP_SECURE =
            new EResponseCode(-8002, "Tài khoản cần cài đặt bảo mật để tiếp tục", "");
        /// <summary>
        /// Giao dịch dưới hạn mức bảo mật tài khoản
        /// </summary>
        public static readonly EResponseCode UNDER_TRANSACTION_LIMIT =
            new EResponseCode(-8003, "Giao dịch dưới hạn mức bảo mật tài khoản", "");
        /// <summary>
        /// Tài khoản cần xác thực bảo mật để tiếp tục
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NEED_VERIFICATION_CODE =
            new EResponseCode(-8004, "Tài khoản cần xác thực bảo mật để tiếp tục", "");
        /// <summary>
        /// Mã xác thực không chính xác
        /// </summary>
        public static readonly EResponseCode VERIFICATION_CODE_INVALID =
            new EResponseCode(-8005, "Mã xác thực không chính xác", "");
        /// <summary>
        /// Vượt số lần được phép gửi OTP trong ngày
        /// </summary>
        public static readonly EResponseCode OTP_EXCEEDS_DAILY_LIMIT =
            new EResponseCode(-8006, "Vượt số lần được phép gửi OTP trong ngày", "");
        /// <summary>
        /// Sai mã xác thực quá số lần cho phép, bị khóa tính năng xác thực
        /// </summary>
        public static readonly EResponseCode VERIFICATION_CODE_INVALID_EXCEEDS_LIMIT =
            new EResponseCode(-8007, "Sai mã xác thực quá số lần cho phép, bị khóa tính năng xác thực", "");
        /// <summary>
        /// Yêu cầu nhận mã xác thực đã được chấp nhận, vui lòng thử lại sau
        /// </summary>
        public static readonly EResponseCode VERIFICATION_CODE_SENT =
            new EResponseCode(-8008, "Yêu cầu nhận mã xác thực đã được chấp nhận, vui lòng thử lại sau", "");
        /// <summary>
        /// Tài khoản chưa kích hoạt
        /// </summary>
        public static readonly EResponseCode ACCOUNT_INACTIVE =
            new EResponseCode(-8033, "Tài khoản chưa kích hoạt", "");
        /// <summary>
        /// Tài khoản đã tồn tại
        /// </summary>
        public static readonly EResponseCode ACCOUNT_ALREADY_EXISTS =
            new EResponseCode(-8046, "Tài khoản đã tồn tại", "");
        /// <summary>
        /// Tài khoản đã bị khóa
        /// </summary>
        public static readonly EResponseCode ACCOUNT_BLOCKED =
            new EResponseCode(-8048, "Tài khoản đã bị khóa", "");
        /// <summary>
        /// Tài khoản không hoạt động
        /// </summary>
        public static readonly EResponseCode ACCOUNT_UNACTIVE =
            new EResponseCode(-8049, "Tài khoản không hoạt động", "");
        /// <summary>
        /// Tài khoản không tồn tại
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_EXISTS =
            new EResponseCode(-8050, "Tài khoản không tồn tại", "");
        /// <summary>
        /// Mật khẩu phải có độ dài từ 4 - 18 ký tự
        /// </summary>
        public static readonly EResponseCode ACCOUNT_PASSWORD_RULE_INVALID =
            new EResponseCode(-8052, "Mật khẩu phải có độ dài từ 4 - 18 ký tự", "");
        /// <summary>
        /// Sai mật khẩu
        /// </summary>
        public static readonly EResponseCode ACCOUNT_INCORRECT_PASSWORD =
            new EResponseCode(-8053, "Sai mật khẩu", "");
        /// <summary>
        /// Tài khoản bị tạm khóa 15 phút do đăng nhập sai 5 lần
        /// </summary>
        public static readonly EResponseCode ACCOUNT_BLOCK_LOGIN_FAIL =
            new EResponseCode(-8054, "Tài khoản bị tạm khóa 15 phút do đăng nhập sai 5 lần", "");
        /// <summary>
        /// Tài khoản chưa xác thực email, vui lòng xác thực
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_VERIFY_EMAIL =
            new EResponseCode(-8055, "Tài khoản chưa xác thực email, vui lòng xác thực", "");
        /// <summary>
        /// Tài khoản đã KYC Bank rồi
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFIED_BANK =
            new EResponseCode(-8056, "Tài khoản đã KYC Bank rồi", "");
        /// <summary>
        /// Tài khoản chuyển nhận trùng nhau
        /// </summary>
        public static readonly EResponseCode ACCOUNT_DUPLICATE =
            new EResponseCode(-8057, "Tài khoản chuyển nhận trùng nhau", "");
        /// <summary>
        /// Tài khoản chưa định danh ngân hàng
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_KYC_BANK =
            new EResponseCode(-8058, "Tài khoản chưa định danh ngân hàng", "");
        /// <summary>
        /// Tài khoản chưa xác thực CMND/CCCD
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_VERIFY_CMND =
            new EResponseCode(-8059, "Tài khoản chưa xác thực CMND/CCCD", "");
        /// <summary>
        /// Chờ duyệt định danh ngân hàng
        /// </summary>
        public static readonly EResponseCode ACCOUNT_KYC_REVIEW =
            new EResponseCode(-8060, "Chờ duyệt định danh ngân hàng", "");
        /// <summary>
        /// Chờ duyệt xác thực CMND/CCCD
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFY_REVIEW =
            new EResponseCode(-8061, "Chờ duyệt xác thực CMND/CCCD", "");
        /// <summary>
        /// Tài khoản chưa định danh và xác thực
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_VERIFY_IDENTITY =
            new EResponseCode(-8062, "Tài khoản chưa định danh và xác thực", "");
        /// <summary>
        /// Tài khoản chờ duyệt định danh và xác thực
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFY_IDENTITY_REVIEW =
            new EResponseCode(-8063, "Tài khoản chờ duyệt định danh và xác thực", "");
        /// <summary>
        /// Xác thực CMND/CCCD quá 3 lần
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFY_OVER_3_TIME =
            new EResponseCode(-8064, "Xác thực CMND/CCCD quá 3 lần", "");
        /// <summary>
        /// Tài khoản đã đăng ký sử dụng dịch vụ
        /// </summary>
        public static readonly EResponseCode ACCOUNT_SERVICE_EXIST =
            new EResponseCode(-8065, "Tài khoản đã đăng ký sử dụng dịch vụ", "");
        /// <summary>
        /// Tài khoản chưa xác thực số điện thoại, vui lòng xác thực
        /// </summary>
        public static readonly EResponseCode ACCOUNT_NOT_VERIFY_MOBILE =
            new EResponseCode(-8066, "Tài khoản chưa xác thực số điện thoại, vui lòng xác thực", "");
        /// <summary>
        /// Tài khoản đã được xác thực số điện thoại
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFYED_MOBILE =
            new EResponseCode(-8067, "Tài khoản đã được xác thực số điện thoại", "");
        /// <summary>
        /// Số điện thoại đã được xác thực cho 5 tài khoản
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFYED_MOBILE_OVER_5_TIME =
            new EResponseCode(-8068, "Số điện thoại đã xác thực cho 5 tài khoản", "");
        /// <summary>
        /// Email đã xác thực cho 5 tài khoản
        /// </summary>
        public static readonly EResponseCode ACCOUNT_VERIFYED_EMAIL_OVER_5_TIME =
            new EResponseCode(-8069, "Email đã xác thực cho 5 tài khoản", "");
        /// <summary>
        /// Lỗi kết nối ngân hàng
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_CONNECT_FAIL =
            new EResponseCode(-8500, "Lỗi kết nối ngân hàng", "Lỗi nghiệp vụ kết nối bank");
        /// <summary>
        /// Số thẻ không hợp l
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_CARDNUMBER_INVALID =
            new EResponseCode(-8501, "Số thẻ không hợp lệ", "");
        /// <summary>
        /// Số thẻ không phải thẻ nội địa
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_CARDNUMBER_NOT_DOMESTIC =
            new EResponseCode(-8502, "Số thẻ không phải thẻ nội địa", "");
        /// <summary>
        /// Số thẻ không phải thẻ MB
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_CARDNUMBER_NOT_MB =
            new EResponseCode(-8503, "Số thẻ không phải thẻ MB", "");
        /// <summary>
        /// Tên chủ thẻ không hợp lệ
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_CARDNAME_INVALID =
            new EResponseCode(-8504, "Tên chủ thẻ không hợp lệ", "");
        /// <summary>
        /// Ngân hàng không tồn tại hoặc không hợp lệ
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_BANK_INVALID =
            new EResponseCode(-8601, "Ngân hàng không tồn tại hoặc không hợp lệ", "");
        /// <summary>
        /// Yêu cầu không hợp lệ, do thiếu dữ liệu bước sau
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_STEP_AFTER_INVALID =
            new EResponseCode(-8602, "Yêu cầu không hợp lệ", "Yêu cầu không hợp lệ, do thiếu dữ liệu bước sau");
        /// <summary>
        /// Liên kết thẻ đã tồn tại. Vui lòng hủy liên kết cũ để tạo mới
        /// </summary>
        public static readonly EResponseCode BANKTOKEN_BANK_EXISTS =
            new EResponseCode(-8604, "Liên kết thẻ đã tồn tại. Vui lòng hủy liên kết cũ để tạo mới", "");
        /// <summary>
        /// AccessToken không hợp lệ
        /// </summary>
        public static readonly EResponseCode ACCESSTOKEN_INVALID =
            new EResponseCode(-8102, "AccessToken không hợp lệ", "");
        /// <summary>
        /// AccessToken hết hạn
        /// </summary>
        public static readonly EResponseCode ACCESSTOKEN_EXPIRED =
            new EResponseCode(-8103, "AccessToken hết hạn", "");
        #endregion

        #region DatabaseResponseCode
        /// <summary>
        /// Lỗi không xác định từ phía database (Lỗi hệ thống)
        /// </summary>
        public static readonly EResponseCode EXCEPTION_DATABASE =
            new EResponseCode(-99, "Lỗi không xác định", "");
        /// <summary>
        /// Lỗi dữ liệu nhập vào database
        /// </summary>
        public static readonly EResponseCode INPUT_INVALID_DATABASE =
            new EResponseCode(-60, "Lỗi tham số đầu vào", "");
        /// <summary>
        /// Lỗi dữ liệu nhập vào database
        /// </summary>
        public static readonly EResponseCode INPUT_INVALID_DATABASE_600 =
            new EResponseCode(-600, "Lỗi tham số đầu vào", "");
        /// <summary>
        /// Tài khoản đã lên kết phương thức thanh toán từ trước
        /// </summary>
        public static readonly EResponseCode ACCOUNT_LINKED =
            new EResponseCode(-61, "Tài khoản đã liên kết phương thức thanh toán", "");
        /// <summary>
        /// Lỗi dữ liệu nhập vào database
        /// </summary>
        public static readonly EResponseCode STATUS_INVALID_DATABASE =
            new EResponseCode(-601, "Trạng thái không hợp lệ", "");

        #endregion

        #region EcomResponseCode
        /// <summary>
        /// Sản phẩm tạm thời dừng cung cấp
        /// </summary>
        public static readonly EResponseCode PRODUCT_STOPPED =
            new EResponseCode(-5502, "Sản phẩm tạm thời dừng cung cấp", "");
        /// <summary>
        /// Nhà cung cấp không tồn tại
        /// </summary>
        public static readonly EResponseCode PROVIDER_NOT_EXIST =
            new EResponseCode(-5603, "Nhà cung cấp không tồn tại", "");
        /// <summary>
        /// Tính cân nặng giỏ hàng không thành công
        /// </summary>
        public static readonly EResponseCode WEIGHT_CART_FAIL =
            new EResponseCode(-5604, "Lấy trong lượng sản phẩm không thành công.", "");
        /// <summary>
        /// Sản phẩm không tồn tại hoặc không hợp lệ
        /// </summary>
        public static readonly EResponseCode INVALID_PRODUCT =
            new EResponseCode(-5506, "Sản phẩm không tồn tại hoặc không hợp lệ.", "");

        /// <summary>
        /// Không lấy được chính sách chiết khấu bán hàng
        /// </summary>
        public static readonly EResponseCode SALE_POLICY_EXCEPTION =
            new EResponseCode(-5511, "Không lấy được chính sách chiết khấu bán hàng", "");
        /// <summary>
        /// Địa chỉ khách hàng nằm trong danh sách cắt tuyến của đơn vị vận chuyển
        /// </summary>
        public static readonly EResponseCode CUSTOMER_IN_INACTIVE_ZONE =
            new EResponseCode(-5524, "Địa chỉ của quý khách hiện đang trong vùng cắt tuyến của đơn vị vận chuyển. Quý khách vui lòng chọn địa chỉ nhận khác!", "");
        /// <summary>
        /// Địa chỉ người bán nằm trong danh sách cắt tuyến của đơn vị vận chuyển
        /// </summary>
        public static readonly EResponseCode SELLER_IN_INACTIVE_ZONE =
            new EResponseCode(-5525, "Địa chỉ nhà cung cấp đang trong vùng cắt tuyến. Vui lòng liên hệ CSKH!", "");
        /// <summary>
        ///  Không có phương thức vận chuyển nào phù hợp với đơn hàng
        /// </summary>
        public static readonly EResponseCode ORDER_UNAVAILABLE_SHIPPING =
            new EResponseCode(-5553, "Không có phương thức vận chuyển nào phù hợp với đơn hàng", "");
        /// <summary>
        ///   Đơn hàng vượt quá giới hạn vận chuyển
        /// </summary>
        public static readonly EResponseCode ORDER_EXCEED_LIMIT_SHIPPING =
            new EResponseCode(-5554, "Đơn hàng của quý khách vượt quá hạn mức vận chuyển. Vui lòng tách đơn hàng!", "");
        /// <summary>
        ///  Không lấy được phí ship. Vui lòng liên hệ CSKH để được xử lý
        /// </summary>
        public static readonly EResponseCode CANT_GET_SHIPPING_FEE =
            new EResponseCode(-5555, "Không lấy được phí ship. Vui lòng liên hệ CSKH để được xử lý", "");
        /// <summary>
        ///   Đơn hàng không tồn tại 
        /// </summary>
        public static readonly EResponseCode ORDER_NOT_EXIST =
            new EResponseCode(-5550, "Đơn hàng không tồn tại hoặc trạng thái không hợp lệ", "");
        /// <summary>
        ///   Đơn hàng không hợp lệ do bị thay đổi thông tin ( số lượng, sản phẩm,...)
        /// </summary>
        public static readonly EResponseCode ORDER_CHANGED_INFO =
            new EResponseCode(-5551, "Đơn hàng không hợp lệ do thay đổi input. Vui lòng thực hiện lại giao dịch", "");
        /// <summary>
        ///    Khách hàng chia sẻ kho hàng hoặc thanh toán tự đông không đúng key
        /// </summary>
        public static readonly EResponseCode CUSTOMER_INVALID_SECRETKEY =
            new EResponseCode(-5510, "Khách hàng chia sẻ kho hàng hoặc thanh toán tự đông không đúng key", "");
        /// <summary>
        ///  Vượt hạn mức mua hàng không đăng nhập tối đa. Vui lòng đăng nhập để mua hàng không giới hạn!
        /// </summary>
        public static readonly EResponseCode OVER_TRANSACTION_LIMIT_GUEST =
            new EResponseCode(-5514, "Vượt hạn mức mua hàng không đăng nhập tối đa. Vui lòng đăng nhập để mua hàng không giới hạn!", "");
        /// <summary>
        ///  Vượt quá hạn mức mua hàng theo ngày hoặc tháng
        /// </summary>
        public static readonly EResponseCode OVER_TRANSACTION_LIMIT =
            new EResponseCode(-5513, "Vượt quá hạn mức mua hàng theo ngày hoặc tháng!", "");

        /// <summary>
        /// Đơn hàng hợp lệ, tiếp tục thực hiện thanh toán
        /// </summary>
        public static readonly EResponseCode ORDER_ALLOW_CONTINUE_PAYMENT =
            new EResponseCode(0, "Đơn hàng hợp lệ, tiếp tục thực hiện thanh toán", "");
        /// <summary>
        /// Phương thức thanh toán không hợp lệ
        /// </summary>
        public static readonly EResponseCode PAYTYPE_INVALID =
            new EResponseCode(-5601, "Phương thức thanh toán không hợp lệ", "");
        /// <summary>
        /// Đơn hàng đối tác đã tồn tại
        /// </summary>
        public static readonly EResponseCode ORDER_PARTNER_EXISTED =
            new EResponseCode(-5552, "Đơn hàng đối tác đã tồn tại", "");
        /// <summary>
        /// Mua hàng không thành công, giao dịch thất bại
        /// </summary>
        public static readonly EResponseCode ORDER_UNSUCCESS =
            new EResponseCode(-5515, "Mua hàng không thành công, giao dịch thất bại", "");

        #endregion

        #region TransactionResponseCode
        /// <summary>
        ///  Bank ko tồn tại
        /// </summary>
        public static readonly EResponseCode BANKPAYMENT_NOT_EXIST =
            new EResponseCode(-6506, "Phương thức thanh toán không hợp lệ", "");
        /// <summary>
        ///Bank ko tồn tại
        /// </summary>
        public static readonly EResponseCode PAYMENTType_NOT_EXIST =
            new EResponseCode(-968, "Phương thức thanh toán không hợp lệ", "");
        /// <summary>
        /// Tài khoản nhận không tồn tại
        /// </summary>
        public static readonly EResponseCode RECEIVER_ACCOUNT_INVALID =
            new EResponseCode(-6705, "Tài khoản nhận không tồn tại", "");
        /// <summary>
        /// Đơn hàng không hợp lệ
        /// </summary>
        public static readonly EResponseCode ORDER_INVALID =
            new EResponseCode(-6606, "Đơn hàng không hợp lệ", "");
        #endregion

        public EResponseCode(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
