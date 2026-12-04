using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using APIs.Admin.Controllers;
using DataAccess.Ticket.DAO;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Model.Admin;
using Moq;
using Service.Admin.Service;
using Xunit;
using System.Linq;

namespace Security.Tests
{
    public class VoucherManagementTests
    {
        [Fact]
        public async Task SaveVoucher_ShouldReturnId_WhenSuccess()
        {
            // Arrange
            var mockDao = new Mock<IVoucherDAO>();
            var newId = 999L;
            mockDao.Setup(d => d.Save(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<long>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<DateTime>(), It.IsAny<DateTime?>(),
                It.IsAny<TimeSpan?>(), It.IsAny<TimeSpan?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte?>(), It.IsAny<byte?>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(newId);

            var service = new VoucherService(mockDao.Object);
            var request = new VoucherSaveRequestModel { VoucherID = 0, VoucherCode = "TEST" };

            // Act
            var result = await service.Save(request, "admin");

            // Assert
            Assert.Equal(1, result.ResponseCode);
            Assert.Contains("999", result.Description);
        }

        [Fact]
        public async Task GetListVoucher_ShouldReturnMultiRS_WhenSuccess()
        {
            // Arrange
            var mockDao = new Mock<IVoucherDAO>();
            var dbList = new List<object>
            {
                new { TotalRow = 1, VoucherID = 1L, VoucherCode = "V1", Status = "ACTIVE", StartTime = DateTime.Now, EndTime = DateTime.Now.AddDays(1) }
            };
            mockDao.Setup(d => d.GetList(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync(dbList);

            var service = new VoucherService(mockDao.Object);
            var request = new VoucherGetListRequestModel { PageIndex = 1, PageSize = 20 };

            // Act
            var result = await service.GetList(request);

            // Assert
            Assert.Equal(1, result.ResponseCode);
            Assert.NotNull(result.Data);
            Assert.Single(result.Data.Vouchers);
            Assert.Equal("V1", result.Data.Vouchers[0].VoucherCode);
            Assert.Equal(1, result.Data.TotalRecords);
        }

        [Fact]
        public async Task ChangeStatusVoucher_ShouldThrow_WhenExpired()
        {
            // Arrange
            var mockDao = new Mock<IVoucherDAO>();
            // SP trả về -99 để báo lỗi
            mockDao.Setup(d => d.ChangeStatus(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(-99L);

            var service = new VoucherService(mockDao.Object);
            var request = new VoucherChangeStatusRequestModel { VoucherID = 1, Status = "ACTIVE" };

            // Act
            var result = await service.ChangeStatus(request, "admin");

            // Assert
            Assert.Equal(-99, result.ResponseCode); 
        }

        [Fact]
        public void DeleteVoucher_ShouldFail_WhenUnauthenticated()
        {
            // Kiểm tra thuộc tính [Authorize] có tồn tại trên Controller
            var type = typeof(VoucherController);
            var hasAuthorizeAttribute = type.GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true).Any();
            
            // Assert
            Assert.True(hasAuthorizeAttribute, "VoucherController must have [Authorize] attribute to block unauthenticated requests");
        }
    }
}
