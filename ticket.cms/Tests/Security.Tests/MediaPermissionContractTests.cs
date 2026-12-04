using CMS.Helpers;
using DataAccess.AdminAPI.DAO;
using DataAccess.AdminAPI.DAOImpl;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json;
using Xunit;

namespace Security.Tests;

public class MediaPermissionContractTests
{
    [Theory]
    [InlineData(false, false, true, true, true)]
    [InlineData(true, false, true, true, true)]
    [InlineData(false, true, true, true, true)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, true, false, true, false)]
    [InlineData(true, true, false, false, true)]
    public void RealDaoProjectionGatesAllOperationsByAllowedAndGrant(bool allowed, bool grant, bool insert, bool update, bool delete)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["ConnectionStrings:CMS_Admin"] = Encrypt.TripleDESEncrypt("LegacyPayment@2026", "fixture-only") }).Build();
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Auth_CheckPermission", It.IsAny<MySqlParameter[]>()))
            .Callback((string procedure, MySqlParameter[] parameters) =>
            {
                parameters.Single(p => p.ParameterName == "p_json_output").Value = JsonConvert.SerializeObject(new
                {
                    ResponseCode = 1,
                    Data = new { user_id = 7, function_id = 10, action_name = "ShowManager", is_allowed = allowed, is_grant = grant,
                        is_insert = insert, is_update = update, is_delete = delete }
                });
            }).Returns(0);
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("CMS_Admin", "fixture-only")).Returns(helper.Object);
        var permission = new UserRoleDAOImpl(factory.Object, Mock.Of<IUsersDAO>(), new HttpContextAccessor()).CheckPermission(7, "ShowManager");
        Assert.Equal(10, permission.FunctionID);
        Assert.Equal(allowed && grant, permission.IsGrant);
        Assert.Equal(allowed && grant, permission.IsRead);
        Assert.Equal(allowed && grant && insert, permission.IsInsert);
        Assert.Equal(allowed && grant && update, permission.IsUpdate);
        Assert.Equal(allowed && grant && delete, permission.IsDelete);
        Assert.Equal(allowed && grant && update, AllowPermissionFilter.HasPermissionAllowed(permission, new[] { "IsUpdate" }));
        helper.VerifyAll();
    }
}
