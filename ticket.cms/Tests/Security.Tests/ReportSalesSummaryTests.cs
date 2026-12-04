using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using CMS.Controllers;

namespace Security.Tests
{
    public class ReportSalesSummaryTests
    {
        [Fact]
        public void Test_ReportSalesSummary_DTO_Properties_SchemaValidation()
        {
            // Verify properties exist on ReportSalesSummary DTO
            var dtoType = typeof(ReportSalesSummary);
            var expectedProperties = new[]
            {
                "ScheduleId", "StartTime", "ShowName",
                "TotalOrderCount", "PaidOrderCount", "CanceledOrderCount",
                "TotalSeatCount", "PaidSeatCount", "CanceledSeatCount",
                "CheckedInSeats", "NotCheckedInSeats",
                "OccupancyRate", "TotalRevenue"
            };

            foreach (var propName in expectedProperties)
            {
                var prop = dtoType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                Assert.True(prop != null, $"Property '{propName}' is missing on ReportSalesSummary DTO model!");
            }
        }

        [Fact]
        public void Test_ReportSalesSummaryResponse_Contains_GridData_And_Footer()
        {
            // Verify ReportSalesSummaryResponse structure
            var response = new ReportSalesSummaryResponse();
            Assert.NotNull(response.GridData);
            Assert.NotNull(response.Footer);

            // Verify Footer properties
            var footerType = typeof(ReportSalesSummaryFooter);
            var expectedFooterProps = new[]
            {
                "TotalRecords", "TotalOrderCount", "PaidOrderCount", "CanceledOrderCount",
                "TotalSeatCount", "PaidSeatCount", "CanceledSeatCount",
                "CheckedInSeats", "NotCheckedInSeats",
                "OccupancyRate", "TotalRevenue"
            };

            foreach (var propName in expectedFooterProps)
            {
                var prop = footerType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                Assert.True(prop != null, $"Property '{propName}' is missing on ReportSalesSummaryFooter DTO model!");
            }
        }

        [Fact]
        public void Test_ReportController_ReportSalesSummary_Partial_Returns_PartialView()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 10;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportSalesSummary>
            {
                new ReportSalesSummary
                {
                    ScheduleId = 1,
                    StartTime = DateTime.Now,
                    ShowName = "Show Test",
                    TotalRevenue = 1000000
                }
            };

            var mockResponse = new ReportSalesSummaryResponse
            {
                GridData = mockGridData,
                Footer = new ReportSalesSummaryFooter
                {
                    TotalRecords = 1,
                    TotalRevenue = 1000000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_RevenueSummary(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = controller.ReportSalesSummary_Partial(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: null,
                keyWord: "Ticket",
                pageIndex: 1,
                pageSize: 10
            ) as PartialViewResult;

            Assert.NotNull(result);
            var model = result.Model as ReportSalesSummaryResponse;
            Assert.NotNull(model);
            Assert.Single(model.GridData);
            Assert.Equal("Show Test", model.GridData[0].ShowName);
            Assert.Equal(10, controller.ViewBag.TotalRecords);
            Assert.Equal(1, controller.ViewBag.PageIndex);
            Assert.Equal(10, controller.ViewBag.PageSize);
        }

        [Fact]
        public async Task Test_ReportController_ReportSalesSummary_ExportToExcel_Returns_FileResult()
        {
            var mockLogger = new Mock<ILogger<HomeController>>();
            var mockReportDAO = new Mock<IReportDAO>();
            var mockShowDAO = new Mock<DataAccess.Ticket.DAOImpl.IShowDAO>();
            var mockScheduleDAO = new Mock<IScheduleDAO>();

            int totalRecords = 1;
            int code = 1;
            string message = "Success";

            var mockGridData = new List<ReportSalesSummary>
            {
                new ReportSalesSummary
                {
                    ScheduleId = 1,
                    StartTime = DateTime.Now,
                    ShowName = "Show Test",
                    TotalRevenue = 1000000
                }
            };

            var mockResponse = new ReportSalesSummaryResponse
            {
                GridData = mockGridData,
                Footer = new ReportSalesSummaryFooter
                {
                    TotalRecords = 1,
                    TotalRevenue = 1000000
                }
            };

            mockReportDAO.Setup(dao => dao.Report_RevenueSummary(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<int?>(),
                It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
                out totalRecords, out code, out message))
                .Returns(mockResponse);

            var controller = new ReportController(mockLogger.Object, mockReportDAO.Object, mockShowDAO.Object, mockScheduleDAO.Object);

            var result = await controller.ReportSalesSummary_ExportToExcel(
                fromDate: "22/09/2026 00:00:00",
                toDate: "23/09/2026 23:59:59",
                showID: 10,
                scheduleID: null,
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
