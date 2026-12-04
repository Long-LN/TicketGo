using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Lib.Utils.Enum
{
    /// <summary>
    /// Order status enumeration mapping to database values.
    /// </summary>
    public class EStatusOrder : Enumeration<EStatusOrder, int>
    {
        /// <summary>Khởi tạo</summary>
        public static readonly EStatusOrder INIT =
            new EStatusOrder(12, "INIT", "Khởi tạo");

        /// <summary>Đang thanh toán</summary>
        public static readonly EStatusOrder CHECKOUT =
            new EStatusOrder(13, "CHECKOUT", "Đang thanh toán");

        /// <summary>Đã thanh toán</summary>
        public static readonly EStatusOrder PAID =
            new EStatusOrder(14, "PAID", "Đã thanh toán");

        /// <summary>KH hủy</summary>
        public static readonly EStatusOrder CANCELED =
            new EStatusOrder(15, "CANCELED", "KH hủy");

        /// <summary>Hết hạn</summary>
        public static readonly EStatusOrder CANCELED_TIMEOUT =
            new EStatusOrder(16, "CANCELED_TIMEOUT", "Hết hạn");

        /// <summary>Admin hủy</summary>
        public static readonly EStatusOrder CANCELED_BY_ADMIN =
            new EStatusOrder(17, "CANCELED_BY_ADMIN", "Admin hủy");

        /// <summary>Chờ hoàn tiền</summary>
        public static readonly EStatusOrder PENDING_REFUND =
            new EStatusOrder(18, "PENDING_REFUND", "Chờ hoàn tiền");

        /// <summary>Đã hoàn tiền</summary>
        public static readonly EStatusOrder REFUNDED =
            new EStatusOrder(19, "REFUNDED", "Đã hoàn tiền");

        /// <summary>Hoàn một phần</summary>
        public static readonly EStatusOrder PARTIAL_REFUND =
            new EStatusOrder(25, "PARTIAL_REFUND", "Hoàn một phần");

        /// <summary>
        /// Constructor
        /// </summary>
        public EStatusOrder(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
