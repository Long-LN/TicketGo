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

public sealed class BusinessSectorDaoTests
{
    [Fact]
    public void ListUsesContractParametersAndOutTotalEvenWithoutRows()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetListSP<BusinessSectorDto>("CMS_SP_BusinessSector_GetList", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] parameters) =>
            {
                Assert.Equal(new[] { "p_Keyword", "p_Status", "p_PageIndex", "p_PageSize", "p_TotalRecords" },
                    parameters.Select(p => p.ParameterName));
                Assert.Equal(DBNull.Value, parameters[0].Value);
                Assert.Equal("HIDDEN", parameters[1].Value);
                Assert.Equal(3, parameters[2].Value);
                Assert.Equal(5, parameters[3].Value);
                Assert.Equal(ParameterDirection.Output, parameters[4].Direction);
                parameters[4].Value = 7;
                return new();
            });
        var result = CreateDao(helper).GetList(new BusinessSectorListRequest
        { Status = "HIDDEN", PageIndex = 3, PageSize = 5 });
        Assert.Empty(result.Sectors);
        Assert.Equal(7, result.TotalRecords);
        helper.VerifyAll();
    }

    [Fact]
    public void DetailSuppliesRequiredOutParameter()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.GetInstanceSP<BusinessSectorDto>("CMS_SP_BusinessSector_GetById", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] parameters) =>
            {
                Assert.Equal(new[] { "p_SectorId", "p_TotalRecords" }, parameters.Select(p => p.ParameterName));
                Assert.Equal(4, parameters[0].Value);
                Assert.Equal(ParameterDirection.Output, parameters[1].Direction);
                parameters[1].Value = 1;
                return new BusinessSectorDto { SectorId = 4, Title = "Lĩnh vực" };
            });
        Assert.Equal(4, CreateDao(helper).GetById(4)!.SectorId);
        helper.VerifyAll();
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, -3)]
    public void SavesOnlyContractFieldsAndReturnsProcedureResult(bool insert, int code)
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        var procedure = insert ? "CMS_SP_BusinessSector_Insert" : "CMS_SP_BusinessSector_Update";
        helper.Setup(x => x.ExecuteNonQuerySP(procedure, It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] parameters) =>
            {
                var expected = new List<string>();
                if (!insert) expected.Add("p_SectorId");
                expected.AddRange(new[] { "p_Position", "p_Icon", "p_Title", "p_Description", "p_LinkCta",
                    insert ? "p_CreatedBy" : "p_UpdatedBy" });
                if (insert) expected.Add("p_NewSectorId");
                expected.AddRange(new[] { "p_ResponseCode", "p_ResponseMessage" });
                Assert.Equal(expected, parameters.Select(p => p.ParameterName));
                var map = parameters.ToDictionary(p => p.ParameterName);
                Assert.Equal(3, map["p_Position"].Value);
                Assert.Equal(DBNull.Value, map["p_Icon"].Value);
                Assert.Equal("Lĩnh vực", map["p_Title"].Value);
                Assert.Equal(DBNull.Value, map["p_Description"].Value);
                Assert.Equal("/linh-vuc", map["p_LinkCta"].Value);
                Assert.Equal("editor", map[insert ? "p_CreatedBy" : "p_UpdatedBy"].Value);
                if (insert) map["p_NewSectorId"].Value = 4;
                else Assert.Equal(4, map["p_SectorId"].Value);
                Assert.Equal(ParameterDirection.Output, map["p_ResponseCode"].Direction);
                Assert.Equal(255, map["p_ResponseMessage"].Size);
                map["p_ResponseCode"].Value = code;
                map["p_ResponseMessage"].Value = "Kết quả SP";
                return 1;
            });
        var dao = CreateDao(helper);
        var request = new BusinessSectorSaveRequest
        { SectorId = 4, Position = 3, Title = "Lĩnh vực", LinkCta = "/linh-vuc", AuditUser = "editor" };
        BaseActionResponse result;
        if (insert)
        {
            var created = dao.Insert(request);
            Assert.Equal(4, created.NewSectorId);
            result = created;
        }
        else result = dao.Update(request);
        Assert.Equal(code, result.ResponseCode);
        Assert.Equal("Kết quả SP", result.ResponseMessage);
        helper.VerifyAll();
    }

    [Fact]
    public void DeletePassesActorAndPreservesProcedureFailure()
    {
        var helper = new Mock<IMySQLHelper>(MockBehavior.Strict);
        helper.Setup(x => x.ExecuteNonQuerySP("CMS_SP_BusinessSector_Delete", It.IsAny<MySqlParameter[]>()))
            .Returns((string _, MySqlParameter[] parameters) =>
            {
                Assert.Equal(new[] { "p_SectorId", "p_DeletedBy", "p_ResponseCode", "p_ResponseMessage" },
                    parameters.Select(p => p.ParameterName));
                Assert.Equal(4, parameters[0].Value);
                Assert.Equal("editor", parameters[1].Value);
                parameters[2].Value = -1;
                parameters[3].Value = "Không tồn tại";
                return 0;
            });
        var result = CreateDao(helper).Delete(4, "editor");
        Assert.Equal(-1, result.ResponseCode);
        Assert.Equal("Không tồn tại", result.ResponseMessage);
        helper.VerifyAll();
    }

    private static BusinessSectorDAOImpl CreateDao(Mock<IMySQLHelper> helper)
    {
        Config.configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:Ticket"] = Encrypt.TripleDESEncrypt("Legacy@Ticket", "test-only") }).Build();
        var factory = new Mock<IMySQLHelperFactory>(MockBehavior.Strict);
        factory.Setup(x => x.GetOrAddDBHelper("Ticket", "test-only")).Returns(helper.Object);
        return new BusinessSectorDAOImpl(factory.Object);
    }
}
