using DataAccess.Ticket.DTO;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Mvc;
using Model.AppCheckIn;
using Service.AppCheckIn.Interfaces;

namespace APIs.AppCheckIn.Controllers;

[Route("v{version:apiVersion}/[action]")]
[ApiVersion("1.0")]
[ValidateModel]
[ApiController]
public class GateWebController : ControllerBase
{
    private readonly IGateWebService _gateService;
    public GateWebController(IGateWebService gateService)
    {
        _gateService = gateService;
    }

    [HttpPost]
    public async Task<IActionResult> Login([FromBody] GateWebLoginRequestData requestData)
    {
        var response = await _gateService.GateWebLogin(requestData);
        return Ok(response);
    }
    [HttpPost]
    public async Task<IActionResult> Logout([FromBody] GateWebLogoutRequestData requestData)
    {
        var response = await _gateService.GateWebLogout(requestData);
        return Ok(response);
    }
    [HttpPost]
    public async Task<IActionResult> ValidateTicketQR([FromBody] GateWebValidateTicketQRRequestData requestData)
    {
        var response = await _gateService.GateWebValidateTicketQR(requestData);
        return Ok(response);
    }
    [HttpPost]
    public async Task<IActionResult> ConfirmCheckIn([FromBody] GateWebConfirmCheckInRequestData requestData)
    {
        var response = await _gateService.ConfirmTicketCheckIn(requestData);
        return Ok(response);
    }
    [HttpGet]
    public async Task<IActionResult> GetActiveSchedules([FromQuery] GateWebGetActiveSchedulesRequestData requestData)
    {
        var response = await _gateService.GetActiveSchedules(requestData);
        return Ok(response);
    }
    [HttpGet]
    public async Task<IActionResult> GetCheckInHistory([FromQuery] GateWebGetCheckInHistoryRequestData requestData)
    {
        var response = await _gateService.GetCheckInHistory(requestData);
        return Ok(response);
    }
    [HttpGet]
    public async Task<IActionResult> GetScheduleStats([FromQuery] GateWebGetScheduleStatsRequestData requestData)
    {
        var response = await _gateService.GetScheduleStats(requestData);
        return Ok(response);
    }
    [HttpGet]
    public async Task<IActionResult> GetAccountInfo([FromQuery] GetAccountInfoRequestData requestData)
    {
        var response = await _gateService.GetAccountInfo(requestData.UserName);
        return Ok(response);
    }

    [HttpGet]
    public async Task<IActionResult> GetScheduleDetail(int scheduleId)
    {
        var response = await _gateService.GetScheduleDetail(scheduleId);
        return Ok(response);
    }
}
