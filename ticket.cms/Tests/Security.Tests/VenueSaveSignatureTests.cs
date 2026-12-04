using System.Data;
using DataAccess.Ticket.DAOImpl;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.Extensions.Configuration;
using Moq;
using MySqlConnector;
using MySQLHelpers;
using Xunit;

namespace Security.Tests;

public class VenueSaveSignatureTests
{
    [Theory]
    [InlineData(1, 73)]
    [InlineData(-3, 0)]
    public void NoProvinceFlowMatchesDeployedSignatureAndPreservesOutputs(int responseCode, int expectedId)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only")
        }).Build();
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_Venue_Save", It.IsAny<MySqlParameter[]>()))
            .Returns((string name, MySqlParameter[] parameters) =>
            {
                Assert.Equal(new[] { "p_VenueID", "p_VenueName", "p_VenueAddr", "p_ProvinceId", "p_Status", "p_Note", "p_UpdatedBy", "p_NewVenueID", "p_ResponseCode", "p_ResponseMessage" }, parameters.Select(p => p.ParameterName));
                Assert.Equal(new object[] { 0, "Venue", "Address", DBNull.Value, "INACTIVE", "Note", "admin" }, parameters.Take(7).Select(p => p.Value));
                Assert.All(parameters.Take(7), p => Assert.Equal(ParameterDirection.Input, p.Direction));
                Assert.All(parameters.Skip(7), p => Assert.Equal(ParameterDirection.Output, p.Direction));
                Assert.Equal(MySqlDbType.Int32, parameters[7].MySqlDbType);
                Assert.Equal(MySqlDbType.Int32, parameters[8].MySqlDbType);
                Assert.Equal(MySqlDbType.VarChar, parameters[9].MySqlDbType);
                Assert.Equal(255, parameters[9].Size);
                parameters[7].Value = 73;
                parameters[8].Value = responseCode;
                parameters[9].Value = "deployed result";
                return 1;
            });
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        var result = new VenueDAOImpl(factory.Object).Save(new VenueSaveData
        {
            VenueName = "Venue", VenueAddr = "Address", Status = "INACTIVE", Note = "Note", UpdatedBy = "admin"
        });
        Assert.Equal(responseCode, result.ResponseCode);
        Assert.Equal("deployed result", result.ResponseMessage);
        Assert.Equal(expectedId, result.NewVenueID);
        helper.VerifyAll();
        helper.VerifyNoOtherCalls();
    }
}
