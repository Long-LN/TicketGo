using System.ComponentModel.DataAnnotations;
using APIs.Admin.Helpers;
using CMS.Helpers;
using CMS.Models;
using DataAccess.AdminAPI.DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Model.Admin;
using Xunit;

namespace Security.Tests;

public class BannerSecurityTests
{
    [Theory]
    [InlineData(null, null, false)]
    [InlineData("short", "short", false)]
    [InlineData("12345678901234567890123456789012", null, false)]
    [InlineData("12345678901234567890123456789012", "wrong", false)]
    [InlineData("12345678901234567890123456789012", "12345678901234567890123456789012", true)]
    public void BannerMutationsRequireMatchingDeploymentSecret(string? configured, string? supplied, bool allowed)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalApi:BannerMutationKey"] = configured
        }).Build();
        var http = new DefaultHttpContext();
        if (supplied != null) http.Request.Headers[BannerMutationKeyFilter.HeaderName] = supplied;
        var context = new AuthorizationFilterContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), new List<IFilterMetadata>());

        new BannerMutationKeyFilter(config).OnAuthorization(context);

        if (allowed) Assert.Null(context.Result);
        else Assert.IsType<UnauthorizedResult>(context.Result);
    }

    [Fact]
    public void ReadAndUpdatePermissionsRemainIndependent()
    {
        var permission = new UserFunction { IsGrant = true, IsRead = false, IsUpdate = true };

        Assert.False(AllowPermissionFilter.HasPermissionAllowed(permission, new[] { "IsRead" }));
        Assert.True(AllowPermissionFilter.HasPermissionAllowed(permission, new[] { "IsUpdate" }));
        Assert.False(AllowPermissionFilter.HasPermissionAllowed(new UserFunction(), Array.Empty<string>()));
    }

    [Fact]
    public void EmptyImageBatchPassesRequestValidation()
    {
        var request = new BannerBatchSave_Req
        {
            CategoryCode = "HOME", CategoryStatus = "ACTIVE", Banners = new(), ExpectedRevision = new string('A', 64)
        };

        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
        var apiRequest = new BannerBatchSave_RequestData
        {
            CategoryCode = "HOME", CategoryStatus = "ACTIVE", UpdatedBy = "editor", Banners = new()
        };
        Assert.True(Validator.TryValidateObject(apiRequest, new ValidationContext(apiRequest),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Theory]
    [InlineData("IMAGE")]
    [InlineData("VIDEO")]
    public void BannerUpdateMayRetainExistingMediaWhenUrlIsNull(string bannerType)
    {
        var request = new BannerUpdate_RequestData
        {
            BannerID = 1, BannerName = "Banner", BannerType = bannerType,
            Position = 1, UpdatedBy = "editor", ImageUrl = null, VideoUrl = null
        };

        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Theory]
    [InlineData("IMAGE")]
    [InlineData("VIDEO")]
    public void BannerInsertStillRequiresItsMediaUrl(string bannerType)
    {
        var request = new BannerInsert_RequestData
        {
            CategoryCode = "HOME", BannerName = "Banner", BannerType = bannerType,
            Position = 1, CreatedBy = "editor", ImageUrl = null, VideoUrl = null
        };

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Fact]
    public void BannerUpdateStillRejectsAnUnsafeProvidedVideoUrl()
    {
        var request = new BannerUpdate_RequestData
        {
            BannerID = 1, BannerName = "Banner", BannerType = "VIDEO",
            Position = 1, UpdatedBy = "editor", VideoUrl = "javascript:alert(1)"
        };

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Theory]
    [InlineData("/\\evil.example")]
    [InlineData("/%5cevil.example")]
    public void BannerRejectsAmbiguousInternalRedirect(string redirect)
    {
        var request = new BannerInsert_RequestData
        {
            CategoryCode = "HOME", BannerName = "Banner", BannerType = "IMAGE",
            Position = 1, CreatedBy = "editor", ImageUrl = "https://cdn.example/banner.png",
            RedirectUrl = redirect
        };

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request),
            new List<ValidationResult>(), validateAllProperties: true));
    }

    [Theory]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.BatchSaveBanners))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.DeleteBannerCategory))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.ToggleBannerCategoryStatus))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.InsertBanner))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.UpdateBanner))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.DeleteBanner))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.ToggleBannerStatus))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.GetListBanner))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.GetDetailBanner))]
    [InlineData(nameof(APIs.Admin.Controllers.SystemManageController.GetBannerCategories))]
    public void NewBannerMutationsAreProtected(string action)
    {
        var method = typeof(APIs.Admin.Controllers.SystemManageController).GetMethod(action)!;
        Assert.Single(method.GetCustomAttributes(typeof(BannerMutationKeyAttribute), true));
    }

}
