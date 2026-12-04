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
    public class ReportSalesDetailTests
    {
        [Fact]
        public void Test_ReportSalesDetail_DTO_Properties_SchemaValidation()
        {
            // Verify all 20+ Tech Spec properties exist on ReportSalesDetail DTO
            var dtoType = typeof(ReportSalesDetail);
            var expectedProperties = new[]
            {
                "STT", "OrderTime", "OrderTimeStr", "OrderCode", "TransactionCode",
                "PartnerCode", "ShowName", "HallName", "ScheduleTime", "ScheduleTimeStr",
                "CustomerName", "CustomerEmail", "CustomerPhone",
                "SeatCount", "SeatNames", "OrderValue", "FeeAmount", "VoucherCode",
                "DiscountAmount", "FinalAmount", "PaymentMethod", "Description"
            };

            foreach (var propName in expectedProperties)
            {
                var prop = dtoType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                Assert.True(prop != null, $"Property '{propName}' is missing on ReportSalesDetail DTO model!");
            }
        }

        [Fact]
        public void Test_ReportSalesDetailResponse_Contains_GridData_And_Footer()
        {
            // Verify ReportSalesDetailResponse structure
            var response = new ReportSalesDetailResponse();
            Assert.NotNull(response.GridData);
            Assert.NotNull(response.Footer);

            // Verify Footer properties
            var footerType = typeof(ReportSalesDetailFooter);
            Assert.NotNull(footerType.GetProperty("TotalRecords"));
            Assert.NotNull(footerType.GetProperty("SumSeatCount"));
            Assert.NotNull(footerType.GetProperty("SumOrderValue"));
            Assert.NotNull(footerType.GetProperty("SumFeeAmount"));
            Assert.NotNull(footerType.GetProperty("SumDiscountAmount"));
            Assert.NotNull(footerType.GetProperty("SumFinalAmount"));
        }

        [Fact]
        public void Test_ReportController_ReportSalesDetail_Partial_Returns_PartialView()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 10;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportSalesDetail>
            {
                new ReportSalesDetail
                {
                    STT = "1",
                    OrderCode = "SMT-2026-001",
                    ShowName = "Vở Nhạc Kịch Sắc Màu 2026",
                    SeatNames = "A1, A2",
                    FinalAmount = 500000
                }
            };

            var mockResponse = new ReportSalesDetailResponse
            {
                GridData = mockGridData,
                Footer = new ReportSalesDetailFooter
                {
                    TotalRecords = 1,
                    SumSeatCount = 2,
                    SumFinalAmount = 500000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_SalesDetail(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = controller.ReportSalesDetail_Partial(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: 25,
                keyWord: "Ticket",
                pageIndex: 1,
                pageSize: 10
            ) as PartialViewResult;

            Assert.NotNull(result);
            var model = result.Model as ReportSalesDetailResponse;
            Assert.NotNull(model);
            Assert.Single(model.GridData);
            Assert.Equal("SMT-2026-001", model.GridData[0].OrderCode);
            Assert.Equal(10, controller.ViewBag.TotalRecords);
            Assert.Equal(1, controller.ViewBag.PageIndex);
            Assert.Equal(10, controller.ViewBag.PageSize);
        }

        [Fact]
        public async Task Test_ReportController_ReportSalesDetail_ExportToExcel_Returns_FileResult()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 1;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportSalesDetail>
            {
                new ReportSalesDetail
                {
                    STT = "1",
                    OrderTime = DateTime.Now,
                    OrderCode = "SMT-2026-99887",
                    TransactionCode = "TX-1002",
                    PartnerCode = "PARTNER-01",
                    ShowName = "Vở Nhạc Kịch Sắc Màu 2026",
                    HallName = "Rạp Sân khấu vuông",
                    ScheduleTime = DateTime.Now,
                    CustomerName = "Nguyễn Văn An",
                    CustomerEmail = "an@example.com",
                    CustomerPhone = "0912345678",
                    SeatCount = 2,
                    SeatNames = "Hàng A (A1, A2)",
                    OrderValue = "500.000",
                    FeeAmount = 20000,
                    VoucherCode = "VOUCHER-50K",
                    DiscountAmount = 50000,
                    FinalAmount = 470000,
                    PaymentMethod = "VNPAY",
                    Description = "Đã thanh toán thành công"
                }
            };

            var mockResponse = new ReportSalesDetailResponse
            {
                GridData = mockGridData,
                Footer = new ReportSalesDetailFooter
                {
                    TotalRecords = 1,
                    SumSeatCount = 2,
                    SumFeeAmount = 20000,
                    SumDiscountAmount = 50000,
                    SumFinalAmount = 470000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_SalesDetail(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = await controller.ReportSalesDetail_ExportToExcel(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: 25,
                keyWord: ""
            );

            Assert.NotNull(result);
            var fileResult = Assert.IsType<FileContentResult>(result);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileResult.ContentType);
            Assert.NotNull(fileResult.FileContents);
            Assert.True(fileResult.FileContents.Length > 0, "Generated Excel file must not be empty!");
        }
    }
}
