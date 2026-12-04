using System.Security.Cryptography;
using System.Text;
using DataAccess.AdminAPI.DTO;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class Program
{
    private static int assertions;
    private static string connectionString = string.Empty;
    private static string adminUsername = "local.admin";
    private static readonly HashSet<string> proceduresCalled = new(StringComparer.Ordinal);

    private static void Require(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException(description);
        }
        Interlocked.Increment(ref assertions);
    }

    private static JObject Call(string procedure, object payload, int actor = 1)
    {
        var parameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("p_json_input", JsonConvert.SerializeObject(new
            {
                context = new { UserID = actor, Username = actor == 1 ? adminUsername : "local.staff", request_id = Guid.NewGuid().ToString("N") },
                payload
            }))
            .AddOutput("p_json_output", MySqlDbType.JSON)
            .Build();
        var helper = new MySQLHelper(connectionString);
        helper.ExecuteNonQuerySP(procedure, parameters);
        lock (proceduresCalled)
        {
            proceduresCalled.Add(procedure);
        }
        var output = parameters.GetValue<string>("p_json_output");
        var result = JObject.Parse(output);
        Require(result["ResponseCode"] != null && result["Description"] != null && result["ErrorCode"] != null && result.ContainsKey("Data"), "Envelope fields must map to the existing CMS DTO.");
        return result;
    }

    private static string Hash(string value)
    {
        return Convert.ToHexStringLower(MD5.HashData(Encoding.ASCII.GetBytes(value)));
    }

    private static object Permission(int functionId, bool allowed, bool canInsert = false)
    {
        return new { FunctionID = functionId, IsGrant = allowed ? 1 : 0, IsRead = allowed ? 1 : 0, IsInsert = canInsert ? 1 : 0, IsUpdate = 0, IsDelete = 0 };
    }

    private static int Code(JObject result)
    {
        return result.Value<int>("ResponseCode");
    }

    private static async Task Main(string[] args)
    {
        if (args.Length != 1 && !(args.Length == 2 && args[1] == "--p2"))
        {
            throw new ArgumentException("Supply only the isolated .runtime/contract-test.json path.");
        }
        var config = JObject.Parse(File.ReadAllText(args[0]));
        adminUsername = config.Value<string>("admin_username") ?? "local.admin";
        Require(config.Value<string>("host") == "127.0.0.1", "Refuse a non-loopback host before opening a socket.");
        Require(config.Value<int>("port") == 33407, "Refuse another MySQL port before opening a socket.");
        Require(config.Value<string>("schema") == "cms_admin_local", "Refuse a non-local schema before opening a socket.");
        connectionString = new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1", Port = 33407, Database = "cms_admin_local", UserID = "ticket_app",
            Password = config.Value<string>("password"), ConnectionProtocol = MySqlConnectionProtocol.Tcp,
            SslMode = MySqlSslMode.None, AllowPublicKeyRetrieval = true, ConnectionTimeout = 2
        }.ConnectionString;
        await using (var connection = new MySqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await using var command = new MySqlCommand("SELECT InstanceID FROM LocalInstance WHERE Purpose = 'ticket-local-p0'", connection);
            Require((await command.ExecuteScalarAsync())?.ToString() == config.Value<string>("instance_id"), "Refuse a different instance before mutation tests.");
            var denied = false;
            try
            {
                await using var forbidden = new MySqlCommand("SELECT * FROM mysql.user", connection);
                await forbidden.ExecuteScalarAsync();
            }
            catch (MySqlException)
            {
                denied = true;
            }
            Require(denied, "The application account must not read global MySQL accounts.");
        }

        if (args.Length == 2)
        {
            PerformanceContractTests.Run(connectionString);
            return;
        }
        var adminHash = Hash(config.Value<string>("admin_password") ?? throw new InvalidOperationException("Missing local fixture secret."));
        var staffHash = Hash(config.Value<string>("staff_password") ?? throw new InvalidOperationException("Missing local fixture secret."));
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = adminUsername, Password = adminHash }, 0)) == 1, "Valid CMS MD5 credentials must authenticate.");
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = adminUsername, Password = "wrong" }, 0)) < 0, "Wrong passwords must fail.");
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = "local.locked", Password = staffHash }, 0)) < 0, "Locked users must fail authentication.");
        var detail = Call("CMS_SP_User_GetDetail", new { TargetUserID = 0, TargetUsername = adminUsername }, 0);
        var typedUser = detail.ToObject<CmsProcedureResult<CmsUserDetailData>>()?.Data;
        Require(typedUser?.UserID == 1 && typedUser.IsAdministrator && typedUser.Status && !typedUser.IsLock, "User JSON casing and boolean fields must deserialize through the existing DTO.");
        Require(typedUser?.Password == string.Empty, "The DTO response must not expose a password hash to existing logging.");
        Require(Code(Call("CMS_SP_User_GetList", new { PageIndex = 1, PageSize = 1 }, 2)) == -403, "A limited employee cannot list users.");
        var userPage = Call("CMS_SP_User_GetList", new { PageIndex = 1, PageSize = 1 }).ToObject<CmsProcedureResult<CmsPagedData<CmsUserDetailData>>>();
        Require(userPage?.Data?.Items.Count == 1 && userPage.Data.TotalRecords >= 3, "User pagination and total count must map to CmsPagedData.");
        Require(Code(Call("CMS_SP_User_GetList", new { PageIndex = 0, PageSize = 1 })) < 0, "Invalid pagination must fail.");
        Require(Code(Call("CMS_SP_User_Save", new { UserID = 1, IsLock = true })) < 0, "The last active admin cannot be locked.");
        Require(Code(Call("CMS_SP_User_Delete", new { UserID = 1 })) < 0, "The last active admin cannot be deleted.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUserLog" }, 2)) == 1, "The employee can read the seeded log function.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUser" }, 2)) == -403, "The employee cannot manage users.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUserLog" }, 3)) == -403, "Locked users cannot retain effective permissions.");
        var functionList = Call("CMS_SP_Function_GetList", new { UserID = 2, IsGrant = 1, PageSize = 100000, PageIndex = 1 }, 2).ToObject<CmsProcedureResult<List<CmsFunctionData>>>();
        Require(functionList?.Data?.Any(item => item.ActionName == "ManagerUserLog") == true && functionList.Data.All(item => item.ActionName != "ManagerUser"), "Employee menu filtering must match effective permissions.");
        Require(Call("CMS_SP_Function_GetDetail", new { TargetFunctionID = 0, TargetActionName = "ManagerUser" })["Data"]?["function_id"]?.Value<int>() == 11, "Function lookups must support action names.");

        var testKey = Guid.NewGuid().ToString("N");
        var password = Hash("LocalContractFixture" + testKey);
        var created = Call("CMS_SP_User_Save", new { UserID = 0, Username = "test." + testKey, FullName = "Nhân viên thử nghiệm", Password = password, Status = true });
        Require(Code(created) == 1, "Create a synthetic CMS user.");
        var userId = created["Data"]!["UserID"]!.Value<int>();
        Require(Code(Call("CMS_SP_User_Save", new { UserID = userId, IsAdministrator = true }, userId)) == -403, "Self-updates cannot elevate privileges.");
        Require(Code(Call("CMS_SP_UserFunction_SaveMatrix", new { TargetUserID = userId, Permissions = new[] { Permission(12, true) } }, 2)) == -403, "Limited employees cannot grant rights.");
        Require(Code(Call("CMS_SP_UserFunction_SaveMatrix", new { TargetUserID = userId, Permissions = new[] { Permission(12, true), Permission(int.MaxValue, true) } })) < 0, "A matrix containing an unknown function must fail.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUserLog" }, userId)) == -403, "A failed matrix must roll back every earlier item.");
        Require(Code(Call("CMS_SP_UserFunction_SaveMatrix", new { TargetUserID = userId, Permissions = new[] { Permission(12, true) } })) == 1, "Grant a single function.");
        var matrix = Call("CMS_SP_UserFunction_GetMatrix", new { TargetUserID = userId, IncludeUnassigned = 0 }).ToObject<CmsProcedureResult<List<CmsUserFunctionData>>>();
        Require(matrix?.Data?.Single().IsGrant == true && matrix.Data.Single().IsRead && !matrix.Data.Single().IsInsert, "Rights must deserialize and retain independent operation flags.");
        Require(Code(Call("CMS_SP_UserFunction_SaveMatrix", new { TargetUserID = userId, Permissions = new[] { Permission(13, true) } })) == 1, "Patch a second function.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUserLog" }, userId)) == 1, "Patching another function must preserve earlier rights.");
        Require(Code(Call("CMS_SP_UserFunction_SaveMatrix", new { TargetUserID = userId, Permissions = new[] { Permission(12, false) } })) == 1, "Revoke a function.");
        Require(Code(Call("CMS_SP_Auth_CheckPermission", new { ActionName = "ManagerUserLog" }, userId)) == -403, "Revocation must take effect immediately.");
        var changedHash = Hash("ChangedLocalFixture" + testKey);
        Require(Code(Call("CMS_SP_User_Save", new { UserID = userId, PasswordOld = password, Password = changedHash }, userId)) == 1, "A user can change their own password with the old hash.");
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = "test." + testKey, Password = password }, 0)) < 0, "Old passwords stop working.");
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = "test." + testKey, Password = changedHash }, 0)) == 1, "New passwords work.");

        var duplicateName = "race." + testKey;
        var race = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(() => Call("CMS_SP_User_Save", new
        {
            UserID = 0, Username = duplicateName, FullName = "Concurrent local fixture", Password = password, Status = true
        }))));
        Require(race.Count(result => Code(result) == 1) == 1 && race.Count(result => Code(result) == -51) == 1, "Concurrent duplicate usernames must have exactly one winner.");
        var raceUserId = race.Single(result => Code(result) == 1)["Data"]!["UserID"]!.Value<int>();

        var group = Call("CMS_SP_GroupUser_Save", new { GroupID = 0, GroupName = "Thử nghiệm " + testKey, Status = true });
        Require(Code(group) == 1, "Create a local group.");
        var groupId = group["Data"]!["GroupID"]!.Value<int>();
        var groupPage = Call("CMS_SP_GroupUser_GetList", new { Keyword = testKey, PageIndex = 1, PageSize = 10 }).ToObject<CmsProcedureResult<CmsPagedData<CmsGroupUserData>>>();
        Require(groupPage?.Data?.TotalRecords == 1 && groupPage.Data.Items.Single().GroupID == groupId, "Group filters/counts must map to the existing DTO.");
        Require(Code(Call("CMS_SP_GroupUser_Delete", new { GroupID = groupId })) == 1, "Delete the synthetic group.");

        var parent = Call("CMS_SP_Function_Save", new { FunctionID = 0, FunctionName = "Parent " + testKey, ParentID = 0, ActionName = "Parent" + testKey, Order = 1 });
        Require(Code(parent) == 1, "Create a root function.");
        var parentId = parent["Data"]!["FunctionID"]!.Value<int>();
        var child = Call("CMS_SP_Function_Save", new { FunctionID = 0, FunctionName = "Child " + testKey, ParentID = parentId, ActionName = "Child" + testKey, Order = 2 });
        Require(Code(child) == 1, "Create a child function.");
        var childId = child["Data"]!["FunctionID"]!.Value<int>();
        Require(Code(Call("CMS_SP_Function_Delete", new { FunctionID = parentId })) < 0, "A parent with children cannot be deleted.");
        Require(Code(Call("CMS_SP_Function_UpdateOrder", new[] { new { FunctionID = parentId, ParentID = childId, OrderNo = 5 }, new { FunctionID = childId, ParentID = parentId, OrderNo = 6 } })) < 0, "Reject a batch that creates a cycle.");
        var unchangedParent = Call("CMS_SP_Function_GetDetail", new { TargetFunctionID = parentId, TargetActionName = string.Empty }).ToObject<CmsProcedureResult<CmsFunctionData>>();
        Require(unchangedParent?.Data?.ParentID == 0 && unchangedParent.Data.OrderNo == 1, "Cycle validation must roll back all order changes.");
        Require(Code(Call("CMS_SP_Function_UpdateOrder", new[] { new { FunctionID = childId, ParentID = parentId, OrderNo = 9 } })) == 1, "A valid order update must succeed.");
        Require(Code(Call("CMS_SP_Function_Delete", new { FunctionID = childId })) == 1 && Code(Call("CMS_SP_Function_Delete", new { FunctionID = parentId })) == 1, "Delete child then parent fixtures.");

        var logParameters = MySqlParameterExtention.CreateMySqlParameters()
            .AddInput("@_UserID", 1).AddInput("@_FunctionID", 9999).AddInput("@_FunctionName", "Local contract test")
            .AddInput("@_Description", testKey).AddInput("@_LogType", 1).AddInput("@_ClientIP", "127.0.0.1")
            .AddOutput("@_ResponseCode", MySqlDbType.Int32).Build();
        new MySQLHelper(connectionString).ExecuteNonQuerySP("SP_UserLogs_Insert", logParameters);
        proceduresCalled.Add("SP_UserLogs_Insert");
        Require(logParameters.GetValue<int>("@_ResponseCode") == 1, "Legacy scalar log parameters must bind correctly.");
        var from = DateTime.Today.AddDays(-1);
        var to = DateTime.Today.AddDays(2);
        var logs = Call("CMS_SP_UserLogs_GetList", new { FromDate = from, ToDate = to, UserID = 1, FunctionID = 9999, Keyword = testKey, PageIndex = 1, PageSize = 10 }).ToObject<CmsProcedureResult<CmsPagedData<CmsUsersLogData>>>();
        Require(logs?.Data?.Items.Any(item => item.Description == testKey && item.UserID == 1) == true, "Log filters and snake_case DTO fields must work.");
        Require(Code(Call("CMS_SP_UserLogs_Delete", new { FromDate = from, ToDate = to, UserID = 1, FunctionID = 9999 }, 2)) < 0, "Read-only employees cannot delete logs.");
        Require(Code(Call("CMS_SP_UserLogs_Delete", new { FromDate = from, ToDate = to, UserID = userId })) == 1, "Delete must honor user filters without clearing unrelated logs.");
        var afterFilteredDelete = Call("CMS_SP_UserLogs_GetList", new { FromDate = from, ToDate = to, Keyword = testKey, PageIndex = 1, PageSize = 10 });
        Require(afterFilteredDelete["Data"]?["TotalRecords"]?.Value<int>() == 1, "Filtered delete must preserve another user's log.");
        var errors = Call("CMS_SP_ErrorLog_GetList", new { FromDate = from, ToDate = to, PageIndex = 1, PageSize = 10 }).ToObject<CmsProcedureResult<CmsPagedData<CmsErrorLogData>>>();
        Require(errors?.Data?.Items != null, "Error log DTO must receive an array, including an empty result.");
        Require(Code(Call("CMS_SP_ErrorLog_Delete", new { FromDate = to, ToDate = from })) < 0, "Reject a reversed deletion interval.");
        Require(Code(Call("CMS_SP_ErrorLog_Delete", new { FromDate = DateTime.Today.AddYears(-20), ToDate = DateTime.Today.AddYears(-19) })) == 1, "A valid empty error-log interval is supported.");
        Require(Code(Call("CMS_SP_User_Delete", new { UserID = userId })) == 1 && Code(Call("CMS_SP_User_Delete", new { UserID = raceUserId })) == 1, "Soft-delete test users while preserving audit references.");
        Require(Code(Call("CMS_SP_User_Authenticate", new { Username = "test." + testKey, Password = changedHash }, 0)) < 0, "Deleted users cannot authenticate.");
        Require(proceduresCalled.Count == 21, "Exercise all 21 CMS_Admin procedure contracts.");
        Console.WriteLine(JsonConvert.SerializeObject(new { Result = "PASS", Assertions = assertions, Procedures = proceduresCalled.Count, Endpoint = "127.0.0.1:33407", UsesExistingMySqlHelperAndDtos = true }));
        ContentContractTests.Run(connectionString);
        PerformanceContractTests.Run(connectionString);
    }
}
