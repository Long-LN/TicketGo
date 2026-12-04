using Lib.Utils.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin.Enums
{
    public class EStatusSchedule : Enumeration<EStatusSchedule, string>
    {
        protected EStatusSchedule(string id, string name, string description) : base(id, name, description)
        {
        }

        /// <summary>
        /// Lịch diễn mới tạo chưa đến giờ mở bán
        /// </summary>
        public static EStatusSchedule READY = new EStatusSchedule("READY", "Chờ mở bán", "primary");
        /// <summary>
        /// Thời gian hiện tại nằm trong khoảng Mở bán
        /// </summary>
        public static EStatusSchedule OPEN_SALE = new EStatusSchedule("OPEN_SALE", "Đang mở bán", "success");
        /// <summary>
        /// Tạm dừng bán vé thủ công từ Admin
        /// </summary>
        public static EStatusSchedule PAUSED = new EStatusSchedule("PAUSED", "Tạm dừng bán", "danger");
        /// <summary>
        /// Lịch diễn đã bán hết 100% vé mở bán
        /// </summary>
        public static EStatusSchedule SOLD_OUT = new EStatusSchedule("SOLD_OUT", "Hết vé", "danger");
        /// <summary>
        /// Đã qua thời gian Đóng bán vé nhưng Show chưa bắt đầu
        /// </summary>
        public static EStatusSchedule CLOSE_SALE = new EStatusSchedule("CLOSE_SALE", "Đóng bán vé", "danger");
        /// <summary>
        /// Thời gian hiện tại nằm trong khoảng Show đang diễn ra
        /// </summary>
        public static EStatusSchedule RUNNING = new EStatusSchedule("RUNNING", "Đang diễn ra", "primary");
        /// <summary>
        /// Show diễn đã hoàn thành thời gian biểu diễn"
        /// </summary>
        public static EStatusSchedule ENDED = new EStatusSchedule("ENDED", "Đã kết thúc", "danger");
        /// <summary>
        /// Show diễn bị hủy thủ công
        /// </summary>
        public static EStatusSchedule CANCELED = new EStatusSchedule("CANCELED", "Đã hủy", "danger");
    }
}
