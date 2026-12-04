using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Enum
{
    public class Enums
    {
        public enum FunctionId
        {
            System = 1,
            Function = 2,
            User = 3,
            UserLog = 4,
            ErrorSystem = 5,
            Service = 6,
            Report = 7,
            GrantUser = 12,
            GrantService = 16,
            ReportAccLogin = 29, // Tổng Hợp tài khoản đăng nhập
            ReportAccSecure = 30, // Tổng Hợp Tài Khoản Bảo Mật
            ReportAccVerify = 31, // Tổng Hợp Xác Nhận Thông tin tài khoản
            ReportAccRegister = 32, //Tông Hợp Tại Khoản Đăng Ký
            ReportTransactionInput = 34, //[GD-Nạp] Tổng hợp giao dịch
            ReportDynamicTransactionInput = 35, //Báo cáo tùy chỉnh GD nạp
            ReportTransactionOutput = 37, //[GD-Tiêu] Tổng hợp giao dịch
            ReportAccMonitor = 38, //Tổng Hợp Tài Khoản Khách Hàng
            ReportDynamicTransactionOut = 39, //Báo cáo tùy chỉnh GD tiêu
            TransactionInputByMerchant = 41, //[GD-Nap] Theo Bộ Phận
            TransactionInputByProduct = 43, //[GD-Nap] Theo Sản Phẩm
            TransactionInputByProvider = 44, //[GD-Nap] Theo Nhà Cung Cấp
            TransactionOutputByMerchant = 45, //[GD-Tiêu] Theo Bộ Phận
            TransactionOtherGeneral = 47, //[GD-Khác] Tổng hợp
            ReportDynamicAccount = 47, //[Tài Khoản] Báo cáo TK tùy chỉnh
            TransactionSummaryImExIn = 49, //Tổng hợp dữ liệu Xuất Nhập Tồn của TK
            ReportGeneralSystem = 50 //Tổng hợp báo cáo hệ thống tài khoản Legacy
        }

        public enum ServiceType : short
        {
            LegacyMALL = 172, // Sản phẩm vật lý
            LegacyMALL_SBT = 180 // Sàn bán thẻ
        }
        public enum SecureType
        {
            ODPSMS = 1,
            ODPEmail = 2,
            OTPApp = 3,
            OTPMatrix = 4,
            NOTI_TOPUP = 5,
            NOTI_TRANFER = 6,
            NOTI_CASHOUT = 7,
            NOTI_PAYMENT = 8,
            NOTI_PAYMENT365 = 9,
            NOTI_PAYMENTSBT = 88,
            NOTI_RESETPASS = 10,
            NOTI_RECEIVE_TRANFER = 11,
            NOTI_DEBIT = 12,
            NOTI_RECEIVE_PAYMENT = 13,
            NOTI_LOGIN_DEVICE = 14,
            NOTI_RESETPASS_PERIODIC = 16,
            CHECK_DEVICE_LOGIN = 15,
            SYSTEM = 17, // chỉ dành cho gửi từ cms
            SMART_OTP = 18,
            VOICE_OTP = 19,
            TouchFaceID_OTP = 20,
            PIN = 22,
            NOTI_TRANSFER247 = 29,
            Package_VoucherID = 99,
            NOTI_EVENT = 100,
            CustomerMessages = 999
        }

        /// <summary>
        /// Thiết bị thực hiện thanh toán với LegacyPayment
        /// </summary>
        public enum LegacyPaymentDeviceType
        {
            SMS = 1,
            Wap = 2,
            IOS = 3,
            Android = 4,
            WinsPhone = 5,
            FireFox = 6, // Web
            Chrome = 7,
            IE = 8,
            CocCoc = 9,
            Safari = 10,
            Opera = 11,
            OtherWeb = 12
        }

        public enum Secure_ServiceID
        {
            OTP_APP = 1, // Sử dụng  OTP  App
            OTP_REGISTER = 2, // Đăng ký
            OTP_AUTHEN = 3, // Đăng nhập
            OTP_TRANSLIMIT = 5, // OTP Cài đặt hạn mức giao dịch
            OTP_PAYMENT = 100, // OTP Thanh toán, chuyển khoản, đăng ký tự động thanh toán
            OTP_CASHOUT = 101, //OTP Rút tiền
            OTP_CHANGEPASS = 102, // OTP Đổi mật khẩu
            OTP_FORGOTPASS = 103, // OTP Quên mật khẩu
            OTP_ACTIVE_ACOUNT = 104, //OTP Dịch vụ kích hoạt
            OTP_SECURE_DEVICE = 105, //OTP Bảo mật thiết bị
            OTP_SECURE_QRCODE = 106, //OTP Check Bảo mật trên Hệ thống QRCODE
            OTP_SECURE_CHANGEEMAIL = 107,//OTP đổi Email
            OTP_SECURE_KYC = 108,//OTP KYC tên bank khác tên ví
            OTP_SECURE_PAYSMS = 109,//OTP soạn theo cú pháp SMS PAY OTP
            OTP_DEL_SECURE_SMS = 110,//OTP Huy DV bao mat OTPSMS
            OTP_DEL_SECURE_EMAIL = 111,//OTP Huy DV bao mat OTP Email
            OTP_WALLET_TOKEN = 112, // OTP Thanh toán, chuyển khoản token ví pay
            OTP_SETUP_SECURE_VOICE = 113, // OTP đăng ký dịch vụ Voice OTP
            OTP_DEL_SECURE_VOICE = 114, // OTP Hủy dịch vụ Voice OTP
            OTP_TRANSFER_MONEY = 115, // OTP chuyển tiền
            OTP_VIEW_CARD = 116, // OTP xem lại mã thẻ đã mua
            OTP_SECURE_CUSTOM = 999,
            OTP_SETUP_PIN = 117, // OTP đăng ký mã PIN
            OTP_RESET_PIN = 118, // OTP reset mã PIN
            OTP_CHANGE_TELCO = 119, // OTP đăng ký chuyển mạng giữ số
            OTP_ESAVING = 120, // OTP dịch vụ gửi tiết kiệm esaving
            OTP_TRANSFER_EVENT = 121, // OTP chuyển tiền sự kiện
            OTP_VIETLOTTSMS = 122, // OTP dịch vụ vietlott sms
        }

        public enum SecureUtil_Status
        {
            DEACTIVE = 0,
            ACTIVE = 1
        }

        public enum ActionSecure
        {
            DELETE = 0,
            REGISTER = 1,
            CHANGE_MIN_AMOUNT = 2,
            CHANGE_STATUS = 3
        }

        public enum DeviceType
        {
            SMS = 1,
            WAP = 2,
            IOS = 3,
            ANDROID = 4,
            WINSPHONE = 5,
            FIREFOX = 6,
            CHROME = 7,
            IE = 8,
            COCCOC = 9,
            SAFARI = 10,
            OPERA = 11,
            OTHER = 12
        }

        public enum CurrencyType
        {
            VND = 1,
            USD = 2,
            EUR = 3,
            GBP = 4,
            JPY = 5,
            CNY = 6
        }

        public enum NotifyType
        {
            WEBSITE = 1,
            APP = 2,
            SMS = 3
        }
        /// <summary>
        /// Loại tài khoản trên Legacyid
        /// </summary>
        public enum AccountTypeID
        {
            Personal = 1,
            Coporate = 2
        }
        public enum PayType
        {
            TopupByBank = 1,//Nạp online  qua ngân hàng tại LegacyPayment
            TopupByInternationalCard = 2,//Nạp online qua thẻ quốc tế tại LegacyPayment
            TopupByOffice = 3,//Nạp chuyển khoản tại ngân hàng - tự động (ATM/Internet Banking..)
            TopupByCard = 4, //Nạp từ thẻ cào
            TopupByVnPost = 5, //Nạp từ VNPOST
            TopupeOther = 6, //Nạp từ KHÁC
            PaymentByBank = 7,//Thanh toán qua ngân hàng nội địa
            PaymentByInternationalCard = 8,//Thanh toán qua thẻ quốc tế
            TransferMoney = 9,//Chuyển tiền thông thường
            PaymentByWallet = 10,//Thanh toán bằng ví
            Cashout = 11, ////Rút tiền ra ngân hàng online
            CashoutOffline = 12,//Rút tiền ra ngân hàng offline
            TransferMoneyService = 13, //Chuyển tiền dịch vụ
            PaymentBalanceService = 14, //Thanh toán số dư dịch vụ
            RefundMoney = 15,//Hoàn tiền
            RecoveryMoney = 16, //Truy thu
            Freeze_UnFreeze = 17, //Đóng mở băng
            SubFee_ReceiveFee = 18, //Trừ phí, hứng phí
            TopupByLinkedBank = 19, // Nap qua the gan ket
            PaymentLinkedWallet = 20,//Thanh toan qua the gan ket
            CashoutByLinkedBank = 21, // Rut qua the gan ket
            RetreiveBalance = 22, // Thu hồi số dư
            TopupOffline = 23, //Nạp chuyển khoản tại ngân hàng - offline (ATM/Internet Banking..)
            PaymentByPartnerGate = 25,//Thanh toán qua ví đối tác
            PaymentOffline = 26, // TT chuyển khoản off
            PaymentOfflineVirtual = 27, // Thanh toán chuyển khoản offline, tài khoản ảo
            Transfer247 = 29, // Chuyển tiền nhanh 247
        }

        public enum OrderStatus
        {
            Init = 0,//khởi tạo
            Success = 1, // Thành công
            Fail = 2, //  thất bại, hủy
            Processing = 3, //Đang xử lý (Nghi vấn,Chờ duyệt)
            Refund = 4 // Hoàn tiền
        }

        public enum ChargePacketFee
        {
            CUSTOMER_PAY_FEE = 5, //Gói NH1: Phí tính cho người mua
            MERCHANT_PAY_FEE = 6, //Gói NH2: Phí tính cho người bán
        }
        public enum EmailList : int
        {
            MerchantSuccessMailVn = 5541,
            MerchantSuccessMailEn = 5542,
            BuyerSuccessMailVn = 5548,
            BuyerSuccessMailEn = 5545,

            // GD review
            MerchantReviewMailVn = 5544,
            MerchantReviewMailEn = 5546,
            BuyerReviewMailVn = 5543,
            BuyerReviewMailEn = 5547,

            // refund
            MerchantSendRefundRequest = 9558, // đối tác gửi yêu cầu hoàn tiền
            RefundSuccessed = 9559, // hoàn tiền thành công giao dịch
            RefundCancel = 9560, // hủy hoàn tiền giao dịch
            RefundWaitingRequest = 9561, // đã gửi yêu cầu hoàn tiền, chờ

            MerchantSendRefundRequestEn = 10560, // đối tác gửi yêu cầu hoàn tiền
            RefundSuccessedEn = 10558, // hoàn tiền thành công giao dịch
            RefundCancelEn = 10559, // hủy hoàn tiền giao dịch

            MerchantNofiSuccessTransaction = 10563,
            CustomerNofiSuccessTransaction = 10564,
            CustomerNofiSuccessTransactionVN = 11575, // giao dịch thành công tiếng việt
            CustomerNofiSuccessTransactionEN = 11574, // giao dịch thành công tiếng anh
        }
        public enum AppBankResponseStatus : int
        {
            // Cac trang thai trả về cho app Pay

            INIT_REQUEST = 0,                       // Khởi tạo 
            SEND_TO_BANK = 1,                       // Đơn hàng đã được gửi sang Bank thành công hoặc đã tạo Url chuyển sang bank thành công (Với các đơn hàng thực hiện tại Legacy). Thẻ ATM khách chưa bị trừ tiền
            VERIFY_CARD_SUCCESS = 2,                // Kiểm tra thông tin thẻ ngân hàng của khách hàng thành công
            TRANSACTION_REVIEW = 7,                 // TK bank của khách hàng đã bị trừ tiền, đơn hàng sẽ được Admin kiểm tra rủi ro rồi duyệt. Có thể duyệt thành công hoặc thất bại
            TRANSACTION_SUCCESS = 100,              // Thanh toán tại Bank thành công

            // FAIL (THAT BAI, MA LOI RO RANG)
            FAIL = -1,                              //  FAIL -> Đơn hàng thanh toán tại Bank thất bại
            CANCEL = -2,                            //  FAIL -> Khách hàng hủy đơn hàng, Bank thông báo hủy đơn hàng (thông qua url thất bại)

            CARD_INFO_IN_VALID = -3,                //  FAIL -> Thông tin thẻ thanh toán không đúng
            CARD_NOT_PERMIT_PAYMENT = -6,           //  FAIL -> Thẻ bị khóa, chưa đăng ký thanh toán online, nghi vấn hoặc không đủ điều kiện giao dịch
            OTP_BANK_CONFIRM_WRONG = -24,           //  FAIL -> OTP SMS hoặc OTP Token confirm thanh toán không đúng 

            TRY_CARD_TWICE_TIME = -4,               //  FAIL -> Nhập sai thông tin thẻ, được nhập lại thêm hai lần
            TRY_CARD_ONE_TIME = -5,                 //  FAIL -> Nhập sai thông thi thẻ, được nhập lại thêm một lần

            CARD_OVER_QUOTA = -7,                   //  FAIL -> Thẻ đã giao dịch quá hạn mức trong ngày (Hạn mức về số tiền hoặc số lần)
            CARD_NOT_ENOUGHT_MONEY = -8,            //  FAIL -> The/TK khach hang khong du tien de GD


            TRANSACTION_DENY = -20,                 //  FAIL -> Bank từ chối GD

            ERROR_EXCUTE_IN_BANK = -25,             //  FAIL -> Loi biet chac that bai do ngan hang tra ve
            ERROR_EXCUTE_IN_Legacy = -26,              //  FAIL -> Loi khi thuc hien tai he thong Legacy

            // CHUA RO TRANG THAI, XAY RA EXCEPTION HOAC MA LOI CHUA DUOC DINH NGHIA, DU LIEU SAI LECH ...
            AMOUNT_NOT_MATCH = -91,                 //  CHECK -> Bank trả về kết quả giao dịch thành công, nhưng số tiền Bank trả về không khớp với dữ liệu tại Legacy   
            WAITING_CONFIRM = -99,                  //  CHECK -> Các TH Bank trả kết quả thanh toán không thành công (có thể đối soát qua trang quản trị của Bank)
                                                    // End phan bank

            // Các lỗi dữ liệu khi app
            INVALID_REQUEST = -700,                 //  FAIL -> Request khong hop le
            FIELD_REQUIRED_MISSING = -701,          //  FAIL -> Request truyen len thieu tham so
            PARAM_VALUE_INVALID = -702,             //  FAIL -> Gia tri tham so truyen len khong hop le
            WRONG_SIGNATURE = -703,                 //  FAIL -> Sai chu ky          
            TRANSACTION_AMOUNT_INVALID = -704,      //  FAIL -> So tien khong hop le (Qua nho hoac khong hop le)  
            CUSTOMER_ACCOUNT_INVALID = -706,        //  FAIL -> Tai khoan Pay khach hang khong dung       

            TRANSACTION_CONFUSE = -799,             //  CHECK -> Loi nhưng chua biet ro trang thai thanh cong hay that bai                
        }

        public enum Account_LogType
        {
            UPDATE_ACCOUNT_INFO = 1,
            CHANGE_EMAIL = 2,
            CHANGE_MOBILE = 3,
            CHANGE_PASS = 4,
            RESET_PASS_BY_SMS = 5,
            RESET_PASS_BY_EMAIL = 6,
            RESET_PASS_BY_SUPPORT = 7,
            CHANGE_ACCOUNT_TYPE = 8,
            CHANGE_AVATAR = 9
        }
    }
}
