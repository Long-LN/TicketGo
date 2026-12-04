using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Microsoft.Extensions.Configuration;
using Model.HomePage;
using Moq;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

public class LocalCustomerProfileTests
{
    private const string Session = "a01728f2-8e91-4e38-819b-6e4fbc131d60";
    [Theory]
    [InlineData("name")]
    [InlineData("phone")]
    [InlineData("email")]
    [InlineData("gender")]
    [InlineData("date")]
    public async Task Invalid_profile_never_writes(string invalid)
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        var request = Profile();
        if (invalid == "name") request.Fullname = new string('a',51);
        if (invalid == "phone") request.Phone = "bad";
        if (invalid == "email") request.Email = "bad";
        if (invalid == "gender") request.Gender = 3;
        if (invalid == "date") request.DoB = DateTime.UtcNow.AddDays(2);
        Assert.False((await Service(dao).UpdateProfileAsync(7,Session,request,default)).Status);
        dao.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task Owner_identity_and_normalized_profile_are_explicit()
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        dao.Setup(x => x.UpdateProfileAsync(It.Is<LocalCustomerProfileWrite>(r => r.UserId == 7 && r.SessionId == Session && r.Fullname == "Name" && r.Email == "name@example.invalid" && r.Phone == "0901234567" && r.Gender == 0),It.IsAny<CancellationToken>())).ReturnsAsync((1,"Success"));
        Assert.True((await Service(dao).UpdateProfileAsync(7,Session,Profile(),default)).Status);
        dao.VerifyAll();
    }
    [Fact]
    public async Task Wrong_current_password_cannot_rehash_or_revoke()
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        dao.Setup(x => x.GetOwnCredentialAsync(7,Session,It.IsAny<CancellationToken>())).ReturnsAsync(new LocalCustomerCredential { UserId=7,PasswordHash=LocalCustomerPassword.Hash("Other password") });
        Assert.False((await Service(dao).ChangePasswordAsync(7,Session,new() { CurrentPassword="Wrong",NewPassword="New password",ConfirmPassword="New password" },default)).Status);
        dao.Verify(x => x.ChangePasswordAsync(It.IsAny<int>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<string>(),It.IsAny<CancellationToken>()),Times.Never);
    }
    [Fact]
    public async Task New_password_preserves_literal_spaces_and_uses_atomic_expected_hash()
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);
        var old = LocalCustomerPassword.Hash("Current password");
        const string next = " New 'literal' password ";
        dao.Setup(x => x.GetOwnCredentialAsync(7,Session,It.IsAny<CancellationToken>())).ReturnsAsync(new LocalCustomerCredential { UserId=7,PasswordHash=old });
        dao.Setup(x => x.ChangePasswordAsync(7,Session,old,It.Is<string>(hash => LocalCustomerPassword.Verify(next,hash) && !LocalCustomerPassword.Verify(next.Trim(),hash)),It.IsAny<CancellationToken>())).ReturnsAsync((1,"Success"));
        Assert.True((await Service(dao).ChangePasswordAsync(7,Session,new() { CurrentPassword="Current password",NewPassword=next,ConfirmPassword=next },default)).Status);
        dao.VerifyAll();
    }
    [Theory]
    [InlineData(0,"a01728f2-8e91-4e38-819b-6e4fbc131d60")]
    [InlineData(7,"invalid")]
    public async Task Invalid_identity_never_reads_or_writes(int user,string session)
    {
        var dao = new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);var service=Service(dao);
        Assert.False((await service.GetProfileAsync(user,session,default)).Status);
        Assert.False((await service.UpdateProfileAsync(user,session,Profile(),default)).Status);
        Assert.False((await service.ChangePasswordAsync(user,session,new(),default)).Status);
        dao.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task Nonlocal_provider_is_closed()
    {
        var dao=new Mock<ILocalCustomerAuthDAO>(MockBehavior.Strict);var service=Service(dao,false);
        Assert.False((await service.GetProfileAsync(7,Session,default)).Status);
        Assert.False((await service.UpdateProfileAsync(7,Session,Profile(),default)).Status);
        Assert.False((await service.ChangePasswordAsync(7,Session,new(),default)).Status);
        dao.VerifyNoOtherCalls();
    }
    private static LocalCustomerAuthService Service(Mock<ILocalCustomerAuthDAO> dao,bool enabled=true) => new(dao.Object,new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Ticket:Local:Enabled"]=enabled.ToString()}).Build());
    private static LocalCustomerProfileUpdate Profile() => new(){Fullname=" Name ",Email=" NAME@example.invalid ",Phone="+84901234567",Gender=0};
}
