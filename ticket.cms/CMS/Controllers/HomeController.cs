using CMS.Controllers.Common;
using ClosedXML.Excel;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Lib.Utils.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private CommonLib CommonLib = new CommonLib();
        private readonly IUsersDAO usersDAO;
        private readonly IFunctionsDAO functionsDAO;
        private readonly IUsersLogDAO usersLogDAO;
        private readonly IErrorLogDAO errorLogDAO;
        private readonly IUserRoleDAO userRoleDAO;
        private readonly IWebHostEnvironment _env;
        private readonly IActionDescriptorCollectionProvider _actionProvider;

        public HomeController(ILogger<HomeController> logger, IUsersDAO usersDAO, IFunctionsDAO functionsDAO, IUsersLogDAO usersLogDAO, IErrorLogDAO errorLogDAO, IUserRoleDAO userRoleDAO, IWebHostEnvironment env, IActionDescriptorCollectionProvider actionProvider)
        {
            _logger = logger;
            this.usersDAO = usersDAO;
            this.functionsDAO = functionsDAO;
            this.usersLogDAO = usersLogDAO;
            this.errorLogDAO = errorLogDAO;
            this.userRoleDAO = userRoleDAO;
            _env = env;
            _actionProvider = actionProvider;
        }

        [Authorize]
        public IActionResult Index()
        {
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                var functions = functionsDAO.GetListFunctionByUserID(IdentityHelper.UserID, 1);
                return View("LocalIndex", functions.Where(function => function.IsActive && function.IsDisplay
                    && !string.IsNullOrWhiteSpace(function.Url) && function.ActionName != "LocalHome").ToList());
            }
            return RedirectToAction("DashboardManager", "Dashboard");
        }



        #region Quản trị chức năng hệ thống
        [Authorize]
        [AllowPermission("ManagerFunction", UserPermission.IsRead)]
        public IActionResult ManagerFunction()
        {
            var userValidate = new UserValidation();
            new List<Functions>();
            var lst = new List<TreeFunction>();
            var UserID = IdentityHelper.UserID;

            var _ListFunction = functionsDAO.SelectAllFunctionID(-1, string.Empty, -1, -1);
            ViewBag.ListAllFunction = _ListFunction.FindAll(x => true);
            var leve0 = _ListFunction.FindAll(c => c.ParentID == 0);
            leve0.Sort((f1, f2) => f1.Order.CompareTo(f2.Order));
            foreach (var t in leve0)
            {
                var data = new TreeFunction
                {
                    FuntionId = t.FunctionID,
                    ParentId = t.ParentID,
                    text = "(" + t.FunctionID + ") " + t.FunctionName,
                    icon = t.CssIcon,
                    IsBtnGrant = false
                };
                if (!string.IsNullOrEmpty(t.Url))
                {
                    data.IsBtnGrant = true;
                }
                lst.Add(data);
                var chils = CommonLib.GetListTreeFunction(t.FunctionID, _ListFunction);
                data.nodes = chils;
            }

            ViewBag.ListIcon = GetAllIconClasses();
            ViewBag.ListAction = ListAllActions();
            return View(lst);
        }

        [Authorize]
        [AllowPermission("ManagerFunction", UserPermission.IsRead)]
        public IActionResult GetFunctionInfo(int id = 0)
        {
            var result = new Functions();
            if (id > 0)
            {
                result = functionsDAO.GetFunctionByFunctionID(id);
            }
            return Json(result);
        }

        [Authorize]
        [AllowPermission("ManagerFunction", UserPermission.IsRead)]
        public static string GetChildFunction(int FatherID, List<Functions> ListFunction)
        {
            var function = ListFunction.Find(f => f.FunctionID == FatherID);
            var listChirl = ListFunction.FindAll(f => f.ParentID == FatherID);
            listChirl.Sort((f1, f2) => f1.Order.CompareTo(f2.Order));

            var script = "<li class=\"dd-item\" data-id=\"" + FatherID + "\"><div class=\"dd-handle\"><i class=\"" + function.CssIcon + "\" style=\"margin-right:7px\"></i>" + function.FunctionName + "</div>";

            if (listChirl.Count <= 0)
            {
                script += "</li>";
                return script;
            }
            script += "<ol class=\"dd-list\">";
            foreach (var t in listChirl)
            {
                script += GetChildFunction(t.FunctionID, ListFunction);
            }
            script += "</ol>";
            script += "</li>";
            return script;
        }

        [AllowPermission("ManagerFunction", UserPermission.IsInsert, UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public JsonResult SaveDataFunction(Functions function)
        {
            var responseData = new ResponseData();
            var UserName = IdentityHelper.Username;
            if (string.IsNullOrEmpty(function.FunctionName))
            {
                responseData.ResponseCode = -100;
                responseData.Description = "Bạn chưa nhập tên chức năng";
                return Json(responseData);
            }
            function.Url = string.IsNullOrEmpty(function.Url) ? string.Empty : function.Url;
            try
            {
                var result = functionsDAO.InsertUpdateFunction(function);
                responseData.ResponseCode = result;
                if (result > 0)
                {
                    string Description = "";
                    if (function.FunctionID > 0)
                    {
                        responseData.Description = "Tài khoản : " + UserName + " Cập nhật";
                        Description = "cập nhật chức năng :" + function.FunctionName + " (Hệ Thống)";
                    }
                    else
                    {
                        responseData.Description = "Tài khoản : " + UserName + " Thêm mới";
                        Description = "thêm mới chức năng :" + function.FunctionName + " (Hệ Thống)";
                    }
                    //Ghi log

                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = Description,
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                else switch (result)
                    {
                        case -70: responseData.Description = "Tên chức năng đã tồn tại"; break;
                        case -71: responseData.Description = "Đường dẫn đã tồn tại"; break;
                        case -99: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                        default: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                    }
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [AllowPermission("ManagerFunction", UserPermission.IsInsert, UserPermission.IsUpdate)]
        [Authorize]
        [HttpPost]
        public JsonResult SaveOrderFunction(List<NestedOrder> listOrder)
        {
            var responseData = new ResponseData();
            if (!IdentityHelper.IsAuthenticated)
            {
                var url = IdentityHelper.RootUrl + "Account/FormLogin";
                var urlLogout = string.Format("{0}?act=out", url);
                Response.Redirect(urlLogout);
            }
            if (listOrder.Count <= 0)
            {
                responseData.ResponseCode = -100;
                responseData.Description = "không tồn tại danh sách chức năng sắp xếp mới";
                return Json(responseData);
            }

            try
            {
                foreach (var t in listOrder)
                {
                    functionsDAO.UpdateOrder(t.Id, t.FatherID, t.Order);
                }

                responseData.ResponseCode = 1;
                responseData.Description = "Sắp xếp Thành Công Chức Năng";
                //Ghi log

                usersLogDAO.InsertUsersLog(new UsersLog
                {
                    FunctionID = IdentityHelper.Permission.FunctionID,
                    FunctionName = IdentityHelper.Permission.FunctionName,
                    Description = "Sắp xếp chức năng (hệ thống)",
                    UserID = IdentityHelper.UserID,
                    ClientIP = IdentityHelper.ClientIP()
                });
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
            }
            return Json(responseData);
        }
        [AllowPermission("ManagerFunction", UserPermission.IsDelete)]
        [Authorize]
        [HttpPost]
        public JsonResult DeleteFunction(int id)
        {
            var responseData = new ResponseData();
            try
            {
                if (!IdentityHelper.IsAuthenticated)
                {
                    var url = IdentityHelper.RootUrl + "Account/FormLogin";
                    var urlLogout = string.Format("{0}?act=out", url);
                    Response.Redirect(urlLogout);
                }
                if (id > 0)
                {
                    var Function = functionsDAO.GetFunctionByFunctionID(id);
                    if (Function == null)
                    {
                        responseData.ResponseCode = -102;
                        responseData.Description = "chức năng xóa không tồn tại !";
                        return Json(responseData);
                    }
                    var result = functionsDAO.DelleteFunction(id);
                    responseData.ResponseCode = result;
                    if (result > 0)
                    {
                        responseData.Description = "Xóa chức năng Thành Công";
                        //Ghi log
                        usersLogDAO.InsertUsersLog(new UsersLog
                        {
                            FunctionID = IdentityHelper.Permission.FunctionID,
                            FunctionName = IdentityHelper.Permission.FunctionName,
                            Description = "Xóa chức năng " + Function.FunctionName + " (Hệ thống)",
                            UserID = IdentityHelper.UserID,
                            ClientIP = IdentityHelper.ClientIP()
                        });
                    }
                    else switch (result)
                        {
                            case -24: responseData.Description = "Chức năng đang trong trạng thái hoạt động. Hãy tắt trạng thái hoạt động của hệ thống trước khi xóa !"; break;
                            case -25: responseData.Description = "Chức năng không tồn tại trong hệ thống"; break;
                            case -99: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                            default: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                        }
                    return Json(responseData);
                }
                responseData.ResponseCode = -100;
                responseData.Description = "Không xác định chức năng cần xóa";
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        #region Quản trị người dùng
        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public IActionResult ManagerUser()
        {
            return View();
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public IActionResult ListUsers(int? isActive)
        {
            var data = new List<Users>();
            int IsActive = isActive == null ? -1 : (int)isActive;
            if (IdentityHelper.IsAdministrator)
            {
                data = usersDAO.GetListUsers("", IsActive, -1);
            }
            else
            {
                var m_user = usersDAO.SelectByUserID(IdentityHelper.UserID);
                data.Add(m_user);
            }
            return PartialView("ListUsers", data);
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public IActionResult GetUserInfo(int id = 0)
        {
            var data = usersDAO.SelectByUserID(id);
            data.Password = "";
            return Json(data);
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public IActionResult GetGrantUserInfo(int id)
        {
            var userValidate = new UserValidation();
            var UserID = IdentityHelper.UserID;
            bool IsAdministrator = IdentityHelper.IsAdministrator;
            ViewBag.IsAdmin = IsAdministrator;

            var Permission = IdentityHelper.Permission;
            if (Permission == null)
            {
                return Redirect(IdentityHelper.RootUrl + "Home/ErrorPermission");
            }
            var listFunction = new List<FunctionsGrant>();
            var _ListFunction = new List<Functions>();
            var listtree = new List<TreeDataFunction>();
            var userGrant = usersDAO.SelectByUserID(id);
            ViewBag.User = userGrant.Username + " (" + userGrant.FullName + ")";
            ViewBag.IsAdmin = IsAdministrator ? 1 : 0;
            ViewBag.UserId = id;
            int FunctionSystem = 1;
            //Lấy quyền hiện tại của người cần cấp
            var userfunction = userRoleDAO.UserFunction_GetByUserID(id);
            if (IsAdministrator)
            {
                _ListFunction = functionsDAO.SelectAllFunctionID(-1, string.Empty, -1, -1);
                foreach (var f in _ListFunction)
                {
                    listFunction.Add(new FunctionsGrant
                    {
                        FunctionID = f.FunctionID,
                        ParentID = f.ParentID,
                        FunctionName = f.FunctionName,
                        FatherName = f.FatherName,
                        IsReport = f.IsReport,
                        CssIcon = f.CssIcon
                    });
                }
            }
            //Là user mod -> lọc tất cả các chức năng báo cáo của mod 
            else if (Permission.IsGrant)
            {
                var checkMod = userfunction.FindAll(uf => uf.IsGrant == true);
                if (checkMod.Count > 0)
                {
                    return View(listtree);
                }
                var userMod = usersDAO.SelectByUserID(UserID);

                //Lấy danh sách chức năng mà user có quyền mod
                var lst = functionsDAO.GetListFunctionByUserID(UserID, 1);
                foreach (var f in lst)
                {
                    if (f.FunctionID != FunctionSystem && f.ParentID != FunctionSystem)
                        listFunction.Add(new FunctionsGrant
                        {
                            FunctionID = f.FunctionID,
                            ParentID = f.ParentID,
                            FunctionName = f.FunctionName,
                            FatherName = f.FatherName,
                            IsReport = f.IsReport,
                            CssIcon = f.CssIcon
                        });
                }
            }

            if (listFunction != null && listFunction.Count > 0)
            {
                var level0 = new List<FunctionsGrant>();
                level0 = listFunction.FindAll(c => c.ParentID == 0);
                foreach (var t in level0)
                {
                    var data = new TreeDataFunction
                    {
                        FunctionID = t.FunctionID,
                        FunctionName = t.FunctionName,
                        CssIcon = t.CssIcon,
                        ParentID = t.ParentID,
                        IsReport = t.IsReport,
                        IsView = false
                    };
                    if (userfunction != null && userfunction.Count > 0)
                    {
                        var fct = userfunction.Find(uf => uf.FunctionID == t.FunctionID);
                        if (fct != null)
                        {
                            data.IsView = true;
                            data.IsInsert = fct.IsInsert;
                            data.IsUpdate = fct.IsUpdate;
                            data.IsDelete = fct.IsDelete;
                            data.IsGrant = fct.IsGrant;
                        }
                    }
                    listtree.Add(data);
                    var chils = this.GetListTreeFunction(t.FunctionID, listFunction, userfunction);
                    data.Childrent = chils;
                }
            }
            ViewBag.Permission = Permission;
            return PartialView("GetGrantUserInfo", listtree);
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public IActionResult ListUserFunction(int FunctionID)
        {
            var userValidate = new UserValidation();
            var ListUserFunction = new List<UserFunction>();
            var ListUserRole = new List<UserFunction>();
            var UserID = IdentityHelper.UserID;

            var m_function = functionsDAO.GetFunctionByFunctionID(FunctionID);
            if (m_function == null || m_function.FunctionID <= 0)
                return PartialView(ListUserFunction);
            int IsGrant = 2; //Lấy toàn bộ User có quyền
                             //Lấy tất cả User đang hoạt động -> chỉ phân quyền cho User đang hoạt động
            var ListAllUser = usersDAO.GetListUsers(string.Empty, 1, -1);
            //Lọc những tk không phải là admin
            var ListUserFilter = ListAllUser.FindAll(us => us.IsAdministrator == false);
            //Lấy tất cả User có quyền tương ứng vs chức năng hiện tại
            ListUserRole = userRoleDAO.GetListUser_ByRoleFunctionID(FunctionID, IsGrant);

            foreach (var us in ListUserFilter)
            {
                var m_userfunction = new UserFunction
                {
                    UserID = us.UserID,
                    UserName = us.Username,
                    FunctionID = FunctionID,
                    FunctionName = m_function.FunctionName
                };
                //Tìm user có quyền
                var findUser = ListUserRole.Find(ur => ur.UserID == us.UserID);
                if (findUser != null && findUser.UserID > 0)
                {
                    m_userfunction.IsRead = true; //xác định có quyền
                    m_userfunction.IsGrant = findUser.IsGrant;
                    m_userfunction.IsInsert = findUser.IsInsert;
                    m_userfunction.IsUpdate = findUser.IsUpdate;
                    m_userfunction.IsDelete = findUser.IsDelete;
                }
                ListUserFunction.Add(m_userfunction);
            }
            return PartialView(ListUserFunction);
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsInsert, UserPermission.IsUpdate)]
        [HttpPost]
        public JsonResult SaveGrantForListUser([FromBody] UserFunction[] listUserFunction)
        {
            var responseData = new ResponseData();
            var m_permission = new UserFunction();
            var UserID = IdentityHelper.UserID;

            try
            {

                if (listUserFunction == null || listUserFunction.Length == 0)
                {
                    responseData.ResponseCode = -7001;
                    responseData.Description = "Bạn chưa chọn quyền cho user";
                    return Json(responseData);
                }

                var m_function = functionsDAO.GetFunctionByFunctionID(listUserFunction[0].FunctionID);
                if (m_function == null || m_function.FunctionID <= 0)
                {
                    responseData.ResponseCode = -7002;
                    responseData.Description = "Chức năng phân quyền ko tồn tại!";
                    return Json(responseData);
                }
                string ListRole = string.Empty;

                foreach (var userfunction in listUserFunction)
                {
                    if (userfunction.IsRead)
                        ListRole += userfunction.UserID + "," + userfunction.IsInsert + "," + userfunction.IsUpdate + "," + userfunction.IsDelete + ";";
                    else
                    {
                        userRoleDAO.UserFunctionDelete(userfunction.UserID, userfunction.FunctionID);
                    }
                }
                if (string.IsNullOrEmpty(ListRole))
                {
                    responseData.ResponseCode = 1;
                    responseData.Description = "Phân quyền thành công";
                    return Json(responseData);
                }

                if (!string.IsNullOrEmpty(ListRole))
                {
                    ListRole = ListRole.Substring(0, ListRole.Length - 1);
                }
                var Result = userRoleDAO.UserFunctionInsertListByFunctionID(listUserFunction[0].FunctionID, ListRole, UserID);
                if (Result > 0)
                {
                    responseData.Description = "Phân quyền Thành Công";
                    //Ghi log
                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = "phân quyền chức năng " + m_function.FunctionName + " với danh sách TK (" + ListRole + ")",
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                else if (Result == -101)
                    responseData.Description = "Chức năng không tồn tại";
                else if (Result == -600)
                    responseData.Description = "Tham số truyền vào không hợp lệ";
                else
                    responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau !";

                responseData.ResponseCode = Result;

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsRead)]
        public List<TreeDataFunction> GetListTreeFunction(int parentId, List<FunctionsGrant> roots, List<UserFunction> lt1)
        {
            var tmp = new List<TreeDataFunction>();
            var levesub = roots.FindAll(c => c.ParentID == parentId);
            if (levesub.Count <= 0) return tmp;
            foreach (var t in levesub)
            {
                var data = new TreeDataFunction
                {
                    FunctionID = t.FunctionID,
                    ParentID = t.ParentID,
                    FunctionName = t.FunctionName,
                    CssIcon = t.CssIcon,
                    IsReport = t.IsReport,
                    IsView = false
                };
                if (lt1 != null && lt1.Count > 0)
                {
                    var fct = lt1.Find(uf => uf.FunctionID == t.FunctionID);
                    if (fct != null)
                    {
                        data.IsView = true;
                        data.IsInsert = fct.IsInsert;
                        data.IsUpdate = fct.IsUpdate;
                        data.IsDelete = fct.IsDelete;
                        data.IsGrant = fct.IsGrant;
                    }
                }
                tmp.Add(data);
                var childrens = GetListTreeFunction(t.FunctionID, roots, lt1);
                data.Childrent = childrens;
            }

            return tmp;
        }


        [Authorize]
        [AllowPermission("ManagerUser")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SaveDataUser(Users users, string? ConfirmPassword = null)
        {
            var responseData = new ResponseData();
            var UserName = IdentityHelper.Username;

            try
            {
                // The shared add/edit endpoint requires the permission for the requested operation.
                var requiredPermission = users.UserID > 0 ? nameof(UserFunction.IsUpdate) : nameof(UserFunction.IsInsert);
                var permission = IdentityHelper.Permission;
                if (!string.Equals(permission.ActionName, "ManagerUser", StringComparison.Ordinal) ||
                    !AllowPermissionFilter.HasPermissionAllowed(permission, new[] { requiredPermission }))
                {
                    responseData.ResponseCode = -403;
                    responseData.Description = users.UserID > 0 ? "Bạn không có quyền sửa người dùng" : "Bạn không có quyền thêm người dùng";
                    return Json(responseData);
                }

                if (string.IsNullOrEmpty(users.Username))
                {
                    responseData.ResponseCode = -6001;
                    responseData.Description = "Bạn chưa nhập tên tài khoản";
                    return Json(responseData);
                }
                if (string.IsNullOrEmpty(users.Email) || !users.Email.Contains("@"))
                {
                    responseData.ResponseCode = -6002;
                    responseData.Description = "Email chưa nhập hoặc sai định dạng";
                    return Json(responseData);
                }
                users.FullName = string.IsNullOrEmpty(users.FullName) ? string.Empty : users.FullName;
                if (users.UserID <= 0 || !string.IsNullOrEmpty(users.Password) || !string.IsNullOrEmpty(ConfirmPassword))
                {
                    if (!ContentSecurity.IsStrongPassword(users.Password))
                    {
                        return Json(new ResponseData { ResponseCode = -6001, Description = ContentSecurity.PasswordMessage });
                    }
                    if (!string.Equals(users.Password, ConfirmPassword, StringComparison.Ordinal))
                    {
                        return Json(new ResponseData { ResponseCode = -6003, Description = "Mật khẩu xác nhận không khớp" });
                    }
                    users.Password = Encrypt.MD5(users.Password);
                }

                users.CreatedUser = UserName;
                var result = usersDAO.UpdateUsers(users);
                responseData.ResponseCode = result;
                if (result > 0)
                {
                    responseData.Description = users.UserID > 0 ? "Cập nhật Thành Công" : "Thêm mới Thành Công";
                    //Ghi log
                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = permission.FunctionID,
                        FunctionName = permission.FunctionName,
                        Description = responseData.Description + " tài khoản " + users.Username,
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                else switch (result)
                    {
                        case -51: responseData.Description = "Tài khoản đã tồn tại"; break;
                        case -52: responseData.Description = "Email đã tồn tại"; break;
                        case -600: responseData.Description = "Tham số truyền vào không hợp lệ"; break;
                        default: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                    }
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsInsert, UserPermission.IsUpdate)]
        [HttpPost]
        public JsonResult SaveGrantUser(List<AddGrantFunction> ListAddGrant, List<DeleteGrantFunction> ListDelGrant, int UserId)
        {
            var responseData = new ResponseData();
            var UserID = IdentityHelper.UserID;

            bool IsAdministrator = IdentityHelper.IsAdministrator;
            var Permission = IdentityHelper.Permission;

            try
            {
                var Result = -99;
                var m_user = usersDAO.SelectByUserID(UserId);
                if (m_user == null || m_user.UserID <= 0)
                {
                    responseData.ResponseCode = -102;
                    responseData.Description = "Tài khoản phân quyền không tồn tại";
                    return Json(responseData);
                }
                string ListRole = string.Empty;
                string ListDel = string.Empty;
                if (ListDelGrant != null && ListDelGrant.Count > 0)
                {
                    foreach (var Grant in ListDelGrant)
                    {
                        ListDel += Grant.FunctionId + ",";
                    }
                }
                if (ListAddGrant != null && ListAddGrant.Count > 0)
                {
                    foreach (var Grant in ListAddGrant)
                    {
                        ListRole += Grant.FunctionId + "," + Grant.IsGrant + ',' + Grant.IsInsert + "," + Grant.IsUpdate + "," + Grant.IsDelete + ";";
                    }
                }

                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    // Local matrix flags describe the target. The caller's admin flag must never elevate it.
                    var matrix = new List<UserFunction>();
                    foreach (var grant in ListAddGrant ?? new List<AddGrantFunction>())
                    {
                        matrix.Add(new UserFunction
                        {
                            FunctionID = grant.FunctionId,
                            IsGrant = grant.IsGrant,
                            IsRead = grant.IsGrant,
                            IsInsert = grant.IsInsert,
                            IsUpdate = grant.IsUpdate,
                            IsDelete = grant.IsDelete
                        });
                    }
                    foreach (var grant in ListDelGrant ?? new List<DeleteGrantFunction>())
                    {
                        matrix.Add(new UserFunction
                        {
                            FunctionID = grant.FunctionId,
                            IsGrant = false,
                            IsRead = false,
                            IsInsert = false,
                            IsUpdate = false,
                            IsDelete = false
                        });
                    }
                    Result = matrix.Count == 0
                        ? userRoleDAO.UserFunctionDeleteAll(UserId)
                        : userRoleDAO.UserFunctionSaveMatrix(UserId, matrix);
                }
                else if (!string.IsNullOrEmpty(ListRole))
                {
                    if (!IsAdministrator && Permission.IsGrant)
                    {
                        if (!string.IsNullOrEmpty(ListDel))
                        {
                            ListDel = ListDel.Substring(0, ListDel.Length - 1);
                            Result = userRoleDAO.UserFunctionDeleteList(UserId, ListDel);
                        }
                    }
                    ListRole = ListRole.Substring(0, ListRole.Length - 1);
                    Result = userRoleDAO.UserFunctionInsertList(UserId, ListRole, UserID, IsAdministrator);
                }
                else
                {
                    if (!IsAdministrator && Permission.IsGrant)
                    {
                        if (!string.IsNullOrEmpty(ListDel))
                        {
                            ListDel = ListDel.Substring(0, ListDel.Length - 1);
                            Result = userRoleDAO.UserFunctionDeleteList(UserId, ListDel);
                        }
                    }
                    else if (IsAdministrator)
                    {
                        Result = userRoleDAO.UserFunctionDeleteAll(UserId);
                    }
                }

                if (Result > 0)
                {
                    var role = string.Empty;
                    if (!string.IsNullOrEmpty(ListRole))
                    {
                        responseData.Description = "Phân quyền Thành Công";
                        role = ListRole;
                    }
                    else
                    {
                        responseData.Description = "Xóa quyền Thành Công";
                        role = ListDel;
                    }

                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = responseData.Description + " tài khoản : " + m_user.Username,
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                else switch (Result)
                    {
                        case -50:
                            responseData.Description = "Tài khoản không tồn tại";
                            break;
                        case -600:
                            responseData.Description = "Tham số truyền vào không hợp lệ";
                            break;
                        default:
                            responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                            break;
                    }
                responseData.ResponseCode = Result;

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsDelete)]
        [HttpPost]
        public JsonResult DeleteUser(int id)
        {
            var responseData = new ResponseData();
            var UserID = IdentityHelper.UserID;
            bool IsAdministrator = IdentityHelper.IsAdministrator;

            try
            {
                if (id > 0)
                {
                    if (id == 14 && !Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                    {
                        responseData.ResponseCode = -103;
                        responseData.Description = "Bạn không đủ quyền để xóa tài khoản này";
                        return Json(responseData);
                    }
                    var m_user = usersDAO.SelectByUserID(id);
                    if (m_user == null || m_user.UserID <= 0)
                    {
                        responseData.ResponseCode = -101;
                        responseData.Description = "Không tồn tại tài khoản cần xóa";
                        return Json(responseData);
                    }
                    var result = usersDAO.DelleteUsers(id);
                    if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                    {
                        responseData.ResponseCode = result;
                    }
                    if (result > 0)
                    {
                        responseData.Description = "Xóa user Thành Công";
                        //Ghi log
                        usersLogDAO.InsertUsersLog(new UsersLog
                        {
                            FunctionID = 9999,
                            FunctionName = "Xóa user",
                            Description = "Xóa thành công tài khoản " + m_user.Username,
                            UserID = IdentityHelper.UserID,
                            ClientIP = IdentityHelper.ClientIP()
                        });
                    }
                    else switch (result)
                        {
                            case -50: responseData.Description = "Tài Khoản không tồn tại"; break;
                            case -99: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                            default: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                        }
                    return Json(responseData);
                }
                responseData.ResponseCode = -100;
                responseData.Description = "Không xác định user cần xóa";
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [Authorize]
        [AllowPermission("ManagerUser", UserPermission.IsInsert, UserPermission.IsUpdate)]
        [HttpPost]
        public JsonResult UpdateActiveUser(int id)
        {
            var responseData = new ResponseData();
            var UserID = IdentityHelper.UserID;
            bool IsAdministrator = IdentityHelper.IsAdministrator;
            try
            {
                if (id >= 0)
                {
                    var m_user = usersDAO.SelectByUserID(id);
                    if (m_user == null || m_user.UserID <= 0)
                    {
                        responseData.ResponseCode = -101;
                        responseData.Description = "Không tồn tại tài khoản cần xóa";
                        return Json(responseData);
                    }
                    var result = usersDAO.UpdateActiveUser(id);
                    if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                    {
                        responseData.ResponseCode = result;
                    }
                    if (result > 0)
                    {
                        //Ghi log
                        usersLogDAO.InsertUsersLog(new UsersLog
                        {
                            FunctionID = IdentityHelper.Permission.FunctionID,
                            FunctionName = IdentityHelper.Permission.FunctionName,
                            Description = "Cập nhật trạng thái tài khoản " + m_user.Username + " (Hệ Thống)",
                            UserID = IdentityHelper.UserID,
                            ClientIP = IdentityHelper.ClientIP()
                        });
                        responseData.Description = "Cập nhật trạng thái Thành Công";
                    }
                    else switch (result)
                        {
                            case -50: responseData.Description = "Tài Khoản không tồn tại"; break;
                            case -99: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                            default: responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau"; break;
                        }
                    return Json(responseData);
                }
                responseData.ResponseCode = -100;
                responseData.Description = "Không xác định user cần active";
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }
        #endregion

        // List, export and delete must agree on the same inclusive local time range.
        private static bool TryGetLogDateRange(string? from, string? to, bool allowDefault, out DateTime fromDate, out DateTime toDate)
        {
            toDate = DateTime.Now;
            fromDate = toDate.AddDays(-1);
            if (allowDefault && from == null && to == null)
            {
                return true;
            }
            var formats = new[] { "dd/MM/yyyy HH:mm:ss", "d/M/yyyy HH:mm:ss" };
            if (!DateTime.TryParseExact(from, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out fromDate))
            {
                return false;
            }
            if (!DateTime.TryParseExact(to, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out toDate))
            {
                return false;
            }
            return fromDate <= toDate;
        }

        [Authorize]
        [HttpGet]
        [AllowPermission("ManagerUserLog", UserPermission.IsRead)]
        public IActionResult ExportUserLog(string FromDate, string ToDate, int FunctionId, int UserId)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            if (!TryGetLogDateRange(FromDate, ToDate, false, out var fromDate, out var toDate))
            {
                return BadRequest("Khoảng thời gian không hợp lệ.");
            }
            var logs = usersLogDAO.GetListUsersLog(fromDate, toDate, UserId, FunctionId);
            // The current DAO contract caps a page at 100000; never present a capped export as complete.
            if (logs.Count >= 100000)
            {
                return BadRequest("Có quá nhiều nhật ký. Vui lòng thu hẹp bộ lọc.");
            }
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("NhatKyNguoiDung");
            var headers = new[] { "Thời gian", "UserID", "Username", "Họ tên", "Tên chức năng", "Mô tả", "ClientIP" };
            for (var index = 0; index < headers.Length; index++)
            {
                sheet.Cell(1, index + 1).Value = headers[index];
            }
            for (var index = 0; index < logs.Count; index++)
            {
                var log = logs[index];
                var row = index + 2;
                sheet.Cell(row, 1).Value = log.CreatedTime;
                sheet.Cell(row, 1).Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
                sheet.Cell(row, 2).Value = log.UserID;
                sheet.Cell(row, 3).Value = log.Username ?? string.Empty;
                sheet.Cell(row, 4).Value = log.Fullname ?? string.Empty;
                sheet.Cell(row, 5).Value = log.FunctionName ?? string.Empty;
                sheet.Cell(row, 6).Value = log.Description ?? string.Empty;
                sheet.Cell(row, 7).Value = log.ClientIP ?? string.Empty;
            }
            sheet.Row(1).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().Width = 24;
            sheet.Column(6).Width = 70;
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "NhatKyNguoiDung.xlsx");
        }

        [Authorize]
        [HttpGet]
        [AllowPermission("ManagerErrorLog", UserPermission.IsRead)]
        public IActionResult ExportErrorLog(string FromDate, string ToDate)
        {
            if (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                return NotFound();
            }
            if (!TryGetLogDateRange(FromDate, ToDate, false, out var fromDate, out var toDate))
            {
                return BadRequest("Khoảng thời gian không hợp lệ.");
            }
            var logs = errorLogDAO.GetErrorLog(fromDate, toDate, 1, 100000);
            if (logs.Count >= 100000)
            {
                return BadRequest("Có quá nhiều nhật ký. Vui lòng thu hẹp bộ lọc.");
            }
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("NhatKyLoi");
            var headers = new[] { "ErrorTime", "UserName", "ErrorCode", "ErrorState", "ErrorProcedure", "ErrorLine", "ErrorMessage" };
            for (var index = 0; index < headers.Length; index++)
            {
                sheet.Cell(1, index + 1).Value = headers[index];
            }
            for (var index = 0; index < logs.Count; index++)
            {
                var log = logs[index];
                var row = index + 2;
                sheet.Cell(row, 1).Value = log.ErrorTime;
                sheet.Cell(row, 1).Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
                sheet.Cell(row, 2).Value = log.UserName ?? string.Empty;
                sheet.Cell(row, 3).Value = log.ErrorCode;
                sheet.Cell(row, 4).Value = log.ErrorState;
                sheet.Cell(row, 5).Value = log.ErrorProcedure ?? string.Empty;
                sheet.Cell(row, 6).Value = log.ErrorLine;
                sheet.Cell(row, 7).Value = log.ErrorMessage ?? string.Empty;
            }
            sheet.Row(1).Style.Font.Bold = true;
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().Width = 24;
            sheet.Column(7).Width = 70;
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "NhatKyLoi.xlsx");
        }

        #region Quản trị Log người dùng
        [Authorize]
        [AllowPermission("ManagerUserLog", UserPermission.IsRead)]
        public ActionResult ManagerUserLog()
        {
            var listFunction = new List<Functions>();
            var listUser = new List<Users>();
            listFunction = functionsDAO.SelectAllFunctionID(-1, "", -1, -1);
            listFunction = listFunction.FindAll(lf => lf.ActionName != "" && lf.ActionName != null);
            listUser = usersDAO.GetAllUserByStatus(-1);
            ViewBag.ListUser = listUser;
            ViewBag.ListFunction = listFunction;
            return View();
        }
        [Authorize]
        [AllowPermission("ManagerUserLog", UserPermission.IsRead)]
        public ActionResult ListUserLog(string FromDate, string ToDate, int FunctionId, int UserId)
        {
            List<UsersLog> data = new List<UsersLog>();
            var toDate = DateTime.Now;
            var fromDate = toDate.AddDays(-1);
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                if (!TryGetLogDateRange(FromDate, ToDate, true, out fromDate, out toDate))
                {
                    return BadRequest("Khoảng thời gian không hợp lệ.");
                }
            }
            else if (FromDate != null && ToDate != null)
            {
                fromDate = DateTime.ParseExact(FromDate, "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                toDate = DateTime.ParseExact(ToDate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            }
            if (fromDate.CompareTo(toDate) > 0)
            {
                return PartialView(data);
            }
            data = usersLogDAO.GetListUsersLog(fromDate, toDate, UserId, FunctionId);
            return PartialView(data);

        }
        [Authorize]
        [AllowPermission("ManagerUserLog", UserPermission.IsDelete)]
        [HttpPost]
        public JsonResult DelDataUserLog(string fromdate, string todate, int FunctionId, int UserId)
        {
            var responseData = new ResponseData();
            var userValidate = new UserValidation();
            var Permission = IdentityHelper.Permission;
            try
            {
                if (string.IsNullOrEmpty(fromdate) || string.IsNullOrEmpty(todate))
                {
                    responseData.ResponseCode = -600;
                    responseData.Description = "dữ liệu đầu vào không hợp lệ";
                    return Json(responseData);
                }

                DateTime FromDate;
                DateTime ToDate;
                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    if (!TryGetLogDateRange(fromdate, todate, false, out FromDate, out ToDate))
                    {
                        responseData.ResponseCode = -600;
                        responseData.Description = "dữ liệu đầu vào không hợp lệ";
                        return Json(responseData);
                    }
                }
                else
                {
                    FromDate = DateTime.ParseExact(fromdate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                    ToDate = DateTime.ParseExact(todate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                }

                if (DateTime.Compare(FromDate, ToDate) > 0)
                {
                    responseData.ResponseCode = -600;
                    responseData.Description = "dữ liệu đầu vào không hợp lệ";
                    return Json(responseData);
                }
                var hasLogPermission = Config.configuration.GetValue<bool>("Ticket:Local:Enabled")
                    ? Permission.ActionName == "ManagerUserLog"
                    : Permission.FunctionID == (int)Enums.FunctionId.UserLog;
                if (Permission.IsDelete && hasLogPermission)
                {
                    var status = usersLogDAO.DeleteUsersLog(FromDate, ToDate, UserId, FunctionId);
                    if (status > 0)
                    {
                        //Ghi log
                        usersLogDAO.InsertUsersLog(new UsersLog
                        {
                            FunctionID = IdentityHelper.Permission.FunctionID,
                            FunctionName = IdentityHelper.Permission.FunctionName,
                            Description = "Xóa LogUser :  " + fromdate + "-" + todate,
                            UserID = IdentityHelper.UserID,
                            ClientIP = IdentityHelper.ClientIP()
                        });
                        responseData.ResponseCode = 1;
                        responseData.Description = "Xóa thành công";
                        return Json(responseData);
                    }
                    else
                    {
                        responseData.ResponseCode = -2;
                        responseData.Description = "Đã có lỗi xảy ra trong quá trình xóa dữ liệu !";
                        return Json(responseData);
                    }
                }
                responseData.ResponseCode = -3;
                responseData.Description = "Không có quyền xóa";
                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thông đang bận !";
                return Json(responseData);
            }

        }
        #endregion

        #region Quản trị Lỗi Hệ Thống
        [Authorize]
        [AllowPermission("ManagerErrorLog", UserPermission.IsRead)]
        public ActionResult ManagerErrorLog()
        {
            ViewBag.CanDeleteLogs = IdentityHelper.Permission.IsDelete
                && (!Config.configuration.GetValue<bool>("Ticket:Local:Enabled")
                    || usersDAO.SelectByUserID(IdentityHelper.UserID)?.IsAdministrator == true);
            return View();
        }
        [Authorize]
        [AllowPermission("ManagerErrorLog", UserPermission.IsRead)]

        public ActionResult ListErrorLog(string FromDate, string ToDate)
        {
            List<ErrorLog> data = new List<ErrorLog>();

            var toDate = DateTime.Now;
            var fromDate = toDate.AddDays(-1);
            if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
            {
                if (!TryGetLogDateRange(FromDate, ToDate, true, out fromDate, out toDate))
                {
                    return BadRequest("Khoảng thời gian không hợp lệ.");
                }
            }
            else if (FromDate != null && ToDate != null)
            {
                fromDate = DateTime.ParseExact(FromDate, "dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                toDate = DateTime.ParseExact(ToDate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            }
            data = errorLogDAO.GetErrorLog(fromDate, toDate, 1, 100000);
            return PartialView(data);

        }

        [Authorize]
        [AllowPermission("ManagerErrorLog", UserPermission.IsDelete)]
        [HttpPost]
        public JsonResult DelDataErrorLog(string fromdate, string todate)
        {
            var responseData = new ResponseData();
            try
            {
                if (string.IsNullOrEmpty(fromdate) || string.IsNullOrEmpty(todate))
                {
                    responseData.ResponseCode = -600;
                    responseData.Description = "dữ liệu đầu vào không hợp lệ";
                    return Json(responseData);
                }

                DateTime FromDate;
                DateTime ToDate;
                if (Config.configuration.GetValue<bool>("Ticket:Local:Enabled"))
                {
                    if (!TryGetLogDateRange(fromdate, todate, false, out FromDate, out ToDate))
                    {
                        responseData.ResponseCode = -600;
                        responseData.Description = "dữ liệu đầu vào không hợp lệ";
                        return Json(responseData);
                    }
                }
                else
                {
                    FromDate = DateTime.ParseExact(fromdate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                    ToDate = DateTime.ParseExact(todate, "d/M/yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                }

                if (DateTime.Compare(FromDate, ToDate) > 0)
                {
                    responseData.ResponseCode = -600;
                    responseData.Description = "dữ liệu đầu vào không hợp lệ";
                    return Json(responseData);
                }
                var status = errorLogDAO.Delete(FromDate, ToDate);
                if (status >= 0)
                {
                    //Ghi log
                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = IdentityHelper.Permission.FunctionID,
                        FunctionName = IdentityHelper.Permission.FunctionName,
                        Description = "Xóa Log Lỗi hệ thống :  " + fromdate + "-" + todate,//Convert.ToInt32(e.CommandArgument),//txtFolderName.Text,
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                    responseData.ResponseCode = 1;
                    responseData.Description = "Xóa thành công";
                    return Json(responseData);
                }
                else
                {
                    responseData.ResponseCode = -2;
                    responseData.Description = "Đã có lỗi xảy ra trong quá trình xóa dữ liệu !";
                    return Json(responseData);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thông đang bận !";
                return Json(responseData);
            }

        }
        #endregion

        [Authorize]
        public ActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public JsonResult ChangePass(string PasswordOld, string PasswordNew)
        {
            var responseData = new ResponseData();
            var userValidate = new UserValidation();
            try
            {
                if (!IdentityHelper.IsAuthenticated)
                {
                    var url = IdentityHelper.RootUrl + "Account/FormLogin";
                    var urlLogout = string.Format("{0}?act=out", url);
                    Response.Redirect(urlLogout);

                    responseData.ResponseCode = -7001;
                    responseData.Description = "Hãy đăng nhập hệ thống để sử dụng chức năng này";
                    return Json(responseData);
                }

                if (string.IsNullOrEmpty(PasswordOld) || string.IsNullOrEmpty(PasswordNew))
                {
                    responseData.ResponseCode = -7002;
                    responseData.Description = "Mật khẩu cũ và mật khẩu mới không được phép bỏ trống";
                    return Json(responseData);
                }
                if (string.CompareOrdinal(PasswordOld, PasswordNew) == 0)
                {
                    responseData.ResponseCode = -7003;
                    responseData.Description = "Mật khẩu cũ và mật khẩu mới không được phép trùng nhau";
                    return Json(responseData);
                }
                if (PasswordNew.Length < 6 || PasswordNew.Length > 12)
                {
                    responseData.ResponseCode = -7002;
                    responseData.Description = "Mật khẩu mới phải từ 6 đến 12 ký tự";
                    return Json(responseData);
                }
                PasswordOld = Encrypt.MD5(PasswordOld);
                PasswordNew = Encrypt.MD5(PasswordNew);
                var Result = usersDAO.ChangePassword(IdentityHelper.Username, PasswordOld, PasswordNew);
                if (Result > 0)
                {
                    responseData.Description = "Đổi mật khẩu thành công";
                    usersLogDAO.InsertUsersLog(new UsersLog
                    {
                        FunctionID = 999,
                        FunctionName = "Đổi mật khẩu",
                        Description = responseData.Description,
                        UserID = IdentityHelper.UserID,
                        ClientIP = IdentityHelper.ClientIP()
                    });
                }
                else
                {
                    switch (Result)
                    {
                        case -1:
                            responseData.Description = "Tài khoản không tồn tại";
                            break;
                        case -2:
                            responseData.Description = "Tài khoản bị block";
                            break;
                        case -3:
                            responseData.Description = "Mật khẩu cũ không đúng";
                            break;
                        case -409:
                            responseData.Description = "Tên đăng nhập đã tồn tại trong hệ thống";
                            break;
                        case -600:
                            responseData.Description = "Tham số truyền vào không hợp lệ";
                            break;
                        default:
                            responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                            break;
                    }
                }

                responseData.ResponseCode = Result;

                return Json(responseData);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.ResponseCode = -99;
                responseData.Description = "Hệ thống đang bận. Vui lòng quay lại sau";
                return Json(responseData);
            }
        }

        [Route("forbidden")]
        public ActionResult ErrorPermission()
        {
            return View();
        }
        [Route("not-found")]
        public IActionResult NotFound404()
        {
            return View();
        }

        [Route("error")]
        public IActionResult Error500()
        {
            return View();
        }

        #region Private
        public List<string> GetAllIconClasses()
        {
            var iconList = new List<string>();

            // 1. Xác định đường dẫn file trong wwwroot
            string filePath = Path.Combine(_env.WebRootPath, "json/icons.json");

            if (!System.IO.File.Exists(filePath))
            {
                // Trả về list trống hoặc log lỗi nếu không tìm thấy file
                return iconList;
            }

            try
            {
                // 2. Đọc file
                string jsonString = System.IO.File.ReadAllText(filePath);

                // 3. Parse JSON bằng JsonDocument (hiệu năng cao cho file lớn)
                using JsonDocument doc = JsonDocument.Parse(jsonString);
                JsonElement root = doc.RootElement;

                // Mapping prefix cho FA v5
                var styleMap = new Dictionary<string, string>
                {
                    { "solid", "fas" },
                    { "regular", "far" },
                    { "brands", "fab" },
                };

                // 4. Duyệt qua từng icon
                foreach (JsonProperty iconProperty in root.EnumerateObject())
                {
                    string iconName = iconProperty.Name; // VD: "user-tie"
                    JsonElement iconData = iconProperty.Value;

                    if (iconData.TryGetProperty("styles", out JsonElement stylesElement))
                    {
                        foreach (JsonElement style in stylesElement.EnumerateArray())
                        {
                            string styleName = style.GetString() ?? "";
                            if (styleMap.TryGetValue(styleName, out string? prefix))
                            {
                                // Format chuẩn: "fas fa-user-tie"
                                iconList.Add($"{prefix} fa-{iconName}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Xử lý lỗi parse JSON nếu cần
                Console.WriteLine($"Lỗi đọc file icons: {ex.Message}");
            }

            return iconList;
        }

        private List<ActionInfo> ListAllActions()
        {
            var actions = _actionProvider.ActionDescriptors.Items
                .Select(ad => new ActionInfo
                {
                    ControllerName = ad.RouteValues["controller"],
                    ActionName = ad.RouteValues["action"]
                })
                .OrderBy(a => a.ControllerName)
                .ToList();

            return actions;
        }
        #endregion
    }


}
