using System.Data;
using System.Text.Json;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Xunit;

namespace Security.Tests;

public sealed class SiteServiceDaoTests
{
    [Fact]
    public void BatchReorderUsesDeployedProcedureParameters()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_SiteService_BatchReorder", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] parameters) =>
            {
                Assert.Equal(new[] { "p_ServicesJson", "p_UpdatedBy", "p_UpdatedCount", "p_ResponseCode", "p_ResponseMessage" },
                    parameters.Select(p => p.ParameterName));
                var items = JsonSerializer.Deserialize<SiteServiceReorderRequest[]>((string)parameters[0].Value)!;
                Assert.Equal(5, Assert.Single(items).ServiceId);
                Assert.Equal(2, items[0].Position);
                Assert.Equal("editor", parameters[1].Value);
                Assert.Equal(ParameterDirection.Output, parameters[2].Direction);
                Assert.Equal(ParameterDirection.Output, parameters[3].Direction);
                Assert.Equal(ParameterDirection.Output, parameters[4].Direction);
                parameters[2].Value = 1;
                parameters[3].Value = 1;
                parameters[4].Value = "Đã cập nhật";
                return 1;
            });

        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only") }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        var dao = new SiteServiceDAOImpl(factory.Object);

        var result = dao.BatchReorder(new[] { new SiteServiceReorderRequest { ServiceId = 5, Position = 2 } }, "editor");

        Assert.Equal(1, result.ResponseCode);
        Assert.Equal("Đã cập nhật", result.ResponseMessage);
        helper.VerifyAll();
    }
}
