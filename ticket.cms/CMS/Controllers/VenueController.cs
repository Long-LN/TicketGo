using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CMS.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class VenueController : Controller
{
    private readonly IVenueClient client;
    public VenueController(IVenueClient client) { this.client = client; }

    [AllowPermission("VenueManager", UserPermission.IsRead)]
    public IActionResult VenueManager()
    {
        return View();
    }

    [HttpGet, AllowPermission("VenueManager", UserPermission.IsRead)]
    public async Task<IActionResult> GetList(VenueListRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ."));
        }
        var result = await client.GetList(request);
        if (result.ResponseCode != 1)
        {
            return StatusCode(502, result);
        }
        ViewBag.PageIndex = request.PageIndex;
        ViewBag.PageSize = request.PageSize;
        return PartialView("_VenueList", result);
    }

    [HttpGet, TypeFilter(typeof(VenueDetailPermissionFilter))]
    public async Task<IActionResult> GetById(VenueIdRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ."));
        }
        return Json(await client.GetById(request));
    }

    [HttpGet, AllowPermission("VenueManager", UserPermission.IsRead)]
    public async Task<IActionResult> GetDropdown()
    {
        return Json(await client.GetDropdown());
    }

    [HttpPost, AllowPermission("VenueManager", UserPermission.IsInsert)]
    public Task<IActionResult> Create(VenueSaveRequest request)
    {
        if (request.VenueID != 0)
        {
            return Task.FromResult<IActionResult>(BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ.")));
        }
        return Save(request);
    }

    [HttpPost, AllowPermission("VenueManager", UserPermission.IsUpdate)]
    public Task<IActionResult> Update(VenueSaveRequest request)
    {
        if (request.VenueID <= 0)
        {
            return Task.FromResult<IActionResult>(BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ.")));
        }
        return Save(request);
    }

    private async Task<IActionResult> Save(VenueSaveRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ."));
        }
        // Audit identity is supplied by the CMS session, never by posted form data.
        var result = await client.Save(new VenueSaveRequest
        {
            VenueID = request.VenueID, VenueName = request.VenueName, VenueAddr = request.VenueAddr,
            Status = request.Status, UpdatedBy = IdentityHelper.Username
        });
        return Json(result);
    }

    [HttpPost, AllowPermission("VenueManager", UserPermission.IsDelete)]
    public async Task<IActionResult> Delete(VenueIdRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dữ liệu nhập không hợp lệ."));
        }
        return Json(await client.Delete(new VenueIdRequest { VenueID = request.VenueID, UpdatedBy = IdentityHelper.Username }));
    }
}
