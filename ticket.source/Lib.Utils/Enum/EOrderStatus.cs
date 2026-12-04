namespace Lib.Utils.Enum
{
    public class EOrderStatus : Enumeration<EOrderStatus, string>
    {
        public static readonly EOrderStatus INIT =
            new EOrderStatus("INIT", "Khởi tạo", "");

        public static readonly EOrderStatus CHECKOUT =
            new EOrderStatus("CHECKOUT", "Đang thanh toán", "");

        public static readonly EOrderStatus PAID =
            new EOrderStatus("PAID", "Đã thanh toán", "");

        public static readonly EOrderStatus CANCELED =
            new EOrderStatus("CANCELED", "Hủy vé", "");

        public EOrderStatus(string id, string name, string description) : base(id, name, description)
        {
        }
    }
}
