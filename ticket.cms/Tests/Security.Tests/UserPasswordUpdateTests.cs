using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;

namespace Security.Tests;

public class UserPasswordUpdateTests
{
    [Fact]
    public async Task UpdateUserHashesPasswordBeforeSendingItToDao()
    {
        var dao = new Mock<IUserDAO>();
        dao.Setup(x => x.GetUserById(It.IsAny<GetUserByIdRequest>())).Returns(new GetUserByIdResponse
        {
            ResponseCode = 1,
            UserInfo = new UserDto { UserCode = "user-code" }
        });

        UpdateUserRequest? savedRequest = null;
        dao.Setup(x => x.UpdateUser(It.IsAny<UpdateUserRequest>()))
            .Callback<UpdateUserRequest>(request => savedRequest = request)
            .Returns(new BaseActionResponse { ResponseCode = 1 });

        var security = new Mock<ISecurityClient>();
        security.Setup(x => x.EncryptPassword(It.IsAny<ClientRequest.LibraryAPIs.EncryptPassword>()))
            .ReturnsAsync("hashed-password");

        var response = await new UserService(dao.Object, security.Object).UpdateUser(new UserUpdate_RequestData
        {
            UserId = 7,
            Password = "plain-password"
        });

        Assert.Equal(1, response.ResponseCode);
        Assert.NotNull(savedRequest);
        Assert.Equal("user-code", savedRequest.UserCode);
        Assert.Equal("hashed-password", savedRequest.Password);
        security.Verify(x => x.EncryptPassword(It.IsAny<ClientRequest.LibraryAPIs.EncryptPassword>()), Times.Once);
    }
}
