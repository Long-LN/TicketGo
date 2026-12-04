using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using MySQLHelpers;
using Lib.Utils;
using Lib.Utils.Attributes;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Extensions.Configuration;

namespace DataAccess.Ticket.DAOImpl
{

    public class HomePageDAOImpl : IHomePageDAO
    {
        private const int ContentQueryTimeoutSeconds = 4;
        private const int ConsultationCommandTimeoutSeconds = 10;
        private readonly IMySQLHelper dbHelper;

        public HomePageDAOImpl(IMySQLHelperFactory dBHelperFactory)
        {
            this.dbHelper = dBHelperFactory.GetOrAddDBHelper("Ticket", ConnectionString.ResolveLocal("Ticket"));
        }

        public async Task<GlobalSearchResultDto> GlobalSearchAsync(GlobalSearchRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", request.Keyword)
                .AddInput("p_LimitPerType", request.LimitPerType)
                .AddInput("p_Type", request.Type)
                .AddOutput("p_TotalMatches", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            var items = await dbHelper.GetListSPAsync<GlobalSearchItemDto>("SP_B2C_GlobalSearch", ContentQueryTimeoutSeconds, cancellationToken, pars);
            return new GlobalSearchResultDto
            {
                Items = items,
                TotalMatches = pars.GetValue<int>("p_TotalMatches"),
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public HomePageSubmitConsultationResponse SubmitConsultation(HomePageSubmitConsultationRequest request)
        {
            // Public consultation forms share the current SP contract; footer email remains optional.
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_FullName", request.FullName)
                .AddInput("p_PhoneNumber", request.PhoneNumber)
                .AddInput("p_Email", request.Email ?? (object)DBNull.Value)
                .AddInput("p_FormType", Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") == true ? "CONSULTING" : "CONSULT_HOMEPAGE")
                .AddInput("p_InterestedProject", request.InterestedProject ?? (object)DBNull.Value)
                .AddInput("p_InterestedCourse", DBNull.Value)
                .AddInput("p_AppliedPosition", DBNull.Value)
                .AddInput("p_CvFileUrl", DBNull.Value)
                .AddInput("p_Message", DBNull.Value)
                .AddInput("p_IpAddress", request.IpAddress ?? (object)DBNull.Value)
                .AddOutput("p_SubmissionId", MySqlDbType.Int64)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            dbHelper.ExecuteNonQuerySP("SP_Public_SubmitContactForm", ConsultationCommandTimeoutSeconds, pars);
            return new HomePageSubmitConsultationResponse
            {
                SubmissionId = pars.GetValue<long>("p_SubmissionId"),
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public HomePageSubmitConsultationResponse SubmitTraining(HomePageSubmitTrainingRequest request)
        {
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
                throw new InvalidOperationException("Training submission is available only in local mode.");

            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_FullName", request.FullName)
                .AddInput("p_PhoneNumber", request.PhoneNumber)
                .AddInput("p_Email", request.Email)
                .AddInput("p_FormType", "TRAINING")
                .AddInput("p_InterestedProject", DBNull.Value)
                .AddInput("p_InterestedCourse", request.InterestedCourse ?? (object)DBNull.Value)
                .AddInput("p_AppliedPosition", DBNull.Value)
                .AddInput("p_CvFileUrl", DBNull.Value)
                .AddInput("p_Message", request.Message ?? (object)DBNull.Value)
                .AddInput("p_IpAddress", request.IpAddress ?? (object)DBNull.Value)
                .AddOutput("p_SubmissionId", MySqlDbType.Int64)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            dbHelper.ExecuteNonQuerySP("SP_Public_SubmitContactForm", ConsultationCommandTimeoutSeconds, pars);
            return new HomePageSubmitConsultationResponse
            {
                SubmissionId = pars.GetValue<long>("p_SubmissionId"),
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public async Task<HomePageAboutDTO?> GetAboutAsync(CancellationToken cancellationToken)
        {
            if (Config.configuration?.GetValue<bool>("Ticket:Local:Enabled") != true)
                throw new InvalidOperationException("Local About projection is disabled.");
            var rows = await dbHelper.GetListSPAsync<HomePageAboutDTO>("SP_About_Get", ContentQueryTimeoutSeconds, cancellationToken);
            return rows.SingleOrDefault();
        }

        public async Task<CareerApplicationCreateResponse> SubmitCareerApplicationAsync(CareerApplicationCreateRequest request, CancellationToken cancellationToken)
        {
            var parameters = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_FullName", request.FullName)
                .AddInput("p_PhoneNumber", request.PhoneNumber)
                .AddInput("p_Email", request.Email)
                .AddInput("p_FormType", "RECRUITMENT")
                .AddInput("p_InterestedProject", DBNull.Value)
                .AddInput("p_InterestedCourse", DBNull.Value)
                .AddInput("p_AppliedPosition", request.AppliedPosition)
                .AddInput("p_CvFileUrl", request.CvFileUrl)
                .AddInput("p_Message", DBNull.Value)
                .AddInput("p_IpAddress", request.IpAddress ?? (object)DBNull.Value)
                .AddOutput("p_SubmissionId", MySqlDbType.Int64)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            await dbHelper.ExecuteNonQuerySPAsync("SP_Public_SubmitContactForm", 15, cancellationToken, parameters);
            return new CareerApplicationCreateResponse
            {
                SubmissionId = parameters.GetValue<long>("p_SubmissionId"),
                ResponseCode = parameters.GetValue<int>("p_ResponseCode"),
                ResponseMessage = parameters.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public async Task<List<HomePageBannerDto>> GetActiveBannersAsync(CancellationToken cancellationToken)
        {
            return await dbHelper.GetListSPAsync<HomePageBannerDto>("SP_Banner_GetActive", ContentQueryTimeoutSeconds, cancellationToken);
        }

        public async Task<List<HomePageShowDto>> GetHomeShowsAsync(HomePageGetHomeShowsRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .AddInput("p_CategoryID", request.CategoryID ?? (object)DBNull.Value)
                .Build();
            return await dbHelper.GetListSPAsync<HomePageShowDto>("SP_B2C_GetHomeShows", ContentQueryTimeoutSeconds, cancellationToken, pars);
        }

        public async Task<HomePageShowDetailDto> GetShowDetailAsync(HomePageGetShowDetailRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", request.ShowID)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();
            var lists = await dbHelper.GetMultipleListsSPAsync(
                "SP_B2C_GetShowDetail",
                ContentQueryTimeoutSeconds,
                cancellationToken,
                new[] { typeof(HomePageShowDetailDto), typeof(HomePageShowVenueDto) },
                pars);
            var result = lists[0].Cast<HomePageShowDetailDto>().FirstOrDefault() ?? new HomePageShowDetailDto();
            result.ScheduleVenues = lists[1].Cast<HomePageShowVenueDto>().ToList();
            result.ResponseCode = pars.GetValue<int>("p_ResponseCode");
            result.ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";
            return result;
        }

        public async Task<HomePageScheduleListDto> GetShowSchedulesAsync(int showId, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", showId)
                .AddInput("p_FromDate", DBNull.Value)
                .AddInput("p_ToDate", DBNull.Value)
                .AddOutput("p_ResponseCode", MySqlDbType.Int64)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 500)
                .Build();
            var schedules = await dbHelper.GetListSPAsync<ShowScheduleDropdownResponse>(
                "SP_ShowSchedule_GetListForDropdown",
                ContentQueryTimeoutSeconds,
                cancellationToken,
                pars);
            return new HomePageScheduleListDto
            {
                Schedules = schedules,
                ResponseCode = pars.GetValue<int>("p_ResponseCode"),
                ResponseMessage = pars.GetValue<string>("p_ResponseMessage") ?? ""
            };
        }

        public async Task<List<HomePageUpcomingShowDto>> GetUpcomingShowsAsync(HomePageGetUpcomingShowsRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .Build();
            return await dbHelper.GetListSPAsync<HomePageUpcomingShowDto>(
                "SP_Show_GetUpcoming",
                ContentQueryTimeoutSeconds,
                cancellationToken,
                pars);
        }

        public async Task<List<HomePageNewsDto>> GetMostViewedNewsAsync(HomePageGetMostViewedNewsRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .AddInput("p_CategoryID", request.CategoryID)
                .Build();
            return await dbHelper.GetListSPAsync<HomePageNewsDto>("SP_News_GetMostViewed", ContentQueryTimeoutSeconds, cancellationToken, pars);
        }

        public async Task<List<HomePageNewsDto>> GetLatestNewsAsync(HomePageGetLatestNewsRequest request, CancellationToken cancellationToken)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .Build();
            return await dbHelper.GetListSPAsync<HomePageNewsDto>("SP_News_GetLatest", ContentQueryTimeoutSeconds, cancellationToken, pars);
        }

        public async Task<List<HomePageSponsorDto>> GetSponsorsAsync(CancellationToken cancellationToken)
        {
            return await dbHelper.GetListSPAsync<HomePageSponsorDto>("SP_Sponsor_GetAll", ContentQueryTimeoutSeconds, cancellationToken);
        }

        public async Task<List<HomePageSitePartnerDto>> GetSitePartnersAsync(CancellationToken cancellationToken)
        {
            return await dbHelper.GetListSPAsync<HomePageSitePartnerDto>("SP_SitePartner_GetAll", ContentQueryTimeoutSeconds, cancellationToken);
        }

        [LogParameter]
        public List<HomePageShowDto> GetHomeShows(HomePageGetHomeShowsRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .AddInput("p_CategoryID", request.CategoryID ?? (object)DBNull.Value)
                .Build();

            var list = dbHelper.GetListSP<HomePageShowDto>("SP_B2C_GetHomeShows", pars);
            return list ?? new List<HomePageShowDto>();
        }

        [LogParameter]
        public List<HomePageMyOrderDto> GetMyOrders(HomePageGetMyOrdersRequest request, out int totalRecords)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CustomerID", request.CustomerID)
                .AddInput("p_Status", string.IsNullOrEmpty(request.Status) ? DBNull.Value : request.Status)
                .AddInput("p_PageIndex", request.PageIndex)
                .AddInput("p_PageSize", request.PageSize)

                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            var list = dbHelper.GetListSP<HomePageMyOrderDto>("SP_B2C_GetMyOrders", pars);
            totalRecords = pars.GetValue<int>("p_TotalRecords");

            return list ?? new List<HomePageMyOrderDto>();
        }

        [LogParameter]
        public HomePageMyProfileDto GetMyProfile(HomePageGetMyProfileRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_UserId", request.UserId ?? (object)DBNull.Value)
                .AddInput("p_UserCode", request.UserCode ?? (object)DBNull.Value)
                .AddInput("p_Username", request.Username ?? (object)DBNull.Value)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetInstanceSP<HomePageMyProfileDto>("SP_B2C_GetMyProfile", pars);

            var code = pars.GetValue<int>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new HomePageMyProfileDto();
            }

            result.ResponseCode = code;
            result.ResponseMessage = msg ?? "";

            return result;
        }

        [LogParameter]
        public List<HomePageMyTicketDto> GetMyTickets(HomePageGetMyTicketsRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CustomerID", request.CustomerID)
                .AddInput("p_OrderID", request.OrderID)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<HomePageMyTicketDto>("SP_B2C_GetMyTickets", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageMyTicketDto>();
        }

        [LogParameter]
        public List<HomePageTicketDetailDto> GetTicketDetail(HomePageGetTicketDetailRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CustomerID", request.CustomerID)
                .AddInput("p_OrderID", request.OrderID)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<HomePageTicketDetailDto>("SP_B2C_GetTicketDetail", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageTicketDetailDto>();
        }

        [LogParameter]
        public HomePageShowDetailDto GetShowDetail(HomePageGetShowDetailRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ShowID", request.ShowID)

                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var lists = dbHelper.GetMultipleListsSP("SP_B2C_GetShowDetail", pars,
                typeof(HomePageShowDetailDto), typeof(HomePageShowVenueDto));
            var result = lists[0].Cast<HomePageShowDetailDto>().FirstOrDefault() ?? new HomePageShowDetailDto();
            result.ScheduleVenues = lists.Count > 1 ? lists[1].Cast<HomePageShowVenueDto>().ToList() : new();

            var code = pars.GetValue<int>("p_ResponseCode");
            var msg = pars.GetValue<string>("p_ResponseMessage");

            if (result == null)
            {
                result = new HomePageShowDetailDto();
            }

            result.ResponseCode = code;
            result.ResponseMessage = msg ?? "";

            return result;
        }
        [LogParameter]
        public List<HomePageUpcomingShowDto> GetUpcomingShows(HomePageGetUpcomingShowsRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .Build();

            var list = dbHelper.GetListSP<HomePageUpcomingShowDto>("SP_Show_GetUpcoming", pars);
            return list ?? new List<HomePageUpcomingShowDto>();
        }
        [LogParameter]
        public List<HomePageShowActiveDto> GetShowListActive(HomePageGetShowListActiveRequest request, out int totalRecords, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PageIndex", request.PageIndex)
                .AddInput("p_PageSize", request.PageSize)
                .AddInput("p_CategoryID", request.CategoryID ?? (object)DBNull.Value)
                .AddInput("p_Keyword", string.IsNullOrEmpty(request.Keyword) ? DBNull.Value : request.Keyword)
                .AddInput("p_ProvinceId", request.ProvinceId ?? (object)DBNull.Value)
                .AddInput("p_VenueId", request.VenueId ?? (object)DBNull.Value)
                .AddInput("p_ShowDate", request.ShowDate ?? (object)DBNull.Value)
                .AddInput("p_FromDate", request.FromDate ?? (object)DBNull.Value)
                .AddInput("p_ToDate", request.ToDate ?? (object)DBNull.Value)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            var list = dbHelper.GetListSP<HomePageShowActiveDto>("SP_Show_GetList_Active", pars);

            totalRecords = pars.GetValue<int>("p_TotalRecords");
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageShowActiveDto>();
        }
        [LogParameter]
        public List<HomePageShowDropdownDto> GetShowListForDropdown(HomePageGetShowListForDropdownRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Keyword", string.IsNullOrEmpty(request.Keyword) ? DBNull.Value : request.Keyword)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 200)
                .Build();

            var list = dbHelper.GetListSP<HomePageShowDropdownDto>("SP_Show_GetListForDropdown", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageShowDropdownDto>();
        }
        [LogParameter]
        public List<HomePageShowCategoryDto> GetShowCategoryList(out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<HomePageShowCategoryDto>("SP_ShowCategory_GetList", pars);

            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageShowCategoryDto>();
        }
        [LogParameter]
        public List<HomePageLocationDropdownDto> GetLocationDropdown(out int totalRecords, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<HomePageLocationDropdownDto>("SP_B2C_Location_GetDropdown", pars);

            totalRecords = pars.GetValue<int>("p_TotalRecords");
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageLocationDropdownDto>();
        }
        [LogParameter]
        public List<HomePageVenueDropdownDto> GetVenueDropdown(HomePageGetVenueDropdownRequest request, out int totalRecords, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ProvinceId", request.ProvinceId ?? (object)DBNull.Value)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var list = dbHelper.GetListSP<HomePageVenueDropdownDto>("SP_B2C_Venue_GetDropdown", pars);

            totalRecords = pars.GetValue<int>("p_TotalRecords");
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage") ?? "";

            return list ?? new List<HomePageVenueDropdownDto>();
        }
        [LogParameter]
        public List<HomePageBannerDto> GetActiveBanners()
        {
            var list = dbHelper.GetListSP<HomePageBannerDto>("SP_Banner_GetActive");
            return list ?? new List<HomePageBannerDto>();
        }
        [LogParameter]
        public List<HomePageNewsDto> GetLatestNews(HomePageGetLatestNewsRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Limit", request.Limit)
                .Build();

            var list = dbHelper.GetListSP<HomePageNewsDto>("SP_News_GetLatest", pars);
            return list ?? new List<HomePageNewsDto>();
        }
        [LogParameter]
        public HomePageGetNewsByIdResponse GetNewsById(HomePageGetNewsByIdRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ArticleID", request.ArticleID)
                // Required by the deployed SP; this endpoint maps the article result only.
                .AddInput("p_RelatedLimit", 0)
                .Build();

            var result = dbHelper.GetInstanceSP<HomePageGetNewsByIdResponse>("SP_News_GetById", pars);

            if (result == null)
            {
                result = new HomePageGetNewsByIdResponse();
            }
            return result;
        }
        [LogParameter]
        public List<HomePageNewsDto> GetNewsList(HomePageGetNewsListRequest request, out int totalRecords)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_CategoryID", request.CategoryID ?? (object)DBNull.Value)
                .AddInput("p_PageIndex", request.PageIndex)
                .AddInput("p_PageSize", request.PageSize)
                .AddInput("p_LimitPerCategory", request.LimitPerCategory ?? (object)DBNull.Value)
                .AddOutput("p_TotalRecords", MySqlDbType.Int32)
                .Build();

            var list = dbHelper.GetListSP<HomePageNewsDto>("SP_News_GetList", pars);
            totalRecords = pars.GetValue<int>("p_TotalRecords");

            return list ?? new List<HomePageNewsDto>();
        }
        [LogParameter]
        public List<HomePageNewsCategoryDto> GetNewsCategoryList()
        {
            var list = dbHelper.GetListSP<HomePageNewsCategoryDto>("SP_NewsCategory_GetList");
            return list ?? new List<HomePageNewsCategoryDto>();
        }

        public List<HomePageNewsCategoryDto> GetNewsPageCategories()
        {
            const string sql = "SELECT CategoryID, CategoryName, SubTags FROM NewsCategories "
                + "WHERE IsDeleted = 0 AND Status = 'ACTIVE' AND TRIM(CategoryName) = @p_CategoryName";
            return dbHelper.GetList<HomePageNewsCategoryDto>(sql,
                new MySqlParameter("@p_CategoryName", "Tin tức")) ?? new List<HomePageNewsCategoryDto>();
        }

        public List<HomePageNewsDto> GetNewsPageList(HomePageGetNewsListRequest request, out int totalRecords)
        {
            // The public SP has no SubTag filter. Keep its contract for other callers
            // and apply this page's category/tag scope before counting and paging.
            const string fromSql = " FROM NewsArticles a INNER JOIN NewsCategories c ON c.CategoryID = a.CategoryID "
                + "WHERE a.IsDeleted = 0 AND a.Status = 'ACTIVE' AND a.PublishedAt <= NOW() "
                + "AND c.IsDeleted = 0 AND c.Status = 'ACTIVE' AND TRIM(c.CategoryName) = @p_CategoryName "
                + "AND (@p_SubTag IS NULL OR TRIM(a.SubTag) = @p_SubTag) "
                + "AND (@p_CategoryID IS NULL OR a.CategoryID = @p_CategoryID)";
            totalRecords = Convert.ToInt32(dbHelper.ExecuteScalar("SELECT COUNT(*)" + fromSql,
                new MySqlParameter("@p_CategoryName", "Tin tức"),
                new MySqlParameter("@p_CategoryID", request.CategoryID ?? (object)DBNull.Value),
                new MySqlParameter("@p_SubTag", request.SubTag ?? (object)DBNull.Value)));
            const string selectSql = "SELECT a.ArticleID, a.CategoryID, c.CategoryName, a.SubTag, a.Title, a.Description, "
                + "a.ThumbnailUrl, a.PublishedAt, a.Slug, a.CreatedBy, a.ViewCount";
            return dbHelper.GetList<HomePageNewsDto>(selectSql + fromSql
                + " ORDER BY a.PublishedAt DESC, a.ArticleID DESC LIMIT @p_PageSize OFFSET @p_Offset",
                new MySqlParameter("@p_CategoryName", "Tin tức"),
                new MySqlParameter("@p_CategoryID", request.CategoryID ?? (object)DBNull.Value),
                new MySqlParameter("@p_SubTag", request.SubTag ?? (object)DBNull.Value),
                new MySqlParameter("@p_PageSize", request.PageSize),
                new MySqlParameter("@p_Offset", checked((request.PageIndex - 1) * request.PageSize)))
                ?? new List<HomePageNewsDto>();
        }
        [LogParameter]
        public List<HomePageScheduleCalendarDto2> GetScheduleCalendar(HomePageGetScheduleCalendarRequest request, out int responseCode, out string responseMessage)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_Year", request.Year)
                .AddInput("p_Month", request.Month)
                .AddInput("p_ShowID", request.ShowID ?? (object)DBNull.Value)
                .AddOutput("p_ResponseCode", MySqlDbType.Int32)
                .AddOutput("p_ResponseMessage", MySqlDbType.VarChar, 255)
                .Build();

            var result = dbHelper.GetMultipleListsSP("SP_B2C_GetScheduleCalendar", pars, typeof(HomePageScheduleCalendarDto1), typeof(HomePageScheduleCalendarDto2));
            responseCode = pars.GetValue<int>("p_ResponseCode");
            responseMessage = pars.GetValue<string>("p_ResponseMessage");
            var list = ((List<HomePageScheduleCalendarDto2>)result[1]) ?? new();
            return list ?? new List<HomePageScheduleCalendarDto2>();
        }
        [LogParameter]
        public HomePageContactDto GetContact()
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_ContactType", "CUSTOMER")
                .Build();
            var result = dbHelper.GetInstanceSP<HomePageContactDto>("SP_Contact_Get", pars);
            if (result == null)
            {
                result = new HomePageContactDto();
            }
            return result;
        }
        [LogParameter]
        public List<HomePageStaffDto> GetStaffs()
        {
            var list = dbHelper.GetListSP<HomePageStaffDto>("SP_Staff_GetAll");
            return list ?? new List<HomePageStaffDto>();
        }
        [LogParameter]
        public List<HomePageSponsorDto> GetSponsors()
        {
            var list = dbHelper.GetListSP<HomePageSponsorDto>("SP_Sponsor_GetAll");
            return list ?? new List<HomePageSponsorDto>();
        }
        [LogParameter]
        public List<HomePageBannerDto> GetActiveBannersByPage(HomePageGetActiveBannersByPageRequest request)
        {
            var pars = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PageCode", string.IsNullOrEmpty(request.PageCode) ? DBNull.Value : request.PageCode)
                .Build();

            var list = dbHelper.GetListSP<HomePageBannerDto>("SP_Banner_GetActiveByPage", pars);
            return list ?? new List<HomePageBannerDto>();
        }
        [LogParameter]
        public List<HomePageBusinessSectorDto> GetBusinessSectors()
        {
            var list = dbHelper.GetListSP<HomePageBusinessSectorDto>("SP_BusinessSector_GetAll");
            return list ?? new List<HomePageBusinessSectorDto>();
        }
        [LogParameter]
        public List<HomePageSiteCapabilityDto> GetSiteCapabilities()
        {
            var list = dbHelper.GetListSP<HomePageSiteCapabilityDto>("SP_SiteCapability_GetAll");
            return list ?? new List<HomePageSiteCapabilityDto>();
        }

        public async Task<List<SiteServiceDto>> GetSiteServicesAsync(CancellationToken cancellationToken)
        {
            return await dbHelper.GetListSPAsync<SiteServiceDto>("SP_SiteService_GetAll", ContentQueryTimeoutSeconds, cancellationToken);
        }

        public async Task<List<HomePageBannerDto>> GetActiveBannersByPageAsync(HomePageGetActiveBannersByPageRequest request, CancellationToken cancellationToken)
        {
            var parameters = MySqlParameterExtention.CreateMySqlParameters()
                .AddInput("p_PageCode", string.IsNullOrEmpty(request.PageCode) ? DBNull.Value : request.PageCode)
                .Build();
            return await dbHelper.GetListSPAsync<HomePageBannerDto>("SP_Banner_GetActiveByPage", ContentQueryTimeoutSeconds, cancellationToken, parameters);
        }
    }
}
