using APIClient.Ticket.Admin.IAPIClient;
using APIClient.Ticket.Admin.Models.RequestData;
using CMS.Helpers;
using CMS.Models;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Globalization;
using System.Linq;

namespace CMS.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class UserController : Controller
    {
        private const int DefaultPageSize = 10;
        private static bool IsLocal => Config.configuration.GetValue<bool>("Ticket:Local:Enabled");

        private readonly IUserClient userClient;

        public UserController(IUserClient userClient)
        {
            this.userClient = userClient;
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsRead)]
        public IActionResult UserManager()
        {
            return IsLocal ? View("UserManager_Local") : View();
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsRead)]
        public async Task<IActionResult> UserManager_Partial(string? keyword, int? userStatus = -99, string? fromDate = null, string? toDate = null, int pageIndex = 1)
        {
            DateTime? parsedFromDate = null;
            if (!string.IsNullOrWhiteSpace(fromDate))
            {
                if (DateTime.TryParseExact(fromDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateIso))
                {
                    parsedFromDate = dateIso;
                }
                else if (DateTime.TryParseExact(fromDate.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateVi))
                {
                    parsedFromDate = dateVi;
                }
                else if (DateTime.TryParse(fromDate.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateGeneral))
                {
                    parsedFromDate = dateGeneral;
                }
            }

            DateTime? parsedToDate = null;
            if (!string.IsNullOrWhiteSpace(toDate))
            {
                if (DateTime.TryParseExact(toDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateIso))
                {
                    parsedToDate = dateIso;
                }
                else if (DateTime.TryParseExact(toDate.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateVi))
                {
                    parsedToDate = dateVi;
                }
                else if (DateTime.TryParse(toDate.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateGeneral))
                {
                    parsedToDate = dateGeneral;
                }
            }

            if (parsedToDate.HasValue && parsedToDate.Value.TimeOfDay.TotalSeconds == 0)
            {
                parsedToDate = parsedToDate.Value.Date.AddDays(1).AddSeconds(-1);
            }

            if (IsLocal && (!ModelState.IsValid || (!string.IsNullOrWhiteSpace(fromDate) && !parsedFromDate.HasValue) || (!string.IsNullOrWhiteSpace(toDate) && !parsedToDate.HasValue) || parsedFromDate > parsedToDate))
            {
                return BadRequest();
            }

            var model = new ManageUserListViewModel
            {
                Keyword = keyword ?? string.Empty,
                PageSize = DefaultPageSize,
                PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                UserStatus = userStatus ?? -99,
                FromDate = parsedFromDate,
                ToDate = parsedToDate
            };

            var search = string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword.Trim();
            var mappedStatus = userStatus ?? -99;
            if (mappedStatus != -99 && mappedStatus != -2 && mappedStatus != 0 && mappedStatus != 1)
            {
                if (IsLocal)
                {
                    return BadRequest();
                }
                mappedStatus = -99;
            }

            try
            {
                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserGetList
                {
                    Keyword = search,
                    UserStatus = mappedStatus,
                    FromDate = parsedFromDate,
                    ToDate = parsedToDate,
                    PageIndex = model.PageIndex,
                    PageSize = DefaultPageSize
                };

                var apiResponse = await userClient.GetListUser(apiRequest);
                if (IsLocal && apiResponse == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway);
                }
                if (apiResponse != null)
                {
                    model.TotalRecords = apiResponse.TotalRecords;
                    if (apiResponse.Users != null)
                    {
                        foreach (var item in apiResponse.Users)
                        {
                            model.Users.Add(new ManageUserItemViewModel
                            {
                                UserId = item.UserId,
                                Fullname = item.Fullname,
                                Email = item.Email,
                                Phone = item.Phone,
                                DoB = item.DoB,
                                Gender = item.Gender,
                                GenderName = item.GenderName,
                                UserStatus = item.UserStatus,
                                StatusCode = item.StatusCode,
                                StatusName = item.StatusName,
                                MaxTicketPerOrder = item.MaxTicketPerOrder,
                                LimitType = item.LimitType,
                                LimitValue = item.LimitValue,
                                LimitBadgeText = item.LimitBadgeText,
                                TotalOrders = item.TotalOrders ?? 0,
                                TotalSpent = item.TotalSpent ?? 0,
                                CreateAt = item.CreateAt
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return IsLocal ? PartialView("UserManager_Local_Partial", model) : PartialView(model);
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsInsert)]
        public IActionResult UserManager_Create()
        {
            return IsLocal ? View("UserManager_Local_Form", new ManageUserFormViewModel { Gender = null }) : View(new ManageUserFormViewModel());
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsUpdate)]
        public async Task<IActionResult> UserManager_Update(int userId)
        {
            var model = await GetUserFormModel(userId);
            if (model == null)
            {
                return RedirectToAction(nameof(UserManager));
            }

            if (IsLocal && model.IsDeleted)
            {
                return NotFound();
            }
            return IsLocal ? View("UserManager_Local_Form", model) : View(model);
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsRead)]
        public async Task<IActionResult> UserManager_Info(int userId)
        {
            var model = await GetUserFormModel(userId);
            if (model == null)
            {
                return RedirectToAction(nameof(UserManager));
            }

            return IsLocal ? View("UserManager_Local_Info", model) : View(model);
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsRead)]
        public async Task<IActionResult> UserManager_OrderHistoryPartial(int userId, string? status, int pageIndex = 1)
        {
            if (IsLocal && (!ModelState.IsValid || userId <= 0))
            {
                return BadRequest();
            }
            var model = new ManageUserOrderHistoryListViewModel
            {
                UserId = userId,
                Status = status,
                PageIndex = pageIndex <= 0 ? 1 : pageIndex,
                PageSize = DefaultPageSize
            };

            if (userId <= 0)
            {
                return PartialView(model);
            }

            try
            {
                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserGetOrderHistory
                {
                    UserId = userId,
                    Status = string.IsNullOrWhiteSpace(status) ? string.Empty : status.Trim(),
                    PageIndex = model.PageIndex,
                    PageSize = model.PageSize
                };

                var apiResponse = await userClient.GetUserOrderHistory(apiRequest);
                if (IsLocal && apiResponse == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway);
                }
                if (apiResponse != null)
                {
                    model.TotalRecords = apiResponse.TotalRecords;
                    if (apiResponse.Orders != null)
                    {
                        foreach (var order in apiResponse.Orders)
                        {
                            model.Orders.Add(new ManageUserOrderHistoryItemViewModel
                            {
                                OrderId = order.OrderID,
                                OrderCode = order.OrderCode,
                                OrderTime = order.OrderTime,
                                TotalAmount = order.TotalAmount,
                                Status = order.Status,
                                ShowTime = order.ShowTime,
                                ScheduleTime = order.ScheduleTime,
                                TicketCount = order.TicketCount,
                                ShowName = order.ShowName
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return IsLocal ? PartialView("UserManager_Local_History", model) : PartialView(model);
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsInsert)]
        [HttpPost]
        public async Task<JsonResult> UserManager_Insert(ManageUserCreatePostModel requestData)
        {
            if (!ModelState.IsValid)
            {
                var description = ModelState.Values
                    .SelectMany(item => item.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : error.ErrorMessage)
                    .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, description));
            }

            try
            {
                DateTime? dob = null;
                if (!string.IsNullOrWhiteSpace(requestData.DoB))
                {
                    if (!DateTime.TryParseExact(requestData.DoB.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDob))
                    {
                        return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ngày sinh không hợp lệ. Định dạng dd/MM/yyyy."));
                    }

                    dob = parsedDob;
                }

                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserInsert
                {
                    Fullname = requestData.Fullname.Trim(),
                    Email = requestData.Email.Trim(),
                    Phone = requestData.Phone.Trim(),
                    DoB = dob,
                    Gender = requestData.Gender,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    Password = IsLocal ? requestData.Password : requestData.Password.Trim(),
                    CreatedBy = string.IsNullOrWhiteSpace(IdentityHelper.Username) ? "ADMIN_CMS" : IdentityHelper.Username.Trim()
                };

                var apiResponse = await userClient.InsertUser(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể tạo tài khoản."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Tạo tài khoản thành công." : "Không thể tạo tài khoản.")
                    : apiResponse.Description;
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> UserManager_SaveUpdate(ManageUserUpdatePostModel requestData)
        {
            if (!ModelState.IsValid)
            {
                var description = ModelState.Values
                    .SelectMany(item => item.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : error.ErrorMessage)
                    .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, description));
            }

            try
            {
                if (string.IsNullOrWhiteSpace(requestData.Fullname))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập họ và tên."));
                }

                if (string.IsNullOrWhiteSpace(requestData.Email))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập email."));
                }

                // Kiểm tra định dạng Email hợp lệ
                bool isEmailValid = !string.IsNullOrWhiteSpace(requestData.Email) && System.Text.RegularExpressions.Regex.IsMatch(requestData.Email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
                if (!isEmailValid)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Email không đúng định dạng."));
                }

                if (string.IsNullOrWhiteSpace(requestData.Phone))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập số điện thoại."));
                }

                // Kiểm tra định dạng số điện thoại hợp lệ (10 chữ số)
                bool isPhoneValid = !string.IsNullOrWhiteSpace(requestData.Phone) && System.Text.RegularExpressions.Regex.IsMatch(requestData.Phone.Trim(), IsLocal ? @"^(?:0|\+84)[0-9]{9,10}$" : @"^\d{10}$");
                if (!isPhoneValid)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Số điện thoại không đúng định dạng (10 chữ số)."));
                }

                if ((!IsLocal && requestData.Gender == null) || requestData.Gender > 2)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Giới tính không hợp lệ."));
                }

                if (!string.IsNullOrWhiteSpace(requestData.DoB) && !DateTime.TryParseExact(requestData.DoB.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ngày sinh không hợp lệ. Định dạng dd/MM/yyyy."));
                }

                DateTime? dob = null;
                if (!string.IsNullOrWhiteSpace(requestData.DoB))
                {
                    if (!DateTime.TryParseExact(requestData.DoB.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDob))
                    {
                        return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ngày sinh không hợp lệ. Định dạng dd/MM/yyyy."));
                    }

                    if (parsedDob.Date > DateTime.Today)
                    {
                        return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Ngày sinh không được lớn hơn ngày hiện tại."));
                    }

                    dob = parsedDob;
                }


                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserUpdate
                {
                    UserId = requestData.UserId,
                    Fullname = requestData.Fullname.Trim(),
                    Email = requestData.Email.Trim(),
                    Phone = requestData.Phone.Trim(),
                    DoB = dob,
                    Gender = requestData.Gender,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    Password = IsLocal ? requestData.Password ?? string.Empty : string.IsNullOrWhiteSpace(requestData.Password) ? string.Empty : requestData.Password.Trim(),
                    ModifiedBy = string.IsNullOrWhiteSpace(IdentityHelper.Username) ? "ADMIN_CMS" : IdentityHelper.Username.Trim()
                };

                var apiResponse = await userClient.UpdateUser(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể cập nhật tài khoản."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Cập nhật tài khoản thành công." : "Không thể cập nhật tài khoản.")
                    : apiResponse.Description;
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> UserManager_ChangeStatus(ManageUserStatusPostModel requestData)
        {
            if (!ModelState.IsValid)
            {
                var description = ModelState.Values
                    .SelectMany(item => item.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : error.ErrorMessage)
                    .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, description));
            }

            try
            {
                if (requestData.UserStatus is not (1 or -2))
                {
                    return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Trạng thái không hợp lệ."));
                }

                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserChangeStatus
                {
                    UserId = requestData.UserId,
                    UserStatus = requestData.UserStatus,
                    UpdatedBy = IdentityHelper.Username
                };

                var apiResponse = await userClient.ChangeUserStatus(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể cập nhật trạng thái."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Cập nhật trạng thái thành công." : "Không thể cập nhật trạng thái.")
                    : apiResponse.Description;
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsDelete)]
        [HttpPost]
        public async Task<JsonResult> UserManager_Delete(ManageUserDeletePostModel requestData)
        {
            if (!ModelState.IsValid)
            {
                var description = ModelState.Values
                    .SelectMany(item => item.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : error.ErrorMessage)
                    .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, description));
            }


            try
            {
                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserDelete
                {
                    UserId = requestData.UserId,
                    Reason = IsLocal ? requestData.Reason : string.Empty,
                    DeletedBy = string.IsNullOrWhiteSpace(IdentityHelper.Username) ? "ADMIN_CMS" : IdentityHelper.Username.Trim()
                };

                var apiResponse = await userClient.DeleteUser(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể xóa tài khoản."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Xóa tài khoản thành công." : "Không thể xóa tài khoản.")
                    : apiResponse.Description;

                if (!IsLocal && apiResponse.ResponseCode == -2)
                {
                    msg = "Tài khoản đã phát sinh giao dịch";
                }
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> UserManager_ResetPassword(ManageUserResetPasswordPostModel requestData)
        {
            if (!ModelState.IsValid)
            {
                var description = ModelState.Values
                    .SelectMany(item => item.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Dữ liệu đầu vào không hợp lệ." : error.ErrorMessage)
                    .FirstOrDefault() ?? "Dữ liệu đầu vào không hợp lệ.";
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, description));
            }

            try
            {
                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserResetPassword
                {
                    UserId = requestData.UserId,
                    NewPassword = IsLocal ? requestData.NewPassword : requestData.NewPassword.Trim(),
                    UpdatedBy = IdentityHelper.Username
                };

                var apiResponse = await userClient.ResetUserPassword(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể đổi mật khẩu."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Đổi mật khẩu thành công." : "Không thể đổi mật khẩu.")
                    : apiResponse.Description;
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        [Authorize]
        [AllowPermission("UserManager", UserPermission.IsUpdate)]
        [HttpPost]
        public async Task<JsonResult> UserManager_BatchUpdateLimit([FromBody] ManageUserBatchLimitPostModel requestData)
        {
            if (IsLocal && !ModelState.IsValid)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID));
            }
            if (requestData == null || requestData.UserIds == null || requestData.UserIds.Count == 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng chọn ít nhất một tài khoản để thiết lập giới hạn."));
            }

            if (IsLocal && (!requestData.MaxTicketPerOrder.HasValue || requestData.MaxTicketPerOrder.Value <= 0))
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Hạn mức phải là số nguyên dương."));
            }
            if (requestData.MaxTicketPerOrder.HasValue && requestData.MaxTicketPerOrder.Value < 0)
            {
                return Json(new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Số lượng vé tối đa phải lớn hơn 0."));
            }

            try
            {
                var apiRequest = new ClientRequest.TicketAPIsAdmin.UserBatchUpdateLimit
                {
                    UserIds = requestData.UserIds,
                    MaxTicketPerOrder = requestData.MaxTicketPerOrder,
                    UpdatedBy = string.IsNullOrWhiteSpace(IdentityHelper.Username) ? "ADMIN_CMS" : IdentityHelper.Username.Trim()
                };

                var apiResponse = await userClient.BatchUpdateUserLimit(apiRequest);
                if (apiResponse == null)
                {
                    return Json(new DataResponsive().returnData(EResponseCode.FAIL, "Không thể cập nhật giới hạn vé."));
                }

                var msg = string.IsNullOrWhiteSpace(apiResponse.Description)
                    ? (apiResponse.ResponseCode > 0 ? "Cập nhật giới hạn vé hàng loạt thành công." : "Không thể cập nhật giới hạn vé.")
                    : apiResponse.Description;
                return Json(new DataResponsive().returnData(apiResponse.ResponseCode, msg));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Json(new DataResponsive().returnData(EResponseCode.EXCEPTION));
            }
        }

        private async Task<ManageUserFormViewModel?> GetUserFormModel(int userId)
        {
            if (userId <= 0)
            {
                return null;
            }

            try
            {
                var request = new ClientRequest.TicketAPIsAdmin.UserGetById { UserId = userId };
                var apiResponse = await userClient.GetUserById(request);
                if (apiResponse?.UserInfo == null)
                {
                    if (IsLocal)
                    {
                        return null;
                    }
                    // Fallback to sample data for UI testing if DB has no data
                    return new ManageUserFormViewModel
                    {
                        UserId = userId,
                        Fullname = userId == 2 ? "Phạm Minh Tuấn" : userId == 3 ? "Lê Hoàng Nam" : "Nguyễn Thị Hải Yến",
                        Email = userId == 2 ? "tuan.pham@yahoo.com" : userId == 3 ? "hoangnam.le@hotmail.com" : "haiyen.nguyen@gmail.com",
                        Phone = userId == 2 ? "0912987654" : userId == 3 ? "0904555666" : "0988123456",
                        DoB = userId == 2 ? "22/09/1988" : userId == 3 ? "05/12/1995" : "15/04/1992",
                        Gender = userId == 2 || userId == 3 ? (byte)1 : (byte)0,
                        UserStatus = userId == 2 ? -2 : 1,
                        StatusName = userId == 2 ? "Bị khóa" : "Hoạt động",
                        MaxTicketPerOrder = userId == 1 ? 10 : userId == 3 ? 20 : null,
                        CreateAt = new DateTime(2026, 9, 10),
                        RecentOrders = new List<ManageUserOrderHistoryItemViewModel>()
                    };
                }

                var user = apiResponse.UserInfo;
                var summary = apiResponse.OrderSummary;
                return new ManageUserFormViewModel
                {
                    UserId = user.UserId,
                    IsDeleted = user.IsDeleted,
                    Fullname = user.Fullname,
                    Email = user.Email,
                    Phone = user.Phone,
                    DoB = user.DoB.HasValue ? user.DoB.Value.ToString("dd/MM/yyyy") : string.Empty,
                    Gender = IsLocal ? user.Gender : (byte)(user.Gender == 0 ? 0 : (user.Gender is 2 or 3 ? 2 : 1)),
                    GenderName = user.GenderName,
                    UserStatus = user.UserStatus ?? 0,
                    StatusCode = user.StatusCode,
                    StatusName = user.StatusName,
                    MaxTicketPerOrder = user.MaxTicketPerOrder,
                    LimitType = user.LimitType,
                    LimitValue = user.LimitValue,
                    LimitBadgeText = user.LimitBadgeText,
                    TotalOrders = summary?.TotalOrders ?? 0,
                    TotalSpent = summary?.TotalSpent ?? 0,
                    PaidOrders = summary?.PaidOrders ?? 0,
                    RefundedOrders = summary?.RefundedOrders ?? 0,
                    LastOrderTime = summary?.LastOrderTime,
                    CreateAt = user.CreateAt,
                    RecentOrders = apiResponse.RecentOrders?.Select(o => new ManageUserOrderHistoryItemViewModel
                    {
                        OrderId = o.OrderID,
                        OrderCode = o.OrderCode,
                        OrderTime = o.OrderTime,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status,
                        ShowTime = o.ShowTime,
                        ScheduleTime = o.ScheduleTime,
                        ShowName = o.ShowName,
                        TicketCount = o.TicketCount
                    }).ToList() ?? new()
                };
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return null;
            }
        }
    }

    public class ManageUserBatchLimitRequest
    {
        public List<int> UserIds { get; set; } = new List<int>();
        public int? MaxTicketPerOrder { get; set; }
    }
}
