using DataAccess.Ticket.DTO;
using System.ComponentModel.DataAnnotations;

namespace WEB.CheckIn.Models;

public class LoginViewModel
{
}
public class HistoryDetailViewModel
{
    public GateWebScheduleDto scheduleDto { get; set; }
    public int TotalTickets { get; set; }
    public int CheckedInCount { get; set; }
    public List<GateWebCheckInHistoryDto> CheckInHistory { get; set; } = new List<GateWebCheckInHistoryDto>();
}
public class GateWebAccountDto
{
    public string Username { get; set; }
    public string FullName { get; set; }
    public string Email { get; set; }
}
