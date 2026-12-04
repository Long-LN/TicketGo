using APIs.HomePage.Controllers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Model.HomePage;
using Moq;
using Service.HomePage.IService;
using Service.HomePage.Service;
using Xunit;

namespace WebSecurityChecks;

[CollectionDefinition("Static configuration", DisableParallelization = true)]
public class StaticConfigurationCollection { }

[Collection("Static configuration")]
public class TrainingTests
{
    [Theory]
    [InlineData("name")]
    [InlineData("phone")]
    [InlineData("email")]
    [InlineData("long-name")]
    [InlineData("long-email")]
    [InlineData("course")]
    [InlineData("ip")]
    public void Invalid_training_is_rejected_before_DAO(string field)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = Configuration("true");
            var dao = new Mock<IHomePageDAO>(MockBehavior.Strict);
            var request = Request();
            if (field == "name") request.FullName = " ";
            if (field == "phone") request.PhoneNumber = "wrong";
            if (field == "email") request.Email = "wrong";
            if (field == "long-name") request.FullName = new string('a', 101);
            if (field == "long-email") request.Email = new string('a', 101) + "@example.invalid";
            if (field == "course") request.InterestedCourse = new string('a', 256);
            if (field == "ip") request.IpAddress = "not-an-ip";
            var result = new HomePageService(dao.Object, Mock.Of<ITicketDAO>()).SubmitTraining(request);
            Assert.False(result.Status);
            Assert.Null(result.Data);
            dao.VerifyNoOtherCalls();
        }
        finally { Config.configuration = previous; }
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public void Nonlocal_training_cannot_write(string? flag)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = Configuration(flag);
            var dao = new Mock<IHomePageDAO>(MockBehavior.Strict);
            Assert.False(new HomePageService(dao.Object, Mock.Of<ITicketDAO>()).SubmitTraining(Request()).Status);
            dao.VerifyNoOtherCalls();
            var service = new Mock<IHomePageService>(MockBehavior.Strict);
            var controller = new HomePageController(service.Object, Configuration(flag));
            Assert.IsType<NotFoundResult>(controller.SubmitTraining(Request()));
            service.VerifyNoOtherCalls();
        }
        finally { Config.configuration = previous; }
    }

    [Theory]
    [InlineData(123, true)]
    [InlineData(0, false)]
    public void Success_requires_a_persisted_submission_id(long identifier, bool successful)
    {
        var previous = Config.configuration;
        try
        {
            Config.configuration = Configuration("true");
            var dao = new Mock<IHomePageDAO>(MockBehavior.Strict);
            dao.Setup(x => x.SubmitTraining(It.Is<HomePageSubmitTrainingRequest>(r => r.FullName == "Synthetic" && r.Email == "training@example.invalid" && r.InterestedCourse == "Khóa học")))
                .Returns(new HomePageSubmitConsultationResponse { SubmissionId = identifier, ResponseCode = 1 });
            var result = new HomePageService(dao.Object, Mock.Of<ITicketDAO>()).SubmitTraining(Request());
            Assert.Equal(successful, result.Status);
            if (successful) Assert.Equal(identifier, result.Data.SubmissionId);
            else Assert.Null(result.Data);
            dao.VerifyAll();
        }
        finally { Config.configuration = previous; }
    }

    [Fact]
    public void API_ignores_client_IP_and_uses_the_connection()
    {
        var request = Request(); request.IpAddress = "192.0.2.1";
        var service = new Mock<IHomePageService>();
        service.Setup(x => x.SubmitTraining(It.Is<HomePageSubmitTrainingRequestData>(r => r.IpAddress == "127.0.0.1")))
            .Returns(new DataResponsive<HomePageConsultationModel>());
        var controller = new HomePageController(service.Object, Configuration("true"))
        { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        controller.HttpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
        Assert.IsType<OkObjectResult>(controller.SubmitTraining(request));
        service.VerifyAll();
    }

    private static IConfiguration Configuration(string? flag) => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["Ticket:Local:Enabled"] = flag }).Build();
    private static HomePageSubmitTrainingRequestData Request() => new()
    { FullName = " Synthetic ", PhoneNumber = "0901234567", Email = " training@example.invalid ", InterestedCourse = " Khóa học " };
}
