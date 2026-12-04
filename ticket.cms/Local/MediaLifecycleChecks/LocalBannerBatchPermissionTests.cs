using APIs.Admin.Helpers;
using DataAccess.AdminAPI.DTO;
using DataAccess.Ticket.DTO;
using Model.Admin;
using Xunit;

namespace MediaLifecycleChecks;

public sealed class LocalBannerBatchPermissionTests
{
    private const string Root = "http://localhost:9100/ticket-local/Ticket/";

    private static (BannerBatchSave_RequestData Request, BannerCategoryDto Category, List<BannerDto> Rows) Fixture()
    {
        var rows = new List<BannerDto>
        {
            new() { BannerID = 1, CategoryID = 7, CategoryCode = "HOME", BannerName = "A", BannerType = "IMAGE", Position = 1, ImageUrl = "Banner/a.png" },
            new() { BannerID = 2, CategoryID = 7, CategoryCode = "HOME", BannerName = "V", BannerType = "VIDEO", Position = 2, ImageUrl = "Banner/v.png", VideoUrl = "https://localhost/video.mp4" },
            new() { BannerID = 3, CategoryID = 7, CategoryCode = "HOME", BannerName = "B", BannerType = "IMAGE", Position = 3, ImageUrl = "Banner/b.png" }
        };
        var request = new BannerBatchSave_RequestData
        {
            CategoryCode = "HOME", CategoryStatus = "ACTIVE", UpdatedBy = "actor",
            Banners = rows.Select(row => new BannerBatchItem_RequestData
            {
                BannerID = row.BannerID, BannerName = row.BannerName, BannerType = row.BannerType,
                ImageUrl = Root + row.ImageUrl, VideoUrl = row.VideoUrl
            }).ToList()
        };
        return (request, new BannerCategoryDto { CategoryID = 7, CategoryCode = "HOME", Status = "ACTIVE" }, rows);
    }

    [Theory]
    [InlineData("insert", true, false, false, true)]
    [InlineData("insert", false, true, false, false)]
    [InlineData("delete", false, false, true, true)]
    [InlineData("delete", false, true, false, false)]
    [InlineData("update", false, true, false, true)]
    [InlineData("update", true, false, true, false)]
    [InlineData("reorder", false, true, false, true)]
    [InlineData("reorder", true, false, true, false)]
    [InlineData("mixed", true, false, true, true)]
    [InlineData("mixed", true, true, false, false)]
    [InlineData("mixed", false, true, true, false)]
    [InlineData("status", false, true, false, true)]
    [InlineData("status", true, false, true, false)]
    public void EachOperationNeedsItsOwnGrant(string operation, bool insert, bool update, bool delete, bool expected)
    {
        var state = Fixture();
        if (operation is "insert" or "mixed")
        {
            state.Request.Banners.Add(new BannerBatchItem_RequestData { BannerName = "New", BannerType = "IMAGE", ImageUrl = Root + "Banner/new.png" });
        }
        if (operation is "delete" or "mixed")
        {
            state.Request.Banners.RemoveAt(2);
        }
        if (operation == "update")
        {
            state.Request.Banners[0].Title = "New title";
        }
        if (operation == "reorder")
        {
            (state.Request.Banners[0], state.Request.Banners[2]) = (state.Request.Banners[2], state.Request.Banners[0]);
        }
        if (operation == "status")
        {
            state.Request.CategoryStatus = "HIDDEN";
        }
        Assert.Equal(expected, LocalBannerBatchPermission.CanSave(state.Request, new UserFunction
        {
            IsGrant = true, FunctionID = 7, IsInsert = insert, IsUpdate = update, IsDelete = delete
        }, state.Category, state.Rows, Root));
    }

    [Fact]
    public void DeleteOnlyCanKeepVideoInItsCanonicalSlotAfterRemovingFirstImage()
    {
        var state = Fixture();
        state.Request.Banners = new() { state.Request.Banners[2], state.Request.Banners[1] };
        Assert.True(LocalBannerBatchPermission.CanSave(state.Request, new UserFunction { IsGrant = true, FunctionID = 7, IsDelete = true }, state.Category, state.Rows, Root));
        Assert.False(LocalBannerBatchPermission.CanSave(state.Request, new UserFunction { IsGrant = true, FunctionID = 7, IsUpdate = true }, state.Category, state.Rows, Root));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("duplicate")]
    [InlineData("wrong-category")]
    [InlineData("missing-category")]
    [InlineData("readonly")]
    [InlineData("revoked")]
    public void InvalidOwnershipOrPermissionFailsClosed(string problem)
    {
        var state = Fixture();
        var permission = new UserFunction { IsGrant = true, FunctionID = 7, IsInsert = true, IsUpdate = true, IsDelete = true };
        if (problem == "foreign")
        {
            state.Request.Banners[0].BannerID = 999;
        }
        if (problem == "duplicate")
        {
            state.Request.Banners[2].BannerID = 1;
        }
        if (problem == "wrong-category")
        {
            state.Rows[0].CategoryID = 999;
        }
        if (problem == "missing-category")
        {
            Assert.False(LocalBannerBatchPermission.CanSave(state.Request, permission, null, state.Rows, Root));
            return;
        }
        if (problem == "readonly")
        {
            permission.IsInsert = permission.IsUpdate = permission.IsDelete = false;
        }
        if (problem == "revoked")
        {
            permission.IsGrant = false;
        }
        Assert.False(LocalBannerBatchPermission.CanSave(state.Request, permission, state.Category, state.Rows, Root));
    }

    [Fact]
    public void ExistingNullTextAndVideoFieldsCannotBeChangedWithInsertPermission()
    {
        var state = Fixture();
        var permission = new UserFunction { IsGrant = true, FunctionID = 7, IsInsert = true };
        Assert.True(LocalBannerBatchPermission.CanSave(state.Request, permission, state.Category, state.Rows, Root));
        state.Request.Banners[0].Title = "";
        Assert.False(LocalBannerBatchPermission.CanSave(state.Request, permission, state.Category, state.Rows, Root));
        state.Request.Banners[0].Title = null;
        state.Request.Banners[1].VideoUrl = "https://localhost/changed.mp4";
        Assert.False(LocalBannerBatchPermission.CanSave(state.Request, permission, state.Category, state.Rows, Root));
    }
}
