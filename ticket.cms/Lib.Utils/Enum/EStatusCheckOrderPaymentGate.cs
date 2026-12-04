namespace Lib.Utils.Enum
{
    /// <summary>
    /// Enum ánh xạ trạng thái đơn hàng trả về từ API CheckOrderStatus của LegacyPayment.
    /// Khác với EStatusGatePayment (dùng cho callback thanh toán), enum này dùng riêng cho luồng kiểm tra trạng thái.
    /// </summary>
    public class EStatusCheckOrderPaymentGate : Enumeration<EStatusCheckOrderPaymentGate, int>
    {
        public static readonly EStatusCheckOrderPaymentGate SUCCESS =
            new EStatusCheckOrderPaymentGate(1, "SUCCESS", "Thành công");

        public static readonly EStatusCheckOrderPaymentGate FAILED =
            new EStatusCheckOrderPaymentGate(2, "FAILED", "Thất bại");

        public static readonly EStatusCheckOrderPaymentGate SUSPECT =
            new EStatusCheckOrderPaymentGate(3, "SUSPECT", "Nghi vấn");

        public static readonly EStatusCheckOrderPaymentGate REFUNDED =
            new EStatusCheckOrderPaymentGate(4, "REFUNDED", "Hoàn tiền");

        public static readonly EStatusCheckOrderPaymentGate PENDING_REFUND =
            new EStatusCheckOrderPaymentGate(5, "PENDING_REFUND", "Chờ duyệt hoàn tiền");

        public static readonly EStatusCheckOrderPaymentGate CANCEL_REFUND =
            new EStatusCheckOrderPaymentGate(6, "CANCEL_REFUND", "Hủy yêu cầu hoàn tiền");

        public EStatusCheckOrderPaymentGate(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
