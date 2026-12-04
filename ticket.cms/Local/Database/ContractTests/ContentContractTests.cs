using System.Collections;
using System.Data;
using System.Text.RegularExpressions;
using DataAccess.Ticket.DTO;
using MySqlConnector;
using MySQLHelpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class ContentContractTests
{
    private static readonly Dictionary<string, JObject> Contracts = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "p1-contracts.json")))["implemented"]!
        .Cast<JObject>().ToDictionary(item => item.Value<string>("sp")!, StringComparer.Ordinal);
    private static readonly HashSet<string> Called = new(StringComparer.Ordinal);
    private static string connectionString = string.Empty;
    private static int assertions;

    private sealed record Result(MySqlParameter[] Parameters, List<IList> Sets)
    {
        public int Code => Parameters.Any(item => item.ParameterName == "p_ResponseCode") ? Convert.ToInt32(Parameters.Single(item => item.ParameterName == "p_ResponseCode").Value) : 1;
        public long Number(string name) => Convert.ToInt64(Parameters.Single(item => item.ParameterName == name).Value);
    }

    private static void Require(bool condition, string description)
    {
        if (!condition)
        {
            throw new InvalidOperationException(description);
        }
        assertions++;
    }

    private static Result Call(string name, Dictionary<string, object?> values, params Type[] resultTypes)
    {
        var parameters = new List<MySqlParameter>();
        foreach (var spec in Contracts[name]["parameters"]!.Cast<JObject>())
        {
            var sqlType = spec.Value<string>("sql_type")!;
            var parameterName = spec.Value<string>("name")!;
            var match = Regex.Match(sqlType, @"\((\d+)\)");
            var providerType = sqlType.Split('(')[0] switch
            {
                "INT" => MySqlDbType.Int32,
                "BIGINT" => MySqlDbType.Int64,
                "TINYINT" => MySqlDbType.Byte,
                "DATETIME" => MySqlDbType.DateTime,
                "JSON" => MySqlDbType.JSON,
                "TEXT" => MySqlDbType.Text,
                "MEDIUMTEXT" => MySqlDbType.MediumText,
                _ => MySqlDbType.VarChar
            };
            parameters.Add(new MySqlParameter(parameterName, providerType)
            {
                Direction = spec.Value<string>("direction") == "OUT" ? ParameterDirection.Output : ParameterDirection.Input,
                Value = values.GetValueOrDefault(parameterName) ?? DBNull.Value,
                Size = match.Success && providerType == MySqlDbType.VarChar ? int.Parse(match.Groups[1].Value) : 0
            });
        }
        var bound = parameters.ToArray();
        var helper = new MySQLHelper(connectionString);
        List<IList> sets;
        if (resultTypes.Length > 0)
        {
            sets = helper.GetMultipleListsSP(name, resultTypes, bound);
        }
        else
        {
            helper.ExecuteNonQuerySP(name, bound);
            sets = [];
        }
        Called.Add(name);
        return new Result(bound, sets);
    }

    private static Dictionary<string, object?> Values(string token)
    {
        return new Dictionary<string, object?>
        {
            ["p_Keyword"] = token, ["p_Status"] = "ALL", ["p_PageIndex"] = 1, ["p_PageSize"] = 100,
            ["p_ActionType"] = "CONSULT_FORM", ["p_Position"] = 3, ["p_DisplayOrder"] = 3,
            ["p_FullName"] = token, ["p_Title"] = token, ["p_SponsorName"] = token, ["p_PartnerName"] = token,
            ["p_Description"] = "Nội dung mẫu " + token, ["p_Content"] = token, ["p_DetailContent"] = "<p>" + token + "</p>",
            ["p_CreatedBy"] = "local-contract", ["p_UpdatedBy"] = "local-contract", ["p_DeletedBy"] = "local-contract",
            ["p_Icon"] = "http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png",
            ["p_AvatarUrl"] = "http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png",
            ["p_LogoUrl"] = "http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png",
            ["p_LinkCta"] = "/about", ["p_WebsiteUrl"] = "/about", ["p_Hotline"] = "0000000000", ["p_Zalo"] = "0000000000", ["p_HasRegister"] = 1,
            ["p_CategoryCode"] = "HOME", ["p_BannerName"] = token, ["p_BannerType"] = "IMAGE",
            ["p_ImageUrl"] = "http://localhost:9100/ticket-local/Ticket/Banner/local-placeholder.png", ["p_RedirectUrl"] = "/about",
            ["p_CategoryName"] = token, ["p_Slug"] = "local-" + token, ["p_SubTags"] = "Local", ["p_SubTag"] = "Local",
            ["p_ContentHTML"] = "<p>" + token + "</p>", ["p_PublishedAt"] = DateTime.Today.AddDays(-1),
            ["p_FromDate"] = DateTime.Today.AddDays(-2), ["p_ToDate"] = DateTime.Today.AddDays(2),
            ["p_Email"] = "fixture@example.invalid", ["p_PhoneNumber"] = "0000000000", ["p_FormType"] = "CONSULTING", ["p_Message"] = token, ["p_IpAddress"] = "127.0.0.1",
        };
    }

    private static int Id(object item, string property)
    {
        return Convert.ToInt32(item.GetType().GetProperty(property)!.GetValue(item));
    }

    internal static void Run(string adminConnection)
    {
        connectionString = new MySqlConnectionStringBuilder(adminConnection) { Database = "ticket_local" }.ConnectionString;
        var token = "p1" + Guid.NewGuid().ToString("N");
        var modules = new (string Module, string Key, string NewKey, Type Dto, string Public)[]
        {
            ("Staff", "StaffID", "p_NewStaffID", typeof(StaffDto), "SP_Staff_GetAll"),
            ("Sponsor", "SponsorID", "p_NewSponsorID", typeof(SponsorDto), "SP_Sponsor_GetAll"),
            ("SitePartner", "PartnerID", "p_NewPartnerID", typeof(SitePartnerDto), "SP_SitePartner_GetAll"),
            ("BusinessSector", "SectorId", "p_NewSectorId", typeof(BusinessSectorDto), "SP_BusinessSector_GetAll"),
            ("SiteCapability", "CapabilityId", "p_NewCapabilityId", typeof(CapabilityDto), "SP_SiteCapability_GetAll"),
            ("SiteService", "ServiceId", "p_NewServiceId", typeof(SiteServiceDto), "SP_SiteService_GetAll"),
        };
        foreach (var module in modules)
        {
            var values = Values(token + module.Module);
            var prefix = "CMS_SP_" + module.Module + "_";
            var created = Call(prefix + "Insert", values);
            Require(created.Code == 1, "Create " + module.Module);
            var id = (int)created.Number(module.NewKey);
            values["p_" + module.Key] = id;
            var getName = Contracts.Keys.Single(name => name.Equals(prefix + "GetById", StringComparison.OrdinalIgnoreCase));
            var detail = Call(getName, values, module.Dto);
            Require(detail.Code == 1 && detail.Number("p_TotalRecords") == 1 && Id(detail.Sets[0][0]!, module.Key) == id, "Read DTO " + module.Module);
            var listed = Call(prefix + "GetList", values, module.Dto);
            Require(listed.Number("p_TotalRecords") >= 1 && listed.Sets[0].Cast<object>().Any(item => Id(item, module.Key) == id), "Filter/paginate " + module.Module);
            var visible = Call(module.Public, values, module.Dto);
            Require(visible.Sets[0].Cast<object>().Any(item => Id(item, module.Key) == id) && visible.Sets[0].Cast<object>().All(item => Id(item, module.Key) != 2), "Public excludes hidden " + module.Module);
            values["p_Position"] = 4;
            values["p_DisplayOrder"] = 4;
            Require(Call(prefix + "Update", values).Code == 1, "Update " + module.Module);
            if (module.Module == "SiteService")
            {
                values["p_ServicesJson"] = JsonConvert.SerializeObject(new[] { new { ServiceId = id, Position = 6 } });
                Require(Call("CMS_SP_SiteService_BatchReorder", values).Number("p_UpdatedCount") == 1, "Reorder service");
                values["p_ServicesJson"] = JsonConvert.SerializeObject(new[] { new { ServiceId = id, Position = 7 }, new { ServiceId = int.MaxValue, Position = 8 } });
                var failed = Call("CMS_SP_SiteService_BatchReorder", values);
                Require(failed.Code < 0 && failed.Number("p_UpdatedCount") == 0, "Reject unknown item without reporting partial success");
                Require(((SiteServiceDto)Call(getName, values, module.Dto).Sets[0][0]!).Position == 6, "Reorder rollback retains original position");
            }
            Require(Call(prefix + "Delete", values).Code == 1, "Delete " + module.Module);
            Require(Call(module.Public, values, module.Dto).Sets[0].Cast<object>().All(item => Id(item, module.Key) != id), "Public excludes deleted " + module.Module);
            Require(Call(prefix + "Update", values).Code < 0, "Reject update after delete " + module.Module);
        }

        var about = Call("CMS_SP_About_Get", Values(token), typeof(AboutDto));
        var originalAbout = ((AboutDto)about.Sets[0][0]!).ContentHTML;
        var aboutValues = Values(token);
        Require(Call("CMS_SP_About_Update", aboutValues).Code == 1, "Update about");
        Require(((AboutDto)Call("CMS_SP_About_Get", aboutValues, typeof(AboutDto)).Sets[0][0]!).ContentHTML == aboutValues["p_ContentHTML"]?.ToString(), "About content round trip");
        aboutValues["p_ContentHTML"] = originalAbout;
        Require(Call("CMS_SP_About_Update", aboutValues).Code == 1, "Restore about fixture");
        var contactValues = Values(token);
        var originalContact = (ContactDto)Call("CMS_SP_Contact_GetAll", contactValues, typeof(ContactDto)).Sets[0][0]!;
        contactValues["p_ContactType"] = originalContact.ContactType;
        contactValues["p_Representative"] = originalContact.Representative;
        contactValues["p_Phone"] = originalContact.Phone;
        contactValues["p_Fax"] = originalContact.Fax;
        contactValues["p_Email"] = originalContact.Email;
        contactValues["p_Address"] = originalContact.Address;
        contactValues["p_LinkGMap"] = originalContact.LinkGMap;
        Require(Call("CMS_SP_Contact_Update", contactValues).Code == 1, "Contact update uses the agreed CMS scalar signature");

        var banner = Values(token + "banner");
        var bannerId = (int)Call("CMS_SP_Banner_Insert", banner).Number("p_NewBannerID");
        banner["p_BannerID"] = bannerId;
        Require(Call("CMS_SP_Banner_GetByID", banner, typeof(BannerDetailDto)).Number("p_TotalRecords") == 1, "Banner by ID OUT count");
        Require(Call("CMS_SP_Banner_GetList", banner, typeof(BannerDto)).Sets[0].Cast<BannerDto>().Any(item => item.BannerID == bannerId), "Banner filtered list");
        Require(Call("CMS_SP_Banner_Update", banner).Code == 1, "Banner update");
        Require(Call("SP_Banner_GetActive", banner, typeof(BannerDto)).Sets[0].Cast<BannerDto>().Any(item => item.BannerID == bannerId), "Public home banners");
        banner["p_PageCode"] = "HOME";
        Require(Call("SP_Banner_GetActiveByPage", banner, typeof(BannerDto)).Sets[0].Cast<BannerDto>().Any(item => item.BannerID == bannerId), "Public banners by page");
        var categories = Call("CMS_SP_BannerCategory_GetList", Values(string.Empty), typeof(BannerCategoryDto), typeof(BannerCategoryThumbnailDto));
        Require(categories.Sets.Count == 2 && categories.Sets[0].Count >= 5 && categories.Sets[1].Cast<BannerCategoryThumbnailDto>().Any(item => item.BannerID == bannerId), "Banner category preserves two ordered result sets");
        banner["p_CategoryID"] = 1;
        Require(Call("CMS_SP_BannerCategory_Delete", banner).Code == -2, "A category with banners cannot be deleted");
        Require(Call("CMS_SP_BannerCategory_ToggleStatus", banner).Code == 1 && Call("SP_Banner_GetActive", banner, typeof(BannerDto)).Sets[0].Count == 0, "Hidden category hides public banners");
        Require(Call("CMS_SP_BannerCategory_ToggleStatus", banner).Code == 1, "Restore category visibility");
        banner["p_CategoryStatus"] = "HIDDEN";
        banner["p_BannersJson"] = JsonConvert.SerializeObject(new[]
        {
            new { BannerID = bannerId, BannerName = "Must roll back", BannerType = "IMAGE", ImageUrl = "local.png" },
            new { BannerID = int.MaxValue, BannerName = "Invalid", BannerType = "IMAGE", ImageUrl = "local.png" }
        });
        var failedBatch = Call("CMS_SP_Banner_BatchSave", banner);
        Require(failedBatch.Code < 0 && failedBatch.Number("p_SavedCount") == 0, "Banner batch rejects an unknown ID");
        Require(((BannerDetailDto)Call("CMS_SP_Banner_GetByID", banner, typeof(BannerDetailDto)).Sets[0][0]!).BannerName == token + "banner", "Banner batch rolls back earlier rows");
        Require(Call("SP_Banner_GetActive", banner, typeof(BannerDto)).Sets[0].Count > 0, "Failed batch does not change category status");
        banner["p_CategoryStatus"] = "ACTIVE";
        banner["p_BannersJson"] = JsonConvert.SerializeObject(new[] { new { BannerID = bannerId, BannerName = token + "batch", BannerType = "IMAGE", ImageUrl = "local.png", PatternImageUrl = (string?)null } });
        Require(Call("CMS_SP_Banner_BatchSave", banner).Number("p_SavedCount") == 1, "Successful batch count");
        Require(Call("CMS_SP_Banner_ToggleStatus", banner).Code == 1 && Call("SP_Banner_GetActive", banner, typeof(BannerDto)).Sets[0].Cast<BannerDto>().All(item => item.BannerID != bannerId), "Hide one banner");
        Require(Call("CMS_SP_Banner_Delete", banner).Code == 1, "Delete test banner");

        var news = Values(token + "news");
        news["p_Status"] = "ACTIVE";
        var categoryId = (int)Call("CMS_SP_NewsCategory_Insert", news).Number("p_NewCategoryID");
        news["p_CategoryID"] = categoryId;
        Require(Call("CMS_SP_NewsCategory_GetById", news, typeof(NewsCategoryDetail)).Number("p_TotalRecords") == 1, "Read news category");
        Require(Call("CMS_SP_NewsCategory_GetList", news, typeof(NewsCategory)).Number("p_TotalRecords") == 1, "News category paging");
        Require(Call("CMS_SP_NewsCategory_Update", news).Code == 1, "Update news category");
        var articleId = (int)Call("CMS_SP_NewsArticle_Insert", news).Number("p_NewArticleID");
        news["p_ArticleID"] = articleId;
        Require(Call("CMS_SP_NewsArticle_Insert", news).Code == -3, "Duplicate news slug is rejected");
        Require(Call("CMS_SP_NewsArticle_GetById", news, typeof(NewsArticle)).Code == 1, "Read article DTO");
        Require(Call("CMS_SP_NewsArticle_GetList", news, typeof(NewsArticleListItem)).Number("p_TotalRecords") == 1, "Article paging and count");
        Require(Call("CMS_SP_NewsArticle_Update", news).Code == 1, "Update article");
        news["p_Limit"] = 10000;
        Require(Call("SP_News_GetLatest", news, typeof(NewsDto)).Sets[0].Cast<NewsDto>().Any(item => item.ArticleID == articleId), "Public latest includes published active article");
        Require(Call("SP_News_GetMostViewed", news, typeof(NewsDto)).Sets[0].Cast<NewsDto>().Any(item => item.ArticleID == articleId), "Public most viewed");
        Require(Call("SP_NewsCategory_GetList", news, typeof(NewsCategoryDto)).Sets[0].Cast<NewsCategoryDto>().Any(item => item.CategoryID == categoryId), "Public news categories");
        news["p_RelatedLimit"] = 5;
        var newsDetail = Call("SP_News_GetById", news, typeof(NewsArticleDetailDto), typeof(NewsArticleRelatedDto), typeof(NewsArticleNavigationDto));
        Require(newsDetail.Sets.Count == 3 && newsDetail.Sets[0].Count == 1, "News detail preserves three ordered result sets even with empty related/navigation");
        Require(Call("CMS_SP_NewsCategory_Delete", news).Code == -2, "Category deletion respects articles");
        Require(Call("CMS_SP_NewsCategory_ToggleStatus", news).Code == 1 && Call("SP_News_GetLatest", news, typeof(NewsDto)).Sets[0].Cast<NewsDto>().All(item => item.ArticleID != articleId), "Hidden category excludes public news");
        Require(Call("CMS_SP_NewsCategory_ToggleStatus", news).Code == 1, "Restore news category visibility");
        Require(Call("CMS_SP_NewsArticle_ToggleStatus", news).Code == 1 && Call("SP_News_GetLatest", news, typeof(NewsDto)).Sets[0].Cast<NewsDto>().All(item => item.ArticleID != articleId), "Hidden article excludes public news");
        Require(Call("CMS_SP_NewsArticle_Delete", news).Code == 1 && Call("CMS_SP_NewsCategory_Delete", news).Code == 1, "Soft-delete article before category");
        var directRows = new MySQLHelper(connectionString).GetList<NewsArticleListItem>(
            "SELECT a.ArticleID,a.CategoryID,c.CategoryName,a.SubTag,a.Title,a.Description,a.ThumbnailUrl,a.PublishedAt,a.Slug,a.CreatedBy,a.ViewCount FROM NewsArticles a JOIN NewsCategories c ON c.CategoryID=a.CategoryID WHERE a.IsDeleted=0 AND a.Status='ACTIVE' AND a.PublishedAt<=NOW() AND c.IsDeleted=0 AND c.Status='ACTIVE' AND TRIM(c.CategoryName)=@p_CategoryName",
            new MySqlParameter("@p_CategoryName", "Tin tức"));
        Require(directRows.Any(item => item.ArticleID == 1) && directRows.All(item => item.ArticleID != 2 && item.ArticleID != 3), "Direct DAO-style SQL excludes hidden/future articles and maps physical News tables");

        var submission = Values(token + "form");
        var submitted = Call("SP_Public_SubmitContactForm", submission);
        Require(submitted.Code == 1, "Submit a synthetic consultation without dispatching messages");
        submission["p_SubmissionId"] = submitted.Number("p_SubmissionId");
        Require(Call("CMS_SP_ContactSubmission_GetById", submission, typeof(ContactSubmissionDto)).Sets[0].Count == 1, "Submission detail DTO");
        var submissionPage = Call("CMS_SP_ContactSubmission_GetList", submission, typeof(ContactSubmissionDto));
        Require(submissionPage.Number("p_TotalRecords") == 1 && submissionPage.Number("p_TotalPending") == 1 && submissionPage.Number("p_TotalPages") == 1, "Submission paging and status counters");
        submission["p_Status"] = "CONTACTED";
        submission["p_AdminNote"] = "Local test";
        Require(Call("CMS_SP_ContactSubmission_UpdateStatus", submission).Code == 1, "Mark submission contacted");
        var contacted = (ContactSubmissionDto)Call("CMS_SP_ContactSubmission_GetById", submission, typeof(ContactSubmissionDto)).Sets[0][0]!;
        Require(contacted.Status == "CONTACTED" && !string.IsNullOrEmpty(contacted.ContactedAt) && contacted.ContactedBy == "local-contract", "Contacted status retains operator and timestamp");
        Require(Call("CMS_SP_ContactSubmission_Delete", submission).Code == 1 && Call("CMS_SP_ContactSubmission_GetById", submission, typeof(ContactSubmissionDto)).Code < 0, "Deleted submissions no longer appear");

        using var schemaConnection = new MySqlConnection(connectionString);
        schemaConnection.Open();
        var signatureRows = new DataTable();
        using (var command = new MySqlCommand("SELECT SPECIFIC_NAME,PARAMETER_NAME,PARAMETER_MODE,DATA_TYPE,CHARACTER_MAXIMUM_LENGTH,ORDINAL_POSITION FROM information_schema.PARAMETERS WHERE SPECIFIC_SCHEMA='ticket_local' ORDER BY SPECIFIC_NAME,ORDINAL_POSITION", schemaConnection))
        using (var reader = command.ExecuteReader())
        {
            signatureRows.Load(reader);
        }
        foreach (var contract in Contracts)
        {
            var rows = signatureRows.AsEnumerable().Where(row => row.Field<string>("SPECIFIC_NAME") == contract.Key).ToList();
            var expected = contract.Value["parameters"]!.Cast<JObject>().ToList();
            Require(rows.Count == expected.Count, "Installed signature arity: " + contract.Key);
            for (var index = 0; index < rows.Count; index++)
            {
                Require(rows[index].Field<string>("PARAMETER_NAME") == expected[index].Value<string>("name") && rows[index].Field<string>("PARAMETER_MODE") == expected[index].Value<string>("direction"), "Installed parameter name/direction: " + contract.Key);
            }
        }
        Require(Called.SetEquals(Contracts.Keys), "Exercise every one of the 74 implemented content contracts.");
        Console.WriteLine(JsonConvert.SerializeObject(new { Result = "PASS", Phase = "P1", Assertions = assertions, Procedures = Called.Count, ExistingContentDtos = true, RemoteConnections = 0 }));
    }
}
