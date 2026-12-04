namespace Lib.Utils.Enum
{
    public class EPaymentStatus : Enumeration<EPaymentStatus, string>
    {

        public static readonly EPaymentStatus SUCCESS = new EPaymentStatus("SUCCESS", "Thành công", "");
        public static readonly EPaymentStatus PROCESSING = new EPaymentStatus("PROCESSING", "Đang xử lý", "");
        public static readonly EPaymentStatus PENDING_REFUND = new EPaymentStatus("PENDING_REFUND", "Chờ hoàn tiền", "");
        public static readonly EPaymentStatus REFUNDED = new EPaymentStatus("REFUNDED", "Đã hoàn tiền", "");
        public static readonly EPaymentStatus SUSPECT = new EPaymentStatus("SUSPECT", "Nghi vấn", "");
        public static readonly EPaymentStatus FAILED = new EPaymentStatus("FAILED", "Thất bại", "");

        public EPaymentStatus(string id, string name, string description) : base(id, name, description)
        {
        }
    }
}
