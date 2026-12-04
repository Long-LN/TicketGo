using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Model.Admin.Enums;
using Service.Admin.IService;
using System.Globalization;

namespace Service.Admin.Service
{
    public class DashboardService : IDashboardService
    {
        private readonly IDashboardDAO dashboardDAO;

        public DashboardService(IDashboardDAO dashboardDAO)
        {
            this.dashboardDAO = dashboardDAO;
        }

        public Task<DataResponsive<DashboardOverview_ResponseData>> GetDashboardOverview(DashboardOverview_RequestData requestData)
        {
            var responseData = new DataResponsive<DashboardOverview_ResponseData>();
            var returnData = new DashboardOverview_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var selectedMonth = ResolveSelectedMonth(requestData.Year, requestData.Month);
                var responseCode = EResponseCode.FAIL.Id;
                var responseMessage = EResponseCode.FAIL.Name;

                TryPopulateOverviewFromAdminDashboard(selectedMonth, returnData, out responseCode, out responseMessage);
                responseData.returnData(returnData, responseCode, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<DashboardSalesVelocity_ResponseData>> GetDashboardSalesVelocity(DashboardSalesVelocity_RequestData requestData)
        {
            var responseData = new DataResponsive<DashboardSalesVelocity_ResponseData>();
            var returnData = new DashboardSalesVelocity_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var rawResponse = dashboardDAO.GetDashboardSalesVelocity(new GetDashboardSalesVelocityRequest
                {
                    ShowId = requestData.ShowId,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                });

                returnData.Items = MapSalesVelocityItems(rawResponse.Items);
                responseData.returnData(returnData, NormalizeSuccessCode(rawResponse.ResponseCode), rawResponse.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<DashboardOccupancyHeatmap_ResponseData>> GetDashboardOccupancyHeatmap(DashboardOccupancyHeatmap_RequestData requestData)
        {
            var responseData = new DataResponsive<DashboardOccupancyHeatmap_ResponseData>();
            var returnData = new DashboardOccupancyHeatmap_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var rawResponse = dashboardDAO.GetDashboardOccupancyHeatmap(new GetDashboardOccupancyHeatmapRequest
                {
                    ShowId = requestData.ShowId,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                });

                returnData.Items = MapOccupancyItems(rawResponse.Items);
                responseData.returnData(returnData, NormalizeSuccessCode(rawResponse.ResponseCode), rawResponse.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<DashboardChannelDemographics_ResponseData>> GetDashboardChannelDemographics(DashboardChannelDemographics_RequestData requestData)
        {
            var responseData = new DataResponsive<DashboardChannelDemographics_ResponseData>();
            var returnData = new DashboardChannelDemographics_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var rawResponse = dashboardDAO.GetDashboardChannelDemographics(new GetDashboardChannelDemographicsRequest
                {
                    ShowId = requestData.ShowId,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                });

                returnData.Channels = MapChannelSlices(rawResponse.Items);
                responseData.returnData(returnData, NormalizeSuccessCode(rawResponse.ResponseCode), rawResponse.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<DashboardFinanceRecon_ResponseData>> GetDashboardFinanceRecon(DashboardFinanceRecon_RequestData requestData)
        {
            var responseData = new DataResponsive<DashboardFinanceRecon_ResponseData>();
            var returnData = new DashboardFinanceRecon_ResponseData();
            NLogLogger.LogInfo($"requestData: {requestData}");

            try
            {
                var rawResponse = dashboardDAO.GetDashboardFinanceRecon(new GetDashboardFinanceReconRequest
                {
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                });

                returnData.Summary = MapFinanceSummary(rawResponse.Summary);
                returnData.Items = MapFinanceDetailItems(rawResponse.Items);
                responseData.returnData(returnData, NormalizeSuccessCode(rawResponse.ResponseCode), rawResponse.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            NLogLogger.LogInfo($"responseData: {responseData}");
            return Task.FromResult(responseData);
        }

        private bool TryPopulateOverviewFromAdminDashboard(DateTime selectedMonth, DashboardOverview_ResponseData returnData, out int responseCode, out string responseMessage)
        {
            responseCode = EResponseCode.FAIL.Id;
            responseMessage = EResponseCode.FAIL.Name;

            try
            {
                var rawResponse = dashboardDAO.GetDashboardAdminOverview(new GetDashboardAdminRequest
                {
                    Year = selectedMonth.Year,
                    Month = selectedMonth.Month
                });

                if (!IsSuccessCode(rawResponse.ResponseCode))
                {
                    responseCode = rawResponse.ResponseCode;
                    responseMessage = rawResponse.ResponseMessage;
                    NLogLogger.LogWarning($"CMS_SP_Admin_GetDashboard returned ResponseCode = {responseCode}. Message = {responseMessage}.");
                    return false;
                }

                if (!HasCompleteAdminOverview(rawResponse))
                {
                    responseCode = EResponseCode.FAIL.Id;
                    responseMessage = "CMS_SP_Admin_GetDashboard returned incomplete dashboard data.";
                    NLogLogger.LogWarning(responseMessage);
                    return false;
                }

                var summary = rawResponse.Summary.First();
                var selectedMonthEnd = GetMonthEnd(selectedMonth);
                var filterYear = ToNullableInt(summary.FilterYear) ?? selectedMonth.Year;
                var filterMonth = ToNullableInt(summary.FilterMonth) ?? selectedMonth.Month;
                var summaryMonth = new DateTime(filterYear, Math.Clamp(filterMonth, 1, 12), 1);

                returnData.Year = summaryMonth.Year;
                returnData.Month = summaryMonth.Month;
                returnData.PeriodStart = summary.PeriodStart ?? summaryMonth;
                returnData.PeriodEnd = summary.PeriodEnd ?? selectedMonthEnd;
                returnData.Revenue = BuildKpiMetricFromSummary(
                    ToDecimal(summary.Revenue),
                    summary.RevenueGrowth,
                    summary.PreviousRevenue,
                    "currency",
                    0,
                    higherIsBetter: true);
                returnData.TicketsSold = BuildKpiMetricFromSummary(
                    ToDecimal(summary.TicketsSold),
                    summary.TicketsGrowth,
                    summary.PreviousTicketsSold,
                    "number",
                    0,
                    higherIsBetter: true);
                returnData.OccupancyRate = BuildKpiMetricFromSummary(
                    FirstNonNullDecimal(summary.OccupancyRate, summary.AvgFillRate),
                    summary.FillRateGrowth,
                    summary.PreviousOccupancyRate,
                    "percent",
                    1,
                    higherIsBetter: true);
                returnData.CancellationRate = BuildKpiMetricFromSummary(
                    FirstNonNullDecimal(summary.CancellationRate, summary.CancelRate),
                    summary.CancelRateGrowth,
                    summary.PreviousCancellationRate,
                    "percent",
                    1,
                    higherIsBetter: false);
                returnData.RevenueChart = BuildRevenueChart(selectedMonth, rawResponse.RevenueByDay);
                returnData.Channels = MapChannelSlices(rawResponse.ChannelShares);
                returnData.UpcomingSchedules = MapUpcomingSchedules(rawResponse.UpcomingSchedules);
                returnData.TopShows = MapTopShows(rawResponse.TopShows);

                responseCode = NormalizeSuccessCode(rawResponse.ResponseCode);
                responseMessage = rawResponse.ResponseMessage;
                return true;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseCode = EResponseCode.EXCEPTION.Id;
                responseMessage = EResponseCode.EXCEPTION.Name;
                NLogLogger.LogWarning("CMS_SP_Admin_GetDashboard threw an exception.");
                return false;
            }
        }

        private static DashboardKpiMetricModel BuildKpiMetricFromSummary(
            decimal currentValue,
            object? growthValue,
            object? previousValue,
            string valueType,
            int decimalPlaces,
            bool higherIsBetter)
        {
            var resolvedPreviousValue = ResolvePreviousValue(currentValue, growthValue, previousValue);
            var changePercent = ResolveChangePercent(growthValue, currentValue, resolvedPreviousValue);
            var isIncrease = changePercent >= 0m;
            var isPositiveTrend = higherIsBetter
                ? changePercent >= 0m
                : changePercent <= 0m;

            return new DashboardKpiMetricModel
            {
                Value = Math.Round(currentValue, decimalPlaces, MidpointRounding.AwayFromZero),
                PreviousValue = Math.Round(resolvedPreviousValue, decimalPlaces, MidpointRounding.AwayFromZero),
                ChangePercent = Math.Round(Math.Abs(changePercent), 1, MidpointRounding.AwayFromZero),
                IsIncrease = isIncrease,
                IsPositiveTrend = isPositiveTrend,
                ValueType = valueType,
                DecimalPlaces = decimalPlaces
            };
        }

        private static DashboardRevenueChartModel BuildRevenueChart(
            DateTime selectedMonth,
            IEnumerable<DashboardAdminRevenueByDayRawItem> revenueByDay)
        {
            var labels = Enumerable.Range(1, DateTime.DaysInMonth(selectedMonth.Year, selectedMonth.Month))
                .Select(day => day.ToString("00", CultureInfo.InvariantCulture))
                .ToList();
            var currentLookup = (revenueByDay ?? Enumerable.Empty<DashboardAdminRevenueByDayRawItem>())
                .Where(x => x.DayOfMonth > 0)
                .ToDictionary(
                    x => x.DayOfMonth,
                    x => Math.Round(ToDecimal(x.CurrentRevenue), 0, MidpointRounding.AwayFromZero));
            var previousLookup = (revenueByDay ?? Enumerable.Empty<DashboardAdminRevenueByDayRawItem>())
                .Where(x => x.DayOfMonth > 0)
                .ToDictionary(
                    x => x.DayOfMonth,
                    x => Math.Round(ToDecimal(x.PreviousRevenue), 0, MidpointRounding.AwayFromZero));

            return new DashboardRevenueChartModel
            {
                CurrentPeriodLabel = $"Tháng {selectedMonth.Month}/{selectedMonth.Year}",
                PreviousPeriodLabel = $"Tháng {selectedMonth.AddMonths(-1).Month}/{selectedMonth.AddMonths(-1).Year}",
                Labels = labels,
                CurrentPeriodRevenue = labels
                    .Select(label => currentLookup.TryGetValue(ToInt(label), out var amount) ? amount : 0m)
                    .ToList(),
                PreviousPeriodRevenue = labels
                    .Select(label => previousLookup.TryGetValue(ToInt(label), out var amount) ? amount : 0m)
                    .ToList()
            };
        }

        private static List<DashboardChannelSliceModel> MapChannelSlices(IEnumerable<DashboardAdminChannelShareRawItem> rawItems)
        {
            var items = (rawItems ?? Enumerable.Empty<DashboardAdminChannelShareRawItem>())
                .Select(x => new DashboardChannelSliceModel
                {
                    ChannelType = x.CustomerType?.Trim() ?? string.Empty,
                    OrderCount = 0,
                    TicketCount = ToInt(x.TicketShare),
                    Revenue = Math.Round(ToDecimal(x.RevenueShare), 0, MidpointRounding.AwayFromZero)
                })
                .OrderByDescending(x => x.TicketCount)
                .ThenByDescending(x => x.Revenue)
                .ToList();

            var totalTickets = items.Sum(x => x.TicketCount);
            var totalOrders = items.Sum(x => x.OrderCount);
            foreach (var item in items)
            {
                var ratioSource = totalTickets > 0
                    ? (decimal)item.TicketCount / totalTickets * 100m
                    : totalOrders > 0
                        ? (decimal)item.OrderCount / totalOrders * 100m
                        : 0m;
                item.RatioPercent = Math.Round(ratioSource, 1, MidpointRounding.AwayFromZero);
            }

            return items;
        }

        private static List<DashboardChannelSliceModel> MapChannelSlices(IEnumerable<DashboardChannelDemographicsRawItem> rawItems)
        {
            var items = (rawItems ?? Enumerable.Empty<DashboardChannelDemographicsRawItem>())
                .Select(x => new DashboardChannelSliceModel
                {
                    ChannelType = x.ChannelType?.Trim() ?? string.Empty,
                    OrderCount = ToInt(x.OrderCount),
                    TicketCount = ToInt(x.TicketCount),
                    Revenue = Math.Round(ToDecimal(x.Revenue), 0, MidpointRounding.AwayFromZero)
                })
                .OrderByDescending(x => x.TicketCount)
                .ThenByDescending(x => x.Revenue)
                .ToList();

            var totalTickets = items.Sum(x => x.TicketCount);
            var totalOrders = items.Sum(x => x.OrderCount);
            foreach (var item in items)
            {
                var ratioSource = totalTickets > 0
                    ? (decimal)item.TicketCount / totalTickets * 100m
                    : totalOrders > 0
                        ? (decimal)item.OrderCount / totalOrders * 100m
                        : 0m;
                item.RatioPercent = Math.Round(ratioSource, 1, MidpointRounding.AwayFromZero);
            }

            return items;
        }

        private static List<DashboardUpcomingScheduleModel> MapUpcomingSchedules(IEnumerable<DashboardUpcomingScheduleRawItem> rawItems)
        {
            return (rawItems ?? Enumerable.Empty<DashboardUpcomingScheduleRawItem>())
                .Select(x => new DashboardUpcomingScheduleModel
                {
                    ScheduleId = x.ScheduleId,
                    ShowName = x.ShowName?.Trim() ?? string.Empty,
                    StartTime = x.StartTime,
                    Status = x.Status?.Trim() ?? string.Empty,
                    HallName = x.HallName?.Trim() ?? string.Empty,
                    TotalSeats = ToInt(x.TotalSeats),
                    OccupiedSeats = ToInt(x.OccupiedSeats),
                    FillRate = Math.Round(ToDecimal(x.FillRate), 1, MidpointRounding.AwayFromZero)
                })
                .OrderByDescending(x => x.FillRate)
                .ThenBy(x => x.StartTime ?? DateTime.MaxValue)
                .ThenBy(x => x.ShowName)
                .ToList();
        }

        private static List<DashboardTopShowModel> MapTopShows(IEnumerable<DashboardOverviewTopShowRawItem> rawItems)
        {
            return (rawItems ?? Enumerable.Empty<DashboardOverviewTopShowRawItem>())
                .Select(x => new DashboardTopShowModel
                {
                    ShowId = x.ShowID,
                    ShowName = x.ShowName?.Trim() ?? string.Empty,
                    PosterUrl = x.PosterUrl?.Trim() ?? string.Empty,
                    OrderCount = ToInt(x.OrderCount),
                    TicketsSold = ToInt(x.TicketsSold),
                    Revenue = Math.Round(ToDecimal(x.Revenue), 0, MidpointRounding.AwayFromZero)
                })
                .ToList();
        }

        private static List<DashboardSalesVelocityItemModel> MapSalesVelocityItems(IEnumerable<DashboardSalesVelocityRawItem> rawItems)
        {
            return (rawItems ?? Enumerable.Empty<DashboardSalesVelocityRawItem>())
                .Select(x => new DashboardSalesVelocityItemModel
                {
                    SaleDate = x.SaleDate,
                    OrderCount = ToInt(x.OrderCount),
                    TicketsSold = ToInt(x.TicketsSold),
                    DailyRevenue = Math.Round(ToDecimal(x.DailyRevenue), 0, MidpointRounding.AwayFromZero)
                })
                .OrderBy(x => x.SaleDate)
                .ToList();
        }

        private static List<DashboardOccupancyHeatmapItemModel> MapOccupancyItems(IEnumerable<DashboardOccupancyHeatmapRawItem> rawItems)
        {
            return (rawItems ?? Enumerable.Empty<DashboardOccupancyHeatmapRawItem>())
                .Select(x => new DashboardOccupancyHeatmapItemModel
                {
                    ShowName = x.ShowName?.Trim() ?? string.Empty,
                    StartTime = x.StartTime,
                    ScheduleId = x.ScheduleId,
                    SoldSeats = ToInt(x.SoldSeats),
                    CheckedInSeats = ToInt(x.CheckedInSeats),
                    TotalCapacity = ToInt(x.TotalCapacity),
                    OccupancyRate = Math.Round(ToDecimal(x.OccupancyRate), 2, MidpointRounding.AwayFromZero)
                })
                .OrderByDescending(x => x.StartTime ?? DateTime.MinValue)
                .ToList();
        }

        private static DashboardFinanceReconSummaryModel MapFinanceSummary(DashboardFinanceReconSummaryRawItem rawItem)
        {
            return new DashboardFinanceReconSummaryModel
            {
                TotalRevenue = Math.Round(ToDecimal(rawItem?.TotalRevenue), 0, MidpointRounding.AwayFromZero),
                TotalDiscount = Math.Round(ToDecimal(rawItem?.TotalDiscount), 0, MidpointRounding.AwayFromZero),
                TotalRefunds = Math.Round(ToDecimal(rawItem?.TotalRefunds), 0, MidpointRounding.AwayFromZero)
            };
        }

        private static List<DashboardFinanceReconDetailModel> MapFinanceDetailItems(IEnumerable<DashboardFinanceReconDetailRawItem> rawItems)
        {
            return (rawItems ?? Enumerable.Empty<DashboardFinanceReconDetailRawItem>())
                .Select(x => new DashboardFinanceReconDetailModel
                {
                    ReportDate = x.ReportDate,
                    OrderCount = ToInt(x.OrderCount),
                    DayRevenue = Math.Round(ToDecimal(x.DayRevenue), 0, MidpointRounding.AwayFromZero),
                    DayDiscount = Math.Round(ToDecimal(x.DayDiscount), 0, MidpointRounding.AwayFromZero),
                    DayRefunds = Math.Round(ToDecimal(x.DayRefunds), 0, MidpointRounding.AwayFromZero)
                })
                .OrderByDescending(x => x.ReportDate ?? DateTime.MinValue)
                .ToList();
        }

        private static DateTime ResolveSelectedMonth(int year, int month)
        {
            var today = DateTime.Today;
            var safeYear = year is >= 2000 and <= 3000 ? year : today.Year;
            var safeMonth = month is >= 1 and <= 12 ? month : today.Month;
            return new DateTime(safeYear, safeMonth, 1);
        }

        private static DateTime GetMonthEnd(DateTime monthStart)
        {
            return new DateTime(monthStart.Year, monthStart.Month, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
        }

        private static decimal FirstNonNullDecimal(params object?[] values)
        {
            foreach (var value in values)
            {
                if (value != null && value != DBNull.Value)
                {
                    return ToDecimal(value);
                }
            }

            return 0m;
        }

        private static decimal ResolvePreviousValue(decimal currentValue, object? growthValue, object? previousValue)
        {
            if (previousValue != null && previousValue != DBNull.Value)
            {
                return ToDecimal(previousValue);
            }

            if (growthValue == null || growthValue == DBNull.Value)
            {
                return 0m;
            }

            var growth = ToDecimal(growthValue);
            var divisor = 1m + (growth / 100m);
            if (divisor == 0m)
            {
                return 0m;
            }

            return currentValue / divisor;
        }

        private static decimal ResolveChangePercent(object? growthValue, decimal currentValue, decimal previousValue)
        {
            if (growthValue != null && growthValue != DBNull.Value)
            {
                return ToDecimal(growthValue);
            }

            if (previousValue == 0m)
            {
                return 0m;
            }

            return (currentValue - previousValue) / previousValue * 100m;
        }

        private static bool HasCompleteAdminOverview(GetDashboardAdminRawResponse rawResponse)
        {
            return rawResponse?.Summary?.Count > 0;
        }

        private static bool IsSuccessCode(int code)
        {
            return code >= 0;
        }

        private static int NormalizeSuccessCode(int code)
        {
            return code >= 0 ? EResponseCode.SUCCESS.Id : code;
        }

        private static int ToInt(object? value)
        {
            return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static int? ToNullableInt(object? value)
        {
            return value == null || value == DBNull.Value ? null : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static decimal ToDecimal(object? value)
        {
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }
    }
}
