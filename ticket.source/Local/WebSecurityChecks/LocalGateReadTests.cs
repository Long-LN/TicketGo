using DataAccess.Ticket.DAO;
using Moq;
using Service.AppCheckIn.Services;
using Xunit;

namespace WebSecurityChecks;

public class LocalGateReadTests
{
    [Theory]
    [InlineData("history",0,"",0,1)]
    [InlineData("history",1,"",0,0)]
    [InlineData("detail",1,"",0,1)]
    [InlineData("unknown",1,"",0,1)]
    public async Task Invalid_read_is_rejected_before_DAO(string operation,int schedule,string keyword,long identifier,int page)
    {
        var dao=new Mock<ILocalGateDAO>(MockBehavior.Strict);
        var result=await new LocalGateService(dao.Object).ReadAsync(operation,new string('a',43),schedule,keyword,identifier,page,default);
        Assert.Equal(400,result.HttpStatus);dao.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task Long_search_is_rejected()
    {
        var dao=new Mock<ILocalGateDAO>(MockBehavior.Strict);
        Assert.Equal(400,(await new LocalGateService(dao.Object).ReadAsync("history",new string('a',43),1,new string('x',101),0,1,default)).HttpStatus);
        dao.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task Revoked_schedule_grant_returns_denial_without_data()
    {
        var dao=new Mock<ILocalGateDAO>(MockBehavior.Strict);
        dao.Setup(x=>x.ReadAsync("history",It.IsAny<string>(),1,"literal%",0,1,It.IsAny<CancellationToken>())).ReturnsAsync((403,-403,"Denied",(string?)null));
        var result=await new LocalGateService(dao.Object).ReadAsync("history",new string('a',43),1," literal% ",0,1,default);
        Assert.Equal(403,result.HttpStatus);Assert.False(result.Result.Status);Assert.Null(result.Result.Data);dao.VerifyAll();
    }
}
