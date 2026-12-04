using DataAccess.Ticket.DTO;

namespace DataAccess.Ticket.DAO
{
    public interface IStaffDAO
    {
        GetStaffListResponse GetStaffList(GetStaffListRequest requestData);
        GetStaffByIdResponse GetStaffById(GetStaffByIdRequest requestData);
        InsertStaffResponse InsertStaff(InsertStaffRequest requestData);
        BaseActionResponse UpdateStaff(UpdateStaffRequest requestData);
        BaseActionResponse DeleteStaff(DeleteStaffRequest requestData);
    }
}
