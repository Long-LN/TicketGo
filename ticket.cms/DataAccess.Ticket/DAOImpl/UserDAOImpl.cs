using DataAccess.Ticket.DAO;
using System.Linq;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using MySqlConnector;
using System.Data;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{
    public class UserDAOImpl : IUserDAO
    {
        private readonly IMySQLHelper dbHelper;
        private static bool IsLocal => Config.configuration.GetValue<bool>("Ticket:Local:Enabled");

        public UserDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            dbHelper = dBHelperFactory.GetOrAddDBHelper(
                "Ticket",
                ConnectionString.ResolveLocal("Ticket"));
        }

        public GetUserListResponse GetUserList(GetUserListRequest requestData)
        {
            var response = new GetUserListResponse();
            try
            {
                // NOTE: SP filter by UserStatus is unreliable. Fetch all and filter in C#.
                var spPageIndex = !IsLocal && requestData.UserStatus != -99 ? 1 : requestData.PageIndex;
                var spPageSize = !IsLocal && requestData.UserStatus != -99 ? 9999 : requestData.PageSize;
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_Keyword", requestData.Keyword)
                    .AddInput("p_UserStatus", IsLocal && requestData.UserStatus != -99 ? requestData.UserStatus.ToString(System.Globalization.CultureInfo.InvariantCulture) : (object)null)
                    .AddInput("p_FromDate", requestData.FromDate)
                    .AddInput("p_ToDate", requestData.ToDate)
                    .AddInput("p_PageIndex", spPageIndex)
                    .AddInput("p_PageSize", spPageSize)
                    .AddInput("p_LimitFilter", string.Empty)
                    .AddInput("p_ReturnResultSet", 1)
                    .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                var allUsers = dbHelper.GetListSP<UserDto>("CMS_SP_User_GetList", pars);
                if (!IsLocal && requestData.UserStatus != -99)
                {
                    allUsers = allUsers.Where(u => (u.UserStatus ?? 0) == requestData.UserStatus).ToList();
                }
                response.Users = allUsers;
                response.TotalRecords = !IsLocal && requestData.UserStatus != -99 ? allUsers.Count : pars.GetValue<int>("p_TotalRecords");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        public InsertUserResponse InsertUser(InsertUserRequest requestData)
        {
            var response = new InsertUserResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserCode", requestData.UserCode ?? string.Empty)
                .AddInput("p_Email", requestData.Email)
                .AddInput("p_Password", requestData.Password)
                .AddInput("p_Fullname", requestData.Fullname)
                .AddInput("p_Phone", requestData.Phone)
                .AddInput("p_DoB", requestData.DoB)
                .AddInput("p_Gender", IsLocal ? requestData.Gender switch { 0 => (byte?)2, 1 => (byte?)1, 2 => (byte?)3, _ => requestData.Gender } : requestData.Gender)
                .AddInput("p_MaxTicketPerOrder", requestData.MaxTicketPerOrder)
                .AddInput("p_CreatedBy", requestData.CreatedBy)
                .AddOutput("p_NewUserId", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            try
            {
                dbHelper.ExecuteNonQuerySP("CMS_SP_User_Insert", pars);
                response.NewUserId = pars.GetValue<int>("p_NewUserId");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }

            return response;
        }

        public BaseActionResponse UpdateUser(UpdateUserRequest requestData)
        {
            var response = new BaseActionResponse();
            try
            {
                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_UserId", requestData.UserId)
                    .AddInput("p_UserCode", requestData.UserCode ?? string.Empty)
                    .AddInput("p_Email", requestData.Email)
                    .AddInput("p_Fullname", requestData.Fullname)
                    .AddInput("p_Phone", requestData.Phone)
                    .AddInput("p_DoB", requestData.DoB)
                    .AddInput("p_Gender", IsLocal ? requestData.Gender switch { 0 => (byte?)2, 1 => (byte?)1, 2 => (byte?)3, _ => requestData.Gender } : requestData.Gender)
                    .AddInput("p_MaxTicketPerOrder", requestData.MaxTicketPerOrder)
                    .AddInput("p_Password", requestData.Password)
                    .AddInput("p_ModifiedBy", requestData.ModifiedBy)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_User_Update", pars);
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }
            return response;
        }

        public BaseActionResponse ChangeUserStatus(ChangeUserStatusRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_UserStatus", requestData.UserStatus)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            if (IsLocal)
            {
                pars = pars.Append(new MySqlParameter("p_Actor", requestData.Actor)).ToArray();
            }

            try
            {
                dbHelper.ExecuteNonQuerySP("CMS_SP_User_ChangeStatus", pars);
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        public BaseActionResponse DeleteUser(DeleteUserRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_Reason", requestData.Reason)
                .AddInput("p_DeletedBy", requestData.DeletedBy)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            try
            {
                dbHelper.ExecuteNonQuerySP("CMS_SP_User_Delete", pars);
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        public BaseActionResponse ResetUserPassword(ResetUserPasswordRequest requestData)
        {
            var response = new BaseActionResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_NewPasswordHash", requestData.NewPasswordHash)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            if (IsLocal)
            {
                pars = pars.Append(new MySqlParameter("p_Actor", requestData.Actor)).ToArray();
            }

            try
            {
                dbHelper.ExecuteNonQuerySP("CMS_SP_User_ResetPassword", pars);
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        public GetUserOrderHistoryResponse GetUserOrderHistory(GetUserOrderHistoryRequest requestData)
        {
            var response = new GetUserOrderHistoryResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddInput("p_Status", requestData.Status)
                .AddInput("p_PageIndex", requestData.PageIndex)
                .AddInput("p_PageSize", requestData.PageSize)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .Build();

            response.Orders = dbHelper.GetListSP<UserOrderHistoryDto>("CMS_SP_User_GetOrderHistory", pars);
            response.TotalRecords = pars.GetValue<int>("p_TotalRecords");
            response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            response.ResponseMessage = string.Empty;
            return response;
        }

        public BatchUpdateUserLimitResponse BatchUpdateUserLimit(BatchUpdateUserLimitRequest requestData)
        {
            var response = new BatchUpdateUserLimitResponse();
            try
            {
                var jsonUserIds = requestData.UserIds != null && requestData.UserIds.Count > 0
                    ? System.Text.Json.JsonSerializer.Serialize(requestData.UserIds)
                    : "[]";

                var pars = MySqlParameterExtention.CreateMySqlParameters()
                    .AddInput("p_UserIdsJson", jsonUserIds)
                    .AddInput("p_MaxTicketPerOrder", requestData.MaxTicketPerOrder)
                    .AddInput("p_UpdatedBy", requestData.UpdatedBy)
                    .AddOutput("p_UpdatedCount", MySqlDbType.Int32)
                    .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                    .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                    .Build();

                dbHelper.ExecuteNonQuerySP("CMS_SP_User_BatchUpdateLimit", pars);
                response.UpdatedCount = pars.GetValue<int>("p_UpdatedCount");
                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        public GetUserByIdResponse GetUserById(GetUserByIdRequest requestData)
        {
            var response = new GetUserByIdResponse();
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", requestData.UserId)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            try
            {
                using var connection = new MySqlConnection(dbHelper.cnnString);
                using var command = new MySqlCommand("CMS_SP_User_GetById", connection);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddRange(pars);
                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    // RS1: Profile khách hàng
                    if (reader.Read())
                    {
                        response.UserInfo = new UserDto
                        {
                            UserId = GetValue<int>(reader, "UserId"),
                            UserCode = GetValue<string>(reader, "UserCode") ?? string.Empty,
                            Fullname = GetValue<string>(reader, "Fullname") ?? string.Empty,
                            Email = GetValue<string>(reader, "Email") ?? string.Empty,
                            Phone = GetValue<string>(reader, "Phone") ?? string.Empty,
                            Gender = GetValue<byte?>(reader, "Gender"),
                            GenderName = GetValue<string>(reader, "GenderName") ?? string.Empty,
                            DoB = GetValue<DateTime?>(reader, "DoB"),
                            MaxTicketPerOrder = GetValue<int?>(reader, "MaxTicketPerOrder"),
                            LimitType = GetValue<string>(reader, "LimitType") ?? string.Empty,
                            LimitValue = GetValue<string>(reader, "LimitValue") ?? string.Empty,
                            LimitBadgeText = GetValue<string>(reader, "LimitBadgeText") ?? string.Empty,
                            UserStatus = GetValue<int?>(reader, "UserStatus"),
                            IsDeleted = IsLocal && GetValue<bool>(reader, "IsDeleted"),
                            StatusCode = GetValue<string>(reader, "StatusCode") ?? string.Empty,
                            StatusName = GetValue<string>(reader, "StatusName") ?? string.Empty,
                            LastLogin = GetValue<DateTime?>(reader, "LastLogin"),
                            CreateAt = GetValue<DateTime?>(reader, "CreateAt")
                        };

                        response.OrderSummary = new UserOrderSummaryDto
                        {
                            TotalOrders = GetValue<int>(reader, "TotalOrders"),
                            TotalSpent = GetValue<decimal>(reader, "TotalSpent"),
                            PaidOrders = GetValue<int>(reader, "PaidOrders"),
                            RefundedOrders = GetValue<int>(reader, "RefundedOrders"),
                            LastOrderTime = GetValue<DateTime?>(reader, "LastOrderTime")
                        };
                    }

                                        

                    // RS2: 10 đơn hàng gần nhất
                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            response.RecentOrders.Add(new UserOrderHistoryDto
                            {
                                OrderID = GetValue<long>(reader, "OrderID"),
                                OrderCode = GetValue<string>(reader, "OrderCode") ?? string.Empty,
                                OrderTime = GetValue<DateTime?>(reader, "OrderTime"),
                                ShowName = GetValue<string>(reader, "ShowName") ?? string.Empty,
                                ShowTime = GetValue<DateTime?>(reader, "ScheduleTime"),
                                TotalAmount = GetValue<decimal?>(reader, "TotalAmount"),
                                Status = GetValue<string>(reader, "OrderStatus") ?? string.Empty,
                                  TicketCount = GetValue<int?>(reader, "TicketCount")
                              });
                        }
                    }
                }

                response.ResponseCode = pars.GetValue<int>("p_ResponseCode");
                response.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? string.Empty;
            }
            catch (Exception ex)
            {
                if (IsLocal)
                {
                    NLogLogger.LogInfo($"Local customer DAO failed: {ex.GetType().Name}");
                }
                else
                {
                    NLogLogger.PublishException(ex);
                }
                response.ResponseCode = -99;
                response.ResponseMessage = IsLocal ? "Local customer operation failed." : ex.Message;
            }


            return response;
        }

        private static T GetValue<T>(MySqlDataReader reader, string column)
        {
            try
            {
                var ordinal = reader.GetOrdinal(column);
                if (reader.IsDBNull(ordinal))
                {
                    return default!;
                }

                var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
                return (T)Convert.ChangeType(reader.GetValue(ordinal), targetType);
            }
            catch
            {
                return default!;
            }
        }
    }
}




