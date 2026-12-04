using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using static APIClient.Ticket.Admin.Models.ClientResponse.TicketAPIsAdmin;

namespace CMS.Models
{
    public class SaveScheduleModel
    {
        public int ScheduleId { get; set; }
        public string? StatusCode { get; set; }
        public bool CanConfigure { get; set; } = true;
        public bool CanEditMetadata { get; set; } = true;
        public bool CanManageSeats { get; set; } = true;

        [DisplayName("Show diễn")]
        public int ShowID { get; set; }

        [DisplayName("Rạp")]
        public int HallId { get; set; }

        [DisplayName("Giờ bắt đầu")]
        [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime StartTime { get; set; } = DateTime.Now;

        [DisplayName("Ngày bắt đầu")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
        public DateTime StartDate { get; set; } = DateTime.Now;

        [DisplayName("Giờ kết thúc")]
        [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? EndTime { get; set; } = DateTime.Now;

        [DisplayName("Thời gian mở bán")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime OpenSaleTime { get; set; } = DateTime.Now;

        [DisplayName("Thời gian đóng bán")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime CloseSaleTime { get; set; } = DateTime.Now;

        [DisplayName("Thời gian check-in")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? CheckInTime { get; set; } = DateTime.Now;

        [DisplayName("Thời gian kết thúc check-in")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime? CheckInEndTime { get; set; }

        [DisplayName("Thời lượng (phút)")]
        [Range(1, int.MaxValue, ErrorMessage = "Thời lượng phải lớn hơn 0")]
        public int Duration { get; set; }

        [DisplayName("Nhân viên phụ trách")]
        public string? ResponsibleStaff { get; set; }
        [DisplayName("Ghi chú")]
        public string? Notes { get; set; }
        [DisplayName("Số lượng ghế khóa")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng ghế khóa phải lớn hơn hoặc bằng 0")]
        public int? BlockedSeats { get; set; }
        public string? ReasonBlockSeats { get; set; }
        public List<ItemGeneralInfo> ListItems { get; set; } = new();
        public List<ItemForSaleDto> ItemsForSale { get; set; } = new();
        public List<PriceHistoryDto> Histories { get; set; } = new List<PriceHistoryDto>();
    }

}
