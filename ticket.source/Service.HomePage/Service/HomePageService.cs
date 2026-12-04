using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Model.HomePage;
using Service.HomePage.IService;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Service.HomePage.Service
{
    public class HomePageService : IHomePageService
    {
        private readonly IHomePageDAO homePageDAO;
        private readonly ITicketDAO ticketDAO;

        public HomePageService(IHomePageDAO homePageDAO, ITicketDAO ticketDAO)
        {
            this.homePageDAO = homePageDAO;
            this.ticketDAO = ticketDAO;
        }


        public async Task<DataResponsive<GlobalSearchResponseModel>> GlobalSearch(GlobalSearchRequestData request, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<GlobalSearchResponseModel>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (string.IsNullOrWhiteSpace(request.Keyword))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập từ khóa tìm kiếm.");
            }
            var keyword = request.Keyword.Trim();
            if (keyword.Length > 200)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Từ khóa tìm kiếm không được vượt quá 200 ký tự.");
            }
            if (request.LimitPerType < 1 || request.LimitPerType > 50)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Giới hạn mỗi nhóm phải từ 1 đến 50.");
            }
            var type = request.Type?.Trim().ToUpperInvariant() ?? "ALL";
            if (type is not ("ALL" or "SHOW" or "VIDEO" or "NEWS" or "SERVICE"))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Nhóm tìm kiếm không hợp lệ.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var queryTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            queryTimeout.CancelAfter(TimeSpan.FromSeconds(4));
            try
            {
                var result = await homePageDAO.GlobalSearchAsync(new GlobalSearchRequest
                {
                    Keyword = keyword,
                    LimitPerType = request.LimitPerType,
                    Type = type
                }, queryTimeout.Token);
                if (result.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }
                var data = new GlobalSearchResponseModel
                {
                    TotalMatches = result.TotalMatches,
                    Items = result.Items.Select(item => new GlobalSearchItemModel
                    {
                        EntityType = item.EntityType,
                        EntityTypeName = item.EntityTypeName,
                        EntityId = item.EntityId,
                        Title = item.Title,
                        SubTitle = item.SubTitle,
                        ImageUrl = item.ImageUrl,
                        DetailUrl = item.DetailUrl,
                        ExtraInfo = item.ExtraInfo,
                        HighlightText = item.HighlightText,
                        OrderWeight = item.OrderWeight
                    }).ToList()
                };
                return response.returnData(data, result.ResponseCode, result.ResponseMessage);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException) when (queryTimeout.IsCancellationRequested)
            {
                return response.returnData(EResponseCode.EXCEPTION, "Tìm kiếm quá thời gian chờ. Vui lòng thử lại.");
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public DataResponsive<HomePageConsultationModel> SubmitConsultation(HomePageSubmitConsultationRequestData request)
        {
            var response = new DataResponsive<HomePageConsultationModel>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }

            var fullName = request.FullName?.Trim();
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập họ và tên, tối đa 100 ký tự.");
            }
            if (fullName.Length > 100)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập họ và tên, tối đa 100 ký tự.");
            }

            var phoneNumber = request.PhoneNumber?.Trim();
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return response.returnData(EResponseCode.MOBILE_INVALID);
            }
            if (!Regex.IsMatch(phoneNumber, @"\A[+0-9 ()-]{9,20}\z"))
            {
                return response.returnData(EResponseCode.MOBILE_INVALID);
            }
            if (!new PhoneAttribute().IsValid(phoneNumber))
            {
                return response.returnData(EResponseCode.MOBILE_INVALID);
            }

            var email = request.Email?.Trim();
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true && string.IsNullOrEmpty(email))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập email.");
            }
            if (email?.Length > 100)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Email không đúng định dạng hoặc vượt quá 100 ký tự.");
            }
            if (!string.IsNullOrEmpty(email) && !new EmailAddressAttribute().IsValid(email))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Email không đúng định dạng hoặc vượt quá 100 ký tự.");
            }

            var interestedProject = request.InterestedProject?.Trim();
            if (interestedProject?.Length > 200)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Dự án quan tâm không được vượt quá 200 ký tự.");
            }

            if (!string.IsNullOrEmpty(request.IpAddress) && !IPAddress.TryParse(request.IpAddress, out _))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Địa chỉ IP không hợp lệ.");
            }

            try
            {
                var daoResponse = homePageDAO.SubmitConsultation(new HomePageSubmitConsultationRequest
                {
                    FullName = fullName,
                    PhoneNumber = phoneNumber,
                    Email = string.IsNullOrEmpty(email) ? null : email,
                    InterestedProject = string.IsNullOrEmpty(interestedProject) ? null : interestedProject,
                    IpAddress = request.IpAddress
                });
                if (daoResponse.ResponseCode != EResponseCode.SUCCESS.Id)
                {
                    return response.returnData(daoResponse.ResponseCode, daoResponse.ResponseMessage);
                }
                if (daoResponse.SubmissionId <= 0)
                {
                    NLogLogger.LogWarning("SP nhận đăng ký tư vấn trả thành công nhưng thiếu SubmissionId.");
                    return response.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ.");
                }

                return response.returnData(new HomePageConsultationModel
                {
                    SubmissionId = daoResponse.SubmissionId
                }, EResponseCode.SUCCESS, daoResponse.ResponseMessage);
            }
            catch (Exception ex)
            {
                // Database exception messages can contain submitted personal data.
                NLogLogger.LogWarning($"Không gửi được đăng ký tư vấn ({ex.GetType().Name}).");
                return response.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ.");
            }
        }

        public DataResponsive<HomePageConsultationModel> SubmitTraining(HomePageSubmitTrainingRequestData request)
        {
            var response = new DataResponsive<HomePageConsultationModel>();
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
                return response.returnData(EResponseCode.DATA_NOT_FOUND);
            if (request == null)
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);

            var fullName = request.FullName?.Trim();
            var phone = request.PhoneNumber?.Trim();
            var email = request.Email?.Trim();
            var course = request.InterestedCourse?.Trim();
            if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập họ và tên, tối đa 100 ký tự.");
            if (string.IsNullOrWhiteSpace(phone) || !Regex.IsMatch(phone, @"\A[+0-9 ()-]{9,20}\z") || !new PhoneAttribute().IsValid(phone))
                return response.returnData(EResponseCode.MOBILE_INVALID);
            if (string.IsNullOrWhiteSpace(email) || email.Length > 100 || !new EmailAddressAttribute().IsValid(email))
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vui lòng nhập email hợp lệ, tối đa 100 ký tự.");
            if (course?.Length > 255)
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Khóa học quan tâm tối đa 255 ký tự.");
            if (!string.IsNullOrEmpty(request.IpAddress) && !IPAddress.TryParse(request.IpAddress, out _))
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Địa chỉ IP không hợp lệ.");
            try
            {
                var result = homePageDAO.SubmitTraining(new HomePageSubmitTrainingRequest
                {
                    FullName = fullName, PhoneNumber = phone, Email = email,
                    InterestedCourse = string.IsNullOrEmpty(course) ? null : course,
                    Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
                    IpAddress = request.IpAddress
                });
                if (result.ResponseCode != EResponseCode.SUCCESS.Id)
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                if (result.SubmissionId > 0)
                    return response.returnData(new HomePageConsultationModel { SubmissionId = result.SubmissionId }, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.LogWarning($"Không xác nhận được đăng ký đào tạo ({ex.GetType().Name}).");
            }
            return response.returnData(EResponseCode.EXCEPTION, "Chưa thể xác nhận đăng ký. Vui lòng liên hệ để được hỗ trợ trước khi gửi lại.");
        }

        public async Task<DataResponsive<HomePageAbout>> GetAbout(CancellationToken cancellationToken = default)
        {
            var result = new DataResponsive<HomePageAbout>();
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
                return result.returnData(EResponseCode.DATA_NOT_FOUND);
            try
            {
                var row = await homePageDAO.GetAboutAsync(cancellationToken);
                return row == null ? result.returnData(EResponseCode.DATA_NOT_FOUND)
                    : result.returnData(new HomePageAbout { ContentHTML = row.ContentHTML }, EResponseCode.SUCCESS);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                NLogLogger.LogWarning($"Không tải được nội dung giới thiệu ({ex.GetType().Name}).");
                return result.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HomePageContentModel>> GetHomePageContent(HomePageGetContentRequestData request, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<HomePageContentModel>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.ShowLimit < 1 || request.ShowLimit > 12)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.NewsLimit < 1 || request.NewsLimit > 12)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.CategoryID <= 0)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var aggregateTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            aggregateTimeout.CancelAfter(TimeSpan.FromSeconds(10));
            // The async DAO path owns a connection per operation and supports cancellation.
            var bannersTask = LoadContentSource(token => GetActiveBanners(token), aggregateTimeout.Token);
            var showsTask = LoadContentSource(
                token => GetHomeShows(new HomePageGetHomeShowsRequestData
                {
                    Limit = request.ShowLimit,
                    CategoryID = request.CategoryID
                }, token),
                aggregateTimeout.Token);
            var newsTask = LoadContentSource(
                token => GetLatestNews(new HomePageGetLatestNewsRequestData
                {
                    Limit = request.NewsLimit
                }, token),
                aggregateTimeout.Token);
            var partnersTask = LoadContentSource(token => GetSitePartners(token), aggregateTimeout.Token);
            await Task.WhenAll(bannersTask, showsTask, newsTask, partnersTask);
            var content = new HomePageContentModel
            {
                Banners = await bannersTask,
                Shows = await showsTask,
                News = await newsTask,
                Partners = await partnersTask
            };

            var detailTasks = new Dictionary<int, Task<DataResponsive<HomePageShowDetailModel>>>();
            var scheduleTasks = new Dictionary<int, Task<DataResponsive<List<ShowScheduleDropdownResponse>>>>();
            if (content.Shows.Status && content.Shows.ResponseCode == EResponseCode.SUCCESS.Id && content.Shows.Data != null)
            {
                // Enrich primary shows while the optional upcoming source is loading.
                foreach (var show in content.Shows.Data.Where(item => item != null).Take(request.ShowLimit))
                {
                    if (show.ShowID > 0 && !detailTasks.ContainsKey(show.ShowID))
                    {
                        detailTasks[show.ShowID] = LoadContentSource(
                            token => LoadShowDetail(new HomePageGetShowDetailRequestData
                            {
                                ShowID = show.ShowID
                            }, token),
                            aggregateTimeout.Token);
                        scheduleTasks[show.ShowID] = LoadContentSource(token => GetHomeShowSchedules(show.ShowID, token), aggregateTimeout.Token);
                    }
                }
            }

            var upcomingSourceFailed = false;
            if (request.CategoryID == null && content.Shows.Status
                && content.Shows.ResponseCode == EResponseCode.SUCCESS.Id && content.Shows.Data != null
                && content.Shows.Data.Count < request.ShowLimit)
            {
                var upcoming = await LoadContentSource(
                    token => GetUpcomingShows(new HomePageGetUpcomingShowsRequestData
                    {
                        Limit = request.ShowLimit
                    }, token),
                    aggregateTimeout.Token);
                if (upcoming.Status && upcoming.ResponseCode == EResponseCode.SUCCESS.Id && upcoming.Data != null)
                {
                    var showIds = content.Shows.Data.Where(show => show != null).Select(show => show.ShowID).ToHashSet();
                    foreach (var show in upcoming.Data.Take(request.ShowLimit))
                    {
                        if (show == null)
                        {
                            continue;
                        }
                        if (show.ShowID <= 0)
                        {
                            continue;
                        }
                        if (string.IsNullOrWhiteSpace(show.ShowName))
                        {
                            continue;
                        }
                        if (!showIds.Add(show.ShowID))
                        {
                            continue;
                        }
                        content.Shows.Data.Add(new HomePageShowModel
                        {
                            ShowID = show.ShowID,
                            ShowCode = show.ShowCode,
                            ShowName = show.ShowName,
                            ShortDescription = show.ShortDescription,
                            PosterUrl = show.PosterUrl,
                            AvatarUrl = show.AvatarUrl,
                            Duration = show.Duration,
                            Status = show.Status
                        });
                    }
                }
                else
                {
                    upcomingSourceFailed = true;
                }
            }

            var sections = new[]
            {
                content.Banners.Status && content.Banners.ResponseCode == EResponseCode.SUCCESS.Id && content.Banners.Data != null,
                content.Shows.Status && content.Shows.ResponseCode == EResponseCode.SUCCESS.Id && content.Shows.Data != null,
                content.News.Status && content.News.ResponseCode == EResponseCode.SUCCESS.Id && content.News.Data != null,
                content.Partners.Status && content.Partners.ResponseCode == EResponseCode.SUCCESS.Id && content.Partners.Data != null
            };

            var scheduleSourceFailed = false;
            if (sections[1])
            {
                // Check all bounded candidates before applying the visible-show quota.
                foreach (var show in content.Shows.Data!.Where(item => item != null))
                {
                    if (show.ShowID > 0 && !detailTasks.ContainsKey(show.ShowID))
                    {
                        detailTasks[show.ShowID] = LoadContentSource(
                            token => LoadShowDetail(new HomePageGetShowDetailRequestData
                            {
                                ShowID = show.ShowID
                            }, token),
                            aggregateTimeout.Token);
                        scheduleTasks[show.ShowID] = LoadContentSource(token => GetHomeShowSchedules(show.ShowID, token), aggregateTimeout.Token);
                    }
                }
                await Task.WhenAll(detailTasks.Values.Cast<Task>().Concat(scheduleTasks.Values));
                foreach (var detail in detailTasks)
                {
                    content.ShowDetails[detail.Key] = await detail.Value;
                }
                var now = DateTime.Now;
                var visibleShows = new List<HomePageShowModel>();
                foreach (var show in content.Shows.Data!.Where(item => item != null))
                {
                    if (visibleShows.Count >= request.ShowLimit)
                    {
                        break;
                    }
                    show.ScheduleStatusLabel = "Chưa tải được lịch diễn";
                    show.CanBook = false;
                    if (!scheduleTasks.TryGetValue(show.ShowID, out var scheduleTask))
                    {
                        visibleShows.Add(show);
                        scheduleSourceFailed = true;
                        continue;
                    }
                    var schedules = await scheduleTask;
                    var state = ResolveShowSchedule(schedules, show.ShowID, now);
                    if (!state.SourceSucceeded)
                    {
                        show.ScheduleStatusLabel = state.Label;
                        visibleShows.Add(show);
                        scheduleSourceFailed = true;
                        continue;
                    }
                    var selected = state.Schedule;
                    if (selected == null)
                    {
                        continue;
                    }
                    show.DisplayScheduleId = selected.ScheduleId;
                    show.ScheduleStatus = selected.Status?.Trim().ToUpperInvariant();
                    show.ScheduleStatusLabel = state.Label;
                    show.NearestScheduleTime = selected.StartTime;
                    show.CanBook = show.ScheduleStatus == "OPEN_SALE" && selected.StartTime > now;
                    if (content.ShowDetails.TryGetValue(show.ShowID, out var detail)
                        && detail.Status && detail.ResponseCode == EResponseCode.SUCCESS.Id
                        && detail.Data?.ShowID == show.ShowID)
                    {
                        detail.Data.DisplayScheduleId = show.DisplayScheduleId;
                        detail.Data.ScheduleStatus = show.ScheduleStatus;
                        detail.Data.ScheduleStatusLabel = show.ScheduleStatusLabel;
                        detail.Data.CanBook = show.CanBook;
                        detail.Data.IsOpenSale = show.CanBook;
                        detail.Data.NearestScheduleTime = selected.StartTime;
                    }
                    visibleShows.Add(show);
                }
                content.Shows.Data = visibleShows;
                var visibleIds = visibleShows.Select(show => show.ShowID).ToHashSet();
                foreach (var showId in content.ShowDetails.Keys.Where(showId => !visibleIds.Contains(showId)).ToList())
                {
                    content.ShowDetails.Remove(showId);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            var anySuccess = sections.Any(success => success);
            content.IsPartial = anySuccess && (upcomingSourceFailed || scheduleSourceFailed || sections.Any(success => !success)
                || content.ShowDetails.Values.Any(detail => !detail.Status
                    || detail.ResponseCode != EResponseCode.SUCCESS.Id || detail.Data == null));

            return response.returnData(content, anySuccess ? EResponseCode.SUCCESS : EResponseCode.EXCEPTION);
        }

        private static (bool SourceSucceeded, ShowScheduleDropdownResponse? Schedule, string Label) ResolveShowSchedule(
            DataResponsive<List<ShowScheduleDropdownResponse>> schedules, int showId, DateTime now)
        {
            if (!schedules.Status || schedules.ResponseCode != EResponseCode.SUCCESS.Id || schedules.Data == null)
            {
                return (false, null, "Chưa tải được lịch diễn");
            }
            foreach (var schedule in schedules.Data)
            {
                if (schedule == null)
                {
                    return (false, null, "Chưa tải được lịch diễn");
                }
                if (schedule.ScheduleId <= 0)
                {
                    return (false, null, "Chưa tải được lịch diễn");
                }
                if (schedule.ShowID != showId)
                {
                    return (false, null, "Chưa tải được lịch diễn");
                }
                if (schedule.StartTime == default)
                {
                    return (false, null, "Chưa tải được lịch diễn");
                }
            }

            var selected = schedules.Data.Where(schedule => schedule.StartTime > now)
                .OrderBy(schedule => schedule.Status?.Trim().ToUpperInvariant() switch
                {
                    "OPEN_SALE" => 0,
                    "READY" => 1,
                    "SOLD_OUT" => 2,
                    "CLOSE_SALE" => 3,
                    _ => 4
                })
                .ThenBy(schedule => schedule.StartTime)
                .ThenBy(schedule => schedule.ScheduleId)
                .FirstOrDefault(schedule => schedule.Status?.Trim().ToUpperInvariant() is "OPEN_SALE" or "READY" or "SOLD_OUT" or "CLOSE_SALE");
            if (selected == null)
            {
                if (schedules.Data.Any(schedule => schedule.Status?.Trim().ToUpperInvariant()
                    is not ("OPEN_SALE" or "READY" or "SOLD_OUT" or "CLOSE_SALE" or "PAUSED" or "RUNNING" or "ENDED" or "CANCELED")))
                {
                    return (false, null, "Trạng thái lịch đang cập nhật");
                }
                return (true, null, string.Empty);
            }

            // State transitions belong to DB/backend; only map the stored status for public display.
            var label = selected.Status.Trim().ToUpperInvariant() switch
            {
                "OPEN_SALE" => "Đang mở bán",
                "READY" => "Sắp diễn ra",
                "SOLD_OUT" => "Hết vé",
                "CLOSE_SALE" => "Đã đóng bán",
                _ => string.Empty
            };
            return (true, selected, label);
        }

        private async Task<DataResponsive<List<ShowScheduleDropdownResponse>>> GetHomeShowSchedules(int showId, CancellationToken cancellationToken)
        {
            var result = await homePageDAO.GetShowSchedulesAsync(showId, cancellationToken);
            return new DataResponsive<List<ShowScheduleDropdownResponse>>().returnData(
                result.Schedules,
                result.ResponseCode,
                result.ResponseMessage);
        }

        private async Task<DataResponsive<T>> LoadContentSource<T>(Func<CancellationToken, Task<DataResponsive<T>>> load, CancellationToken aggregateToken,
            string errorDescription = "Không tải được nguồn dữ liệu trang chủ trong thời gian cho phép.")
        {
            using var sourceTimeout = CancellationTokenSource.CreateLinkedTokenSource(aggregateToken);
            sourceTimeout.CancelAfter(TimeSpan.FromSeconds(4));
            try
            {
                sourceTimeout.Token.ThrowIfCancellationRequested();
                var result = await load(sourceTimeout.Token);
                if (!sourceTimeout.IsCancellationRequested && result != null)
                {
                    return result;
                }
            }
            catch (OperationCanceledException) when (sourceTimeout.IsCancellationRequested)
            {
                // Query cancellation is awaited before returning; no database work is left running in a disposed scope.
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
            }

            return new DataResponsive<T>().returnData(EResponseCode.EXCEPTION, errorDescription);
        }

        public async Task<DataResponsive<List<HomePageShowModel>>> GetHomeShows(HomePageGetHomeShowsRequestData requestData, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageShowModel>>();
            try
            {
                var reqDB = new HomePageGetHomeShowsRequest
                {
                    Limit = requestData.Limit,
                    CategoryID = requestData.CategoryID
                };

                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetHomeShowsAsync(reqDB, cancellationToken)
                    : homePageDAO.GetHomeShows(reqDB);

                var listModel = listDto.Select(x => new HomePageShowModel
                {
                    TargetAudience = x.TargetAudience,
                    NearestScheduleId = x.NearestScheduleId,
                    ShowID = x.ShowID,
                    ShowCode = x.ShowCode,
                    ShowName = x.ShowName,
                    Description = x.Description,
                    PosterUrl = x.PosterUrl,
                    AvatarUrl = x.AvatarUrl,
                    Duration = x.Duration,
                    Status = x.Status,
                    ShortDescription = x.ShortDescription,
                    MinPrice = x.MinPrice,
                    OpenSaleScheduleCount = x.OpenSaleScheduleCount,
                    NearestScheduleTime = x.NearestScheduleTime,
                    ListCategoryName = x.ListCategoryName
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<PagingResponse<HomePageMyOrderModel>>> GetMyOrders(HomePageGetMyOrdersRequestData requestData)
        {
            var response = new DataResponsive<PagingResponse<HomePageMyOrderModel>>();
            try
            {
                var reqDB = new HomePageGetMyOrdersRequest
                {
                    CustomerID = requestData.CustomerID,
                    Status = requestData.Status,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                int totalRecords;
                var listDto = homePageDAO.GetMyOrders(reqDB, out totalRecords);

                var listModel = listDto.Select(x => new HomePageMyOrderModel
                {
                    OrderID = x.OrderID,
                    PaymentCode = x.PaymentCode,
                    ShowName = x.ShowName,
                    Duration = x.Duration,
                    ScheduleTime = x.ScheduleTime,
                    OrderTime = x.OrderTime,
                    SubtotalAmount = x.SubtotalAmount,
                    DiscountAmount = x.DiscountAmount,
                    TotalAmount = x.TotalAmount,
                    Status = x.Status,
                    TotalTickets = x.TotalTickets
                }).ToList();

                var paging = new PagingResponse<HomePageMyOrderModel>
                {
                    Items = listModel,
                    TotalRecords = totalRecords,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                return response.returnData(paging, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<HomePageMyProfileModel>> GetMyProfile(HomePageGetMyProfileRequestData requestData)
        {
            var response = new DataResponsive<HomePageMyProfileModel>();
            try
            {
                var reqDB = new HomePageGetMyProfileRequest
                {
                    UserId = requestData.UserId
                };

                var result = homePageDAO.GetMyProfile(reqDB);

                if (result.ResponseCode <= 0)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }

                var data = new HomePageMyProfileModel
                {
                    UserId = result.UserId,
                    UserCode = result.UserCode,
                    Fullname = result.Fullname,
                    Email = result.Email,
                    Phone = result.Phone,
                    DoB = result.DoB,
                    Gender = result.Gender,
                    CreateAt = result.CreateAt
                };

                return response.returnData(data, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<List<HomePageMyTicketModel>>> GetMyTickets(HomePageGetMyTicketsRequestData requestData)
        {
            var response = new DataResponsive<List<HomePageMyTicketModel>>();
            try
            {
                var reqDB = new HomePageGetMyTicketsRequest
                {
                    CustomerID = requestData.CustomerID,
                    OrderID = requestData.OrderID
                };

                int resCode;
                string resMsg;
                var listDto = homePageDAO.GetMyTickets(reqDB, out resCode, out resMsg);

                if (resCode <= 0)
                {
                    return response.returnData(resCode, resMsg);
                }

                var listModel = listDto.Select(x => new HomePageMyTicketModel
                {
                    OrderID = x.OrderID,
                    PaymentCode = x.PaymentCode,
                    ShowName = x.ShowName,
                    HallName = x.HallName,
                    ScheduleTime = x.ScheduleTime,
                    OrderTime = x.OrderTime,
                    TotalAmount = x.TotalAmount,
                    Status = x.Status,
                    TicketCount = x.TicketCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, resMsg);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageTicketDetailModel>>> GetTicketDetail(HomePageGetTicketDetailRequestData requestData)
        {
            var response = new DataResponsive<List<HomePageTicketDetailModel>>();
            try
            {
                var reqDB = new HomePageGetTicketDetailRequest
                {
                    CustomerID = requestData.CustomerID,
                    OrderID = requestData.OrderID
                };

                int resCode;
                string resMsg;
                var listDto = homePageDAO.GetTicketDetail(reqDB, out resCode, out resMsg);

                if (resCode <= 0)
                {
                    return response.returnData(resCode, resMsg);
                }

                var listModel = listDto.Select(x => new HomePageTicketDetailModel
                {
                    OrderID = x.OrderID,
                    PaymentCode = x.PaymentCode,
                    OrderTime = x.OrderTime,
                    TotalAmount = x.TotalAmount,
                    DiscountAmount = x.DiscountAmount,
                    OrderStatus = x.OrderStatus,
                    PaymentMethod = x.PaymentMethod,
                    ShowName = x.ShowName,
                    HallName = x.HallName,
                    ScheduleTime = x.ScheduleTime,
                    ScheduleEndTime = x.ScheduleEndTime,
                    TicketID = x.TicketID,
                    QRCodeHash = x.QRCodeHash,
                    CheckInStatus = x.CheckInStatus,
                    CheckInTime = x.CheckInTime,
                    RowName = x.RowName,
                    SeatNumber = x.SeatNumber,
                    SeatLabel = x.SeatLabel,
                    SeatTypeName = x.SeatTypeName,
                    SeatTypeColor = x.SeatTypeColor,
                    BasePrice = x.BasePrice,
                    SeatDiscount = x.SeatDiscount,
                    FinalPrice = x.FinalPrice
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, resMsg);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HomePageOrderGetByIdModel>> GetOrderById(HomePageGetOrderByIdRequestData requestData)
        {
            var response = new DataResponsive<HomePageOrderGetByIdModel>();
            try
            {
                var reqDB = new TicketOrderGetByIdRequest
                {
                    OrderID = requestData.OrderID,
                    PaymentCode = requestData.PaymentCode
                };

                var resultDto = ticketDAO.GetOrderById(reqDB);

                if (resultDto.ResponseCode <= 0)
                {
                    return response.returnData(resultDto.ResponseCode, resultDto.ResponseMessage);
                }

                var model = new HomePageOrderGetByIdModel
                {
                    OrderID = resultDto.OrderID,
                    TransCode_Gateway = resultDto.TransCode_Gateway,
                    PaymentCode = resultDto.PaymentCode,
                    CustomerID = resultDto.CustomerID,
                    CustomerName = resultDto.CustomerName,
                    CustomerPhone = resultDto.CustomerPhone,
                    CustomerEmail = resultDto.CustomerEmail,
                    ScheduleId = resultDto.ScheduleId,
                    ShowID = resultDto.ShowID,
                    ShowName = resultDto.ShowName,
                    HallName = resultDto.HallName,
                    ScheduleTime = resultDto.ScheduleTime,
                    ScheduleEndTime = resultDto.ScheduleEndTime,
                    CheckInOpenTime = resultDto.CheckInOpenTime,
                    OrderTime = resultDto.OrderTime,
                    PaymentMethod = resultDto.PaymentMethod,
                    PartnerId = resultDto.PartnerId,
                    PartnerName = resultDto.PartnerName,
                    SubtotalAmount = resultDto.SubtotalAmount,
                    DiscountAmount = resultDto.DiscountAmount,
                    TotalAmount = resultDto.TotalAmount,
                    Status = resultDto.Status,
                    HoldExpiredAt = resultDto.HoldExpiredAt,
                    Reason = resultDto.Reason,
                    PartnerNote = resultDto.PartnerNote,
                    UpdatedAt = resultDto.UpdatedAt,
                    TicketsJSON = resultDto.TicketsJSON,
                    AffCode = resultDto.AffiliateCode
                };

                return response.returnData(model, EResponseCode.SUCCESS, resultDto.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HomePageOrderFullDetailModel>> GetOrderFullDetail(HomePageGetOrderFullDetailRequestData requestData)
        {
            var response = new DataResponsive<HomePageOrderFullDetailModel>();
            try
            {
                // 1. Lấy thông tin đơn hàng bằng OrderToken
                var orderResult = ticketDAO.GetOrderByToken(requestData.OrderToken);

                if (orderResult.ResponseCode <= 0)
                {
                    return response.returnData(orderResult.ResponseCode, orderResult.ResponseMessage);
                }

                var orderModel = new HomePageOrderByTokenModel
                {
                    OrderID = orderResult.OrderID,
                    TransCode_Gateway = orderResult.TransCode_Gateway,
                    PaymentCode = orderResult.PaymentCode,
                    OrderTime = orderResult.OrderTime,
                    TotalAmount = orderResult.TotalAmount,
                    DiscountAmount = orderResult.DiscountAmount,
                    SubtotalAmount = orderResult.SubtotalAmount,
                    OrderStatus = orderResult.OrderStatus,
                    PaymentMethod = orderResult.PaymentMethod,
                    CustomerName = orderResult.CustomerName,
                    CustomerPhone = orderResult.CustomerPhone,
                    CustomerEmail = orderResult.CustomerEmail,
                    ShowName = orderResult.ShowName,
                    HallName = orderResult.HallName,
                    ScheduleTime = orderResult.ScheduleTime,
                    ScheduleEndTime = orderResult.ScheduleEndTime,
                    TicketCount = orderResult.TicketCount,
                    CheckInFromTime = orderResult.CheckInFromTime,
                    CheckInToTime = orderResult.CheckInToTime
                };

                // 2. Lấy danh sách vé chi tiết
                var ticketReq = new HomePageGetTicketDetailRequest
                {
                    CustomerID = orderResult.CustomerID,
                    OrderID = orderResult.OrderID
                };

                int resCode;
                string resMsg;
                var ticketListDto = homePageDAO.GetTicketDetail(ticketReq, out resCode, out resMsg);

                var ticketModels = new List<HomePageTicketDetailModel>();
                if (resCode > 0 && ticketListDto != null)
                {
                    ticketModels = ticketListDto.Select(x => new HomePageTicketDetailModel
                    {
                        OrderID = x.OrderID,
                        PaymentCode = x.PaymentCode,
                        OrderTime = x.OrderTime,
                        TotalAmount = x.TotalAmount,
                        DiscountAmount = x.DiscountAmount,
                        OrderStatus = x.OrderStatus,
                        PaymentMethod = x.PaymentMethod,
                        ShowName = x.ShowName,
                        HallName = x.HallName,
                        ScheduleTime = x.ScheduleTime,
                        ScheduleEndTime = x.ScheduleEndTime,
                        TicketID = x.TicketID,
                        QRCodeHash = x.QRCodeHash,
                        CheckInStatus = x.CheckInStatus,
                        CheckInTime = x.CheckInTime,
                        RowName = x.RowName,
                        SeatNumber = x.SeatNumber,
                        SeatLabel = x.SeatLabel,
                        SeatTypeName = x.SeatTypeName,
                        SeatTypeColor = x.SeatTypeColor,
                        BasePrice = x.BasePrice,
                        SeatDiscount = x.SeatDiscount,
                        FinalPrice = x.FinalPrice
                    }).ToList();
                }

                var fullDetail = new HomePageOrderFullDetailModel
                {
                    Order = orderModel,
                    Tickets = ticketModels
                };

                return response.returnData(fullDetail, EResponseCode.SUCCESS, orderResult.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HomePageShowDetailModel>> GetShowDetail(HomePageGetShowDetailRequestData requestData, CancellationToken cancellationToken = default)
        {
            if (requestData == null)
            {
                return new DataResponsive<HomePageShowDetailModel>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (requestData.ShowID <= 0)
            {
                return new DataResponsive<HomePageShowDetailModel>().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            cancellationToken.ThrowIfCancellationRequested();
            var detailTask = LoadContentSource(token => LoadShowDetail(requestData, token), cancellationToken);
            var schedulesTask = LoadContentSource(token => GetHomeShowSchedules(requestData.ShowID, token), cancellationToken);
            await Task.WhenAll(detailTask, schedulesTask);
            cancellationToken.ThrowIfCancellationRequested();
            var response = await detailTask;
            if (!response.Status || response.ResponseCode != EResponseCode.SUCCESS.Id || response.Data?.ShowID != requestData.ShowID)
            {
                return response;
            }

            var state = ResolveShowSchedule(await schedulesTask, requestData.ShowID, DateTime.Now);
            response.Data.DisplayScheduleId = state.Schedule?.ScheduleId;
            response.Data.ScheduleStatus = state.Schedule?.Status?.Trim().ToUpperInvariant();
            response.Data.ScheduleStatusLabel = string.IsNullOrEmpty(state.Label)
                ? "Chưa có lịch diễn có thể đặt vé" : state.Label;
            response.Data.CanBook = response.Data.ScheduleStatus == "OPEN_SALE";
            response.Data.IsOpenSale = response.Data.CanBook;
            if (state.Schedule != null)
            {
                response.Data.NearestScheduleTime = state.Schedule.StartTime;
            }
            return response;
        }

        private async Task<DataResponsive<HomePageShowDetailModel>> LoadShowDetail(HomePageGetShowDetailRequestData requestData, CancellationToken cancellationToken)
        {
            var response = new DataResponsive<HomePageShowDetailModel>();
            try
            {
                var reqDB = new HomePageGetShowDetailRequest
                {
                    ShowID = requestData.ShowID
                };

                var result = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetShowDetailAsync(reqDB, cancellationToken)
                    : homePageDAO.GetShowDetail(reqDB);

                if (result.ResponseCode <= 0)
                {
                    return response.returnData(result.ResponseCode, result.ResponseMessage);
                }

                var listSchedule = !string.IsNullOrEmpty(result.SchedulesJson) ? result.SchedulesJson.StringToObject<List<Model.HomePage.HomePageScheduleCalendarScheduleModel>>() : new();
                var nearNestSchedule = listSchedule.Where(x => x.OpenSaleTime < DateTime.Now && x.CloseSaleTime > DateTime.Now)
                    .MinBy(x => x.StartTime);
                var listGallery = !string.IsNullOrEmpty(result.GalleryJson) ? result.GalleryJson.StringToObject<List<ShowGalleryInfo>>() : new();
                var listCategory = !string.IsNullOrEmpty(result.CategoryJson) ? result.CategoryJson.StringToObject<List<HomePageShowCategoryModel>>() : new();
                var listCoreValue = !string.IsNullOrEmpty(result.CoreValuesJson) ? result.CoreValuesJson.StringToObject<List<HomePageShowCoreValueModel>>() : new();
                var listRole = !string.IsNullOrEmpty(result.RolesJson) ? result.RolesJson.StringToObject<List<HomePageShowRoleModel>>() : new();
                var data = new HomePageShowDetailModel
                {
                    TargetAudience = result.TargetAudience,
                    NearestHallName = result.NearestHallName,
                    HallNames = result.ScheduleVenues
                        .Where(schedule => !string.IsNullOrWhiteSpace(schedule.HallName))
                        .OrderBy(schedule => schedule.StartTime)
                        .Select(schedule => schedule.HallName!.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList(),
                    ShowID = result.ShowID,
                    ShowCode = result.ShowCode,
                    ShowName = result.ShowName,
                    Description = result.Description,
                    ShortDescription = result.ShortDescription,
                    Duration = result.Duration,
                    PosterUrl = result.PosterUrl,
                    AvatarUrl = result.AvatarUrl,
                    TrailerUrl = result.TrailerUrl,
                    Director = result.Director,
                    Performers = result.Performers,
                    Status = result.Status,
                    ExpectedStartDate = result.ExpectedStartDate,
                    ExpectedEndDate = result.ExpectedEndDate,
                    MinPrice = nearNestSchedule?.MinPrice ?? result.MinPrice ?? 0,
                    GalleryData = listGallery.OrderBy(x => x.DisplayOrder).Select(x => x.ImageUrl).ToList(),
                    NearestScheduleTime = nearNestSchedule?.StartTime ?? result.NearestScheduleTime ?? result.ExpectedStartDate,
                    CategoryData = listCategory,
                    SubTitle = result.SubTitle,
                    Producer = result.Producer,
                    SuitableVenue = result.SuitableVenue,
                    WorkOrigin = result.WorkOrigin,
                    CoreValuesData = listCoreValue,
                    RolesData = listRole
                };

                return response.returnData(data, EResponseCode.SUCCESS, result.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<List<HomePageUpcomingShowModel>>> GetUpcomingShows(HomePageGetUpcomingShowsRequestData requestData, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageUpcomingShowModel>>();
            try
            {
                var reqDB = new HomePageGetUpcomingShowsRequest
                {
                    Limit = requestData.Limit
                };

                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetUpcomingShowsAsync(reqDB, cancellationToken)
                    : homePageDAO.GetUpcomingShows(reqDB);

                var listModel = listDto.Select(x => new HomePageUpcomingShowModel
                {
                    ShowID = x.ShowID,
                    ShowCode = x.ShowCode,
                    ShowName = x.ShowName,
                    ShortDescription = x.ShortDescription,
                    PosterUrl = x.PosterUrl,
                    AvatarUrl = x.AvatarUrl,
                    Duration = x.Duration,
                    ExpectedStartDate = x.ExpectedStartDate,
                    ExpectedEndDate = x.ExpectedEndDate,
                    Status = x.Status
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<PagingResponse<HomePageShowActiveModel>>> GetShowListActive(HomePageGetShowListActiveRequestData requestData)
        {
            var response = new DataResponsive<PagingResponse<HomePageShowActiveModel>>();
            try
            {
                var reqDB = new HomePageGetShowListActiveRequest
                {
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize,
                    CategoryID = requestData.CategoryID,
                    Keyword = requestData.Keyword,
                    ProvinceId = requestData.ProvinceId,
                    VenueId = requestData.VenueId,
                    ShowDate = requestData.ShowDate,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate
                };

                int totalRecords, responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetShowListActive(reqDB, out totalRecords, out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageShowActiveModel
                {
                    ShowID = x.ShowID,
                    ShowCode = x.ShowCode,
                    ShowName = x.ShowName,
                    ShortDescription = x.ShortDescription,
                    AvatarUrl = x.AvatarUrl,
                    PosterUrl = x.PosterUrl,
                    Duration = x.Duration,
                    Status = x.Status,
                    TargetAudience = x.TargetAudience,
                    Director = x.Director,
                    Performers = x.Performers,
                    NextShowTime = x.NextShowTime,
                    VenueName = x.VenueName,
                    VenueAddr = x.VenueAddr,
                    ProvinceName = x.ProvinceName,
                    OpenSaleScheduleCount = x.OpenSaleScheduleCount,
                    MinPrice = x.MinPrice
                }).ToList();

                var paging = new PagingResponse<HomePageShowActiveModel>
                {
                    Items = listModel,
                    TotalRecords = totalRecords,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                return response.returnData(paging, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageShowDropdownModel>>> GetShowListForDropdown(HomePageGetShowListForDropdownRequestData requestData)
        {
            var response = new DataResponsive<List<HomePageShowDropdownModel>>();
            try
            {
                var reqDB = new HomePageGetShowListForDropdownRequest
                {
                    Keyword = requestData.Keyword
                };

                int responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetShowListForDropdown(reqDB, out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageShowDropdownModel
                {
                    ShowID = x.ShowID,
                    ShowCode = x.ShowCode,
                    ShowName = x.ShowName,
                    ShortDescription = x.ShortDescription,
                    AvatarUrl = x.AvatarUrl,
                    PosterUrl = x.PosterUrl,
                    Status = x.Status
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageShowCategoryModel>>> GetShowCategoryList()
        {
            var response = new DataResponsive<List<HomePageShowCategoryModel>>();
            try
            {
                int responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetShowCategoryList(out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageShowCategoryModel
                {
                    CategoryID = x.CategoryID,
                    CategoryName = x.CategoryName,
                    ShowCount = x.ShowCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageLocationDropdownModel>>> GetLocationDropdown()
        {
            var response = new DataResponsive<List<HomePageLocationDropdownModel>>();
            try
            {
                int totalRecords, responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetLocationDropdown(out totalRecords, out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageLocationDropdownModel
                {
                    ProvinceId = x.ProvinceId,
                    ProvinceName = x.ProvinceName,
                    RawProvinceName = x.RawProvinceName,
                    Code = x.Code,
                    Type = x.Type,
                    TotalVenues = x.TotalVenues,
                    ActiveShowCount = x.ActiveShowCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageVenueDropdownModel>>> GetVenueDropdown(HomePageGetVenueDropdownRequestData requestData)
        {
            var response = new DataResponsive<List<HomePageVenueDropdownModel>>();
            try
            {
                var reqDB = new HomePageGetVenueDropdownRequest
                {
                    ProvinceId = requestData.ProvinceId
                };

                int totalRecords, responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetVenueDropdown(reqDB, out totalRecords, out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageVenueDropdownModel
                {
                    VenueID = x.VenueID,
                    VenueName = x.VenueName,
                    VenueAddr = x.VenueAddr,
                    ProvinceId = x.ProvinceId,
                    ProvinceName = x.ProvinceName,
                    TotalHalls = x.TotalHalls,
                    ActiveShowCount = x.ActiveShowCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }


        public async Task<DataResponsive<List<HomePageScheduleCalendarPerformDateModel>>> GetScheduleCalendar(HomePageGetScheduleCalendarRequestData requestData)
        {
            var response = new DataResponsive<List<HomePageScheduleCalendarPerformDateModel>>();
            try
            {
                var reqDB = new HomePageGetScheduleCalendarRequest
                {
                    Year = requestData.Year,
                    Month = requestData.Month,
                    ShowID = requestData.ShowID
                };

                int responseCode;
                string responseMessage;
                var listDto = homePageDAO.GetScheduleCalendar(reqDB, out responseCode, out responseMessage);

                if (responseCode <= 0)
                {
                    return response.returnData(responseCode, responseMessage);
                }

                var listModel = listDto.Select(x => new HomePageScheduleCalendarPerformDateModel
                {
                    ShowID = x.ShowID,
                    AvailableSeats = x.AvailableSeats,
                    AvatarUrl = x.AvatarUrl,
                    CloseSaleTime = x.CloseSaleTime,
                    EndTime = x.EndTime,
                    MinPrice = x.MinPrice,
                    OpenSaleTime = x.OpenSaleTime,
                    PosterUrl = x.PosterUrl,
                    ScheduleId = x.ScheduleId,
                    ShowName = x.ShowName,
                    Duration = x.Duration,
                    StartTime = x.StartTime
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS, responseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBanners(CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageBannerModel>>();
            try
            {
                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetActiveBannersAsync(cancellationToken)
                    : homePageDAO.GetActiveBanners();

                var listModel = listDto.Select(x => new HomePageBannerModel
                {
                    Title = x.Title,
                    Slogan = x.Slogan,
                    Description = x.Description,
                    ButtonText = x.ButtonText,
                    ButtonUrl = x.ButtonUrl,
                    BannerShape = x.BannerShape,
                    PatternImageUrl = x.PatternImageUrl,
                    BannerType = x.BannerType,
                    VideoUrl = x.VideoUrl,
                    BannerID = x.BannerID,
                    BannerName = x.BannerName,
                    Position = x.Position,
                    ImageUrl = x.ImageUrl,
                    RedirectUrl = x.RedirectUrl,
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }
        public async Task<DataResponsive<List<HomePageNewsModel>>> GetMostViewedNews(HomePageGetMostViewedNewsRequestData requestData, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageNewsModel>>();
            if (requestData == null || requestData.CategoryID < 0)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            try
            {
                var reqDB = new HomePageGetMostViewedNewsRequest
                {
                    Limit = Math.Clamp(requestData.Limit ?? 2, 1, 20),
                    CategoryID = requestData.CategoryID
                };

                var listDto = new List<HomePageNewsDto>();
                if (requestData.ExcludeStandaloneCategories)
                {
                    foreach (var category in GetNewsPageCategories(requestData.CategoryID))
                    {
                        reqDB.CategoryID = category.CategoryID;
                        listDto.AddRange(await homePageDAO.GetMostViewedNewsAsync(reqDB, cancellationToken));
                    }
                    listDto = listDto.OrderByDescending(item => item.ViewCount)
                        .ThenByDescending(item => item.PublishedAt).ThenByDescending(item => item.ArticleID)
                        .Take(reqDB.Limit.Value).ToList();
                }
                else
                {
                    listDto = await homePageDAO.GetMostViewedNewsAsync(reqDB, cancellationToken);
                }
                var listModel = listDto.Select(x => new HomePageNewsModel
                {
                    ArticleID = x.ArticleID,
                    CategoryID = x.CategoryID,
                    CategoryName = x.CategoryName,
                    Slug = x.Slug,
                    Title = x.Title,
                    Description = x.Description,
                    ThumbnailUrl = x.ThumbnailUrl,
                    PublishedAt = x.PublishedAt,
                    CreatedBy = x.CreatedBy,
                    ViewCount = x.ViewCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageNewsModel>>> GetLatestNews(HomePageGetLatestNewsRequestData requestData, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageNewsModel>>();
            try
            {
                var reqDB = new HomePageGetLatestNewsRequest
                {
                    Limit = requestData.Limit
                };

                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetLatestNewsAsync(reqDB, cancellationToken)
                    : homePageDAO.GetLatestNews(reqDB);
                var listModel = listDto.Select(x => new HomePageNewsModel
                {
                    ArticleID = x.ArticleID,
                    CategoryID = x.CategoryID,
                    CategoryName = x.CategoryName,
                    Slug = x.Slug,
                    Title = x.Title,
                    Description = x.Description,
                    ThumbnailUrl = x.ThumbnailUrl,
                    PublishedAt = x.PublishedAt
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<HomePageNewsDetailNavModel>> GetNewsById(HomePageGetNewsByIdRequestData requestData)
        {
            var response = new DataResponsive<HomePageNewsDetailNavModel>();
            try
            {
                var reqDB = new HomePageGetNewsByIdRequest
                {
                    ArticleID = requestData.ArticleID
                };

                var resultDto = homePageDAO.GetNewsById(reqDB);

                if (resultDto == null || resultDto.ArticleID == 0)
                {
                    return response.returnData(EResponseCode.DATA_NOT_FOUND);
                }

                var model = new HomePageNewsDetailNavModel
                {
                    Article = new HomePageNewsDetailModel
                    {
                        ArticleID = resultDto.ArticleID,
                        CategoryID = resultDto.CategoryID,
                        CategoryName = resultDto.CategoryName,
                        Title = resultDto.Title,
                        Description = resultDto.Description,
                        ThumbnailUrl = resultDto.ThumbnailUrl,
                        ContentHTML = resultDto.ContentHTML,
                        SeoTitle = resultDto.SeoTitle,
                        SeoDescription = resultDto.SeoDescription,
                        SeoKeyword = resultDto.SeoKeyword,
                        SeoImage = resultDto.SeoImage,
                        PublishedAt = resultDto.PublishedAt
                    },
                    PrevArticle = resultDto.PrevArticleID != null ? new HomePageNewsNextPrevModel
                    {
                        ArticleID = resultDto.PrevArticleID.Value,
                        Title = resultDto.PrevTitle,
                        ThumbnailUrl = resultDto.PrevThumbnailUrl
                    } : null,
                    NextArticle = resultDto.NextArticleID != null ? new HomePageNewsNextPrevModel
                    {
                        ArticleID = resultDto.NextArticleID.Value,
                        Title = resultDto.NextTitle,
                        ThumbnailUrl = resultDto.NextThumbnailUrl
                    } : null
                };

                return response.returnData(model, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<PagingResponse<HomePageNewsModel>>> GetNewsList(HomePageGetNewsListRequestData requestData)
        {
            var response = new DataResponsive<PagingResponse<HomePageNewsModel>>();
            if (requestData == null || (requestData.NewsOnly
                && (requestData.PageIndex < 1 || requestData.PageSize < 1 || requestData.PageSize > 100
                    || requestData.SubTag?.Trim().Length > 100))
                || (!requestData.NewsOnly && !string.IsNullOrWhiteSpace(requestData.SubTag)))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            try
            {
                var reqDB = new HomePageGetNewsListRequest
                {
                    CategoryID = requestData.CategoryID,
                    SubTag = string.IsNullOrWhiteSpace(requestData.SubTag) ? null : requestData.SubTag.Trim(),
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize,
                    LimitPerCategory = requestData.LimitPerCategory
                };

                if (requestData.ExcludeStandaloneCategories && (requestData.PageIndex < 1 || requestData.PageSize < 1))
                {
                    return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }
                int totalRecords;
                var listDto = requestData.NewsOnly
                    ? homePageDAO.GetNewsPageList(reqDB, out totalRecords)
                    : requestData.ExcludeStandaloneCategories
                    ? GetNewsPageArticles(reqDB, out totalRecords)
                    : homePageDAO.GetNewsList(reqDB, out totalRecords);
                var listModel = listDto.Select(x => new HomePageNewsModel
                {
                    ArticleID = x.ArticleID,
                    CategoryID = x.CategoryID,
                    CategoryName = x.CategoryName,
                    Title = x.Title,
                    Description = x.Description,
                    ThumbnailUrl = x.ThumbnailUrl,
                    PublishedAt = x.PublishedAt,
                    Slug = x.Slug,
                    CreatedBy = x.CreatedBy,
                    SubTag = x.SubTag,
                }).ToList();

                var pagingResponse = new PagingResponse<HomePageNewsModel>
                {
                    Items = listModel,
                    TotalRecords = totalRecords,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                return response.returnData(pagingResponse, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        private List<HomePageNewsCategoryDto> GetNewsPageCategories(int? categoryId)
        {
            return homePageDAO.GetNewsCategoryList()
                .Where(category => category.CategoryID > 0
                    && !Lib.Utils.Helper.NewsCategoryHelper.IsExcludedFromNewsPage(category.CategoryName)
                    && (!categoryId.HasValue || categoryId == 0 || category.CategoryID == categoryId))
                .DistinctBy(category => category.CategoryID).ToList();
        }

        private List<HomePageNewsDto> GetNewsPageArticles(HomePageGetNewsListRequest request, out int totalRecords)
        {
            // Merge the first N pages of each eligible category before paging globally.
            // Summing each SP total keeps pagination correct without loading every article.
            var articles = new List<HomePageNewsDto>();
            totalRecords = 0;
            var offset = checked((request.PageIndex - 1) * request.PageSize);
            foreach (var category in GetNewsPageCategories(request.CategoryID))
            {
                var categoryRequest = new HomePageGetNewsListRequest
                {
                    CategoryID = category.CategoryID,
                    PageIndex = 1,
                    PageSize = request.PageSize,
                    LimitPerCategory = request.LimitPerCategory
                };
                var firstPage = homePageDAO.GetNewsList(categoryRequest, out var categoryTotal);
                totalRecords = checked(totalRecords + categoryTotal);
                articles.AddRange(firstPage);
                var pages = (int)Math.Ceiling(categoryTotal / (double)request.PageSize);
                for (var page = 2; page <= Math.Min(request.PageIndex, pages); page++)
                {
                    categoryRequest.PageIndex = page;
                    articles.AddRange(homePageDAO.GetNewsList(categoryRequest, out _));
                }
            }
            return articles.OrderByDescending(article => article.PublishedAt)
                .ThenByDescending(article => article.ArticleID)
                .Skip(offset).Take(request.PageSize).ToList();
        }

        public async Task<DataResponsive<List<HomePageNewsCategoryModel>>> GetNewsCategoryList()
        {
            var response = new DataResponsive<List<HomePageNewsCategoryModel>>();
            try
            {
                var listDto = homePageDAO.GetNewsCategoryList();
                var listModel = listDto.Select(x => new HomePageNewsCategoryModel
                {
                    CategoryID = x.CategoryID,
                    CategoryName = x.CategoryName,
                    ArticleCount = x.ArticleCount
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public Task<DataResponsive<List<string>>> GetNewsSubTagList()
        {
            var response = new DataResponsive<List<string>>();
            try
            {
                var tags = homePageDAO.GetNewsPageCategories()
                    .SelectMany(category => (category.SubTags ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                return Task.FromResult(response.returnData(tags, EResponseCode.SUCCESS));
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return Task.FromResult(response.returnData(EResponseCode.EXCEPTION));
            }
        }

        public async Task<DataResponsive<HomePageContactModel>> GetContact()
        {
            var response = new DataResponsive<HomePageContactModel>();
            try
            {
                var dto = homePageDAO.GetContact();
                var model = new HomePageContactModel
                {
                    Representative = dto.Representative,
                    Phone = dto.Phone,
                    Fax = dto.Fax,
                    Email = dto.Email,
                    Address = dto.Address,
                    LinkGMap = dto.LinkGMap,
                    UpdatedAt = dto.UpdatedAt
                };
                return response.returnData(model, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageStaffModel>>> GetStaffs()
        {
            var response = new DataResponsive<List<HomePageStaffModel>>();
            try
            {
                var listDto = homePageDAO.GetStaffs();
                var listModel = listDto.OrderBy(x => x.DisplayOrder).Select(x => new HomePageStaffModel
                {
                    StaffID = x.StaffID,
                    FullName = x.FullName,
                    Title = x.Title,
                    DisplayOrder = x.DisplayOrder,
                    AvatarUrl = x.AvatarUrl,
                    Description = x.Description
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageSitePartnerModel>>> GetSitePartners(CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageSitePartnerModel>>();
            try
            {
                var listDto = await homePageDAO.GetSitePartnersAsync(cancellationToken);
                var listModel = listDto.OrderBy(partner => partner.DisplayOrder).ThenBy(partner => partner.PartnerID).Select(partner => new HomePageSitePartnerModel
                {
                    PartnerID = partner.PartnerID,
                    PartnerName = partner.PartnerName,
                    LogoUrl = partner.LogoUrl,
                    WebsiteUrl = partner.WebsiteUrl,
                    DisplayOrder = partner.DisplayOrder
                }).ToList();
                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageSponsorModel>>> GetSponsors(CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageSponsorModel>>();
            try
            {
                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetSponsorsAsync(cancellationToken)
                    : homePageDAO.GetSponsors();
                var listModel = listDto.Select(x => new HomePageSponsorModel
                {
                    SponsorID = x.SponsorID,
                    SponsorName = x.SponsorName,
                    LogoUrl = x.LogoUrl
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageBannerModel>>> GetActiveBannersByPage(HomePageGetActiveBannersByPageRequestData requestData, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<List<HomePageBannerModel>>();
            try
            {
                var reqDB = new HomePageGetActiveBannersByPageRequest
                {
                    PageCode = requestData.PageCode
                };

                var listDto = cancellationToken.CanBeCanceled
                    ? await homePageDAO.GetActiveBannersByPageAsync(reqDB, cancellationToken)
                    : homePageDAO.GetActiveBannersByPage(reqDB);
                var listModel = listDto.OrderBy(x => x.Position).Select(x => new HomePageBannerModel
                {
                    Title = x.Title,
                    Slogan = x.Slogan,
                    Description = x.Description,
                    ButtonText = x.ButtonText,
                    ButtonUrl = x.ButtonUrl,
                    BannerShape = x.BannerShape,
                    PatternImageUrl = x.PatternImageUrl,
                    BannerType = x.BannerType,
                    VideoUrl = x.VideoUrl,
                    BannerID = x.BannerID,
                    BannerName = x.BannerName,
                    Position = x.Position,
                    ImageUrl = x.ImageUrl,
                    RedirectUrl = x.RedirectUrl
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageBusinessSectorModel>>> GetBusinessSectors()
        {
            var response = new DataResponsive<List<HomePageBusinessSectorModel>>();
            try
            {
                var listDto = homePageDAO.GetBusinessSectors();
                var listModel = listDto.OrderBy(x => x.Position ?? int.MaxValue).Select(x => new HomePageBusinessSectorModel
                {
                    SectorId = x.SectorId,
                    Position = x.Position,
                    Icon = x.Icon,
                    Title = x.Title,
                    Description = x.Description,
                    LinkCta = x.LinkCta
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<List<HomePageSiteCapabilityModel>>> GetSiteCapabilities()
        {
            var response = new DataResponsive<List<HomePageSiteCapabilityModel>>();
            try
            {
                var listDto = homePageDAO.GetSiteCapabilities();
                var listModel = listDto.OrderBy(x => x.Position ?? int.MaxValue).Select(x => new HomePageSiteCapabilityModel
                {
                    CapabilityId = x.CapabilityId,
                    Position = x.Position,
                    Icon = x.Icon,
                    Title = x.Title,
                    Description = x.Description,
                    LinkCta = x.LinkCta
                }).ToList();

                return response.returnData(listModel, EResponseCode.SUCCESS);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<ServiceSystemContentModel>> GetServiceSystemContent(ServiceSystemListRequestData request, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<ServiceSystemContentModel>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.PageIndex < 1)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.PageSize < 1 || request.PageSize > 100)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }

            cancellationToken.ThrowIfCancellationRequested();
            using var aggregateTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            aggregateTimeout.CancelAfter(TimeSpan.FromSeconds(10));
            var bannersTask = LoadContentSource(
                token => GetActiveBannersByPage(new HomePageGetActiveBannersByPageRequestData
                {
                    PageCode = "SERVICES"
                }, token),
                aggregateTimeout.Token,
                "Chưa tải được banner hệ thống dịch vụ.");
            var servicesTask = LoadContentSource(
                token => GetServiceSystemList(request, token),
                aggregateTimeout.Token,
                "Chưa tải được danh sách dịch vụ.");
            await Task.WhenAll(bannersTask, servicesTask);
            cancellationToken.ThrowIfCancellationRequested();

            var content = new ServiceSystemContentModel
            {
                Banners = await bannersTask,
                Services = await servicesTask
            };
            var bannersSuccess = content.Banners.Status && content.Banners.ResponseCode == EResponseCode.SUCCESS.Id && content.Banners.Data != null;
            var servicesSuccess = content.Services.Status && content.Services.ResponseCode == EResponseCode.SUCCESS.Id && content.Services.Data != null;
            content.IsPartial = bannersSuccess != servicesSuccess;
            return response.returnData(content, bannersSuccess || servicesSuccess ? EResponseCode.SUCCESS : EResponseCode.EXCEPTION);
        }

        public async Task<DataResponsive<PagingResponse<SiteServiceModel>>> GetServiceSystemList(ServiceSystemListRequestData request, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<PagingResponse<SiteServiceModel>>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.PageIndex < 1)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.PageSize < 1 || request.PageSize > 100)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }

            try
            {
                var services = await homePageDAO.GetSiteServicesAsync(cancellationToken);
                var ordered = services.OrderBy(service => service.Position ?? int.MaxValue).ThenBy(service => service.ServiceId).ToList();
                // The verified public SP returns all services; paginate in the application layer.
                var offset = (long)(request.PageIndex - 1) * request.PageSize;
                var items = offset >= ordered.Count
                    ? new List<SiteServiceModel>()
                    : ordered.Skip((int)offset).Take(request.PageSize).Select(MapSiteService).ToList();
                var paging = new PagingResponse<SiteServiceModel>
                {
                    Items = items,
                    TotalRecords = ordered.Count,
                    PageIndex = request.PageIndex,
                    PageSize = request.PageSize
                };
                return response.returnData(paging, EResponseCode.SUCCESS);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        public async Task<DataResponsive<SiteServiceModel>> GetServiceSystemDetail(ServiceSystemDetailRequestData request, CancellationToken cancellationToken = default)
        {
            var response = new DataResponsive<SiteServiceModel>();
            if (request == null)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }
            if (request.ServiceId < 1)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
            }

            try
            {
                // Resolve only from the public set; CMS GetById must not expose hidden services.
                var services = await homePageDAO.GetSiteServicesAsync(cancellationToken);
                var service = services.FirstOrDefault(item => item.ServiceId == request.ServiceId);
                if (service == null)
                {
                    return response.returnData(EResponseCode.DATA_NOT_FOUND);
                }
                return response.returnData(MapSiteService(service), EResponseCode.SUCCESS);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                return response.returnData(EResponseCode.EXCEPTION);
            }
        }

        private static SiteServiceModel MapSiteService(SiteServiceDto service)
        {
            return new SiteServiceModel
            {
                ServiceId = service.ServiceId,
                Position = service.Position,
                Icon = service.Icon,
                Title = service.Title,
                Description = service.Description,
                Content = service.Content,
                DetailContent = service.DetailContent,
                Hotline = service.Hotline,
                Zalo = service.Zalo,
                HasRegister = service.HasRegister,
                LinkCta = service.LinkCta,
                ActionType = service.ActionType
            };
        }
    }
}
