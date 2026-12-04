using DataAccess.Ticket.DTO;
namespace DataAccess.Ticket.DAO;
public interface IVenueDAO
{
    VenueResult GetList(VenueQuery request);
    VenueResult GetById(int venueID);
    VenueResult GetDropdown();
    /// <summary>
    /// Gửi dữ liệu địa điểm tới thủ tục lưu và nhận mã địa điểm cùng kết quả xử lý.
    /// </summary>
    VenueResult Save(VenueSaveData request);
    /// <summary>
    /// Yêu cầu đổi trạng thái địa điểm và trả kết quả từ thủ tục xử lý.
    /// </summary>
    VenueResult ChangeStatus(int venueID, string status, string? updatedBy);
    VenueResult Delete(int venueID, string? updatedBy);
}
