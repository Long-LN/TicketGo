using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Enum
{
    public class ESecureServiceID : Enumeration<int>
    {

        /// <summary>
        /// Thành công
        /// </summary>
        public static readonly ESecureServiceID OTP_APP =
            new ESecureServiceID(1, "Sử dụng  OTP  App", "");
        public static readonly ESecureServiceID OTP_REGISTER =
            new ESecureServiceID(2, "Đăng ký", "");
        public static readonly ESecureServiceID OTP_AUTHEN =
            new ESecureServiceID(3, "Đăng nhập", "");
        public static readonly ESecureServiceID OTP_TRANSLIMIT =
            new ESecureServiceID(5, "OTP cài đặt hạn mức giao dịch", "");
        public static readonly ESecureServiceID OTP_PAYMENT =
            new ESecureServiceID(100, "OTP thanh toán, chuyển khoán", "");
        public static readonly ESecureServiceID OTP_CASHOUT =
            new ESecureServiceID(101, "OTP rút tiền", "");
        public static readonly ESecureServiceID OTP_CHANGEPASS =
            new ESecureServiceID(102, "OTP đổi mật khẩu", "");
        public static readonly ESecureServiceID OTP_FORGOTPASS =
            new ESecureServiceID(103, "OTP quên mật khẩu", "");
        public static readonly ESecureServiceID OTP_ACTIVE_ACOUNT =
            new ESecureServiceID(104, "OTP dịch vụ kích hoạt", "");
        public static readonly ESecureServiceID OTP_SECURE_DEVICE =
            new ESecureServiceID(105, "OTP bảo mật thiết bị", "");
        public static readonly ESecureServiceID OTP_SECURE_QRCODE =
            new ESecureServiceID(106, "OTP check bảo mật trên hệ thống QRCode", "");
        public static readonly ESecureServiceID OTP_SECURE_CHANGEEMAIL =
            new ESecureServiceID(107, "OTP đổi Email", "");
        public static readonly ESecureServiceID OTP_SECURE_KYC =
            new ESecureServiceID(108, "OTP KYC tên bank khác tên ví", "");
        public static readonly ESecureServiceID OTP_DEL_SECURE_SMS =
            new ESecureServiceID(110, "OTP hủy dịch vụ bảo mật OTP SMS", "");
        public static readonly ESecureServiceID OTP_DEL_SECURE_EMAIL =
            new ESecureServiceID(111, "OTP hủy dịch vụ bảo mật OTP Email", "");
        public static readonly ESecureServiceID OTP_SECURE_CUSTOM =
            new ESecureServiceID(999, "", "");
        public static readonly ESecureServiceID OTP_VOICE_RESEND =
            new ESecureServiceID(113, "", "");
        public static readonly ESecureServiceID OTP_VOICE_DELETE =
            new ESecureServiceID(114, "", "");
        public static readonly ESecureServiceID OTP_TRANSFER_MONEY =
            new ESecureServiceID(115, "OTP chuyển tiền", "");
        public static readonly ESecureServiceID OTP_VIEW_CARD =
            new ESecureServiceID(116, "OTP xem mã thẻ đã mua", "");
        public ESecureServiceID(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
