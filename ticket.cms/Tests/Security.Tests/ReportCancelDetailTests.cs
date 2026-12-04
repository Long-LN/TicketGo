using CMS.Controllers;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;

namespace Security.Tests
{
    public class ReportCancelDetailTests
    {
        [Fact]
        public void Test_ReportCancelDetail_DTO_Properties_SchemaValidation()
        {
            // Verify all Tech Spec properties exist on ReportCancelDetail DTO
            var dtoType = typeof(ReportCancelDetail);
            var expectedProperties = new[]
            {
                "STT", "PurchaseTime", "CancelTime", "OrderCode", "ShowName",
                "ScheduleTime", "CustomerName", "CustomerEmail",
                "CustomerPhone", "SeatCount", "OrderValue", "FeeAmount",
                "FinalAmount", "PaymentMethod", "Description", "CancelType", "CancelReason"
            };

            foreach (var propName in expectedProperties)
            {
                var prop = dtoType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                Assert.True(prop != null, $"Property '{propName}' is missing on ReportCancelDetail DTO model!");
            }
        }

        [Fact]
        public void Test_ReportCancelDetailResponse_Contains_GridData_And_Footer()
        {
            // Verify ReportCancelDetailResponse structure
            var response = new ReportCancelDetailResponse();
            Assert.NotNull(response.GridData);
            Assert.NotNull(response.Footer);

            // Verify Footer properties
            var footerType = typeof(ReportCancelDetailFooter);
            Assert.NotNull(footerType.GetProperty("TotalRecords"));
            Assert.NotNull(footerType.GetProperty("TotalSeatCount"));
            Assert.NotNull(footerType.GetProperty("TotalOrderValue"));
            Assert.NotNull(footerType.GetProperty("TotalFeeAmount"));
            Assert.NotNull(footerType.GetProperty("TotalFinalAmount"));
        }

        [Fact]
        public void Test_ReportController_ReportCancelDetail_Partial_Returns_PartialView()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 5;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportCancelDetail>
            {
                new ReportCancelDetail
                {
                    STT = "1",
                    PurchaseTime = DateTime.Now.AddDays(-2).ToString("dd/MM/yyyy HH:mm:ss"),
                    CancelTime = DateTime.Now.AddDays(-1).ToString("dd/MM/yyyy HH:mm:ss"),
                    OrderCode = "SMT-CANCEL-001",
                    ShowName = "Vở Nhạc Kịch Sắc Màu 2026",
                    CustomerName = "Nguyễn Văn An",
                    SeatCount = 2,
                    OrderValue = 500000,
                    FeeAmount = 20000,
                    FinalAmount = 480000,
                    CancelType = "Khách hàng yêu cầu hủy",
                    CancelReason = "Bận việc đột xuất"
                }
            };

            var mockResponse = new ReportCancelDetailResponse
            {
                GridData = mockGridData,
                Footer = new ReportCancelDetailFooter
                {
                    TotalRecords = 1,
                    TotalSeatCount = 2,
                    TotalOrderValue = 500000,
                    TotalFeeAmount = 20000,
                    TotalFinalAmount = 480000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_CancelDetail(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = controller.ReportCancelDetail_Partial(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: 25,
                cancelType: "Khách hàng yêu cầu hủy",
                keyword: "Ticket",
                pageIndex: 1,
                pageSize: 10
            ) as PartialViewResult;

            Assert.NotNull(result);
            var model = result.Model as ReportCancelDetailResponse;
            Assert.NotNull(model);
            Assert.Single(model.GridData);
            Assert.Equal("SMT-CANCEL-001", model.GridData[0].OrderCode);
            Assert.Equal(5, controller.ViewBag.TotalRecords);
            Assert.Equal(1, controller.ViewBag.PageIndex);
            Assert.Equal(10, controller.ViewBag.PageSize);
        }

        [Fact]
        public async Task Test_ReportController_ReportCancelDetail_ExportToExcel_Returns_FileResult()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 1;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportCancelDetail>
            {
                new ReportCancelDetail
                {
                    STT = "1",
                    PurchaseTime = DateTime.Now.AddDays(-2).ToString("dd/MM/yyyy HH:mm:ss"),
                    CancelTime = DateTime.Now.AddDays(-1).ToString("dd/MM/yyyy HH:mm:ss"),
                    OrderCode = "SMT-CANCEL-002",
                    ShowName = "Vở Nhạc Kịch Sắc Màu 2026",
                    ScheduleTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                    CustomerName = "Trần Thị Bích",
                    CustomerEmail = "bich@example.com",
                    CustomerPhone = "0987654321",
                    SeatCount = 1,
                    OrderValue = 250000,
                    FeeAmount = 10000,
                    FinalAmount = 240000,
                    PaymentMethod = "VNPAY",
                    Description = "Đã hoàn tiền",
                    CancelType = "Hệ thống tự động hủy quá hạn",
                    CancelReason = "Quá hạn thanh toán 15 phút"
                }
            };

            var mockResponse = new ReportCancelDetailResponse
            {
                GridData = mockGridData,
                Footer = new ReportCancelDetailFooter
                {
                    TotalRecords = 1,
                    TotalSeatCount = 1,
                    TotalOrderValue = 250000,
                    TotalFeeAmount = 10000,
                    TotalFinalAmount = 240000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_CancelDetail(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = await controller.ReportCancelDetail_ExportToExcel(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: 25,
                cancelType: "",
                keyword: ""
            );

            Assert.NotNull(result);
            var fileResult = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileResult.ContentType);
            Assert.NotNull(fileResult.FileContents);
            Assert.True(fileResult.FileContents.Length > 0, "Generated Excel file must not be empty!");
        }
    }
}
