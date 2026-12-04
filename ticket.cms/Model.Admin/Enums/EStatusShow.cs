using Lib.Utils.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace Model.Admin.Enums
{
    public class EStatusShow : Enumeration<EStatusShow, string>
    {
        protected EStatusShow(string id, string name, string color) : base(id, name, color)
        {
        }

        /// <summary>
        /// Cho phép giữ nguyên trạng thái, chuyển Nháp sang Sẵn sàng hoặc Sẵn sàng sang Đã đóng.
        /// </summary>
        /// <remarks>Điều kiện đóng theo lịch diễn phải được kiểm tra tại thủ tục lưu; hàm này chỉ kiểm tra cặp trạng thái.</remarks>
        public static bool CanChangeStatus(string current, string target)
        {
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(target)
                || GetById(current) == null || GetById(target) == null)
            {
                return false;
            }
            // READY -> CLOSED is a candidate; the SP must atomically check related Schedules.
            return current == target || (current == "DRAFT" && target == "READY")
                || (current == "READY" && target == "CLOSED");
        }

        public static EStatusShow DRAFT = new EStatusShow("DRAFT", "Lưu nháp", "secondary");
        public static EStatusShow READY = new EStatusShow("READY", "Sẵn sàng", "success");
        public static EStatusShow CLOSED = new EStatusShow("CLOSED", "Đã đóng", "danger");
    }
}
